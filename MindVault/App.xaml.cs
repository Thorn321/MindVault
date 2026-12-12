using Microsoft.EntityFrameworkCore;
using MindVault.Data;
using MindVault.Views;
using System.Windows;

namespace MindVault
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            using (var db = DbContextFactory.Create())
            {
                db.Database.Migrate();
            }

            var loginWindow = new LoginWindow();
            loginWindow.Show();
        }
    }
}