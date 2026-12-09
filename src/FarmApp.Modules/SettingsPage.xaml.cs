// ============================================================
// 文件：SettingsPage.xaml.cs
// 作用：设置页：切换 RU/中文、浅色/深色主题、字体大小。
// 说明：设置保存在 UiSettings 静态属性中，关闭程序后恢复默认。
// ============================================================
using System.Windows;
using System.Windows.Controls;

namespace FarmApp.Modules;

/// <summary>界面设置页。</summary>
public partial class SettingsPage : UserControl
{
    /// <summary>构造函数：同步滑块和当前设置，订阅语言变化。</summary>
    public SettingsPage()
    {
        InitializeComponent();
        FontSlider.Value = UiSettings.FontSize;
        FontLabel.Text = UiSettings.FontSize + " pt";
        Loc.Changed += ApplyLanguage;
        ApplyLanguage();
    }

    /// <summary>按当前语言刷新设置页文字。</summary>
    private void ApplyLanguage()
    {
        var zh = Loc.Language == UiLanguage.Zh;
        TitleText.Text = zh ? "界面设置" : "Настройка интерфейса";
        SubText.Text = zh ? "修改立即生效，关闭程序后失效。" : "Изменения применяются сразу и действуют до закрытия приложения.";
        LangLabel.Text = zh ? "语言" : "Язык";
        RuBtn.Content = zh ? "俄语" : "Русский";
        ZhBtn.Content = "中文";
        ThemeLabel.Text = zh ? "主题" : "Тема оформления";
        LightBtn.Content = zh ? "浅色" : "Светлая";
        DarkBtn.Content = zh ? "深色" : "Тёмная";
        FontTitle.Text = zh ? "字体大小" : "Размер шрифта";
    }

    private void Ru_Click(object sender, RoutedEventArgs e) => Loc.Set(UiLanguage.Ru);
    private void Zh_Click(object sender, RoutedEventArgs e) => Loc.Set(UiLanguage.Zh);

    private void Light_Click(object sender, RoutedEventArgs e) => UiSettings.SetTheme(false);
    private void Dark_Click(object sender, RoutedEventArgs e) => UiSettings.SetTheme(true);

    private void FontSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (FontLabel == null) return;
        FontLabel.Text = (int)e.NewValue + " pt";
        UiSettings.SetFontSize(e.NewValue);
    }
}
