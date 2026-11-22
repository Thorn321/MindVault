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
    /// Interakční logika pro RegisterWindow.xaml
    /// </summary>
    public partial class RegisterWindow : Window
    {
        public RegisterWindow()
        {
            InitializeComponent();
        }

        private async void RegisterButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (PasswordBox.Password != PasswordAgainBox.Password)
            {
                MessageBox.Show(
                    "Hesla se neshodují.",
                    "MindVault",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var service = new UserService();

            var result = await service.RegisterAsync(
                UsernameTextBox.Text,
                PasswordBox.Password);

            if (!result.Success)
            {
                MessageBox.Show(
                    result.Error,
                    "MindVault",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            MessageBox.Show(
                "Účet byl úspěšně vytvořen.",
                "MindVault",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            Close();
        }

        private void BackButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }
    }
}