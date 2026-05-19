using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace VLADIK.Application
{
    public static class GridDataFilter
    {
        public static string Normalize(string value) => (value ?? string.Empty).Trim().ToLowerInvariant();

        public static bool RowMatchesSearch(DataRow row, string search, params string[] columnNames)
        {
            return RowMatchesSearch(row, search, (IEnumerable<string>)columnNames);
        }

        public static bool RowMatchesSearch(DataRow row, string search, IEnumerable<string> columnNames)
        {
            var term = Normalize(search);
            if (term.Length == 0) return true;

            foreach (var column in columnNames)
            {
                if (!row.Table.Columns.Contains(column)) continue;
                var cell = Convert.ToString(row[column]);
                if (Normalize(cell).Contains(term)) return true;
            }

            return false;
        }

        public static DataTable Apply(DataTable source, Func<DataRow, bool> predicate)
        {
            if (source == null) return new DataTable();
            if (predicate == null) return source.Copy();

            var rows = source.AsEnumerable().Where(predicate);
            return rows.Any() ? rows.CopyToDataTable() : source.Clone();
        }

        public static IList<string> GetDistinctValues(DataTable source, string columnName)
        {
            if (source == null || !source.Columns.Contains(columnName))
            {
                return Array.Empty<string>();
            }

            return source.AsEnumerable()
                .Select(r => Convert.ToString(r[columnName]))
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(v => v)
                .ToList();
        }

        public static bool IsAllFilterValue(string selected, string allCaption)
        {
            return string.IsNullOrEmpty(selected) || string.Equals(selected, allCaption, StringComparison.Ordinal);
        }
    }
}
