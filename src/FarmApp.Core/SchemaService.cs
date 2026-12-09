// ============================================================
// 文件：SchemaService.cs
// 作用：读取数据库元数据，生成通用 SELECT，执行通用 INSERT/UPDATE/DELETE。
// 说明：本文件是“通用表格页”的核心；新增表通常只需要在 Defs 中加一行。
// ============================================================
using System.Data;
using MySqlConnector;

namespace FarmApp.Core;

/// <summary>
/// 表结构服务。它不把 25 张表的字段写死，而是运行时从 information_schema 读取：
/// 列名、类型、主键、外键、默认值。这样一套界面可以服务所有表。
/// </summary>
public sealed class SchemaService
{
    private readonly Db _db;

    // 缓存 TableInfo，避免每次打开同一张表都重新读 information_schema。
    private readonly Dictionary<string, TableInfo> _cache = new();

    // 缓存父表的列，用于决定外键显示哪一列（наименование、номер、фамилия 等）。
    private readonly Dictionary<string, List<(string Name, string Type)>> _columnsCache = new();

    /// <summary>
    /// 程序内部表键到数据库表的映射：
    /// key = 菜单 page 中使用的短键；
    /// Title = 界面标题；
    /// Table = MySQL 中的真实表名；
    /// Dict = 是否是 справочник。
    /// </summary>
    public static readonly IReadOnlyDictionary<string, (string Title, string Table, bool Dict)> Defs =
        new Dictionary<string, (string, string, bool)>
        {
            ["cultures"] = ("Культуры", "Культура", true),
            ["plots"] = ("Участки", "Участок", true),
            ["warehouses"] = ("Склады продукции", "Склад продукции", true),
            ["positions"] = ("Должности", "Должность", true),
            ["organizations"] = ("Организации", "Организация", true),
            ["compatibility"] = ("Совместимость культур", "Совместимость культур", true),
            ["spare_parts"] = ("Запчасти", "Запчасть", true),
            ["fertilizers"] = ("Удобрения", "Удобрение", true),
            ["employees"] = ("Работники", "Работник", false),
            ["plans"] = ("Планы севооборота", "План севооборота", false),
            ["plan_items"] = ("Строки плана", "Строка плана", false),
            ["harvests"] = ("Уборка", "Уборка", false),
            ["machinery"] = ("Техника", "Техника", false),
            ["work_orders"] = ("Наряды на работы", "Наряд на работы", false),
            ["contracts"] = ("Договоры", "Договор", false),
            ["defect_reports"] = ("Дефектовочные ведомости", "Дефектовочная ведомость", false),
            ["defect_items"] = ("Строки ведомости", "Строка ведомости", false),
            ["part_deliveries"] = ("Поставки запчастей", "Поставка запчасти", false),
            ["repair_orders"] = ("Наряды на ремонт", "Наряд на ремонт", false),
            ["repair_workers"] = ("Работники ремонта", "Работник ремонта", false),
            ["hr_events"] = ("Кадровые мероприятия", "Кадровое мероприятие", false),
            ["users"] = ("Пользователи", "Пользователь", false),
            ["waybills"] = ("Товарные накладные", "Товарная накладная", false),
            ["batches"] = ("Партии продукции", "Партия продукции", false),
            ["fertilizer_norms"] = ("Нормы внесения", "Норма внесения", false),
        };

    /// <summary>构造函数：注入数据库访问对象。</summary>
    public SchemaService(Db db) => _db = db;

