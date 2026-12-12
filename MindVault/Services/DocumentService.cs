using MindVault.Data;
using MindVault.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace MindVault.Services
{
    public class DocumentService
    {
        private static string GetDataRoot()
        {
            return Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "MindVault");
        }

        private static string GetUserFilesDirectory(int userId)
        {
            return Path.Combine(
                GetDataRoot(),
                "Files",
                userId.ToString());
        }

        // KONTROLA CESTY K SOUBORU

        private static string GetDocumentPath(
            Document document,
            int userId)
        {
            string absolutePath = Path.GetFullPath(
                Path.Combine(
                    GetDataRoot(),
                    document.FilePath));

            string userDirectory =
                Path.TrimEndingDirectorySeparator(
                    Path.GetFullPath(
                        GetUserFilesDirectory(userId)))
                + Path.DirectorySeparatorChar;

            if (!absolutePath.StartsWith(
                userDirectory,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Neplatná cesta k dokumentu.");
            }

            return absolutePath;
        }

        // NAČTENÍ DOKUMENTŮ AKTUÁLNÍ SLOŽKY

        public async Task<List<Document>> GetDocumentsAsync(
            int? folderId)
        {
            if (UserSession.UserId is not int userId)
                return new List<Document>();

            using var db = DbContextFactory.Create();

            return await EntityFrameworkQueryableExtensions
                .ToListAsync(
                    db.Documents
                        .Where(d =>
                            d.UserId == userId &&
                            d.FolderId == folderId)
                        .OrderBy(d => d.Name));
        }

        // NAČTENÍ VŠECH DOKUMENTŮ

        public async Task<List<Document>> GetAllDocumentsAsync()
        {
            if (UserSession.UserId is not int userId)
                return new List<Document>();

            using var db = DbContextFactory.Create();

            return await EntityFrameworkQueryableExtensions
                .ToListAsync(
                    db.Documents
                        .Where(d => d.UserId == userId)
                        .OrderBy(d => d.Name));
        }

        // IMPORT DOKUMENTU

        public async Task<(bool Success, string Error)>
            ImportDocumentAsync(
                string sourcePath,
                string name,
                int? folderId)
        {
            if (UserSession.UserId is not int userId)
                return (false, "Uživatel není přihlášen.");

            if (!File.Exists(sourcePath))
                return (false, "Vybraný soubor neexistuje.");

            name = name.Trim();

            if (string.IsNullOrWhiteSpace(name) ||
                name.Length > 255)
            {
                return (false, "Neplatný název dokumentu.");
            }

            string extension = Path.GetExtension(sourcePath)
                .ToLowerInvariant();

            if (extension is not (".pdf" or ".docx" or ".txt"))
                return (false, "Nepodporovaný typ souboru.");

            string? destinationPath = null;

            bool copied = false;

            try
            {
                using var db = DbContextFactory.Create();

                // Kontrola cílové složky.

                if (folderId.HasValue)
                {
                    bool exists =
                        await EntityFrameworkQueryableExtensions
                            .AnyAsync(
                                db.Folders,
                                f => f.Id == folderId &&
                                     f.UserId == userId);

                    if (!exists)
                    {
                        return (false,
                            "Cílová složka neexistuje.");
                    }
                }

                string userDirectory =
                    GetUserFilesDirectory(userId);

                Directory.CreateDirectory(userDirectory);

                string storedFileName =
                    $"{Guid.NewGuid()}{extension}";

                destinationPath = Path.Combine(
                    userDirectory,
                    storedFileName);

                File.Copy(
                    sourcePath,
                    destinationPath,
                    false);

                copied = true;

                var fileInfo = new FileInfo(destinationPath);

                string relativePath =
                    Path.GetRelativePath(
                        GetDataRoot(),
                        destinationPath);

                var document = new Document
                {
                    Name = name,
                    FilePath = relativePath,
                    FileType = extension.TrimStart('.'),
                    FileSize = fileInfo.Length,
                    FolderId = folderId,
                    UserId = userId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };

                db.Documents.Add(document);

                await db.SaveChangesAsync();

                return (true, "");
            }
            catch (Exception ex)
            {
                // Pokud se nepodaří zapsat metadata,
                // odstraníme vytvořenou kopii.

                if (copied && destinationPath != null)
                {
                    try
                    {
                        File.Delete(destinationPath);
                    }
                    catch
                    {
                        return (false,
                            "Import selhal a nepodařilo se " +
                            "odstranit vytvořenou kopii: " +
                            ex.Message);
                    }
                }

                return (false,
                    $"Soubor se nepodařilo uložit: {ex.Message}");
            }
        }

        // OTEVŘENÍ DOKUMENTU

        public async Task<(bool Success, string Error)>
            OpenDocumentAsync(int documentId)
        {
            if (UserSession.UserId is not int userId)
                return (false, "Uživatel není přihlášen.");

            try
            {
                using var db = DbContextFactory.Create();

                var document =
                    await EntityFrameworkQueryableExtensions
                        .FirstOrDefaultAsync(
                            db.Documents,
                            d => d.Id == documentId &&
                                 d.UserId == userId);

                if (document == null)
                    return (false, "Dokument nebyl nalezen.");

                string absolutePath =
                    GetDocumentPath(document, userId);

                if (!File.Exists(absolutePath))
                    return (false, "Soubor na disku neexistuje.");

                string extension = Path.GetExtension(absolutePath)
                    .ToLowerInvariant();

                if (extension is not (".pdf" or ".docx" or ".txt"))
                    return (false, "Nepodporovaný formát.");

                Process.Start(new ProcessStartInfo
                {
                    FileName = absolutePath,
                    UseShellExecute = true
                });

                return (true, "");
            }
            catch (Exception ex)
            {
                return (false,
                    $"Soubor nelze otevřít: {ex.Message}");
            }
        }

        // PŘEJMENOVÁNÍ DOKUMENTU

        public async Task<(bool Success, string Error)>
            RenameDocumentAsync(
                int documentId,
                string newName)
        {
            if (UserSession.UserId is not int userId)
                return (false, "Uživatel není přihlášen.");

            newName = newName.Trim();

            if (string.IsNullOrWhiteSpace(newName) ||
                newName.Length > 255)
            {
                return (false, "Neplatný název dokumentu.");
            }

            using var db = DbContextFactory.Create();

            var document =
                await EntityFrameworkQueryableExtensions
                    .FirstOrDefaultAsync(
                        db.Documents,
                        d => d.Id == documentId &&
                             d.UserId == userId);

            if (document == null)
                return (false, "Dokument nebyl nalezen.");

            document.Name = newName;

            document.UpdatedAt = DateTime.Now;

            await db.SaveChangesAsync();

            return (true, "");
        }

        // PŘESUNUTÍ DOKUMENTU

        public async Task<(bool Success, string Error)>
            MoveDocumentAsync(
                int documentId,
                int? targetFolderId)
        {
            if (UserSession.UserId is not int userId)
                return (false, "Uživatel není přihlášen.");

            using var db = DbContextFactory.Create();

            var document =
                await EntityFrameworkQueryableExtensions
                    .FirstOrDefaultAsync(
                        db.Documents,
                        d => d.Id == documentId &&
                             d.UserId == userId);

            if (document == null)
                return (false, "Dokument nebyl nalezen.");

            // Ověříme existenci cílové složky
            // a jejího vlastníka.

            if (targetFolderId.HasValue)
            {
                bool folderExists =
                    await EntityFrameworkQueryableExtensions
                        .AnyAsync(
                            db.Folders,
                            f => f.Id == targetFolderId &&
                                 f.UserId == userId);

                if (!folderExists)
                {
                    return (false,
                        "Cílová složka nebyla nalezena.");
                }
            }

            document.FolderId = targetFolderId;

            document.UpdatedAt = DateTime.Now;

            await db.SaveChangesAsync();

            return (true, "");
        }

        // SMAZÁNÍ DOKUMENTU

        public async Task<(bool Success, string Error)>
            DeleteDocumentAsync(int documentId)
        {
            if (UserSession.UserId is not int userId)
                return (false, "Uživatel není přihlášen.");

            using var db = DbContextFactory.Create();

            var document =
                await EntityFrameworkQueryableExtensions
                    .FirstOrDefaultAsync(
                        db.Documents,
                        d => d.Id == documentId &&
                             d.UserId == userId);

            if (document == null)
                return (false, "Dokument nebyl nalezen.");

            string absolutePath =
                GetDocumentPath(document, userId);

            string? temporaryPath = null;

            // Soubor nejdříve dočasně přejmenujeme,
            // aby jej bylo možné obnovit při chybě databáze.

            try
            {
                if (File.Exists(absolutePath))
                {
                    string path =
                        absolutePath +
                        "." + Guid.NewGuid() +
                        ".pending-delete";

                    File.Move(absolutePath, path);

                    temporaryPath = path;
                }

                db.Documents.Remove(document);

                await db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                if (temporaryPath != null)
                {
                    try
                    {
                        File.Move(
                            temporaryPath,
                            absolutePath);
                    }
                    catch (Exception restoreException)
                    {
                        return (false,
                            "Mazání selhalo a soubor nelze " +
                            "automaticky obnovit: " +
                            restoreException.Message);
                    }
                }

                return (false,
                    $"Dokument nelze smazat: {ex.Message}");
            }

            // Po úspěšném zápisu do databáze
            // odstraníme dočasný soubor.

            if (temporaryPath != null)
            {
                try
                {
                    File.Delete(temporaryPath);
                }
                catch
                {
                    return (true,
                        "Záznam byl odstraněn, ale na disku " +
                        "zůstala dočasná kopie souboru.");
                }
            }

            return (true, "");
        }

        // VYHLEDÁVÁNÍ DOKUMENTŮ

        public async Task<List<Document>>
            SearchDocumentsAsync(string searchText)
        {
            var documents = await GetAllDocumentsAsync();

            searchText = searchText.Trim();

            if (string.IsNullOrWhiteSpace(searchText))
                return documents;

            return documents
                .Where(d => d.Name.Contains(
                    searchText,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }
}