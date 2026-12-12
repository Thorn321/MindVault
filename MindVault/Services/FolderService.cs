using Microsoft.EntityFrameworkCore;
using MindVault.Data;
using MindVault.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MindVault.Services
{
    // Položka pro výběr cílové složky.
    public record FolderOption(int? Id, string Name);

    public class FolderService
    {
        // NAČTENÍ SLOŽEK

        public async Task<List<Folder>> GetFoldersAsync(
            int? parentFolderId = null)
        {
            if (UserSession.UserId is not int userId)
                return new List<Folder>();

            using var db = DbContextFactory.Create();

            return await EntityFrameworkQueryableExtensions
                .ToListAsync(
                    db.Folders
                        .Where(f =>
                            f.UserId == userId &&
                            f.ParentFolderId == parentFolderId)
                        .OrderBy(f => f.Name));
        }

        // NALEZENÍ SLOŽKY PODLE ID

        public async Task<Folder?> GetFolderByIdAsync(int folderId)
        {
            if (UserSession.UserId is not int userId)
                return null;

            using var db = DbContextFactory.Create();

            return await EntityFrameworkQueryableExtensions
                .FirstOrDefaultAsync(
                    db.Folders,
                    f => f.Id == folderId &&
                         f.UserId == userId);
        }

        // NAČTENÍ VŠECH SLOŽEK UŽIVATELE

        public async Task<List<Folder>> GetAllFoldersAsync()
        {
            if (UserSession.UserId is not int userId)
                return new List<Folder>();

            using var db = DbContextFactory.Create();

            return await EntityFrameworkQueryableExtensions
                .ToListAsync(
                    db.Folders
                        .Where(f => f.UserId == userId)
                        .OrderBy(f => f.Name));
        }

        // VYTVOŘENÍ SLOŽKY

        public async Task<(bool Success, string Error)>
            CreateFolderAsync(
                string name,
                int? parentFolderId = null)
        {
            if (UserSession.UserId is not int userId)
                return (false, "Uživatel není přihlášen.");

            name = name.Trim();

            if (string.IsNullOrWhiteSpace(name) ||
                name.Length > 255)
            {
                return (false, "Neplatný název složky.");
            }

            using var db = DbContextFactory.Create();

            var folders = await EntityFrameworkQueryableExtensions
                .ToListAsync(
                    db.Folders.Where(f => f.UserId == userId));

            // Kontrola vlastníka nadřazené složky.

            if (parentFolderId.HasValue &&
                !folders.Any(f => f.Id == parentFolderId))
            {
                return (false, "Nadřazená složka neexistuje.");
            }

            bool exists = folders.Any(f =>
                f.ParentFolderId == parentFolderId &&
                string.Equals(
                    f.Name,
                    name,
                    StringComparison.OrdinalIgnoreCase));

            if (exists)
                return (false, "Složka s tímto názvem už existuje.");

            var folder = new Folder
            {
                Name = name,
                UserId = userId,
                ParentFolderId = parentFolderId,
                CreatedAt = DateTime.Now
            };

            db.Folders.Add(folder);

            await db.SaveChangesAsync();

            return (true, "");
        }

        // PŘEJMENOVÁNÍ SLOŽKY

        public async Task<(bool Success, string Error)>
            RenameFolderAsync(int folderId, string newName)
        {
            if (UserSession.UserId is not int userId)
                return (false, "Uživatel není přihlášen.");

            newName = newName.Trim();

            if (string.IsNullOrWhiteSpace(newName) ||
                newName.Length > 255)
            {
                return (false, "Neplatný název složky.");
            }

            using var db = DbContextFactory.Create();

            var folders = await EntityFrameworkQueryableExtensions
                .ToListAsync(
                    db.Folders.Where(f => f.UserId == userId));

            var folder = folders.FirstOrDefault(
                f => f.Id == folderId);

            if (folder == null)
                return (false, "Složka nebyla nalezena.");

            bool exists = folders.Any(f =>
                f.Id != folderId &&
                f.ParentFolderId == folder.ParentFolderId &&
                string.Equals(
                    f.Name,
                    newName,
                    StringComparison.OrdinalIgnoreCase));

            if (exists)
            {
                return (false,
                    "Složka s tímto názvem už existuje.");
            }

            folder.Name = newName;

            await db.SaveChangesAsync();

            return (true, "");
        }

        // PŘESUNUTÍ SLOŽKY

        public async Task<(bool Success, string Error)>
            MoveFolderAsync(
                int folderId,
                int? targetFolderId)
        {
            if (UserSession.UserId is not int userId)
                return (false, "Uživatel není přihlášen.");

            using var db = DbContextFactory.Create();

            var folders = await EntityFrameworkQueryableExtensions
                .ToListAsync(
                    db.Folders.Where(f => f.UserId == userId));

            var folder = folders.FirstOrDefault(
                f => f.Id == folderId);

            if (folder == null)
                return (false, "Složka nebyla nalezena.");

            // Kontrola celé hierarchie cílové složky.

            var visited = new HashSet<int>();

            int? currentId = targetFolderId;

            while (currentId.HasValue)
            {
                // Složku nelze přesunout do sebe
                // ani do některé z jejích podsložek.

                if (currentId.Value == folderId)
                {
                    return (false,
                        "Složku nelze přesunout do sebe " +
                        "ani do vlastní podsložky.");
                }

                if (!visited.Add(currentId.Value))
                {
                    return (false,
                        "Neplatná struktura složek.");
                }

                var currentFolder = folders.FirstOrDefault(
                    f => f.Id == currentId.Value);

                if (currentFolder == null)
                {
                    return (false,
                        "Cílová složka nebyla nalezena.");
                }

                currentId = currentFolder.ParentFolderId;
            }

            // Kontrola duplicitního názvu v cílové složce.

            bool exists = folders.Any(f =>
                f.Id != folderId &&
                f.ParentFolderId == targetFolderId &&
                string.Equals(
                    f.Name,
                    folder.Name,
                    StringComparison.OrdinalIgnoreCase));

            if (exists)
            {
                return (false,
                    "V cílové složce již existuje " +
                    "složka se stejným názvem.");
            }

            // Změníme pouze nadřazenou složku.

            folder.ParentFolderId = targetFolderId;

            await db.SaveChangesAsync();

            return (true, "");
        }

        // SEZNAM CÍLOVÝCH SLOŽEK PRO PŘESOUVÁNÍ

        public async Task<List<FolderOption>>
            GetMoveTargetsAsync(int? excludedFolderId = null)
        {
            var folders = await GetAllFoldersAsync();

            var options = new List<FolderOption>
            {
                new FolderOption(null, "Moje dokumenty")
            };

            var folderDictionary =
                folders.ToDictionary(f => f.Id);

            foreach (var folder in folders)
            {
                var parts = new List<string>();
                var visited = new HashSet<int>();

                int? currentId = folder.Id;

                bool valid = true;

                while (currentId.HasValue)
                {
                    // Při přesunu složky skryjeme ji samotnou
                    // a všechny její podsložky.

                    if (currentId == excludedFolderId ||
                        !visited.Add(currentId.Value) ||
                        !folderDictionary.TryGetValue(
                            currentId.Value,
                            out var currentFolder))
                    {
                        valid = false;
                        break;
                    }

                    parts.Insert(0, currentFolder.Name);

                    currentId =
                        currentFolder.ParentFolderId;
                }

                if (valid)
                {
                    string path =
                        "Moje dokumenty / " +
                        string.Join(" / ", parts);

                    options.Add(
                        new FolderOption(folder.Id, path));
                }
            }

            return options
                .OrderBy(f => f.Name)
                .ToList();
        }

        // SMAZÁNÍ SLOŽKY

        public async Task<(bool Success, string Error)>
            DeleteFolderAsync(int folderId)
        {
            if (UserSession.UserId is not int userId)
                return (false, "Uživatel není přihlášen.");

            using var db = DbContextFactory.Create();

            using var transaction =
                await db.Database.BeginTransactionAsync();

            // Načteme složky kvůli kontrole celé hierarchie.

            var folders = await EntityFrameworkQueryableExtensions
                .ToListAsync(db.Folders);

            var folder = folders.FirstOrDefault(f =>
                f.Id == folderId &&
                f.UserId == userId);

            if (folder == null)
                return (false, "Složka nebyla nalezena.");

            int? parentId = folder.ParentFolderId;

            // Najdeme složku a všechny její podsložky.

            var folderIds = new HashSet<int>();
            var queue = new Queue<int>();

            queue.Enqueue(folderId);

            while (queue.Count > 0)
            {
                int id = queue.Dequeue();

                if (!folderIds.Add(id))
                    continue;

                var children = folders.Where(
                    f => f.ParentFolderId == id);

                foreach (var child in children)
                {
                    if (child.UserId != userId)
                    {
                        return (false,
                            "Neplatný vlastník podsložky.");
                    }

                    queue.Enqueue(child.Id);
                }
            }

            // Ověříme nadřazenou složku.

            if (parentId.HasValue &&
                (folderIds.Contains(parentId.Value) ||
                 !folders.Any(f =>
                     f.Id == parentId.Value &&
                     f.UserId == userId)))
            {
                return (false,
                    "Neplatná nadřazená složka.");
            }

            var ids = folderIds.ToArray();

            // Najdeme všechny dokumenty v mazaných složkách.

            var documents =
                await EntityFrameworkQueryableExtensions
                    .ToListAsync(
                        db.Documents.Where(d =>
                            d.FolderId.HasValue &&
                            ids.Contains(d.FolderId.Value)));

            // Najdeme všechny poznámky.

            var notes =
                await EntityFrameworkQueryableExtensions
                    .ToListAsync(
                        db.Notes.Where(n =>
                            n.FolderId.HasValue &&
                            ids.Contains(n.FolderId.Value)));

            if (documents.Any(d => d.UserId != userId) ||
                notes.Any(n => n.UserId != userId))
            {
                return (false,
                    "Neplatný vlastník uloženého obsahu.");
            }

            // Dokumenty a poznámky zachováme
            // přesunutím do nadřazené složky.

            foreach (var document in documents)
            {
                document.FolderId = parentId;
                document.UpdatedAt = DateTime.Now;
            }

            foreach (var note in notes)
            {
                note.FolderId = parentId;
                note.UpdatedAt = DateTime.Now;
            }

            await db.SaveChangesAsync();

            // Odstraníme složku a všechny její podsložky.

            var foldersToDelete = folders
                .Where(f => folderIds.Contains(f.Id))
                .ToList();

            db.Folders.RemoveRange(foldersToDelete);

            await db.SaveChangesAsync();

            await transaction.CommitAsync();

            return (true, "");
        }
    }
}