    /// <summary>
    /// 获取一张表的完整元数据；第一次调用读 information_schema，之后走缓存。
    /// </summary>
    /// <param name="key">Defs 中的短键，例如 cultures。</param>
    public TableInfo Get(string key)
    {
        if (_cache.TryGetValue(key, out var cached)) return cached;
        if (!Defs.TryGetValue(key, out var def))
            throw new ArgumentException($"Неизвестная таблица: {key}");

        // 读取列：类型、NULL、主键标记、自增、默认值、字符串长度。
        var cols = _db.Query("""
            SELECT COLUMN_NAME, DATA_TYPE, COLUMN_TYPE, IS_NULLABLE, COLUMN_KEY,
                   EXTRA, COLUMN_DEFAULT, CHARACTER_MAXIMUM_LENGTH
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @t
            ORDER BY ORDINAL_POSITION
            """, new MySqlParameter("@t", def.Table));

        // 读取外键：本表列 -> 父表.父列。
        var fks = _db.Query("""
            SELECT COLUMN_NAME, REFERENCED_TABLE_NAME, REFERENCED_COLUMN_NAME
            FROM information_schema.KEY_COLUMN_USAGE
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @t
              AND REFERENCED_TABLE_NAME IS NOT NULL
            """, new MySqlParameter("@t", def.Table));

        // 外键信息转成字典，后面按列名快速查询。
        var fkMap = fks.Rows.Cast<DataRow>().ToDictionary(
            r => r["COLUMN_NAME"].ToString()!,
            r => (Table: r["REFERENCED_TABLE_NAME"].ToString()!,
                  Column: r["REFERENCED_COLUMN_NAME"].ToString()!));

        // 逐列构建 ColumnInfo。
        var list = new List<ColumnInfo>();
        foreach (DataRow r in cols.Rows)
        {
            var name = r["COLUMN_NAME"].ToString()!;
            fkMap.TryGetValue(name, out var fk);
            string? display = null;
            if (!string.IsNullOrEmpty(fk.Table))
                display = DisplayExpression(fk.Table);

            list.Add(new ColumnInfo
            {
                Name = name,
                DataType = r["DATA_TYPE"].ToString()!.ToLowerInvariant(),
                ColumnType = r["COLUMN_TYPE"].ToString()!,
                IsNullable = r["IS_NULLABLE"].ToString() == "YES",
                IsPk = r["COLUMN_KEY"].ToString() == "PRI",
                IsAuto = r["EXTRA"].ToString()!.Contains("auto_increment", StringComparison.OrdinalIgnoreCase),
                IsFk = !string.IsNullOrEmpty(fk.Table),
                RefTable = fk.Table,
                RefColumn = fk.Column,
                RefDisplay = display,
                DefaultValue = r["COLUMN_DEFAULT"] == DBNull.Value ? null : r["COLUMN_DEFAULT"].ToString(),
                MaxLength = r["CHARACTER_MAXIMUM_LENGTH"] == DBNull.Value ? null : Convert.ToInt32(r["CHARACTER_MAXIMUM_LENGTH"]),
            });
        }

        // 组装 TableInfo 并放入缓存。
        var info = new TableInfo
        {
            Key = key, Title = def.Title, TableName = def.Table,
            IsDictionary = def.Dict, Columns = list,
        };
        _cache[key] = info;
        return info;
    }

    /// <summary>按 Defs 顺序返回所有表的元数据。</summary>
    public IEnumerable<TableInfo> All => Defs.Keys.Select(Get);

    /// <summary>
    /// 生成通用 SELECT：
    /// 1) 选择本表所有列 t.*；
    /// 2) 对每个外键 LEFT JOIN 父表；
    /// 3) 额外选择父表的显示列，别名为 __lbl_外键列名。
    /// 这样界面可以显示名称，而保存时仍使用真实 id。
    /// </summary>
    public string BuildSelect(TableInfo t)
    {
        var select = new List<string> { "t.*" };
        var joins = new List<string>();
        int i = 0;
        foreach (var c in t.ForeignKeys)
        {
            i++;
            var alias = "r" + i;
            // RefDisplay 是父表的显示列；没有则退回父表主键列。
            var expr = c.RefDisplay ?? Db.Q(c.RefColumn!);
            select.Add($"{alias}.{expr} AS {Db.Q("__lbl_" + c.Name)}");
            // 外键值可能为 NULL，所以用 LEFT JOIN。
            joins.Add($"LEFT JOIN {Db.Q(c.RefTable!)} {alias} ON {alias}.{Db.Q(c.RefColumn!)} = t.{Db.Q(c.Name)}");
        }
        return $"SELECT {string.Join(", ", select)} FROM {Db.Q(t.TableName)} t " + string.Join(" ", joins);
    }

    /// <summary>加载一张表的全部数据，按主键倒序显示，最新记录在最上面。</summary>
    public DataTable LoadData(TableInfo t)
    {
        var dt = _db.Query(BuildSelect(t) + $" ORDER BY t.{Db.Q(t.Pk.Name)} DESC");
        return dt;
    }

