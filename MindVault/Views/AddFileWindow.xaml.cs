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
        public string SelectedFilePath { get; private set; } = "";

        public string DocumentName =>
            FileNameTextBox.Text.Trim();

        public AddFileWindow()
        {
            InitializeComponent();
        }

        private void BrowseButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter =
                    "Podporované soubory|*.pdf;*.docx;*.txt|" +
                    "PDF|*.pdf|" +
                    "Word|*.docx|" +
                    "Text|*.txt"
            };

            if (dialog.ShowDialog() == true)
            {
                SelectedFilePath = dialog.FileName;

                FilePathTextBox.Text =
                    dialog.FileName;

                FileNameTextBox.Text =
                    System.IO.Path.GetFileName(dialog.FileName);
            }
        }

        private void AddButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(
                    SelectedFilePath))
            {
                MessageBox.Show(
                    "Nejdříve vyber soubor.");

                return;
            }

            if (string.IsNullOrWhiteSpace(
                    DocumentName))
            {
                MessageBox.Show(
                    "Zadej název dokumentu.");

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
