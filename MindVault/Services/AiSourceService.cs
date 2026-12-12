using MindVault.Data;
using MindVault.Models;
using Microsoft.EntityFrameworkCore;
using DocumentFormat.OpenXml.Packaging;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MindVault.Services
{
    public record AiSource(int Id, string Name, bool IsNote)
    {
        public string DisplayName =>
            IsNote ? $"Poznámka: {Name}" : $"Dokument: {Name}";
    }

    public record AiSourceContent(string Text, bool IsTruncated);

    public class AiSourceService
    {
        public const int MaxSourceCharacters = 6000;

        private const long MaxFileSize = 25L * 1024 * 1024;


        // =====================================================
        // NAČTENÍ DOSTUPNÝCH ZDROJŮ
        // =====================================================

        public async Task<List<AiSource>> GetSourcesAsync()
        {
            int userId = GetUserId();

            using var db = DbContextFactory.Create();

            var documents =
                await EntityFrameworkQueryableExtensions.ToListAsync(
                    db.Set<Document>()
                        .AsNoTracking()
                        .Where(d => d.UserId == userId));

            var notes =
                await EntityFrameworkQueryableExtensions.ToListAsync(
                    db.Set<Note>()
                        .AsNoTracking()
                        .Where(n => n.UserId == userId));

            var sources = new List<AiSource>();

            sources.AddRange(documents.Select(d =>
                new AiSource(d.Id, d.Name, false)));

            sources.AddRange(notes.Select(n =>
                new AiSource(n.Id, n.Title ?? "Bez názvu", true)));

            return sources
                .OrderBy(s => s.IsNote)
                .ThenBy(s => s.Name,
                    StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }


        // =====================================================
        // VYTVOŘENÍ POZNÁMKY
        // =====================================================

        public async Task CreateNoteAsync(
            string title, string content)
        {
            int userId = GetUserId();

            title = title.Trim();
            content = content.Trim();

            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Zadej název poznámky.");

            if (title.Length > 100)
                throw new ArgumentException("Název je příliš dlouhý.");

            if (string.IsNullOrWhiteSpace(content))
                throw new ArgumentException("Poznámka je prázdná.");

            using var db = DbContextFactory.Create();

            var note = new Note
            {
                Title = title,
                Content = content,
                UserId = userId,
                FolderId = null,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            db.Set<Note>().Add(note);

            await db.SaveChangesAsync();
        }


        // =====================================================
        // NAČTENÍ OBSAHU ZDROJE
        // =====================================================

        public async Task<AiSourceContent> GetContentAsync(
            AiSource source,
            CancellationToken token)
        {
            int userId = GetUserId();

            using var db = DbContextFactory.Create();

            if (source.IsNote)
            {
                var note =
                    await EntityFrameworkQueryableExtensions
                        .FirstOrDefaultAsync(
                            db.Set<Note>().AsNoTracking(),
                            n => n.Id == source.Id &&
                                 n.UserId == userId,
                            token);

                if (note == null)
                    throw new InvalidOperationException(
                        "Poznámka nebyla nalezena.");

                return PrepareContent(note.Content ?? "");
            }

            var document =
                await EntityFrameworkQueryableExtensions
                    .FirstOrDefaultAsync(
                        db.Set<Document>().AsNoTracking(),
                        d => d.Id == source.Id &&
                             d.UserId == userId,
                        token);

            if (document == null)
                throw new InvalidOperationException(
                    "Dokument nebyl nalezen.");

            string path = ResolveDocumentPath(
                document.FilePath, userId);

            // Extrakce textu nezablokuje grafické rozhraní.
            return await Task.Run(
                () => ReadDocument(path, token), token);
        }


        // =====================================================
        // KONTROLA CESTY K SOUBORU
        // =====================================================

        private static string ResolveDocumentPath(
            string relativePath, int userId)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                throw new IOException("Dokument nemá uloženou cestu.");

            if (Path.IsPathRooted(relativePath))
                throw new IOException("Neplatná cesta dokumentu.");

            string root = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "MindVault");

            string userFolder = Path.GetFullPath(
                Path.Combine(root, "Files", userId.ToString()));

            string fullPath = Path.GetFullPath(
                Path.Combine(root, relativePath));

            string allowedPrefix =
                Path.TrimEndingDirectorySeparator(userFolder)
                + Path.DirectorySeparatorChar;

            if (!fullPath.StartsWith(
                    allowedPrefix,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException(
                    "Přístup k dokumentu není povolen.");
            }

            if (!File.Exists(fullPath))
                throw new FileNotFoundException(
                    "Fyzický soubor nebyl nalezen.");

            return fullPath;
        }


        // =====================================================
        // ČTENÍ DOKUMENTŮ
        // =====================================================

        private static AiSourceContent ReadDocument(
            string path, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            if (new FileInfo(path).Length > MaxFileSize)
                throw new IOException(
                    "Dokument překračuje aktuální limit 25 MiB.");

            string extension =
                Path.GetExtension(path).ToLowerInvariant();

            string text = extension switch
            {
                ".pdf" => ReadPdf(path, token),
                ".docx" => ReadDocx(path, token),
                ".txt" => ReadTxt(path, token),

                _ => throw new NotSupportedException(
                    "Nepodporovaný formát dokumentu.")
            };

            return PrepareContent(text);
        }


        // =====================================================
        // PDF
        // =====================================================

        private static string ReadPdf(
            string path, CancellationToken token)
        {
            using var pdf = PdfDocument.Open(path);

            var result = new StringBuilder();

            foreach (var page in pdf.GetPages())
            {
                token.ThrowIfCancellationRequested();

                AppendLimited(
                    result,
                    ContentOrderTextExtractor.GetText(page));

                if (result.Length > MaxSourceCharacters)
                    break;
            }

            return result.ToString();
        }


        // =====================================================
        // DOCX
        // =====================================================

        private static string ReadDocx(
            string path, CancellationToken token)
        {
            using var document =
                WordprocessingDocument.Open(path, false);

            var body = document.MainDocumentPart?
                .Document.Body;

            if (body == null)
                return "";

            var result = new StringBuilder();

            foreach (var paragraph in body.Descendants<
                DocumentFormat.OpenXml.Wordprocessing.Paragraph>())
            {
                token.ThrowIfCancellationRequested();

                AppendLimited(result, paragraph.InnerText);

                if (result.Length > MaxSourceCharacters)
                    break;
            }

            return result.ToString();
        }


        // =====================================================
        // TXT
        // =====================================================

        private static string ReadTxt(
            string path, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            using var reader = new StreamReader(
                path, Encoding.UTF8, true);

            char[] buffer =
                new char[MaxSourceCharacters + 1];

            int count = reader.ReadBlock(
                buffer, 0, buffer.Length);

            token.ThrowIfCancellationRequested();

            return new string(buffer, 0, count);
        }


        // =====================================================
        // POMOCNÉ METODY
        // =====================================================

        private static void AppendLimited(
            StringBuilder builder, string text)
        {
            int remaining =
                MaxSourceCharacters + 1 - builder.Length;

            if (remaining <= 0)
                return;

            builder.Append(
                text, 0, Math.Min(text.Length, remaining));

            if (builder.Length <= MaxSourceCharacters)
                builder.Append('\n');
        }

        private static AiSourceContent PrepareContent(string text)
        {
            bool truncated =
                text.Length > MaxSourceCharacters;

            if (truncated)
                text = text[..MaxSourceCharacters];

            text = text.Trim();

            if (string.IsNullOrWhiteSpace(text))
            {
                throw new InvalidOperationException(
                    "Ze zdroje se nepodařilo získat text. " +
                    "PDF může být pouze naskenovaný obrázek.");
            }

            return new AiSourceContent(text, truncated);
        }

        private static int GetUserId()
        {
            return UserSession.UserId
                ?? throw new UnauthorizedAccessException(
                    "Uživatel není přihlášen.");
        }
    }
}