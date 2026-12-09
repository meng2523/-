// ============================================================
// 文件：App.xaml.cs
// 作用：WPF 应用程序入口，启动时打开登录窗口。
// ============================================================
using System.Windows;

namespace FarmApp;

/// <summary>应用程序类；真正的业务从 LoginWindow 开始。</summary>
public partial class App : Application
{
    /// <summary>启动时创建并显示登录窗口，而不是直接打开主窗口。</summary>
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var login = new LoginWindow();
        MainWindow = login;
        login.Show();
    }
}
