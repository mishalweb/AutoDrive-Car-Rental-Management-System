using System.Windows;
using AutoDrive.Data;
using AutoDrive.Views;
namespace AutoDrive;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try { AppDbContext.Initialize(); }
        catch(Exception ex) { MessageBox.Show("Database setup failed:\n"+ex.Message, "AutoDrive"); Shutdown(1); return; }
        while (true)
        {
            var login = new LoginWindow();
            if (login.ShowDialog()!=true || login.AuthenticatedUser is null) break;
            var main = new MainWindow(login.AuthenticatedUser);
            main.ShowDialog();
            if (!main.LogoutRequested) break;
        }
        Shutdown();
    }
}