    /// <summary>
    /// 决定外键在界面上显示父表的哪一列。
    /// 先尝试常见名称列，再退回第一个字符串列，最后退回主键列。
    /// </summary>
    public string DisplayExpression(string table)
    {
        // 父表列信息只读一次，之后使用缓存。
        if (!_columnsCache.TryGetValue(table, out var cols))
        {
            var dt = _db.Query("""
                SELECT COLUMN_NAME, DATA_TYPE FROM information_schema.COLUMNS
                WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @t
                ORDER BY ORDINAL_POSITION
                """, new MySqlParameter("@t", table));
            cols = dt.Rows.Cast<DataRow>()
                .Select(r => (r["COLUMN_NAME"].ToString()!, r["DATA_TYPE"].ToString()!.ToLowerInvariant()))
                .ToList();
            _columnsCache[table] = cols;
        }

        // 按业务含义优先选择更容易读的列。
        foreach (var preferred in new[] { "наименование", "номер", "наименование_банка", "код_ОКПДТР", "фамилия", "артикул", "логин" })
        {
            if (cols.Any(c => c.Item1 == preferred && (c.Item2 is "varchar" or "char" or "text")))
                return Db.Q(preferred);
        }
        var firstText = cols.FirstOrDefault(c => c.Item2 is "varchar" or "char" or "text");
        if (firstText.Item1 is not null) return Db.Q(firstText.Item1);
        return Db.Q(cols[0].Item1);
    }

    /// <summary>
    /// 为外键下拉框加载选项：id 保存真实外键值，label 显示名称。
    /// </summary>
    public List<RefOption> GetRefOptions(ColumnInfo fk)
    {
        var expr = fk.RefDisplay ?? Db.Q(fk.RefColumn!);
        var dt = _db.Query($"SELECT {Db.Q(fk.RefColumn!)} AS id, ({expr}) AS label FROM {Db.Q(fk.RefTable!)} ORDER BY label");
        return dt.Rows.Cast<DataRow>().Select(r => new RefOption(
            Convert.ToInt32(r["id"]), r["label"].ToString() ?? "")).ToList();
    }

    /// <summary>
    /// 通用 INSERT。列名来自元数据，值全部通过 @p0、@p1... 参数传入。
    /// 当前返回 0，因为界面保存后重新 LoadData()，不需要新 id。
    /// </summary>
    public int Insert(TableInfo t, IReadOnlyDictionary<string, object?> values)
    {
        var cols = values.Keys.ToList();
        var ps = cols.Select((c, i) => new MySqlParameter("@p" + i, values[c] ?? DBNull.Value)).ToArray();
        var sql = $"INSERT INTO {Db.Q(t.TableName)} ({string.Join(",", cols.Select(Db.Q))}) " +
                  $"VALUES ({string.Join(",", cols.Select((_, i) => "@p" + i))})";
        _db.Execute(sql, ps);
        return 0;
    }

    /// <summary>通用 UPDATE：按主键更新除主键外的所有字段。</summary>
    public void Update(TableInfo t, object pkValue, IReadOnlyDictionary<string, object?> values)
    {
        var cols = values.Keys.ToList();
        var ps = cols.Select((c, i) => new MySqlParameter("@p" + i, values[c] ?? DBNull.Value)).ToList();
        // 主键单独用 @pk，避免和 SET 参数混在一起。
        ps.Add(new MySqlParameter("@pk", pkValue));
        var sql = $"UPDATE {Db.Q(t.TableName)} SET {string.Join(",", cols.Select((c, i) => $"{Db.Q(c)}=@p{i}"))} " +
                  $"WHERE {Db.Q(t.Pk.Name)}=@pk";
        _db.Execute(sql, ps.ToArray());
    }

    /// <summary>通用 DELETE：按主键删除一行；外键约束由 MySQL 负责检查。</summary>
    public void Delete(TableInfo t, object pkValue)
    {
        _db.Execute($"DELETE FROM {Db.Q(t.TableName)} WHERE {Db.Q(t.Pk.Name)}=@pk",
            new MySqlParameter("@pk", pkValue));
    }
}
