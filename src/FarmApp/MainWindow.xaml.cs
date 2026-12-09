// ============================================================
// 文件：MainWindow.xaml.cs
// 作用：登录后的主窗口：显示用户信息、动态菜单、切换页面、退出。
// 说明：菜单不是写死的，而是由 AuthService 按当前角色从 app_menu/app_right 读取。
// ============================================================
using System.Windows;
using System.Windows.Controls;
using FarmApp.Core;
using FarmApp.Modules;
using CoreMenuItem = FarmApp.Core.MenuItem;

namespace FarmApp;

/// <summary>
/// 主窗口。负责把“菜单项”映射到具体页面，并处理语言切换和退出。
/// </summary>
public partial class MainWindow : Window
{
    // 依赖对象由 LoginWindow 传入，整个主窗口生命周期内复用。
    private readonly Db _db;
    private readonly AuthService _auth;
    private readonly AppUser _user;
    private readonly SchemaService _schema;

    /// <summary>构造函数：保存依赖，初始化欢迎页和菜单。</summary>
    public MainWindow(Db db, AuthService auth, AppUser user)
    {
        InitializeComponent();
        _db = db;
        _auth = auth;
        _user = user;
        _schema = new SchemaService(db);
        UserNameText.Text = user.FullName;
        RoleText.Text = Loc.Role(user.RoleName);
        LogoutButton.Content = Loc.T("Выход");
        AppSubtitle.Text = Loc.Language == UiLanguage.Zh ? "  /  农场企业" : "  /  Фермерское хозяйство";
        ContentArea.Content = new WelcomePage(user);
        LangButton.Content = Loc.Language == UiLanguage.Ru ? "中文" : "RU";
        Loc.Changed += OnLanguageChanged;
        BuildMenu();
        UiSettings.Apply();
    }

    /// <summary>语言变化时刷新标题、角色、退出按钮和菜单文字。</summary>
    private void OnLanguageChanged()
    {
        LangButton.Content = Loc.Language == UiLanguage.Ru ? "中文" : "RU";
        RoleText.Text = Loc.Role(_user.RoleName);
        LogoutButton.Content = Loc.T("Выход");
        AppSubtitle.Text = Loc.Language == UiLanguage.Zh ? "  /  农场企业" : "  /  Фермерское хозяйство";
        BuildMenu();
    }

    /// <summary>右上角“中文 / RU”按钮：在两种界面语言之间切换。</summary>
    private void Lang_Click(object sender, RoutedEventArgs e)
    {
        Loc.Set(Loc.Language == UiLanguage.Ru ? UiLanguage.Zh : UiLanguage.Ru);
    }

    /// <summary>清空并重新构建顶层菜单；子菜单递归构建。</summary>
    private void BuildMenu()
    {
        MainMenu.Items.Clear();
        var roots = _auth.LoadMenu(_user.Id);
        foreach (var root in roots.Where(CanShow))
            MainMenu.Items.Add(BuildMenuItem(root));
    }

    /// <summary>菜单项可显示：自己有读权限，或至少有一个可显示的子项。</summary>
    private static bool CanShow(CoreMenuItem m) => m.CanRead || m.Children.Any(CanShow);

    /// <summary>递归把 MenuItem 转成 WPF MenuItem；有子项时只展开，不直接打开页面。</summary>
    private System.Windows.Controls.MenuItem BuildMenuItem(CoreMenuItem item)
    {
        var mi = new System.Windows.Controls.MenuItem { Header = Loc.Menu(item.Name), Tag = item };
        var children = item.Children.Where(CanShow).ToList();
        if (children.Count > 0)
        {
            foreach (var child in children)
                mi.Items.Add(BuildMenuItem(child));
        }
        else
        {
            mi.Click += (_, _) => OpenPage(item);
        }
        return mi;
    }

    /// <summary>
    /// 根据 app_menu.module 打开对应页面：
    /// table -> 通用表格页；documents -> 文档页；system -> 设置/帮助/关于/改密码/退出。
    /// </summary>
    private void OpenPage(CoreMenuItem item)
    {
        try
        {
            switch (item.Module)
            {
                case "table":
                    if (string.IsNullOrEmpty(item.Page)) return;
                    var table = _schema.Get(item.Page);
                    var page = new GenericTablePage();
                    page.Init(table, _schema, item.CanCreate, item.CanEdit, item.CanDelete);
                    ContentArea.Content = page;
                    break;
                case "documents":
                    ContentArea.Content = new DocumentsPage(_db);
                    break;
                case "system" when item.Page == "settings":
                    ContentArea.Content = new SettingsPage();
                    break;
                case "system" when item.Page == "help":
                    new HelpWindow { Owner = this }.ShowDialog();
                    break;
                case "system" when item.Page == "about":
                    new AboutWindow { Owner = this }.ShowDialog();
                    break;
                case "system" when item.Page == "password":
                    new ChangePasswordWindow(_auth, _user) { Owner = this }.ShowDialog();
                    break;
                case "system" when item.Page == "logout":
                    Logout();
                    break;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось открыть раздел.\n" + ex.Message,
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Logout_Click(object sender, RoutedEventArgs e) => Logout();

    /// <summary>退出当前账号：打开新的登录窗口并关闭主窗口。</summary>
    private void Logout()
    {
        var login = new LoginWindow();
        Application.Current.MainWindow = login;
        login.Show();
        Close();
    }
}




