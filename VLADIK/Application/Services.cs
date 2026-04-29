using System;
using System.Data;
using System.IO;
using System.Text;
using VLADIK.Infrastructure;

namespace VLADIK.Application
{
    public sealed class SessionContext
    {
        public int UserId { get; set; }
        public string RoleCode { get; set; }
        public bool IsAdmin => string.Equals(RoleCode, "ADMIN", StringComparison.OrdinalIgnoreCase);
        public bool IsOperator => !IsAdmin;
        public bool CanManageDirectories => IsAdmin;
        public bool CanDeleteAppeals => IsAdmin;
        public bool CanViewAudit => IsAdmin;
        public string RoleName => IsAdmin ? "Администратор" : "Оператор";
    }

    public sealed class AuthService
    {
        private readonly AuthRepository _authRepository;
        public AuthService(AuthRepository authRepository) { _authRepository = authRepository; }

        public SessionContext Login(string login, string password)
        {
            var result = _authRepository.Validate(login, password);
            if (!result.isSuccess) return null;
            return new SessionContext { UserId = result.userId, RoleCode = result.roleCode };
        }
    }

    public sealed class ReportExportService
    {
        public string ExportToExcelLikeCsv(DataTable table, string path)
        {
            using (var writer = new StreamWriter(path, false, Encoding.UTF8))
            {
                for (var i = 0; i < table.Columns.Count; i++)
                {
                    writer.Write(Escape(table.Columns[i].ColumnName));
                    if (i < table.Columns.Count - 1) writer.Write(";");
                }

                writer.WriteLine();
                foreach (DataRow row in table.Rows)
                {
                    for (var i = 0; i < table.Columns.Count; i++)
                    {
                        writer.Write(Escape(Convert.ToString(row[i])));
                        if (i < table.Columns.Count - 1) writer.Write(";");
                    }

                    writer.WriteLine();
                }
            }

            return path;
        }

        public string ExportToWordRtf(DataTable table, string path)
        {
            var sb = new StringBuilder();
            sb.Append(@"{\rtf1\ansi\deff0");
            sb.Append(@"\b Администрация Жуковского муниципального округа Брянской области\b0\par ");
            sb.Append(@"\b Сводная ведомость исполнения обращений\b0\par ");
            sb.Append($@"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}\par ");
            sb.Append(@"\par ");
            foreach (DataRow row in table.Rows)
            {
                foreach (DataColumn col in table.Columns)
                {
                    sb.Append(col.ColumnName);
                    sb.Append(": ");
                    sb.Append(Convert.ToString(row[col]).Replace(@"\", @"\\").Replace("{", "\\{").Replace("}", "\\}"));
                    sb.Append(@"\par ");
                }

                sb.Append(@"\par ");
            }

            sb.Append("}");
            File.WriteAllText(path, sb.ToString(), Encoding.ASCII);
            return path;
        }

        public string ExportToPdfSimple(DataTable table, string path)
        {
            var content = new StringBuilder();
            content.AppendLine("Administraciya Zhukovskogo municipalnogo okruga Bryanskoi oblasti");
            content.AppendLine("Svodnaya vedomost ispolneniya obrashenii");
            content.AppendLine("Data formirovaniya: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
            content.AppendLine("===============================================================");
            foreach (DataRow row in table.Rows)
            {
                foreach (DataColumn col in table.Columns)
                {
                    content.Append(col.ColumnName).Append(": ").Append(Convert.ToString(row[col])).AppendLine();
                }

                content.AppendLine();
            }

            var text = SanitizeAscii(content.ToString());
            var pdf = BuildSimplePdf(text);
            File.WriteAllBytes(path, pdf);
            return path;
        }

        private static string Escape(string input)
        {
            if (input == null) return string.Empty;
            if (input.Contains(";") || input.Contains("\"") || input.Contains("\n"))
            {
                return "\"" + input.Replace("\"", "\"\"") + "\"";
            }

            return input;
        }

        private static string SanitizeAscii(string value)
        {
            var sb = new StringBuilder(value.Length);
            foreach (var ch in value)
            {
                sb.Append(ch <= 127 ? ch : '?');
            }

            return sb.ToString();
        }

        private static byte[] BuildSimplePdf(string text)
        {
            var streamContent = $"BT /F1 10 Tf 50 780 Td ({text.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)").Replace("\r", string.Empty).Replace("\n", ") Tj T* (")}) Tj ET";
            var body1 = "1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj\n";
            var body2 = "2 0 obj << /Type /Pages /Kids [3 0 R] /Count 1 >> endobj\n";
            var body3 = "3 0 obj << /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >> endobj\n";
            var body4 = $"4 0 obj << /Length {streamContent.Length} >> stream\n{streamContent}\nendstream endobj\n";
            var body5 = "5 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> endobj\n";

            var header = "%PDF-1.4\n";
            var objects = new[] { body1, body2, body3, body4, body5 };
            var sb = new StringBuilder(header);
            var offsets = new int[objects.Length + 1];
            for (var i = 0; i < objects.Length; i++)
            {
                offsets[i + 1] = sb.Length;
                sb.Append(objects[i]);
            }

            var xrefPos = sb.Length;
            sb.Append("xref\n0 6\n0000000000 65535 f \n");
            for (var i = 1; i <= objects.Length; i++)
            {
                sb.Append(offsets[i].ToString("D10")).Append(" 00000 n \n");
            }

            sb.Append("trailer << /Size 6 /Root 1 0 R >>\nstartxref\n").Append(xrefPos).Append("\n%%EOF");
            return Encoding.ASCII.GetBytes(sb.ToString());
        }
    }
}
