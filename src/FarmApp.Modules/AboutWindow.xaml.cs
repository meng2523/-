// ============================================================
// 文件：AboutWindow.xaml.cs
// 作用：显示程序版本、数据库、技术栈和作者。
// ============================================================
using System.Windows;

namespace FarmApp.Modules;

/// <summary>“关于程序”窗口。</summary>
public partial class AboutWindow : Window
{
    public AboutWindow() => InitializeComponent();
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}

