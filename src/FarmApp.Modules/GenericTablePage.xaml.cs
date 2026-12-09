// ============================================================
// 文件：GenericTablePage.xaml.cs
// 作用：所有数据库表共用的表格页面：加载、搜索、排序、增删改。
// 说明：页面本身不知道具体表结构，全部依赖 TableInfo / SchemaService 的元数据。
// ============================================================
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using FarmApp.Core;
using MySqlConnector;

namespace FarmApp.Modules;

/// <summary>
/// 通用表格页。由 MainWindow 打开，并通过 Init 注入表结构和当前角色的 CRUD 权限。
/// </summary>
public partial class GenericTablePage : UserControl
{
    private TableInfo? _table;          // 当前表元数据
    private SchemaService? _schema;     // 数据库元数据/CRUD 服务
    private DataTable? _data;           // 当前查询结果，搜索在它上面做
    private bool _canCreate, _canEdit, _canDelete; // 当前角色权限

    public GenericTablePage()
    {
        InitializeComponent();
        // 选中行变化时，刷新“修改/删除”按钮是否可用。
        Grid.SelectionChanged += (_, _) => UpdateButtons();
    }

    /// <summary>
    /// 初始化页面。每次打开一张表都会调用一次。
    /// </summary>
    public void Init(TableInfo table, SchemaService schema, bool canCreate, bool canEdit, bool canDelete)
    {
        _table = table;
        _schema = schema;
        _canCreate = canCreate;
        _canEdit = canEdit;
        _canDelete = canDelete;

        TitleText.Text = Loc.Table(table.Title);
        SubText.Text = Loc.Language == UiLanguage.Zh
            ? $"表：{table.TableName} · 记录数：0"
            : $"Таблица: {table.TableName} · записей: 0";

        // 按钮文字按当前语言设置；权限不足时直接禁用。
        AddBtn.IsEnabled = canCreate;
        AddBtn.Content = Loc.T("Добавить");
        EditBtn.Content = Loc.T("Изменить");
        DeleteBtn.Content = Loc.T("Удалить");
        ClearBtn.Content = Loc.T("Сбросить");
        SearchLabel.Text = Loc.T("Поиск:");
        Loc.Changed += ApplyLanguage;

        EditBtn.IsEnabled = false;
        DeleteBtn.IsEnabled = false;
        LoadData();
        BuildColumns();
    }

    /// <summary>语言切换后刷新页面上的静态文字。</summary>
    private void ApplyLanguage()
    {
        if (_table == null) return;
        TitleText.Text = Loc.Table(_table.Title);
        AddBtn.Content = Loc.T("Добавить");
        EditBtn.Content = Loc.T("Изменить");
        DeleteBtn.Content = Loc.T("Удалить");
        ClearBtn.Content = Loc.T("Сбросить");
        SearchLabel.Text = Loc.T("Поиск:");
        if (_data != null)
            SubText.Text = Loc.Language == UiLanguage.Zh
                ? $"表：{_table.TableName} · 记录数：{_data.Rows.Count}"
                : $"Таблица: {_table.TableName} · записей: {_data.Rows.Count}";
    }

    /// <summary>
    /// 根据元数据动态生成 DataGrid 列。
    /// 外键列绑定 __lbl_xxx（父表显示名称），普通列绑定原列名。
    /// </summary>
    private void BuildColumns()
    {
        Grid.Columns.Clear();
        if (_table == null || _data == null) return;

        foreach (var c in _table.Columns)
        {
            if (c.IsFk && _data.Columns.Contains("__lbl_" + c.Name))
            {
                // 外键：显示父表名称，并在表头标注指向的表。
                Grid.Columns.Add(new DataGridTextColumn
                {
                    Header = c.Name.Replace("_", " ") + "  →  " + c.RefTable,
                    Binding = new Binding("[__lbl_" + c.Name + "]"),
                    Width = new DataGridLength(1, DataGridLengthUnitType.Auto),
                });
            }
            else
            {
                // 普通列：日期统一格式化，其他列直接显示。
                var b = new Binding("[" + c.Name + "]");
                if (c.IsDate)
                    b.StringFormat = c.DataType == "date" ? "dd.MM.yyyy" : "dd.MM.yyyy HH:mm";
                Grid.Columns.Add(new DataGridTextColumn
                {
                    Header = c.Name.Replace("_", " "),
                    Binding = b,
                    Width = new DataGridLength(1, DataGridLengthUnitType.Auto),
                });
            }
        }
    }

