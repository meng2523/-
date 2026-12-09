// ============================================================
// 文件：TableEditWindow.xaml.cs
// 作用：根据表元数据动态生成新增/修改表单，并做基础校验。
// 说明：控件类型由列类型决定：外键 -> ComboBox，日期 -> DatePicker，
//       tinyint(1) -> CheckBox，text -> 多行 TextBox，其余 -> TextBox。
// ============================================================
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using FarmApp.Core;

namespace FarmApp.Modules;

/// <summary>
/// 通用新增/修改窗口。关闭时 DialogResult=true 表示用户点了“保存”。
/// </summary>
public partial class TableEditWindow : Window
{
    private readonly TableInfo _table;
    private readonly SchemaService _schema;
    private readonly bool _isAdd;
    private readonly DataRow? _row;

    // 列名 -> 输入控件；保存时按列名取值。
    private readonly Dictionary<string, FrameworkElement> _controls = new();

    // 外键下拉选项缓存（当前代码主要用 ComboBox.ItemsSource，保留便于扩展）。
    private readonly Dictionary<string, IReadOnlyList<RefOption>> _refOptions = new();

    /// <summary>保存时收集的“列名 -> 值”，由调用页面交给 SchemaService。</summary>
    public Dictionary<string, object?> Values { get; } = new();

    /// <summary>
    /// 构造函数。
    /// </summary>
    /// <param name="isAdd">true=新增，false=修改。</param>
    /// <param name="row">修改时传入当前行；新增时为 null。</param>
    public TableEditWindow(TableInfo table, SchemaService schema, bool isAdd, DataRow? row = null)
    {
        InitializeComponent();
        _table = table;
        _schema = schema;
        _isAdd = isAdd;
        _row = row;
        Title = (isAdd ? "Добавление: " : "Изменение: ") + table.Title;
        BuildForm();
    }

    /// <summary>遍历所有列，为每一列创建标签和输入控件。</summary>
    private void BuildForm()
    {
        foreach (var c in _table.Columns)
        {
            // 新增时不显示自增主键。
            if (_isAdd && c.IsAuto) continue;

            // 修改时主键只读显示，不能编辑。
            if (!_isAdd && c.IsPk)
            {
                AddField(c, ReadOnlyText(Value(c)?.ToString() ?? ""));
                continue;
            }

            // 外键：下拉框显示父表名称，SelectedValue 保存真实 id。
            if (c.IsFk)
            {
                var opts = _schema.GetRefOptions(c);
                _refOptions[c.Name] = opts;
                var cb = new ComboBox
                {
                    DisplayMemberPath = nameof(RefOption.Label),
                    SelectedValuePath = nameof(RefOption.Id),
                    Height = 30,
                    Margin = new Thickness(0, 2, 0, 8),
                    ItemsSource = opts,
                };
                if (_row != null && Value(c) is not null and not DBNull)
                    cb.SelectedValue = Convert.ToInt32(Value(c));
                else if (opts.Count > 0)
                    cb.SelectedIndex = 0; // 新增默认选第一项
                _controls[c.Name] = cb;
                AddField(c, cb);
                continue;
            }

            // 布尔：CheckBox，保存时转成 0/1。
            if (c.IsBool)
            {
                var chk = new CheckBox { Margin = new Thickness(0, 4, 0, 10) };
                if (_row != null) chk.IsChecked = Convert.ToInt32(Value(c) ?? 0) != 0;
                _controls[c.Name] = chk;
                AddField(c, chk);
                continue;
            }

            // 日期：DatePicker；新增且非空时默认今天。
            if (c.IsDate)
            {
                var dp = new DatePicker { Height = 30, Margin = new Thickness(0, 2, 0, 8) };
                if (_row != null && Value(c) is DateTime dt) dp.SelectedDate = dt;
                else if (_isAdd && !c.IsNullable) dp.SelectedDate = DateTime.Today;
                _controls[c.Name] = dp;
                AddField(c, dp);
                continue;
            }

            // 其他：普通 TextBox；text 类型允许多行。
            var tb = new TextBox
            {
                Height = 30,
                Margin = new Thickness(0, 2, 0, 8),
                MaxLength = c.MaxLength ?? 0,
                Text = _row != null ? Value(c)?.ToString() ?? "" : DefaultText(c),
            };
            if (c.DataType == "text") tb.AcceptsReturn = true;
            _controls[c.Name] = tb;
            AddField(c, tb);
        }
    }

