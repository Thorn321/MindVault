using MindVault.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MindVault.Services
{
    public class DocumentFilterService
    {
        private const long MiB = 1024L * 1024;

        public List<Document> ApplyFilters(
            IEnumerable<Document> documents,
            string searchText,
            string fileType,
            string sizeFilter,
            string dateFilter,
            string sortBy)
        {
            IEnumerable<Document> query = documents;


            // VYHLEDÁVÁNÍ PODLE NÁZVU

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                string[] words = searchText.Split(
                    (char[]?)null,
                    StringSplitOptions.RemoveEmptyEntries);

                query = query.Where(d =>
                    words.All(word =>
                        d.Name.Contains(
                            word,
                            StringComparison.OrdinalIgnoreCase)));
            }


            // FILTROVÁNÍ PODLE TYPU SOUBORU

            if (fileType != "all")
            {
                query = query.Where(d =>
                    string.Equals(
                        d.FileType?.Trim().TrimStart('.'),
                        fileType,
                        StringComparison.OrdinalIgnoreCase));
            }


            // FILTROVÁNÍ PODLE VELIKOSTI

            switch (sizeFilter)
            {
                case "small":

                    query = query.Where(d =>
                        d.FileSize.HasValue &&
                        d.FileSize.Value < MiB);

                    break;

                case "medium":

                    query = query.Where(d =>
                        d.FileSize.HasValue &&
                        d.FileSize.Value >= MiB &&
                        d.FileSize.Value <= 10 * MiB);

                    break;

                case "large":

                    query = query.Where(d =>
                        d.FileSize.HasValue &&
                        d.FileSize.Value > 10 * MiB);

                    break;
            }


            // FILTROVÁNÍ PODLE DATA PŘIDÁNÍ

            DateTime today = DateTime.Today;

            DateTime tomorrow = today.AddDays(1);

            switch (dateFilter)
            {
                case "today":

                    query = query.Where(d =>
                        d.CreatedAt >= today &&
                        d.CreatedAt < tomorrow);

                    break;

                case "week":

                    DateTime weekAgo = today.AddDays(-6);

                    query = query.Where(d =>
                        d.CreatedAt >= weekAgo &&
                        d.CreatedAt < tomorrow);

                    break;

                case "month":

                    DateTime monthAgo = today.AddDays(-29);

                    query = query.Where(d =>
                        d.CreatedAt >= monthAgo &&
                        d.CreatedAt < tomorrow);

                    break;
            }


            // ŘAZENÍ DOKUMENTŮ

            IOrderedEnumerable<Document> orderedQuery;

            switch (sortBy)
            {
                case "name_desc":

                    orderedQuery = query.OrderByDescending(
                        d => d.Name,
                        StringComparer.CurrentCultureIgnoreCase);

                    break;

                case "newest":

                    orderedQuery = query.OrderByDescending(
                        d => d.CreatedAt);

                    break;

                case "oldest":

                    orderedQuery = query.OrderBy(
                        d => d.CreatedAt);

                    break;

                case "size_asc":

                    orderedQuery = query
                        .OrderBy(d => !d.FileSize.HasValue)
                        .ThenBy(d => d.FileSize);

                    break;

                case "size_desc":

                    orderedQuery = query
                        .OrderBy(d => !d.FileSize.HasValue)
                        .ThenByDescending(d => d.FileSize);

                    break;

                default:

                    orderedQuery = query.OrderBy(
                        d => d.Name,
                        StringComparer.CurrentCultureIgnoreCase);

                    break;
            }


            // VRÁCENÍ VÝSLEDKŮ

            return orderedQuery
                .ThenBy(d => d.Id)
                .ToList();
        }
    }
}