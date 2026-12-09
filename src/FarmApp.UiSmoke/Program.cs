// UI 冒烟测试：只创建 WPF 窗口，检查 XAML 能否加载，不显示界面。
using System;
using System.Windows;
using FarmApp;
using FarmApp.Core;

class Program
{
    [STAThread]
    static void Main()
    {
        var app = new Application();
        var cfg = new DbConfig { Host="127.0.0.1", Port=3307, Database="farm_enterprise", User="farm_app", Password="FarmApp_2026!" };
        var db = new Db(cfg);
        var auth = new AuthService(db);
        var user = auth.Login("owner", "Owner_2026!") ?? throw new Exception("login failed");
        var login = new LoginWindow();
        Console.WriteLine("LoginWindow OK " + login.Title);
        var main = new MainWindow(db, auth, user);
        Console.WriteLine("MainWindow OK " + main.Title);
        var page = new FarmApp.Modules.DocumentsPage(db);
        Console.WriteLine("DocumentsPage OK");
        var s = new FarmApp.Modules.SettingsPage();
        Console.WriteLine("SettingsPage OK");
        var h = new FarmApp.Modules.HelpWindow();
        Console.WriteLine("HelpWindow OK");
        var a = new FarmApp.Modules.AboutWindow();
        Console.WriteLine("AboutWindow OK");
        var c = new FarmApp.Modules.ChangePasswordWindow(auth, user);
        Console.WriteLine("ChangePasswordWindow OK");
    }
}


