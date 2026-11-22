using MindVault.Views;
using MindVault.Data;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace MindVault
{


    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            TestDatabase();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            AddFileWindow addFileWindow = new AddFileWindow();

            addFileWindow.Owner = this;
            addFileWindow.ShowDialog();
        }

        private void TestDatabase()
        {
            try
            {
                using var db = DbContextFactory.Create();

                int folders = db.Folders.Count();
                int documents = db.Documents.Count();
                int notes = db.Notes.Count();

                MessageBox.Show(
                    $"Připojení k databázi funguje.\n\n" +
                    $"Složky: {folders}\n" +
                    $"Dokumenty: {documents}\n" +
                    $"Poznámky: {notes}",
                    "MindVault");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.ToString(),
                    "Chyba databáze");
            }
        }
    }
}