    /// <summary>
    /// 新增时的默认文本：非空数值列给 0；有数据库默认值则使用默认值；
    /// CURRENT_TIMESTAMP 这类默认值交给数据库生成，界面留空。
    /// </summary>
    private string DefaultText(ColumnInfo c)
    {
        if (!c.IsNullable && c.DefaultValue is null && c.IsNumeric) return "0";
        if (c.DefaultValue is not null && !c.DefaultValue.Contains("CURRENT", StringComparison.OrdinalIgnoreCase))
            return c.DefaultValue;
        return "";
    }

    /// <summary>创建只读文本框，用于显示修改时的主键。</summary>
    private static TextBox ReadOnlyText(string text) => new()
    {
        Text = text, IsReadOnly = true, Height = 30,
        Margin = new Thickness(0, 2, 0, 8), Background = System.Windows.Media.Brushes.WhiteSmoke,
    };

    /// <summary>把标签和控件成对加入表单面板；非空列标 *，外键标注父表。</summary>
    private void AddField(ColumnInfo c, FrameworkElement control)
    {
        var label = new TextBlock
        {
            Text = c.Name.Replace("_", " ") + (c.IsNullable ? "" : " *"),
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 4, 0, 0),
        };
        if (c.IsFk && !string.IsNullOrEmpty(c.RefTable))
            label.Text += $"  →  {c.RefTable}";
        FormPanel.Children.Add(label);
        FormPanel.Children.Add(control);
    }

    /// <summary>安全读取当前行中的列值；列不存在时返回 null。</summary>
    private object? Value(ColumnInfo c)
    {
        if (_row == null) return null;
        return _row.Table.Columns.Contains(c.Name) ? _row[c.Name] : null;
    }

    /// <summary>
    /// 点击“保存”：把控件值转成数据库值，检查必填，然后关闭窗口。
    /// 真正的 INSERT/UPDATE 由调用页面执行。
    /// </summary>
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            foreach (var c in _table.Columns)
            {
                if (_isAdd && c.IsAuto) continue;
                if (!_isAdd && c.IsPk) continue;
                if (!_controls.TryGetValue(c.Name, out var ctrl)) continue;

                // 按控件类型取值。
                object? value = ctrl switch
                {
                    ComboBox cb when c.IsFk => cb.SelectedValue is null ? null : Convert.ToInt32(cb.SelectedValue),
                    CheckBox chk => chk.IsChecked == true ? 1 : 0,
                    DatePicker dp => dp.SelectedDate,
                    TextBox tb => ParseText(c, tb.Text.Trim()),
                    _ => null,
                };

                // 非空列必须填值。
                if (!c.IsNullable && (value is null || (value is string s && s.Length == 0)))
                    throw new InvalidOperationException($"Поле «{c.Name}» обязательно для заполнения.");
                Values[c.Name] = value ?? DBNull.Value;
            }
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    /// <summary>
    /// 文本转数据库类型：空文本 -> null（可空列）或空串；整数/小数按 InvariantCulture 解析。
    /// </summary>
    private static object? ParseText(ColumnInfo c, string text)
    {
        if (text.Length == 0) return c.IsNullable ? null : text;
        if (c.IsNumeric)
        {
            if (c.DataType is "int" or "bigint" or "smallint" or "tinyint" or "mediumint")
                return int.Parse(text, CultureInfo.InvariantCulture);
            return decimal.Parse(text.Replace(',', '.'), CultureInfo.InvariantCulture);
        }
        return text;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
