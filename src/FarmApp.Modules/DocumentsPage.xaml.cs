// ============================================================
// 文件：DocumentsPage.xaml.cs
// 作用：文档页：预置 SQL、SQL 编辑器、结果表格、CSV/XLSX 导出。
// 说明：只允许 SELECT/WITH 查询，避免在文档页误删数据。
// ============================================================
using System.Data;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using ClosedXML.Excel;
using FarmApp.Core;
using Microsoft.Win32;

namespace FarmApp.Modules;

/// <summary>
/// 文档页。三个预置查询放在 _queries 中，用户也可以直接编辑 SQL。
/// </summary>
public partial class DocumentsPage : UserControl
{
    // 一个预置查询：名称 + SQL 文本。
    private sealed record DocQuery(string Name, string Sql);
    private readonly Db _db;
    private DataTable? _table;

    // 预置查询列表；新增文档只需在这里加一项。
    private readonly List<DocQuery> _queries = new()
    {
        new("Товарная накладная", """
            SELECT n.`номер` AS `Накладная`, n.`дата` AS `Дата`,
                   o.`наименование` AS `Покупатель`,
                   c.`наименование` AS `Культура`,
                   n.`количество_т` AS `Количество, т`,
                   n.`сумма_руб` AS `Сумма, руб`
            FROM `Товарная накладная` n
            JOIN `Договор` d ON d.`id_договора` = n.`id_договора`
            JOIN `Организация` o ON o.`id_организации` = d.`id_покупателя`
            JOIN `Культура` c ON c.`id_культуры` = d.`id_культуры`
            ORDER BY n.`дата` DESC
            """),
        new("Урожайность по годам", """
            SELECT sp.`год` AS `Год`,
                   COUNT(DISTINCT sp.`id_культуры`) AS `Культур`,
                   ROUND(AVG(uh.`фактическая_урожайность_ц_га`),2) AS `Средняя, ц/га`,
                   MAX(uh.`фактическая_урожайность_ц_га`) AS `Максимум`,
                   MIN(uh.`фактическая_урожайность_ц_га`) AS `Минимум`
            FROM `Уборка` uh
            JOIN `Строка плана` sp ON sp.`id_строки` = uh.`id_строки_плана`
            GROUP BY sp.`год`
            ORDER BY sp.`год`
            """),
        new("Наряды на работы", """
            SELECT n.`номер` AS `Наряд`, n.`дата` AS `Дата`,
                   u.`номер` AS `Участок`,
                   CONCAT(r.`фамилия`,' ',r.`имя`) AS `Работник`,
                   n.`работа` AS `Работа`,
                   n.`время_работы_ч` AS `Часы`
            FROM `Наряд на работы` n
            JOIN `Участок` u ON u.`id_участка` = n.`id_участка`
            JOIN `Работник` r ON r.`id_работника` = n.`id_работника`
            ORDER BY n.`дата` DESC
            """),
    };

    /// <summary>构造函数：绑定预置查询并选中第一个。</summary>
    public DocumentsPage(Db db)
    {
        InitializeComponent();
        _db = db;
        DocBox.ItemsSource = _queries;
        DocBox.DisplayMemberPath = nameof(DocQuery.Name);
        if (_queries.Count > 0)
        {
            DocBox.SelectedIndex = 0;
            SqlBox.Text = _queries[0].Sql;
        }
        Loc.Changed += ApplyLanguage;
        ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        var zh = Loc.Language == UiLanguage.Zh;
        DocTitle.Text = zh ? "文档" : "Документы";
        DocSub.Text = zh ? "预置查询、SQL 编辑器和结果导出" : "Готовые запросы, SQL-редактор и экспорт результата";
        DocLabel.Text = zh ? "预置查询：" : "Готовый запрос:";
        RunBtn.Content = zh ? "执行" : "Выполнить";
        ClearBtn.Content = zh ? "清空" : "Очистить";
        CsvBtn.Content = zh ? "导出 CSV" : "Экспорт CSV";
        XlsxBtn.Content = zh ? "导出 Excel" : "Экспорт Excel";
    }

    /// <summary>选择预置查询时，把 SQL 填入编辑器。</summary>
    private void DocBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DocBox.SelectedItem is DocQuery q) SqlBox.Text = q.Sql;
    }

    /// <summary>执行当前 SQL：只允许 SELECT/WITH，结果绑定到 DataGrid。</summary>
    private void Execute_Click(object sender, RoutedEventArgs e)
    {
        var sql = SqlBox.Text.Trim();
        if (!(sql.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) ||
              sql.StartsWith("WITH", StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show("В этом окне разрешены только SELECT/WITH-запросы.",
                "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            _table = _db.Query(sql);
            ResultGrid.AutoGenerateColumns = false;
            ResultGrid.Columns.Clear();
            foreach (DataColumn dc in _table.Columns)
            {
                var b = new Binding("[" + dc.ColumnName + "]");
                if (dc.DataType == typeof(DateTime)) b.StringFormat = "dd.MM.yyyy";
                ResultGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = dc.ColumnName,
                    Binding = b,
                    Width = new DataGridLength(1, DataGridLengthUnitType.Auto),
                });
            }
            ResultGrid.ItemsSource = _table.DefaultView;
            StatusText.Text = $"Результат: {_table.Rows.Count} строк";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Запрос не выполнен.\n" + ex.Message,
                "Ошибка SQL", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>供自动化截图/测试调用，等同于点击“执行”。</summary>
    public void RunCurrent() => Execute_Click(this, new RoutedEventArgs());

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        SqlBox.Text = "";
        ResultGrid.ItemsSource = null;
        _table = null;
        StatusText.Text = "Результат";
    }

    /// <summary>导出 CSV，使用 UTF-8 BOM，Excel 打开中文/俄文不乱码。</summary>
    private void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        if (_table == null) { MessageBox.Show("Сначала выполните запрос."); return; }
        var dlg = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "document.csv" };
        if (dlg.ShowDialog() != true) return;
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(";", _table.Columns.Cast<DataColumn>().Select(c => c.ColumnName)));
        foreach (DataRow row in _table.Rows)
            sb.AppendLine(string.Join(";", row.ItemArray.Select(v =>
                (v?.ToString() ?? "").Replace(";", ",").Replace("\r", " ").Replace("\n", " "))));
        File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
        MessageBox.Show("Файл сохранён: " + dlg.FileName);
    }

    /// <summary>用 ClosedXML 导出 XLSX。</summary>
    private void ExportExcel_Click(object sender, RoutedEventArgs e)
    {
        if (_table == null) { MessageBox.Show("Сначала выполните запрос."); return; }
        var dlg = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = "document.xlsx" };
        if (dlg.ShowDialog() != true) return;

        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Документ");
        for (int c = 0; c < _table.Columns.Count; c++)
            ws.Cell(1, c + 1).Value = _table.Columns[c].ColumnName;
        for (int r = 0; r < _table.Rows.Count; r++)
            for (int c = 0; c < _table.Columns.Count; c++)
                ws.Cell(r + 2, c + 1).Value = _table.Rows[r][c]?.ToString() ?? "";
        ws.Row(1).Style.Font.Bold = true;
        ws.Columns().AdjustToContents();
        wb.SaveAs(dlg.FileName);
        MessageBox.Show("Файл сохранён: " + dlg.FileName);
    }
}