    /// <summary>从数据库重新加载当前表，并恢复搜索条件。</summary>
    private void LoadData()
    {
        if (_table == null || _schema == null) return;
        try
        {
            _data = _schema.LoadData(_table);
            Grid.ItemsSource = _data.DefaultView;
            SubText.Text = Loc.Language == UiLanguage.Zh
                ? $"表：{_table.TableName} · 记录数：{_data.Rows.Count}"
                : $"Таблица: {_table.TableName} · записей: {_data.Rows.Count}";
            SearchBox_TextChanged(null, null);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось загрузить данные.\n" + ex.Message,
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>没有选中行时禁用修改/删除，避免空操作。</summary>
    private void UpdateButtons()
    {
        var has = Grid.SelectedItem is DataRowView;
        EditBtn.IsEnabled = _canEdit && has;
        DeleteBtn.IsEnabled = _canDelete && has;
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => LoadData();

    /// <summary>新增：打开空表单，保存后重新加载表格。</summary>
    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (_table == null || _schema == null || !_canCreate) return;
        var w = new TableEditWindow(_table, _schema, true) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() != true) return;
        try
        {
            _schema.Insert(_table, w.Values);
            LoadData();
        }
        catch (Exception ex) { ShowDbError(ex); }
    }

    private void Edit_Click(object sender, RoutedEventArgs e) => EditSelected();

    // 双击行等同于“修改”。
    private void Grid_MouseDoubleClick(object sender, MouseButtonEventArgs e) => EditSelected();

    /// <summary>修改：把当前 DataRow 传给编辑窗体，保存后按主键 UPDATE。</summary>
    private void EditSelected()
    {
        if (_table == null || _schema == null || !_canEdit) return;
        if (Grid.SelectedItem is not DataRowView view) return;
        var row = view.Row;
        var w = new TableEditWindow(_table, _schema, false, row) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() != true) return;
        try
        {
            _schema.Update(_table, row[_table.Pk.Name], w.Values);
            LoadData();
        }
        catch (Exception ex) { ShowDbError(ex); }
    }

    /// <summary>删除：二次确认后按主键 DELETE；外键约束错误会被捕获。</summary>
    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_table == null || _schema == null || !_canDelete) return;
        if (Grid.SelectedItem is not DataRowView view) return;
        var row = view.Row;
        if (MessageBox.Show("Удалить выбранную запись?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try
        {
            _schema.Delete(_table, row[_table.Pk.Name]);
            LoadData();
        }
        catch (Exception ex) { ShowDbError(ex); }
    }

    /// <summary>
    /// 本地搜索：不重新查数据库，而是在 DataTable.DefaultView 上设置 RowFilter。
    /// 对所有列做字符串转换后 LIKE；单引号和 [ 需要转义。
    /// </summary>
    private void SearchBox_TextChanged(object? sender, TextChangedEventArgs? e)
    {
        if (_data == null || _table == null) return;
        var q = SearchBox.Text.Trim();
        if (q.Length == 0)
        {
            _data.DefaultView.RowFilter = "";
            return;
        }
        var esc = q.Replace("'", "''").Replace("[", "[[]");
        var cols = _table.Columns.Select(c =>
            $"CONVERT([{c.Name}], 'System.String') LIKE '%{esc}%'").ToList();
        try { _data.DefaultView.RowFilter = string.Join(" OR ", cols); }
        catch { _data.DefaultView.RowFilter = ""; }
    }

    private void ClearSearch_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
    }

    /// <summary>统一显示数据库错误；外键/唯一键/CHECK 错误都会在这里出现。</summary>
    private static void ShowDbError(Exception ex)
    {
        var msg = ex is MySqlException m ? m.Message : ex.Message;
        MessageBox.Show("Операция не выполнена.\n" + msg, "Ошибка базы данных",
            MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
