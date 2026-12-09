// 截图工具：用 RenderTargetBitmap 离屏渲染 WPF 页面，生成报告用 PNG。
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FarmApp;
using FarmApp.Core;
using FarmApp.Modules;

class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        var dir = args.Length > 0 ? args[0] : "screenshots";
        Directory.CreateDirectory(dir);
        var app = new Application();
        var cfg = new DbConfig { Host="127.0.0.1", Port=3307, Database="farm_enterprise", User="root", Password="" };
        var db = new Db(cfg);
        var auth = new AuthService(db);
        var user = auth.Login("owner", "Owner_2026!") ?? throw new Exception("login failed");

        RenderWindow(new LoginWindow(), 980, 620, Path.Combine(dir, "01_login.png"));
        var main = new MainWindow(db, auth, user);
        RenderWindow(main, 1280, 800, Path.Combine(dir, "02_main_menu.png"));

        Loc.Set(UiLanguage.Zh);
        RenderWindow(new MainWindow(db, auth, user), 1280, 800, Path.Combine(dir, "02c_main_zh.png"));
        Loc.Set(UiLanguage.Ru);

        var agro = auth.Login("agro", "Agro_2026!");
        if (agro != null)
            RenderWindow(new MainWindow(db, auth, agro), 1280, 800, Path.Combine(dir, "02b_main_agro.png"));

        var schema = new SchemaService(db);
        foreach (var (key, file) in new[] { ("cultures","03_cultures.png"), ("plans","04_plans.png"), ("machinery","05_machinery.png") })
        {
            var page = new GenericTablePage();
            var t = schema.Get(key);
            page.Init(t, schema, true, true, true);
            RenderElement(page, 1200, 720, Path.Combine(dir, file));
        }

        var edit = new TableEditWindow(schema.Get("plans"), schema, true);
        RenderWindow(edit, 620, 680, Path.Combine(dir, "10_edit.png"));
        RenderWindow(new ChangePasswordWindow(auth, user), 460, 360, Path.Combine(dir, "11_password.png"));

        var docs = new DocumentsPage(db);
        docs.RunCurrent();
        RenderElement(docs, 1200, 760, Path.Combine(dir, "06_documents.png"));
        RenderElement(new SettingsPage(), 900, 520, Path.Combine(dir, "07_settings.png"));
        RenderWindow(new AboutWindow(), 560, 420, Path.Combine(dir, "08_about.png"));
        RenderWindow(new HelpWindow(), 820, 740, Path.Combine(dir, "09_help.png"));
        Console.WriteLine("saved to " + Path.GetFullPath(dir));
    }

    static void RenderWindow(Window w, int width, int height, string path)
    {
        w.WindowStyle = WindowStyle.None;
        w.ShowInTaskbar = false;
        w.Left = -20000; w.Top = -20000;
        w.Width = width; w.Height = height;
        w.Show();
        w.UpdateLayout();
        RenderElement((FrameworkElement)w.Content, width, height, path);
        w.Close();
    }

    static void RenderElement(FrameworkElement el, int width, int height, string path)
    {
        el.Measure(new Size(width, height));
        el.Arrange(new Rect(0, 0, width, height));
        el.UpdateLayout();
        var bmp = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(el);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = File.Create(path);
        enc.Save(fs);
    }
}






