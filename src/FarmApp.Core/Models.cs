// ============================================================
// 文件：Models.cs
// 作用：定义数据库连接配置、登录用户、菜单、表结构元数据和下拉选项等模型。
// 说明：这些类只保存数据，不直接访问数据库，供 Core、Modules 和主程序共用。
// ============================================================
using System.Data;

namespace FarmApp.Core;

/// <summary>
/// 数据库连接配置。
/// 可以从 appsettings.json 读取，也可以直接用 RawConnectionString 覆盖。
/// </summary>
public sealed class DbConfig
{
    /// <summary>MySQL 服务器地址。</summary>
    public string Host { get; set; } = "127.0.0.1";

    /// <summary>MySQL 端口，默认 3306。</summary>
    public int Port { get; set; } = 3306;

    /// <summary>数据库名。</summary>
    public string Database { get; set; } = "farm_enterprise";

    /// <summary>应用程序使用的 MySQL 账号（不是 root）。</summary>
    public string User { get; set; } = "farm_app";

    /// <summary>应用程序账号的密码。</summary>
    public string Password { get; set; } = "FarmApp_2026!";

    /// <summary>
    /// 完整连接字符串。若不为空，则优先于 Host/Port/Database/User/Password。
    /// 环境变量 FARMAPP_CONNECTION 也会写入这里。
    /// </summary>
    public string? RawConnectionString { get; set; }

    /// <summary>
    /// 生成 MySqlConnector 使用的连接字符串。
    /// Character Set=utf8mb4 保证俄文、中文都不会乱码。
    /// </summary>
    public string ConnectionString => !string.IsNullOrWhiteSpace(RawConnectionString)
        ? RawConnectionString!
        :
        $"Server={Host};Port={Port};Database={Database};User ID={User};Password={Password};" +
        "Character Set=utf8mb4;AllowUserVariables=true;Connection Timeout=8;";
}

/// <summary>
/// 登录成功后保存在内存中的用户信息。
/// RoleCode 用于业务判断，RoleName 用于界面显示。
/// </summary>
public sealed record AppUser(
    int Id, string Login, string FullName, string RoleCode, string RoleName);

/// <summary>
/// 菜单节点。对应 app_menu 一行，并附带 app_right 中的 CRUD 权限。
/// Children 由 AuthService 按 parent_id 递归填充。
/// </summary>
public sealed class MenuItem
{
    /// <summary>菜单主键 app_menu.id_menu。</summary>
    public int Id { get; init; }

    /// <summary>父菜单 id；顶级菜单为 null。</summary>
    public int? ParentId { get; init; }

    /// <summary>菜单显示名称（俄文，界面可翻译成中文）。</summary>
    public string Name { get; init; } = "";

    /// <summary>
    /// 菜单类型：table（通用表格）、documents（文档）、system（系统窗口）。
    /// MainWindow.OpenPage 根据该字段决定打开哪个页面。
    /// </summary>
    public string Module { get; init; } = "";

    /// <summary>表格键或系统页面标识，例如 cultures、settings、help。</summary>
    public string? Page { get; init; }

    /// <summary>同级菜单排序号。</summary>
    public int SortOrder { get; init; }

    /// <summary>是否允许查看。</summary>
    public bool CanRead { get; init; }

    /// <summary>是否允许新增。</summary>
    public bool CanCreate { get; init; }

    /// <summary>是否允许修改。</summary>
    public bool CanEdit { get; init; }

    /// <summary>是否允许删除。</summary>
    public bool CanDelete { get; init; }

    /// <summary>子菜单列表。</summary>
    public List<MenuItem> Children { get; } = new();
}

/// <summary>
/// 一列的结构信息，来源是 information_schema.COLUMNS 和 KEY_COLUMN_USAGE。
/// 通用表格页和编辑窗体完全依赖这些元数据生成界面。
/// </summary>
public sealed class ColumnInfo
{
    /// <summary>列名，例如 id_культуры、наименование。</summary>
    public string Name { get; init; } = "";

    /// <summary>MySQL DATA_TYPE，例如 int、varchar、date。</summary>
    public string DataType { get; init; } = "";

    /// <summary>完整列类型，例如 varchar(100)、decimal(12,2)。</summary>
    public string ColumnType { get; init; } = "";

    /// <summary>是否允许 NULL。</summary>
    public bool IsNullable { get; init; }

    /// <summary>是否主键。</summary>
    public bool IsPk { get; init; }

    /// <summary>是否 AUTO_INCREMENT。</summary>
    public bool IsAuto { get; init; }

    /// <summary>是否外键。</summary>
    public bool IsFk { get; init; }

    /// <summary>外键指向的表名。</summary>
    public string? RefTable { get; init; }

    /// <summary>外键指向的列名。</summary>
    public string? RefColumn { get; init; }

    /// <summary>外键在界面上显示的列（例如 наименование、номер）。</summary>
    public string? RefDisplay { get; init; }

    /// <summary>数据库默认值。</summary>
    public string? DefaultValue { get; init; }

    /// <summary>字符串最大长度，用于 TextBox.MaxLength。</summary>
    public int? MaxLength { get; init; }

    /// <summary>是否为数值类型，决定编辑时是否做数字解析。</summary>
    public bool IsNumeric => DataType is "int" or "bigint" or "smallint" or "tinyint"
        or "mediumint" or "decimal" or "numeric" or "double" or "float" or "real";

    /// <summary>是否为布尔类型（MySQL 的 tinyint(1)）。</summary>
    public bool IsBool => DataType == "tinyint" && ColumnType.StartsWith("tinyint(1)");

    /// <summary>是否为日期/时间类型，决定是否使用 DatePicker。</summary>
    public bool IsDate => DataType is "date" or "datetime" or "timestamp";
}

/// <summary>
/// 一张表的完整元数据：表键、显示标题、真实表名、列集合。
/// </summary>
public sealed class TableInfo
{
    /// <summary>程序内部使用的短键，例如 cultures。</summary>
    public string Key { get; init; } = "";

    /// <summary>界面显示标题，例如 «Культуры»。</summary>
    public string Title { get; init; } = "";

    /// <summary>数据库中的真实表名，例如 «Культура»。</summary>
    public string TableName { get; init; } = "";

    /// <summary>是否为 справочник（字典表）。</summary>
    public bool IsDictionary { get; init; }

    /// <summary>所有列。</summary>
    public List<ColumnInfo> Columns { get; init; } = new();

    /// <summary>主键列。表必须至少有一个主键。</summary>
    public ColumnInfo Pk => Columns.First(c => c.IsPk);

    /// <summary>所有外键列。</summary>
    public IEnumerable<ColumnInfo> ForeignKeys => Columns.Where(c => c.IsFk);
}

/// <summary>
/// 外键下拉框的一个选项：Id 保存真实外键值，Label 显示给用户看。
/// </summary>
public sealed record RefOption(int Id, string Label);
