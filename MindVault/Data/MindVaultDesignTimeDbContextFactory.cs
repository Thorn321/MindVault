using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using System.IO;

namespace MindVault.Data
{
    public class MindVaultDesignTimeDbContextFactory
        : IDesignTimeDbContextFactory<MindVaultDbContext>
    {
        public MindVaultDbContext CreateDbContext(string[] args)
        {
            string dataFolder = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "MindVault");

            Directory.CreateDirectory(dataFolder);

            string databasePath =
                Path.Combine(dataFolder, "mindvault.db");

            var options =
                new DbContextOptionsBuilder<MindVaultDbContext>()
                    .UseSqlite($"Data Source={databasePath}")
                    .Options;

            return new MindVaultDbContext(options);
        }
    }
}