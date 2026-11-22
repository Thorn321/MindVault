using Microsoft.EntityFrameworkCore;
using System.IO;

namespace MindVault.Data;

public static class DbContextFactory
{
    public static MindVaultDbContext Create()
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