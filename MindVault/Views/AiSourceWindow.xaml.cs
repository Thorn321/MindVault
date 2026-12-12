using MindVault.Services;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace MindVault.Views
{
    public partial class AiSourceWindow : Window
    {
        private readonly AiSourceService _sourceService = new();

        public AiSource? SelectedSource { get; private set; }

        public AiSourceWindow()
        {
            InitializeComponent();
        }


        // NAČTENÍ DOKUMENTŮ A POZNÁMEK

        private async void Window_Loaded(
            object sender, RoutedEventArgs e)
        {
            SourceGrid.IsEnabled = false;

            try
            {
                await LoadSourcesAsync();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
            finally
            {
                SourceGrid.IsEnabled = true;
            }
        }

        private async Task LoadSourcesAsync()
        {
            SourcesListBox.ItemsSource =
                await _sourceService.GetSourcesAsync();
        }


        // VYTVOŘENÍ POZNÁMKY

        private async void SaveNoteButton_Click(
            object sender, RoutedEventArgs e)
        {
            SourceGrid.IsEnabled = false;

            try
            {
                await _sourceService.CreateNoteAsync(
                    NoteTitleTextBox.Text,
                    NoteContentTextBox.Text);

                NoteTitleTextBox.Clear();
                NoteContentTextBox.Clear();

                await LoadSourcesAsync();

                MessageBox.Show(
                    this,
                    "Poznámka byla uložena.",
                    "MindVault",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
            finally
            {
                SourceGrid.IsEnabled = true;
            }
        }


        // VÝBĚR ZDROJE

        private void SelectSourceButton_Click(
            object sender, RoutedEventArgs e)
        {
            SelectSource();
        }

        private void SourcesListBox_MouseDoubleClick(
            object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left &&
                e.OriginalSource is DependencyObject source &&
                System.Windows.Controls.ItemsControl
                    .ContainerFromElement(SourcesListBox, source)
                    is System.Windows.Controls.ListBoxItem)
            {
                SelectSource();
            }
        }

        private void SelectSource()
        {
            if (SourcesListBox.SelectedItem is not AiSource source)
            {
                ShowError("Nejprve vyber dokument nebo poznámku.");
                return;
            }

            SelectedSource = source;
            DialogResult = true;
        }

        private void NoSourceButton_Click(
            object sender, RoutedEventArgs e)
        {
            SelectedSource = null;
            DialogResult = true;
        }


        // CHYBOVÁ HLÁŠENÍ

        private void ShowError(string message)
        {
            MessageBox.Show(
                this,
                message,
                "MindVault",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}