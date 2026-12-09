// ============================================================
// 文件：ChangePasswordWindow.xaml.cs
// 作用：修改当前用户密码，校验长度、确认密码和旧密码。
// ============================================================
using System.Windows;
using FarmApp.Core;

namespace FarmApp.Modules;

/// <summary>修改密码窗口。</summary>
public partial class ChangePasswordWindow : Window
{
    private readonly AuthService _auth;
    private readonly AppUser _user;

    public ChangePasswordWindow(AuthService auth, AppUser user)
    {
        InitializeComponent();
        _auth = auth;
        _user = user;
    }

    /// <summary>保存：先做本地校验，再调用 AuthService 验证旧密码并写新哈希。</summary>
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";

        // 本地校验：长度至少 6 个字符，两次输入必须一致。
        if (NewBox.Password.Length < 6)
        {
            ErrorText.Text = "Новый пароль слишком короткий.";
            return;
        }
        if (NewBox.Password != RepeatBox.Password)
        {
            ErrorText.Text = "Новый пароль и подтверждение не совпадают.";
            return;
        }
        try
        {
            if (!_auth.ChangePassword(_user.Id, OldBox.Password, NewBox.Password))
            {
                ErrorText.Text = "Текущий пароль указан неверно.";
                return;
            }
            MessageBox.Show("Пароль изменён.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}


