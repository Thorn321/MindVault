using MindVault.Services;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace MindVault.Views
{
    public partial class ItemEditWindow : Window
    {
        private readonly bool _isMoveMode;

        public string NewName =>
            NameTextBox.Text.Trim();

        public int? TargetFolderId =>
            (TargetComboBox.SelectedItem as FolderOption)?.Id;

        // KONSTRUKTOR PRO PŘEJMENOVÁNÍ

        public ItemEditWindow(string currentName)
        {
            InitializeComponent();

            _isMoveMode = false;

            Title = "Přejmenovat";

            HeaderText.Text = "Přejmenovat";

            ConfirmButton.Content = "Uložit";

            RenamePanel.Visibility =
                Visibility.Visible;

            MovePanel.Visibility =
                Visibility.Collapsed;

            NameTextBox.Text = currentName;

            Loaded += (sender, e) =>
            {
                NameTextBox.Focus();
                NameTextBox.SelectAll();
            };
        }

        // KONSTRUKTOR PRO PŘESOUVÁNÍ

        public ItemEditWindow(
            List<FolderOption> folders,
            int? currentFolderId)
        {
            InitializeComponent();

            _isMoveMode = true;

            Title = "Přesunout";

            HeaderText.Text = "Přesunout";

            ConfirmButton.Content = "Přesunout";

            RenamePanel.Visibility =
                Visibility.Collapsed;

            MovePanel.Visibility =
                Visibility.Visible;

            TargetComboBox.ItemsSource = folders;

            TargetComboBox.SelectedItem =
                folders.FirstOrDefault(
                    f => f.Id == currentFolderId)
                ?? folders.FirstOrDefault();
        }

        // POTVRZENÍ

        private void ConfirmButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isMoveMode)
            {
                if (TargetComboBox.SelectedItem == null)
                {
                    MessageBox.Show(
                        "Vyber cílovou složku.");

                    return;
                }
            }
            else
            {
                if (string.IsNullOrWhiteSpace(NewName))
                {
                    MessageBox.Show(
                        "Zadej nový název.");

                    return;
                }
            }

            DialogResult = true;
        }
    }
}