using System;
using System.Data.SqlClient;
using System.Windows.Forms;
using AppLayer = VLADIK.Application;
using VLADIK.Forms;
using VLADIK.Infrastructure;

namespace VLADIK
{
    internal static class Program
    {
        /// <summary>
        /// Главная точка входа для приложения.
        /// </summary>
        [STAThread]
        static void Main()
        {
            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
            AppLayer.ExceptionUi.RegisterGlobalHandlers();

            var factory = new DbConnectionFactory();
            var hasher = new PasswordHasher();
            var initializer = new DatabaseInitializer(factory);

            try
            {
                if (!initializer.IsInitialized())
                {
                    MessageBox.Show(
                        "База данных не инициализирована. Выполните скрипт db/001_init.sql в MSSQL, затем перезапустите приложение.",
                        "Требуется инициализация БД",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }
                initializer.EnsureExtendedSchema();

                var authRepository = new AuthRepository(factory, hasher);
                var directories = new DirectoryRepository(factory);
                var appeals = new AppealRepository(factory);
                var authService = new AppLayer.AuthService(authRepository);
                var reportExportService = new AppLayer.ReportExportService();

                directories.EnsureBaseDictionaries();
                authRepository.EnsureDefaultAdmin();

                using (var loginForm = new LoginForm(authService))
                {
                    if (loginForm.ShowDialog() != DialogResult.OK)
                    {
                        return;
                    }

                    System.Windows.Forms.Application.Run(new MainForm(loginForm.Session, authRepository, directories, appeals, reportExportService));
                }
            }
            catch (Exception ex)
            {
                var suffix = ex is SqlException
                    ? "\n\nПроверьте строку подключения (файл DatabaseConnection.txt рядом с exe, переменная VLADIK_DB_CONNECTION или App.config), доступность сервера и настройки TCP/брандмауэра."
                    : string.Empty;
                MessageBox.Show($"Ошибка запуска приложения:\n{AppLayer.ExceptionUi.FormatMessage(ex)}{suffix}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
