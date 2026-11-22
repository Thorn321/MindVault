using MindVault.Services;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace MindVault.Views
{
    /// <summary>
    /// Interakční logika pro LoginWindow.xaml
    /// </summary>
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private async void LoginButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            var service = new UserService();

            var user = await service.LoginAsync(
                UsernameTextBox.Text,
                PasswordBox.Password);

            if (user == null)
            {
                MessageBox.Show(
                    "Neplatné uživatelské jméno nebo heslo.",
                    "MindVault",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            UserSession.Login(
                user.Id,
                user.Username);

            var mainWindow = new MainWindow();
            mainWindow.Show();

            Close();
        }

        private void RegisterButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            var registerWindow = new RegisterWindow
            {
                Owner = this
            };

            registerWindow.ShowDialog();
        }
    }
}