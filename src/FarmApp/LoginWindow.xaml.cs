// ============================================================
// 文件：LoginWindow.xaml.cs
// 作用：登录窗口：读取配置、校验用户名/密码、打开主窗口。
// 说明：认证逻辑在 AuthService，窗口只负责收集输入和显示错误。
// ============================================================
using System.Windows;
using System.Windows.Input;
using FarmApp.Core;
using FarmApp.Modules;

namespace FarmApp;

/// <summary>
/// 登录窗口。支持 RU / 中文 切换，切换后立即刷新标签和错误提示。
/// </summary>
public partial class LoginWindow : Window
{
    // 登录窗口自己创建 Db/AuthService，登录成功后把同一组对象传给 MainWindow。
    private readonly Db _db;
    private readonly AuthService _auth;

    /// <summary>构造函数：加载配置、创建服务、初始化语言。</summary>
    public LoginWindow()
    {
        InitializeComponent();
        _db = new Db(ConfigService.Load());
        _auth = new AuthService(_db);
        Loc.Changed += ApplyLanguage;
        ApplyLanguage();
        LoginBox.Focus();
    }

    /// <summary>按当前语言刷新登录窗口所有文字。</summary>
    private void ApplyLanguage()
    {
        var zh = Loc.Language == UiLanguage.Zh;
        Title = zh ? "FARM ERP — 登录" : "FARM ERP — Вход";
        AppSubtitle.Text = zh ? "农场企业信息管理系统" : "Информационная система фермерского хозяйства";
        LoginLabel.Text = zh ? "登录名" : "Логин";
        PasswordLabel.Text = zh ? "密码" : "Пароль";
        LoginButton.Content = zh ? "登录" : "Войти";
        HintText.Text = zh ? "密码以 PBKDF2 哈希形式保存" : "Пароль хранится в виде PBKDF2-хеша";
        LangBtn.Content = zh ? "RU" : "中文";
    }

    private void Lang_Click(object sender, RoutedEventArgs e)
    {
        Loc.Set(Loc.Language == UiLanguage.Ru ? UiLanguage.Zh : UiLanguage.Ru);
    }

    private void Login_Click(object sender, RoutedEventArgs e) => TryLogin();

    private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) TryLogin();
    }

    /// <summary>
    /// 执行登录：检查空值、调用 AuthService、成功后打开 MainWindow。
    /// 数据库连接失败会显示异常信息，不会让程序崩溃。
    /// </summary>
    private void TryLogin()
    {
        ErrorText.Text = "";
        var login = LoginBox.Text.Trim();
        var password = PasswordBox.Password;
        if (login.Length == 0 || password.Length == 0)
        {
            ErrorText.Text = Loc.Language == UiLanguage.Zh ? "请输入登录名和密码。" : "Введите логин и пароль.";
            return;
        }

        try
        {
            var user = _auth.Login(login, password);
            if (user == null)
            {
                ErrorText.Text = Loc.Language == UiLanguage.Zh ? "登录名或密码错误。" : "Неверный логин или пароль.";
                return;
            }

            var main = new MainWindow(_db, _auth, user);
            Application.Current.MainWindow = main;
            main.Show();
            Close();
        }
        catch (Exception ex)
        {
            ErrorText.Text = (Loc.Language == UiLanguage.Zh ? "无法连接数据库。\n" : "Не удалось подключиться к базе данных.\n") + ex.Message;
        }
    }
}
