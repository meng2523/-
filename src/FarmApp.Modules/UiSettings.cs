
// 文件：UiSettings.cs
// 作用：保存并应用界面主题（浅色/深色）和字体大小。
// 说明：设置只保存在内存中，关闭程序后恢复默认值。
using System.Windows;
using System.Windows.Media;

namespace FarmApp.Modules;

/// <summary>
/// 全局界面设置：主题和字体大小。
/// </summary>
public static class UiSettings
{
    /// <summary>当前是否为深色主题。</summary>
    public static bool DarkMode { get; private set; }

    /// <summary>当前字号，默认 13。</summary>
    public static double FontSize { get; private set; } = 13;

    /// <summary>设置变化事件，页面可订阅以刷新自己的控件。</summary>
    public static event Action? Changed;

    /// <summary>切换主题并立即应用。</summary>
    public static void SetTheme(bool dark)
    {
        DarkMode = dark;
        Apply();
    }

    /// <summary>设置字号并限制在 11–18 之间。</summary>
    public static void SetFontSize(double size)
    {
        FontSize = Math.Clamp(size, 11, 18);
        Apply();
    }

    /// <summary>
    /// 把设置应用到主窗口。
    /// 注意：Application.Current.MainWindow 在登录前是 LoginWindow，登录后是 MainWindow。
    /// </summary>
    public static void Apply()
    {
        if (Application.Current?.MainWindow is { } w)
        {
            w.FontSize = FontSize;
            w.Background = DarkMode ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.WhiteSmoke;
            w.Foreground = DarkMode ? Brushes.White : Brushes.Black;
        }
        Changed?.Invoke();
    }
}
