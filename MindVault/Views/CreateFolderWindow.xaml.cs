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
    /// Interakční logika pro CreateFolderWindow.xaml
    /// </summary>
    public partial class CreateFolderWindow : Window
    {
        public string FolderName =>
           FolderNameTextBox.Text.Trim();

        public CreateFolderWindow()
        {
            InitializeComponent();

            FolderNameTextBox.Focus();
        }

        private void CreateButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FolderName))
            {
                MessageBox.Show(
                    "Zadej název složky.");

                return;
            }

            DialogResult = true;
        }

        private void CancelButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}