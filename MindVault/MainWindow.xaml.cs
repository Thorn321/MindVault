using MindVault.Models;
using MindVault.Services;
using MindVault.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MindVault
{
    public partial class MainWindow : Window
    {
        // =========================================================
        // SLUŽBY A PROMĚNNÉ
        // =========================================================

        private readonly FolderService _folderService = new();
        private readonly DocumentService _documentService = new();
        private readonly DocumentFilterService _documentFilterService = new();

        private int? _selectedFolderId;
        private bool _showingAllFiles;
        private bool _busy;
        private bool _isClosed;
        private int _documentLoadVersion;


        // =========================================================
        // INICIALIZACE APLIKACE
        // =========================================================

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(
            object sender, RoutedEventArgs e)
        {
            Loaded -= MainWindow_Loaded;

            LoggedUserText.Text =
                $"Přihlášen: {UserSession.Username}";

            _selectedFolderId = null;
            _showingAllFiles = false;

            await RunAsync(LoadCurrentFolderAsync);
        }

        protected override void OnClosed(EventArgs e)
        {
            _isClosed = true;
            _documentLoadVersion++;

            base.OnClosed(e);
        }


        // =========================================================
        // ZPRACOVÁNÍ OPERACÍ A CHYB
        // =========================================================

        private async Task RunAsync(Func<Task> action)
        {
            if (_busy || _isClosed)
                return;

            _busy = true;
            MainGrid.IsEnabled = false;

            try
            {
                await action();
            }
            catch (Exception ex)
            {
                if (!_isClosed)
                {
                    MessageBox.Show(
                        ex.Message,
                        "MindVault - Chyba",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
            finally
            {
                _busy = false;

                if (!_isClosed)
                    MainGrid.IsEnabled = true;
            }
        }

        private bool CheckResult(
            (bool Success, string Error) result)
        {
            if (_isClosed)
                return false;

            if (!result.Success)
            {
                MessageBox.Show(
                    result.Error,
                    "MindVault",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            if (!string.IsNullOrWhiteSpace(result.Error))
            {
                MessageBox.Show(
                    result.Error,
                    "MindVault",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }

            return true;
        }


        // =========================================================
        // NAČÍTÁNÍ SLOŽEK A DOKUMENTŮ
        // =========================================================

        private async Task LoadFoldersAsync()
        {
            if (_isClosed)
                return;

            var folders = await _folderService
                .GetFoldersAsync(_selectedFolderId);

            if (!_isClosed)
                FoldersListBox.ItemsSource = folders;
        }

        private async Task LoadDocumentsAsync()
        {
            if (_isClosed)
                return;

            int version = ++_documentLoadVersion;

            string searchText = SearchTextBox.Text.Trim();

            int? folderId = _selectedFolderId;
            bool showAllFiles = _showingAllFiles;
            bool isSearching = !string.IsNullOrWhiteSpace(searchText);

            // Hodnoty vybraných filtrů.

            string fileType =
                FileTypeFilter.SelectedValue as string ?? "all";

            string sizeFilter =
                FileSizeFilter.SelectedValue as string ?? "all";

            string dateFilter =
                DateFilter.SelectedValue as string ?? "all";

            string sortBy =
                SortFilter.SelectedValue as string ?? "name_asc";

            List<Document> documents;
            string title;

            // Určení rozsahu vyhledávání.

            if (isSearching || showAllFiles)
            {
                documents = await _documentService
                    .GetAllDocumentsAsync();

                title = isSearching
                    ? "Výsledky hledání"
                    : "Všechny soubory";
            }
            else
            {
                documents = await _documentService
                    .GetDocumentsAsync(folderId);

                if (folderId.HasValue)
                {
                    var folder = await _folderService
                        .GetFolderByIdAsync(folderId.Value);

                    title = folder?.Name
                        ?? "Složka nebyla nalezena";
                }
                else
                {
                    title = "Moje dokumenty";
                }
            }

            // Použití vyhledávání, filtrů a řazení.

            var filteredDocuments =
                _documentFilterService.ApplyFilters(
                    documents,
                    searchText,
                    fileType,
                    sizeFilter,
                    dateFilter,
                    sortBy);

            // Starší výsledek nesmí přepsat novější.

            if (_isClosed || version != _documentLoadVersion)
                return;

            DocumentsListBox.ItemsSource = filteredDocuments;

            CurrentFolderText.Text = title;

            ResultsCountText.Text =
                $"Počet výsledků: {filteredDocuments.Count}";
        }

        private async Task LoadCurrentFolderAsync()
        {
            await LoadFoldersAsync();
            await LoadDocumentsAsync();
            await UpdateBreadcrumbAsync();
        }


        // =========================================================
        // NAVIGACE MEZI SLOŽKAMI
        // =========================================================

        private async Task NavigateAsync(
            int? folderId,
            bool showAllFiles = false)
        {
            _documentLoadVersion++;

            _selectedFolderId = folderId;
            _showingAllFiles = showAllFiles;

            SearchTextBox.Clear();
            FoldersListBox.SelectedItem = null;

            await LoadCurrentFolderAsync();
        }

        private async void FoldersListBox_MouseDoubleClick(
            object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left ||
                e.OriginalSource is not DependencyObject source)
                return;

            if (ItemsControl.ContainerFromElement(
                    FoldersListBox, source)
                is not ListBoxItem item)
                return;

            if (item.Content is not Folder folder)
                return;

            e.Handled = true;

            await RunAsync(() => NavigateAsync(folder.Id));
        }

        private async void BackButton_Click(
            object sender, RoutedEventArgs e)
        {
            await RunAsync(async () =>
            {
                if (_showingAllFiles)
                {
                    await NavigateAsync(null);
                    return;
                }

                if (_selectedFolderId == null)
                {
                    SearchTextBox.Clear();
                    await LoadDocumentsAsync();
                    return;
                }

                var folder = await _folderService
                    .GetFolderByIdAsync(_selectedFolderId.Value);

                await NavigateAsync(folder?.ParentFolderId);
            });
        }

        private async void AllFilesButton_Click(
            object sender, RoutedEventArgs e)
        {
            await RunAsync(() => NavigateAsync(null, true));
        }


        // =========================================================
        // NAVIGAČNÍ CESTA - BREADCRUMB
        // =========================================================

        private async Task UpdateBreadcrumbAsync()
        {
            if (_isClosed)
                return;

            BreadcrumbPanel.Children.Clear();

            AddBreadcrumbButton("Moje dokumenty", null);

            // Speciální pohled Všechny soubory.

            if (_showingAllFiles)
            {
                AddBreadcrumbSeparator();

                BreadcrumbPanel.Children.Add(
                    new TextBlock
                    {
                        Text = "Všechny soubory",
                        FontSize = 13,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(5, 0, 5, 0)
                    });

                return;
            }

            if (_selectedFolderId == null)
                return;

            var folders = await _folderService.GetAllFoldersAsync();

            if (_isClosed)
                return;

            var folderDictionary = folders.ToDictionary(f => f.Id);
            var folderPath = new Stack<Folder>();
            var visited = new HashSet<int>();

            int? currentId = _selectedFolderId;

            // Procházení hierarchie od aktuální složky ke kořenu.

            while (currentId.HasValue)
            {
                if (!visited.Add(currentId.Value))
                    break;

                if (!folderDictionary.TryGetValue(
                        currentId.Value, out var folder))
                    break;

                folderPath.Push(folder);
                currentId = folder.ParentFolderId;
            }

            // Zásobník obrátí pořadí složek.

            foreach (var folder in folderPath)
            {
                AddBreadcrumbSeparator();
                AddBreadcrumbButton(folder.Name, folder.Id);
            }
        }

        private void AddBreadcrumbButton(
            string name, int? folderId)
        {
            var button = new Button
            {
                Content = name,
                FontSize = 13,
                Foreground = Brushes.Black,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(8, 5, 8, 5),
                Cursor = Cursors.Hand,
                ToolTip = $"Otevřít: {name}"
            };

            button.Click += async (sender, e) =>
            {
                await RunAsync(() => NavigateAsync(folderId));
            };

            BreadcrumbPanel.Children.Add(button);
        }

        private void AddBreadcrumbSeparator()
        {
            BreadcrumbPanel.Children.Add(
                new TextBlock
                {
                    Text = "›",
                    FontSize = 18,
                    Foreground = Brushes.Gray,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(2, 0, 2, 0)
                });
        }


        // =========================================================
        // KONTEXTOVÉ MENU
        // =========================================================

        private void Item_RightClick(
            object sender, MouseButtonEventArgs e)
        {
            if (sender is ListBoxItem item)
            {
                item.IsSelected = true;
                item.Focus();
            }
        }

        private static T? GetContextItem<T>(
            object sender) where T : class
        {
            if (sender is not MenuItem menuItem)
                return null;

            var menu = menuItem.Parent as ContextMenu
                ?? ItemsControl.ItemsControlFromItemContainer(
                    menuItem) as ContextMenu;

            if (menu?.PlacementTarget is ListBoxItem item)
                return item.Content as T;

            return null;
        }


        // =========================================================
        // SPRÁVA SLOŽEK
        // =========================================================

        // Vytvoření složky.

        private async void NewFolderButton_Click(
            object sender, RoutedEventArgs e)
        {
            await RunAsync(async () =>
            {
                var window = new CreateFolderWindow
                {
                    Owner = this
                };

                if (window.ShowDialog() != true)
                    return;

                var result = await _folderService.CreateFolderAsync(
                    window.FolderName,
                    _selectedFolderId);

                if (CheckResult(result))
                    await LoadFoldersAsync();
            });
        }

        // Přejmenování složky.

        private async void RenameFolderButton_Click(
            object sender, RoutedEventArgs e)
        {
            var folder = GetContextItem<Folder>(sender);

            if (folder == null)
                return;

            await RunAsync(async () =>
            {
                var window = new ItemEditWindow(folder.Name)
                {
                    Owner = this
                };

                if (window.ShowDialog() != true)
                    return;

                var result = await _folderService.RenameFolderAsync(
                    folder.Id,
                    window.NewName);

                if (CheckResult(result))
                    await LoadCurrentFolderAsync();
            });
        }

        // Přesunutí složky.

        private async void MoveFolderButton_Click(
            object sender, RoutedEventArgs e)
        {
            var folder = GetContextItem<Folder>(sender);

            if (folder == null)
                return;

            await RunAsync(async () =>
            {
                var targets = await _folderService
                    .GetMoveTargetsAsync(folder.Id);

                var window = new ItemEditWindow(
                    targets, folder.ParentFolderId)
                {
                    Owner = this
                };

                if (window.ShowDialog() != true)
                    return;

                var result = await _folderService.MoveFolderAsync(
                    folder.Id,
                    window.TargetFolderId);

                if (CheckResult(result))
                    await LoadCurrentFolderAsync();
            });
        }

        // Smazání složky.

        private async void DeleteFolderButton_Click(
            object sender, RoutedEventArgs e)
        {
            var folder = GetContextItem<Folder>(sender);

            if (folder == null)
                return;

            await RunAsync(async () =>
            {
                var answer = MessageBox.Show(
                    $"Opravdu smazat složku „{folder.Name}“ " +
                    "a všechny její podsložky?\n\n" +
                    "Dokumenty a poznámky budou zachovány " +
                    "přesunutím do nadřazené složky.",
                    "Smazání složky",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning,
                    MessageBoxResult.No);

                if (answer != MessageBoxResult.Yes)
                    return;

                var result = await _folderService
                    .DeleteFolderAsync(folder.Id);

                if (CheckResult(result))
                    await LoadCurrentFolderAsync();
            });
        }


        // =========================================================
        // SPRÁVA DOKUMENTŮ
        // =========================================================

        // Přidání dokumentu.

        private async void AddFileButton_Click(
            object sender, RoutedEventArgs e)
        {
            await RunAsync(async () =>
            {
                var window = new AddFileWindow
                {
                    Owner = this
                };

                if (window.ShowDialog() != true)
                    return;

                var result = await _documentService
                    .ImportDocumentAsync(
                        window.SelectedFilePath,
                        window.DocumentName,
                        _selectedFolderId);

                if (CheckResult(result))
                    await LoadDocumentsAsync();
            });
        }

        // Otevření dokumentu dvojklikem.

        private async void DocumentsListBox_MouseDoubleClick(
            object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left ||
                e.OriginalSource is not DependencyObject source)
                return;

            if (ItemsControl.ContainerFromElement(
                    DocumentsListBox, source)
                is not ListBoxItem item)
                return;

            if (item.Content is not Document document)
                return;

            e.Handled = true;

            await RunAsync(async () =>
            {
                var result = await _documentService
                    .OpenDocumentAsync(document.Id);

                CheckResult(result);
            });
        }

        // Přejmenování dokumentu.

        private async void RenameFileButton_Click(
            object sender, RoutedEventArgs e)
        {
            var document = GetContextItem<Document>(sender);

            if (document == null)
                return;

            await RunAsync(async () =>
            {
                var window = new ItemEditWindow(document.Name)
                {
                    Owner = this
                };

                if (window.ShowDialog() != true)
                    return;

                var result = await _documentService
                    .RenameDocumentAsync(
                        document.Id,
                        window.NewName);

                if (CheckResult(result))
                    await LoadDocumentsAsync();
            });
        }

        // Přesunutí dokumentu.

        private async void MoveFileButton_Click(
            object sender, RoutedEventArgs e)
        {
            var document = GetContextItem<Document>(sender);

            if (document == null)
                return;

            await RunAsync(async () =>
            {
                var targets = await _folderService
                    .GetMoveTargetsAsync();

                var window = new ItemEditWindow(
                    targets, document.FolderId)
                {
                    Owner = this
                };

                if (window.ShowDialog() != true)
                    return;

                var result = await _documentService
                    .MoveDocumentAsync(
                        document.Id,
                        window.TargetFolderId);

                if (CheckResult(result))
                    await LoadDocumentsAsync();
            });
        }

        // Smazání dokumentu.

        private async void DeleteFileButton_Click(
            object sender, RoutedEventArgs e)
        {
            var document = GetContextItem<Document>(sender);

            if (document == null)
                return;

            await RunAsync(async () =>
            {
                var answer = MessageBox.Show(
                    $"Opravdu smazat „{document.Name}“?",
                    "MindVault",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question,
                    MessageBoxResult.No);

                if (answer != MessageBoxResult.Yes)
                    return;

                var result = await _documentService
                    .DeleteDocumentAsync(document.Id);

                if (CheckResult(result))
                    await LoadDocumentsAsync();
            });
        }


        // =========================================================
        // VYHLEDÁVÁNÍ A FILTROVÁNÍ
        // =========================================================

        private async Task RefreshSearchAsync()
        {
            if (!IsLoaded || _busy || _isClosed)
                return;

            int expectedVersion = _documentLoadVersion + 1;

            try
            {
                await LoadDocumentsAsync();
            }
            catch (Exception ex)
            {
                if (!_isClosed &&
                    expectedVersion == _documentLoadVersion)
                {
                    MessageBox.Show(
                        ex.Message,
                        "Chyba vyhledávání a filtrování",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
        }

        private async void SearchTextBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            await RefreshSearchAsync();
        }

        private async void Filter_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            await RefreshSearchAsync();
        }

        private async void ResetFiltersButton_Click(
            object sender, RoutedEventArgs e)
        {
            await RunAsync(async () =>
            {
                SearchTextBox.Clear();

                FileTypeFilter.SelectedIndex = 0;
                FileSizeFilter.SelectedIndex = 0;
                DateFilter.SelectedIndex = 0;
                SortFilter.SelectedIndex = 0;

                await LoadDocumentsAsync();
            });
        }


        // =========================================================
        // ODHLÁŠENÍ
        // =========================================================

        private void LogoutButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (_busy || _isClosed)
                return;

            _documentLoadVersion++;

            UserSession.Logout();

            var loginWindow = new LoginWindow();
            loginWindow.Show();

            Close();
        }
    }
}