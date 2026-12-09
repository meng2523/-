// ============================================================
// 文件：WelcomePage.xaml.cs
// 作用：主窗口的欢迎页，显示当前用户和简短操作说明。
// ============================================================
using System.Windows.Controls;
using FarmApp.Core;

namespace FarmApp.Modules;

/// <summary>欢迎页；语言切换时刷新自己的文字。</summary>
public partial class WelcomePage : UserControl
{
    private readonly AppUser _user;

    /// <summary>构造函数：保存当前用户并立即按语言渲染。</summary>
    public WelcomePage(AppUser user)
    {
        InitializeComponent();
        _user = user;
        Loc.Changed += ApplyLanguage;
        ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        if (Loc.Language == UiLanguage.Zh)
        {
            TitleText.Text = "主窗口";
            HelloText.Text = $"{_user.FullName} · 角色：{Loc.Role(_user.RoleName)}";
            BodyText.Text = "请选择上方菜单。\n菜单内容取决于用户角色。\n\n" +
                            "字典 — 维护基础信息。\n" +
                            "业务 — 计划、产量、农机、作业单、合同。\n" +
                            "文档 — 预置查询与导出。\n" +
                            "帮助和其他 — 手册、设置、修改密码、退出。";
        }
        else
        {
            TitleText.Text = "Главное окно";
            HelloText.Text = $"{_user.FullName} · роль: {_user.RoleName}";
            BodyText.Text = "Выберите пункт верхнего меню.\n" +
                            "Состав меню зависит от роли пользователя.\n\n" +
                            "Справочники — работа со справочной информацией.\n" +
                            "Операции — планы, урожайность, техника, наряды, договоры.\n" +
                            "Документы — готовые запросы и экспорт.\n" +
                            "Справка и Разное — руководство, настройка, смена пароля, выход.";
        }
    }
}
