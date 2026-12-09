
// 文件：AuthService.cs
// 作用：登录认证、按角色加载菜单、修改密码。
// 说明：菜单权限来自 app_menu + app_right；密码校验委托给 PasswordHasher。
using MySqlConnector;

namespace FarmApp.Core;

/// <summary>
/// 认证与授权服务。
/// </summary>
public sealed class AuthService
{
    private readonly Db _db;

    /// <summary>构造函数：注入数据库访问对象。</summary>
    public AuthService(Db db) => _db = db;

    /// <summary>
    /// 校验登录名和密码。
    /// </summary>
    /// <returns>成功返回 AppUser；用户不存在、被禁用或密码错误返回 null。</returns>
    public AppUser? Login(string login, string password)
    {
        // 使用参数化查询，login 中的引号不会改变 SQL 结构。
        var dt = _db.Query("""
            SELECT u.id_user, u.login, u.password_hash, u.password_salt,
                   u.full_name, r.code AS role_code, r.name AS role_name
            FROM `app_user` u
            JOIN `app_role` r ON r.id_role = u.id_role
            WHERE u.login = @login AND u.active = 1
            LIMIT 1
            """, new MySqlParameter("@login", login));
        if (dt.Rows.Count == 0) return null;
        var row = dt.Rows[0];

        // 用数据库中的盐重新计算哈希，再与保存的哈希做固定时间比较。
        if (!PasswordHasher.Verify(password, row["password_salt"].ToString()!, row["password_hash"].ToString()!))
            return null;

        return new AppUser(
            Convert.ToInt32(row["id_user"]), row["login"].ToString()!,
            row["full_name"].ToString()!, row["role_code"].ToString()!,
            row["role_name"].ToString()!);
    }

    /// <summary>
    /// 加载指定角色的菜单树。
    /// 先查出所有菜单和该角色的权限，再按 parent_id 组装成树。
    /// </summary>
    /// <param name="roleId">app_role.id_role。</param>
    public List<MenuItem> LoadMenu(int roleId)
    {
        // LEFT JOIN 保证没有配置权限的菜单也能查出来，权限字段用 COALESCE 变成 0。
        var dt = _db.Query("""
            SELECT m.id_menu, m.parent_id, m.name, m.module, m.page, m.sort_order,
                   COALESCE(r.can_read,0) can_read,
                   COALESCE(r.can_create,0) can_create,
                   COALESCE(r.can_edit,0) can_edit,
                   COALESCE(r.can_delete,0) can_delete
            FROM `app_menu` m
            LEFT JOIN `app_right` r ON r.id_menu = m.id_menu AND r.id_role = @role
            ORDER BY m.sort_order, m.id_menu
            """, new MySqlParameter("@role", roleId));

        // 先转换成 MenuItem 列表。
        var all = dt.Rows.Cast<System.Data.DataRow>().Select(row => new MenuItem
        {
            Id = Convert.ToInt32(row["id_menu"]),
            ParentId = row["parent_id"] == DBNull.Value ? null : Convert.ToInt32(row["parent_id"]),
            Name = row["name"].ToString()!,
            Module = row["module"].ToString()!,
            Page = row["page"] == DBNull.Value ? null : row["page"].ToString(),
            SortOrder = Convert.ToInt32(row["sort_order"]),
            CanRead = Convert.ToInt32(row["can_read"]) != 0,
            CanCreate = Convert.ToInt32(row["can_create"]) != 0,
            CanEdit = Convert.ToInt32(row["can_edit"]) != 0,
            CanDelete = Convert.ToInt32(row["can_delete"]) != 0,
        }).ToList();

        // 用局部函数递归挂接子菜单。
        foreach (var item in all.Where(x => x.ParentId is null))
            Attach(item);

        void Attach(MenuItem parent)
        {
            foreach (var child in all.Where(x => x.ParentId == parent.Id))
            {
                parent.Children.Add(child);
                Attach(child);
            }
        }

        // 父菜单只要自己可读，或至少有一个可见子菜单，就显示。
        bool Visible(MenuItem m) => m.CanRead || m.Children.Any(Visible);
        return all.Where(x => x.ParentId is null && Visible(x)).ToList();
    }

    /// <summary>
    /// 修改密码：先验证旧密码，再生成新盐和新哈希，最后 UPDATE app_user。
    /// </summary>
    /// <returns>旧密码正确并更新成功返回 true，否则 false。</returns>
    public bool ChangePassword(int userId, string oldPassword, string newPassword)
    {
        var dt = _db.Query("SELECT password_hash, password_salt FROM `app_user` WHERE id_user=@id",
            new MySqlParameter("@id", userId));
        if (dt.Rows.Count == 0) return false;
        var row = dt.Rows[0];

        // 旧密码必须匹配，防止他人直接改密码。
        if (!PasswordHasher.Verify(oldPassword, row["password_salt"].ToString()!, row["password_hash"].ToString()!))
            return false;

        // 每次修改都换新盐，旧哈希彻底失效。
        var salt = PasswordHasher.NewSalt();
        var hash = PasswordHasher.Hash(newPassword, salt);
        _db.Execute("UPDATE `app_user` SET password_hash=@h, password_salt=@s WHERE id_user=@id",
            new MySqlParameter("@h", hash), new MySqlParameter("@s", salt),
            new MySqlParameter("@id", userId));
        return true;
    }
}
