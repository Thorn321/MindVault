using Microsoft.Win32;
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
    public partial class AddFileWindow : Window
    {
        public AddFileWindow()
        {
            InitializeComponent();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FilePathTextBox.Text))
            {
                MessageBox.Show(
                    "Nejdříve vyber soubor.",
                    "MindVault",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            MessageBox.Show(
                "Soubor byl přidán.",
                "MindVault");

            DialogResult = true;
            Close();
        }

        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();

            dialog.Filter =
                "Podporované soubory|*.pdf;*.docx;*.txt|" +
                "PDF soubory|*.pdf|" +
                "Word dokumenty|*.docx|" +
                "Textové soubory|*.txt|" +
                "Všechny soubory|*.*";

            if (dialog.ShowDialog() == true)
            {
                FilePathTextBox.Text = dialog.FileName;

                // automaticky doplní název
                FileNameTextBox.Text =
                    System.IO.Path.GetFileName(dialog.FileName);
                }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
