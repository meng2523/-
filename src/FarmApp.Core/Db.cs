// 作用：对 MySqlConnector 的薄封装，统一执行 Query / Execute / Scalar。
// 说明：所有 SQL 值都必须通过 MySqlParameter 传入，避免 SQL 注入。
using System.Data;
using MySqlConnector;

namespace FarmApp.Core;

/// <summary>
/// 数据库访问入口。每次操作打开一个连接，用完由 using 自动关闭；
/// MySqlConnector 内部有连接池，因此不需要自己维护长连接。
/// </summary>
public sealed class Db
{
    /// <summary>当前数据库配置。</summary>
    public DbConfig Config { get; }

    /// <summary>连接字符串，供调试或显示使用。</summary>
    public string ConnectionString => Config.ConnectionString;

    /// <summary>构造函数：保存配置，不立即连接数据库。</summary>
    public Db(DbConfig config) => Config = config;

    /// <summary>创建并打开一个新连接。</summary>
    private MySqlConnection Open()
    {
        var c = new MySqlConnection(ConnectionString);
        c.Open();
        return c;
    }

    /// <summary>
    /// 执行 SELECT，返回 DataTable。
    /// </summary>
    /// <param name="sql">带 @参数 的 SQL 文本。</param>
    /// <param name="args">MySqlParameter 参数数组。</param>
    public DataTable Query(string sql, params MySqlParameter[] args)
    {
        using var c = Open();
        using var cmd = new MySqlCommand(sql, c);
        if (args.Length > 0) cmd.Parameters.AddRange(args);
        using var da = new MySqlDataAdapter(cmd);
        var dt = new DataTable();
        da.Fill(dt); // 由 DataAdapter 填充列和行
        return dt;
    }

    /// <summary>
    /// 执行 INSERT / UPDATE / DELETE，返回受影响行数。
    /// </summary>
    public int Execute(string sql, params MySqlParameter[] args)
    {
        using var c = Open();
        using var cmd = new MySqlCommand(sql, c);
        if (args.Length > 0) cmd.Parameters.AddRange(args);
        return cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// 执行只返回单个值的查询，例如 COUNT(*)、LAST_INSERT_ID()。
    /// </summary>
    public object? Scalar(string sql, params MySqlParameter[] args)
    {
        using var c = Open();
        using var cmd = new MySqlCommand(sql, c);
        if (args.Length > 0) cmd.Parameters.AddRange(args);
        return cmd.ExecuteScalar();
    }

    /// <summary>
    /// 给 MySQL 标识符（表名、列名）加反引号，并转义内部反引号。
    /// 注意：只用于程序内部可信的表名/列名，不能直接拼接用户输入。
    /// </summary>
    public static string Q(string identifier) =>
        "`" + identifier.Replace("`", "``") + "`";
}
