using System.Windows;
using AutoDrive.Data;
using AutoDrive.Models;
using AutoDrive.Services;
namespace AutoDrive.Views;
public partial class LoginWindow : Window
{
    public User? AuthenticatedUser { get; private set; }
    public LoginWindow() { InitializeComponent(); Username.Focus(); }
    private void SignIn(object sender,RoutedEventArgs e)
    {
        try { using var db=new AppDbContext(); var name=Username.Text.Trim().ToLowerInvariant();
            var user=db.Users.SingleOrDefault(x=>x.Username==name && x.IsActive);
            if(user is null || !PasswordService.Verify(Password.Password,user.PasswordHash)) { Error.Text="Invalid username or password."; return; }
            db.AuditLogs.Add(new AuditLog {Username=user.Username,Action="Signed in",CreatedAt=DateTime.Now}); db.SaveChanges();
            AuthenticatedUser=user; DialogResult=true;
        } catch(Exception ex) { Error.Text=ex.Message; }
    }
}
