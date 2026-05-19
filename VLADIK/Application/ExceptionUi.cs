using System;
using System.Data.SqlClient;
using System.Text;
using System.Windows.Forms;

namespace VLADIK.Application
{
    /// <summary>
    /// Единая обработка исключений и подтверждений для WinForms.
    /// </summary>
    public static class ExceptionUi
    {
        public static void RegisterGlobalHandlers()
        {
            System.Windows.Forms.Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            System.Windows.Forms.Application.ThreadException += (s, e) => ShowError(null, e.Exception, "Необработанная ошибка");
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                {
                    ShowError(null, ex, "Критическая ошибка");
                }
            };
        }

        public static void Execute(IWin32Window owner, Action action, string errorTitle = "Ошибка")
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                ShowError(owner, ex, errorTitle);
            }
        }

        public static void ShowError(IWin32Window owner, Exception ex, string title)
        {
            MessageBox.Show(owner, FormatMessage(ex), title, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public static void ShowWarning(IWin32Window owner, string message, string title = "Внимание")
        {
            MessageBox.Show(owner, message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static void ShowInfo(IWin32Window owner, string message, string title = "Информация")
        {
            MessageBox.Show(owner, message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static bool Confirm(IWin32Window owner, string message, string title = "Подтверждение")
        {
            return MessageBox.Show(owner, message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        public static string FormatMessage(Exception ex)
        {
            if (ex == null) return "Неизвестная ошибка.";

            var sql = ex as SqlException ?? ex.InnerException as SqlException;
            if (sql != null)
            {
                return FormatSqlException(sql, ex);
            }

            if (ex is InvalidOperationException)
            {
                return ex.Message;
            }

            var sb = new StringBuilder(ex.Message);
            if (ex.InnerException != null && !string.IsNullOrWhiteSpace(ex.InnerException.Message))
            {
                sb.AppendLine().AppendLine().Append(ex.InnerException.Message);
            }

            return sb.ToString();
        }

        private static string FormatSqlException(SqlException sql, Exception ex)
        {
            foreach (SqlError err in sql.Errors)
            {
                switch (err.Number)
                {
                    case 547:
                        return "Операция невозможна: запись связана с другими данными (например, обращениями). " +
                               "Сначала удалите или измените связанные записи.";
                    case 2627:
                    case 2601:
                        return "Такая запись уже существует. Проверьте уникальные поля (логин, телефон, паспорт и т.п.).";
                    case -2:
                        return "Превышено время ожидания ответа сервера базы данных. Повторите операцию позже.";
                    case 18456:
                        return "Ошибка входа в SQL Server. Проверьте строку подключения и учётные данные.";
                    case 4060:
                        return "Не удалось открыть базу данных. Проверьте имя БД в строке подключения.";
                }
            }

            var baseText = ex.Message;
            if (sql.Number == 2)
            {
                baseText = "Не удалось подключиться к серверу базы данных.\n" + baseText +
                           "\n\nПроверьте доступность SQL Server, строку подключения и брандмауэр.";
            }

            return baseText;
        }
    }
}
