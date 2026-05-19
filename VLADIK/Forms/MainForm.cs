using System;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using VLADIK.Application;
using VLADIK.Infrastructure;

namespace VLADIK.Forms
{
    public sealed class MainForm : Form
    {
        private readonly SessionContext _session;
        private readonly AuthRepository _authRepository;
        private readonly DirectoryRepository _directoryRepository;
        private readonly AppealRepository _appealRepository;
        private readonly ReportExportService _reportExportService;

        private readonly DataGridView _citizensGrid = new DataGridView();
        private readonly DataGridView _employeesGrid = new DataGridView();
        private readonly DataGridView _topicsGrid = new DataGridView();
        private readonly DataGridView _appealsGrid = new DataGridView();
        private readonly DataGridView _reportGrid = new DataGridView();
        private readonly DataGridView _duplicatesGrid = new DataGridView();
        private readonly DataGridView _usersGrid = new DataGridView();
        private readonly DataGridView _auditGrid = new DataGridView();
        private readonly DataGridView _appealHistoryGrid = new DataGridView();
        private readonly DataGridView _appealAttachmentsGrid = new DataGridView();
        private readonly TextBox _appealsSearchBox = new TextBox();
        private readonly ComboBox _statusFilter = new ComboBox();
        private readonly ComboBox _appealsTopicFilter = new ComboBox();
        private readonly ComboBox _appealsOverdueFilter = new ComboBox();
        private readonly TextBox _citizensSearchBox = new TextBox();
        private readonly TextBox _employeesSearchBox = new TextBox();
        private readonly ComboBox _employeesDeptFilter = new ComboBox();
        private readonly TextBox _topicsSearchBox = new TextBox();
        private readonly TextBox _auditSearchBox = new TextBox();
        private readonly ComboBox _auditEntityFilter = new ComboBox();
        private readonly ComboBox _auditActionFilter = new ComboBox();
        private readonly TextBox _usersSearchBox = new TextBox();
        private readonly ComboBox _usersRoleFilter = new ComboBox();
        private readonly ComboBox _usersActiveFilter = new ComboBox();
        private readonly Label _welcomeLabel = new Label();
        private readonly Label _metricTotal = new Label();
        private readonly Label _metricInProgress = new Label();
        private readonly Label _metricClosed = new Label();
        private readonly Label _metricOverdue = new Label();
        private readonly Label _metricCitizens = new Label();
        private readonly Label _metricEmployees = new Label();
        private readonly Label _operatorHint = new Label();
        private readonly TabControl _contentTabs = new TabControl();
        private readonly Timer _autoRefreshTimer = new Timer();
        private readonly ComboBox _reportTypeBox = new ComboBox();
        private readonly DateTimePicker _reportFromDate = new DateTimePicker();
        private readonly DateTimePicker _reportToDate = new DateTimePicker();

        private readonly MaskedTextBox _dupPhone = new MaskedTextBox("+7 (000) 000-00-00");
        private readonly TextBox _dupEmail = new TextBox();
        private readonly MaskedTextBox _dupPassport = new MaskedTextBox("0000 000000");
        private readonly Button _dupSearchButton = new Button();
        private readonly Button _openAttachmentButton = new Button();
        private readonly Button _usersRefreshButton = new Button();
        private readonly Button _usersAddButton = new Button();
        private readonly Button _usersResetPasswordButton = new Button();
        private readonly Button _usersChangeRoleButton = new Button();
        private readonly Button _usersToggleActiveButton = new Button();
        private readonly Label _appealDetailTitle = new Label();
        private readonly Label _appealDetailLine1 = new Label();
        private readonly Label _appealDetailLine2 = new Label();
        private readonly Label _appealDetailLine3 = new Label();
        private readonly Label _appealDetailLine4 = new Label();
        private readonly ComboBox _appealExecutorCombo = new ComboBox();
        private readonly Button _btnAssignExecutor = new Button();
        private readonly Button _btnSetInProgress = new Button();
        private readonly Button _btnCloseAppeal = new Button();
        private readonly Button _btnPrintAppealCard = new Button();
        private int _currentAppealId;
        private int _currentAssignedEmployeeId;
        private const string OrgName = "Администрация Жуковского муниципального округа Брянской области";
        private const string OrgAddress = "Брянская область, г. Жуковка";
        private const string OrgPhone = "тел. +7 (48334) XX-XXX";
        private const string FilterAllStatuses = "Все статусы";
        private const string FilterAllTopics = "Все темы";
        private const string FilterAllOverdue = "Все";
        private const string FilterOverdueOnly = "Только просроченные";
        private const string FilterNotOverdue = "Без просрочки";
        private const string FilterAllDepartments = "Все отделы";
        private const string FilterAllEntities = "Все сущности";
        private const string FilterAllActions = "Все действия";
        private const string FilterAllRoles = "Все роли";
        private const string FilterAllAccounts = "Все учётные записи";
        private const string FilterActiveOnly = "Только активные";
        private const string FilterInactiveOnly = "Только заблокированные";

        private DataTable _appealsRaw = new DataTable();
        private DataTable _citizensRaw = new DataTable();
        private DataTable _employeesRaw = new DataTable();
        private DataTable _topicsRaw = new DataTable();
        private DataTable _auditRaw = new DataTable();
        private DataTable _usersRaw = new DataTable();
        private DataTable _printReportTable = new DataTable();
        private string _printDocumentTitle = string.Empty;
        private string _activeReportKey = "summary";

        public MainForm(SessionContext session, AuthRepository authRepository, DirectoryRepository directoryRepository, AppealRepository appealRepository, ReportExportService reportExportService)
        {
            _session = session;
            _authRepository = authRepository;
            _directoryRepository = directoryRepository;
            _appealRepository = appealRepository;
            _reportExportService = reportExportService;
            InitializeUi();
            ExceptionUi.Execute(this, LoadAll, "Ошибка загрузки данных");
            ConfigureAutoRefresh();
            KeyPreview = true;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F1)
            {
                ShowContextHelp();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void ShowContextHelp()
        {
            var moduleKey = _contentTabs.SelectedTab?.Name ?? HelpTexts.KeyGeneral;
            HelpForm.ShowForModule(this, moduleKey, _session.IsAdmin);
        }

        private void InitializeUi()
        {
            Text = "Информационная система учета обращений";
            Width = 1380;
            Height = 840;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(245, 247, 250);

            var root = new Panel { Dock = DockStyle.Fill };
            var sideMenu = CreateSideMenu();
            var topHeader = CreateTopHeader();
            var contentHost = CreateContentHost();

            root.Controls.Add(contentHost);
            root.Controls.Add(topHeader);
            root.Controls.Add(sideMenu);
            Controls.Add(root);
        }

        private Panel CreateSideMenu()
        {
            var sideMenu = new Panel
            {
                Dock = DockStyle.Left,
                Width = 240,
                BackColor = Color.FromArgb(31, 41, 55)
            };

            var title = new Label
            {
                Text = "ИС Обращения",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 13f),
                Height = 56,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleCenter
            };

            sideMenu.Controls.Add(CreateMenuButton("Справка (F1)", ShowContextHelp));
            sideMenu.Controls.Add(CreateMenuButton("Отчеты", () => SwitchModule("REPORTS")));
            sideMenu.Controls.Add(CreateMenuButton("Карточка обращения", () => SwitchModule("APPEAL_CARD")));
            sideMenu.Controls.Add(CreateMenuButton("Журнал аудита", () => SwitchModule("AUDIT")));
            sideMenu.Controls.Add(CreateMenuButton("Темы обращений", () => SwitchModule("TOPICS")));
            sideMenu.Controls.Add(CreateMenuButton("Сотрудники", () => SwitchModule("EMPLOYEES")));
            sideMenu.Controls.Add(CreateMenuButton("Граждане", () => SwitchModule("CITIZENS")));
            sideMenu.Controls.Add(CreateMenuButton("Обращения", () => SwitchModule("APPEALS")));
            sideMenu.Controls.Add(CreateMenuButton("Главное меню", () => SwitchModule("DASHBOARD")));
            sideMenu.Controls.Add(CreateMenuButton("Дубли", () => SwitchModule("DUPLICATES")));
            if (_session.IsAdmin)
            {
                sideMenu.Controls.Add(CreateMenuButton("Пользователи", () => SwitchModule("USERS")));
            }
            sideMenu.Controls.Add(title);
            return sideMenu;
        }

        private Panel CreateTopHeader()
        {
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor = Color.White
            };

            _welcomeLabel.Text = $"Роль: {_session.RoleName}";
            _welcomeLabel.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            _welcomeLabel.ForeColor = Color.FromArgb(33, 37, 41);
            _welcomeLabel.Left = 18;
            _welcomeLabel.Top = 12;
            _welcomeLabel.Width = 480;

            _operatorHint.Text = _session.IsAdmin
                ? "Доступны все функции, включая управление справочниками и удаление. F1 — справка по текущему модулю."
                : "Режим оператора: работа с обращениями и отчётами. F1 — справка по текущему модулю.";
            _operatorHint.Font = new Font("Segoe UI", 9f);
            _operatorHint.ForeColor = Color.FromArgb(100, 116, 139);
            _operatorHint.Left = 18;
            _operatorHint.Top = 34;
            _operatorHint.Width = 820;

            header.Controls.Add(_welcomeLabel);
            header.Controls.Add(_operatorHint);
            return header;
        }

        private Panel CreateContentHost()
        {
            var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            _contentTabs.Dock = DockStyle.Fill;
            _contentTabs.Appearance = TabAppearance.FlatButtons;
            _contentTabs.SizeMode = TabSizeMode.Fixed;
            _contentTabs.ItemSize = new Size(0, 1);
            _contentTabs.Multiline = true;

            _contentTabs.TabPages.Add(CreateDashboardPage());
            _contentTabs.TabPages.Add(CreateAppealsPage());
            _contentTabs.TabPages.Add(CreateCitizensPage());
            _contentTabs.TabPages.Add(CreateEmployeesPage());
            _contentTabs.TabPages.Add(CreateTopicsPage());
            _contentTabs.TabPages.Add(CreateReportsPage());
            _contentTabs.TabPages.Add(CreateAuditPage());
            _contentTabs.TabPages.Add(CreateAppealCardPage());
            _contentTabs.TabPages.Add(CreateDuplicatesPage());
            if (_session.IsAdmin)
            {
                _contentTabs.TabPages.Add(CreateUsersPage());
            }

            content.Controls.Add(_contentTabs);
            return content;
        }

        private TabPage CreateDashboardPage()
        {
            var page = NewPage("DASHBOARD");
            var quickActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 56,
                Padding = new Padding(0, 0, 0, 8)
            };

            quickActions.Controls.Add(CreateFlatButton("Быстро: новое обращение", (s, e) => AddAppeal(), 200));
            quickActions.Controls.Add(CreateFlatButton("Быстро: сформировать отчет", (s, e) => { BuildSummary(); SwitchModule("REPORTS"); }, 220));
            quickActions.Controls.Add(CreateFlatButton("Быстро: просроченные", (s, e) =>
            {
                SwitchModule("APPEALS");
                _appealsOverdueFilter.SelectedItem = FilterOverdueOnly;
                ApplyAppealsFilter();
            }, 180));

            var metricsGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 190,
                ColumnCount = 3,
                RowCount = 2,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 0, 0, 8)
            };
            metricsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            metricsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            metricsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            metricsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            metricsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            metricsGrid.Controls.Add(CreateMetricCard("Всего обращений", _metricTotal), 0, 0);
            metricsGrid.Controls.Add(CreateMetricCard("В работе", _metricInProgress), 1, 0);
            metricsGrid.Controls.Add(CreateMetricCard("Закрыто", _metricClosed), 2, 0);
            metricsGrid.Controls.Add(CreateMetricCard("Просрочено", _metricOverdue), 0, 1);
            metricsGrid.Controls.Add(CreateMetricCard("Граждан", _metricCitizens), 1, 1);
            metricsGrid.Controls.Add(CreateMetricCard("Активных сотрудников", _metricEmployees), 2, 1);

            var info = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Главное меню предназначено для ежедневной работы оператора:\n" +
                       "- Контролируйте просрочки и нагрузку по обращениям.\n" +
                       "- Переходите в модуль обращений через быстрое меню.\n" +
                       "- Формируйте печатные отчеты в конце рабочего дня.",
                Font = new Font("Segoe UI", 10f),
                ForeColor = Color.FromArgb(55, 65, 81),
                Padding = new Padding(8),
                BackColor = Color.White
            };

            page.Controls.Add(info);
            page.Controls.Add(metricsGrid);
            page.Controls.Add(quickActions);
            return page;
        }

        private TabPage CreateCitizensPage()
        {
            var page = NewPage("CITIZENS");
            ConfigureGrid(_citizensGrid);
            WireSearchBox(_citizensSearchBox, 260, "ФИО, телефон, email, адрес, паспорт", ApplyCitizensFilter);
            var panel = CreateToolbar(
                CreateFlatButton("Добавить", (s, e) => AddCitizen(), 110, _session.CanManageDirectories),
                CreateFlatButton("Изменить", (s, e) => UpdateCitizen(), 110, _session.CanManageDirectories),
                CreateFlatButton("Удалить", (s, e) => DeleteCitizen(), 110, _session.CanManageDirectories),
                CreateFlatButton("Сброс", (s, e) => ResetCitizensFilter(), 90),
                _citizensSearchBox);
            page.Controls.Add(_citizensGrid);
            page.Controls.Add(panel);
            return page;
        }

        private TabPage CreateEmployeesPage()
        {
            var page = NewPage("EMPLOYEES");
            ConfigureGrid(_employeesGrid);
            WireSearchBox(_employeesSearchBox, 220, "ФИО, отдел, должность, контакты", ApplyEmployeesFilter);
            WireFilterCombo(_employeesDeptFilter, 180, ApplyEmployeesFilter);
            var panel = CreateToolbar(
                CreateFlatButton("Добавить", (s, e) => AddEmployee(), 110, _session.CanManageDirectories),
                CreateFlatButton("Изменить", (s, e) => UpdateEmployee(), 110, _session.CanManageDirectories),
                CreateFlatButton("Деактивировать", (s, e) => DeactivateEmployee(), 130, _session.CanManageDirectories),
                CreateFlatButton("Сброс", (s, e) => ResetEmployeesFilter(), 90),
                _employeesSearchBox,
                _employeesDeptFilter);
            page.Controls.Add(_employeesGrid);
            page.Controls.Add(panel);
            return page;
        }

        private TabPage CreateTopicsPage()
        {
            var page = NewPage("TOPICS");
            ConfigureGrid(_topicsGrid);
            WireSearchBox(_topicsSearchBox, 260, "Название темы", ApplyTopicsFilter);
            var panel = CreateToolbar(
                CreateFlatButton("Добавить", (s, e) => AddTopic(), 110, _session.CanManageDirectories),
                CreateFlatButton("Изменить", (s, e) => UpdateTopic(), 110, _session.CanManageDirectories),
                CreateFlatButton("Удалить", (s, e) => DeleteTopic(), 110, _session.CanManageDirectories),
                CreateFlatButton("Сброс", (s, e) => ResetTopicsFilter(), 90),
                _topicsSearchBox);
            page.Controls.Add(_topicsGrid);
            page.Controls.Add(panel);
            return page;
        }

        private TabPage CreateAppealsPage()
        {
            var page = NewPage("APPEALS");
            ConfigureGrid(_appealsGrid);

            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 78,
                BackColor = Color.White,
                Padding = new Padding(8, 6, 8, 6),
                WrapContents = true
            };

            panel.Controls.Add(CreateFlatButton("Новое обращение", (s, e) => AddAppeal(), 160));
            panel.Controls.Add(CreateFlatButton("Закрыть обращение", (s, e) => CloseAppeal(), 160));
            panel.Controls.Add(CreateFlatButton("Удалить", (s, e) => DeleteAppeal(), 100, _session.CanDeleteAppeals));
            panel.Controls.Add(CreateFlatButton("Обновить", (s, e) => LoadAppeals(), 100));
            panel.Controls.Add(CreateFlatButton("Сброс", (s, e) => ResetAppealsFilter(), 90));

            WireSearchBox(_appealsSearchBox, 240, "Заявитель, тема, исполнитель, №", ApplyAppealsFilter);
            WireFilterCombo(_statusFilter, 150, ApplyAppealsFilter);
            WireFilterCombo(_appealsTopicFilter, 170, ApplyAppealsFilter);
            WireFilterCombo(_appealsOverdueFilter, 170, ApplyAppealsFilter);

            _appealsOverdueFilter.Items.Add(FilterAllOverdue);
            _appealsOverdueFilter.Items.Add(FilterOverdueOnly);
            _appealsOverdueFilter.Items.Add(FilterNotOverdue);
            _appealsOverdueFilter.SelectedIndex = 0;

            panel.Controls.Add(_appealsSearchBox);
            panel.Controls.Add(_statusFilter);
            panel.Controls.Add(_appealsTopicFilter);
            panel.Controls.Add(_appealsOverdueFilter);

            _appealsGrid.SelectionChanged += (s, e) =>
            {
                if (_contentTabs.SelectedTab != null && _contentTabs.SelectedTab.Name == "APPEAL_CARD")
                {
                    LoadAppealCardFromSelection();
                }
            };

            page.Controls.Add(_appealsGrid);
            page.Controls.Add(panel);
            return page;
        }

        private TabPage CreateReportsPage()
        {
            var page = NewPage("REPORTS");
            ConfigureGrid(_reportGrid);
            _reportTypeBox.Width = 290;
            _reportTypeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _reportTypeBox.Items.Add(new ReportOption("summary", "1. Сводка исполнения по статусам"));
            _reportTypeBox.Items.Add(new ReportOption("topic", "2. Аналитика по тематикам"));
            _reportTypeBox.Items.Add(new ReportOption("department", "3. Нагрузка по отделам"));
            _reportTypeBox.Items.Add(new ReportOption("overdue", "4. Детализация просроченных обращений"));
            _reportTypeBox.Items.Add(new ReportOption("trend", "5. Помесячная динамика"));
            _reportTypeBox.Items.Add(new ReportOption("journal", "6. Журнал регистрации обращений"));
            _reportTypeBox.SelectedIndex = 0;

            _reportFromDate.Format = DateTimePickerFormat.Short;
            _reportToDate.Format = DateTimePickerFormat.Short;
            _reportFromDate.Value = DateTime.Today.AddMonths(-6);
            _reportToDate.Value = DateTime.Today;

            var panel = CreateToolbar(
                _reportTypeBox,
                _reportFromDate,
                _reportToDate,
                CreateFlatButton("Сформировать", (s, e) => BuildSummary(), 130),
                CreateFlatButton("Печать", (s, e) => PrintSummary(), 110),
                CreateFlatButton("Экспорт Excel", (s, e) => ExportSummary("excel"), 130),
                CreateFlatButton("Экспорт Word", (s, e) => ExportSummary("word"), 130),
                CreateFlatButton("Экспорт PDF", (s, e) => ExportSummary("pdf"), 130));

            page.Controls.Add(_reportGrid);
            page.Controls.Add(panel);
            return page;
        }

        private TabPage CreateAuditPage()
        {
            var page = NewPage("AUDIT");
            ConfigureGrid(_auditGrid);
            WireSearchBox(_auditSearchBox, 240, "Пользователь, действие, детали", ApplyAuditFilter);
            WireFilterCombo(_auditEntityFilter, 140, ApplyAuditFilter);
            WireFilterCombo(_auditActionFilter, 140, ApplyAuditFilter);
            var panel = CreateToolbar(
                CreateFlatButton("Обновить журнал", (s, e) => LoadAudit(), 150, _session.CanViewAudit),
                CreateFlatButton("Сброс", (s, e) => ResetAuditFilter(), 90, _session.CanViewAudit),
                _auditSearchBox,
                _auditEntityFilter,
                _auditActionFilter);
            page.Controls.Add(_auditGrid);
            page.Controls.Add(panel);
            return page;
        }

        private TabPage CreateAppealCardPage()
        {
            var page = NewPage("APPEAL_CARD");
            ConfigureGrid(_appealHistoryGrid);
            ConfigureGrid(_appealAttachmentsGrid);

            _appealDetailTitle.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            _appealDetailTitle.AutoSize = false;
            _appealDetailTitle.Width = 720;

            _appealDetailLine1.AutoSize = false;
            _appealDetailLine1.Width = 720;
            _appealDetailLine2.AutoSize = false;
            _appealDetailLine2.Width = 720;
            _appealDetailLine3.AutoSize = false;
            _appealDetailLine3.Width = 720;
            _appealDetailLine4.AutoSize = false;
            _appealDetailLine4.Width = 720;

            _appealExecutorCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _appealExecutorCombo.Width = 300;

            _btnAssignExecutor.Text = "Назначить исполнителя";
            _btnSetInProgress.Text = "В работу";
            _btnCloseAppeal.Text = "Закрыть с ответом";
            _btnAssignExecutor.Height = 34;
            _btnSetInProgress.Height = 34;
            _btnCloseAppeal.Height = 34;

            _btnAssignExecutor.FlatStyle = FlatStyle.Flat;
            _btnSetInProgress.FlatStyle = FlatStyle.Flat;
            _btnCloseAppeal.FlatStyle = FlatStyle.Flat;

            _btnAssignExecutor.BackColor = Color.FromArgb(59, 130, 246);
            _btnAssignExecutor.ForeColor = Color.White;
            _btnSetInProgress.BackColor = Color.FromArgb(59, 130, 246);
            _btnSetInProgress.ForeColor = Color.White;
            _btnCloseAppeal.BackColor = Color.FromArgb(244, 63, 94);
            _btnCloseAppeal.ForeColor = Color.White;
            _btnPrintAppealCard.Height = 34;
            _btnPrintAppealCard.FlatStyle = FlatStyle.Flat;
            _btnPrintAppealCard.BackColor = Color.FromArgb(99, 102, 241);
            _btnPrintAppealCard.ForeColor = Color.White;
            _btnPrintAppealCard.Text = "Печать карточки";

            _btnAssignExecutor.Click += (s, e) =>
            {
                if (_currentAppealId <= 0)
                {
                    ExceptionUi.ShowInfo(this, "Сначала загрузите карточку обращения (кнопка «Загрузить данные»).");
                    return;
                }
                if (!InputValidators.TryGetComboInt(_appealExecutorCombo, out var employeeId, out var comboError))
                {
                    ExceptionUi.ShowWarning(this, comboError ?? "Выберите исполнителя.");
                    return;
                }
                ExecuteSafely(() =>
                {
                    _appealRepository.AssignAppealToEmployee(_currentAppealId, employeeId, _session.UserId);
                    LoadAppealCardFromSelection();
                    LoadDashboard();
                });
            };

            _btnSetInProgress.Click += (s, e) =>
            {
                if (_currentAppealId <= 0)
                {
                    ExceptionUi.ShowInfo(this, "Сначала загрузите карточку обращения.");
                    return;
                }
                ExecuteSafely(() =>
                {
                    var comment = PromptDialog.Show(this, "Комментарий", "Краткий комментарий (необязательно)", 500);
                    _appealRepository.ChangeAppealStatus(_currentAppealId, "IN_PROGRESS", comment, _session.UserId);
                    LoadAppealCardFromSelection();
                    BuildSummary(false);
                    LoadDashboard();
                });
            };

            _btnCloseAppeal.Click += (s, e) =>
            {
                if (_currentAppealId <= 0) return;
                var signedById = _appealExecutorCombo.SelectedValue != null
                    ? Convert.ToInt32(_appealExecutorCombo.SelectedValue)
                    : _currentAssignedEmployeeId;

                if (signedById <= 0)
                {
                    MessageBox.Show("Не выбран исполнитель для подписи ответа.", "Закрытие обращения", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using (var dialog = new CloseAppealForm())
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    ExecuteSafely(() =>
                    {
                        var responseNumber = string.IsNullOrWhiteSpace(dialog.ResponseNumber)
                            ? $"OUT-{DateTime.Now:yyyyMMddHHmmss}"
                            : dialog.ResponseNumber.Trim();

                        _appealRepository.CloseAppeal(
                            _currentAppealId,
                            responseNumber,
                            DateTime.Today,
                            dialog.ResponseText,
                            signedById,
                            _session.UserId);

                        LoadAppealCardFromSelection();
                        BuildSummary(false);
                        LoadDashboard();
                    });
                }
            };

            _btnPrintAppealCard.Click += (s, e) =>
            {
                if (_currentAppealId <= 0) return;
                PrintAppealCard();
            };

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 270 };
            split.Panel1.Controls.Add(_appealHistoryGrid);
            split.Panel2.Controls.Add(_appealAttachmentsGrid);

            _openAttachmentButton.Text = "Открыть вложение";
            _openAttachmentButton.Width = 150;
            _openAttachmentButton.Click += (s, e) => OpenSelectedAttachment();
            var panel = CreateToolbar(
                CreateFlatButton("Загрузить данные выбранного обращения", (s, e) => LoadAppealCardFromSelection(), 260),
                CreateFlatButton("Добавить вложение", (s, e) => AddAttachmentToSelectedAppeal(), 150),
                _openAttachmentButton);

            var detailsLeft = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(12, 12, 6, 12),
                BackColor = Color.White
            };
            detailsLeft.Controls.Add(_appealDetailTitle);
            detailsLeft.Controls.Add(_appealDetailLine1);
            detailsLeft.Controls.Add(_appealDetailLine2);
            detailsLeft.Controls.Add(_appealDetailLine3);
            detailsLeft.Controls.Add(_appealDetailLine4);

            var detailsRight = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(6, 12, 12, 12),
                BackColor = Color.White
            };
            detailsRight.Controls.Add(new Label { Text = "Исполнитель", AutoSize = true, Font = new Font("Segoe UI", 9f) });
            detailsRight.Controls.Add(_appealExecutorCombo);
            detailsRight.Controls.Add(_btnAssignExecutor);
            detailsRight.Controls.Add(_btnSetInProgress);
            detailsRight.Controls.Add(_btnCloseAppeal);
            detailsRight.Controls.Add(_btnPrintAppealCard);

            var detailsPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 170,
                ColumnCount = 2,
                BackColor = Color.White
            };
            detailsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
            detailsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
            detailsPanel.Controls.Add(detailsLeft, 0, 0);
            detailsPanel.Controls.Add(detailsRight, 1, 0);

            page.Controls.Add(split);
            page.Controls.Add(panel);
            page.Controls.Add(detailsPanel);
            return page;
        }

        private TabPage CreateDuplicatesPage()
        {
            var page = NewPage("DUPLICATES");
            ConfigureGrid(_duplicatesGrid);

            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.White,
                Padding = new Padding(8, 6, 8, 6)
            };

            _dupSearchButton.Text = "Найти дубли";
            _dupSearchButton.Width = 140;
            _dupSearchButton.Height = 30;

            var lblPhone = new Label { Text = "Телефон", AutoSize = true, Padding = new Padding(0, 8, 0, 0) };
            var lblEmail = new Label { Text = "Email", AutoSize = true, Padding = new Padding(0, 8, 0, 0) };
            var lblPassport = new Label { Text = "Паспорт", AutoSize = true, Padding = new Padding(0, 8, 0, 0) };

            InputValidators.ConfigurePhoneMask(_dupPhone);
            InputValidators.ConfigurePassportMask(_dupPassport);
            InputValidators.ConfigureEmailTextBox(_dupEmail);
            _dupPhone.Width = 180;
            _dupEmail.Width = 220;
            _dupPassport.Width = 140;

            panel.Controls.Add(lblPhone);
            panel.Controls.Add(_dupPhone);
            panel.Controls.Add(lblEmail);
            panel.Controls.Add(_dupEmail);
            panel.Controls.Add(lblPassport);
            panel.Controls.Add(_dupPassport);
            panel.Controls.Add(_dupSearchButton);

            _dupSearchButton.Click += (s, e) =>
            {
                ExecuteSafely(() =>
                {
                    var phone = _dupPhone.Text;
                    var email = _dupEmail.Text.Trim();
                    var passport = _dupPassport.Text;
                    if (!InputValidators.HasDuplicateSearchCriteria(phone, email, passport))
                    {
                        ExceptionUi.ShowWarning(this, "Укажите хотя бы один критерий: телефон, email или паспорт.");
                        return;
                    }
                    if (!InputValidators.ValidatePhoneOptional(_dupPhone, out var phoneError))
                    {
                        ExceptionUi.ShowWarning(this, phoneError);
                        return;
                    }
                    if (!InputValidators.ValidatePassportOptional(_dupPassport, out var passportError))
                    {
                        ExceptionUi.ShowWarning(this, passportError);
                        return;
                    }
                    if (!InputValidators.ValidateEmailOptional(email, out var emailError))
                    {
                        ExceptionUi.ShowWarning(this, emailError);
                        return;
                    }
                    var table = _directoryRepository.FindCitizenDuplicates(phone, email, passport, null);
                    _duplicatesGrid.DataSource = table;
                    ApplyGridLocalization();
                });
            };

            page.Controls.Add(_duplicatesGrid);
            page.Controls.Add(panel);
            return page;
        }

        private TabPage CreateUsersPage()
        {
            var page = NewPage("USERS");
            ConfigureGrid(_usersGrid);

            _usersRefreshButton.Text = "Обновить";
            _usersRefreshButton.Width = 120;
            _usersResetPasswordButton.Text = "Сброс пароля";
            _usersResetPasswordButton.Width = 140;
            _usersChangeRoleButton.Text = "Сменить роль";
            _usersChangeRoleButton.Width = 130;
            _usersToggleActiveButton.Text = "Актив/блок";
            _usersToggleActiveButton.Width = 120;
            _usersAddButton.Text = "Новый пользователь";
            _usersAddButton.Width = 160;

            WireSearchBox(_usersSearchBox, 200, "Логин", ApplyUsersFilter);
            WireFilterCombo(_usersRoleFilter, 130, ApplyUsersFilter);
            WireFilterCombo(_usersActiveFilter, 170, ApplyUsersFilter);
            _usersActiveFilter.Items.Add(FilterAllAccounts);
            _usersActiveFilter.Items.Add(FilterActiveOnly);
            _usersActiveFilter.Items.Add(FilterInactiveOnly);
            _usersActiveFilter.SelectedIndex = 0;

            var panel = CreateToolbar(
                _usersRefreshButton,
                _usersAddButton,
                _usersResetPasswordButton,
                _usersChangeRoleButton,
                _usersToggleActiveButton,
                CreateFlatButton("Сброс", (s, e) => ResetUsersFilter(), 90),
                _usersSearchBox,
                _usersRoleFilter,
                _usersActiveFilter);

            _usersRefreshButton.Click += (s, e) => ExecuteSafely(LoadUsers);
            _usersAddButton.Click += (s, e) =>
            {
                using (var dialog = new UserEditorForm())
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    ExecuteSafely(() =>
                    {
                        _authRepository.CreateUser(dialog.Login, dialog.Password, dialog.RoleCode, _session.UserId);
                        LoadUsers();
                    });
                }
            };

            _usersResetPasswordButton.Click += (s, e) =>
            {
                if (!RequireGridSelection(_usersGrid, "пользователя")) return;
                var userId = Convert.ToInt32(_usersGrid.CurrentRow.Cells["UserId"].Value);
                using (var dialog = new PasswordResetForm())
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    ExecuteSafely(() =>
                    {
                        _authRepository.ResetUserPassword(userId, dialog.NewPassword, _session.UserId);
                        LoadUsers();
                    });
                }
            };

            _usersChangeRoleButton.Click += (s, e) =>
            {
                if (!RequireGridSelection(_usersGrid, "пользователя")) return;
                var userId = Convert.ToInt32(_usersGrid.CurrentRow.Cells["UserId"].Value);
                using (var dialog = new RoleChangeForm())
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    ExecuteSafely(() =>
                    {
                        _authRepository.SetUserRole(userId, dialog.RoleCode, _session.UserId);
                        LoadUsers();
                    });
                }
            };

            _usersToggleActiveButton.Click += (s, e) =>
            {
                if (!RequireGridSelection(_usersGrid, "пользователя")) return;
                var userId = Convert.ToInt32(_usersGrid.CurrentRow.Cells["UserId"].Value);
                var login = Convert.ToString(_usersGrid.CurrentRow.Cells["Login"].Value);
                var isActive = Convert.ToBoolean(_usersGrid.CurrentRow.Cells["IsActive"].Value);
                if (isActive && userId == _session.UserId)
                {
                    ExceptionUi.ShowWarning(this, "Нельзя заблокировать свою учётную запись.");
                    return;
                }
                var action = isActive ? "заблокировать" : "разблокировать";
                if (!ExceptionUi.Confirm(this, $"{action} пользователя «{login}»?")) return;
                ExecuteSafely(() =>
                {
                    _authRepository.SetUserActive(userId, !isActive, _session.UserId);
                    LoadUsers();
                });
            };

            page.Controls.Add(_usersGrid);
            page.Controls.Add(panel);
            return page;
        }

        private void LoadUsers()
        {
            if (!_session.IsAdmin) return;
            _usersRaw = _authRepository.GetUsersWithRoles();
            PopulateFilterCombo(_usersRoleFilter, _usersRaw, "RoleCode", FilterAllRoles);
            ApplyUsersFilter();
        }

        private static FlowLayoutPanel CreateToolbar(params Control[] controls)
        {
            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.White,
                Padding = new Padding(8, 10, 8, 8),
                WrapContents = false,
                AutoScroll = true
            };

            foreach (var control in controls)
            {
                panel.Controls.Add(control);
            }

            return panel;
        }

        private Panel CreateMetricCard(string title, Label value)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(6),
                BackColor = Color.White
            };

            var titleLabel = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 30,
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(107, 114, 128),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0)
            };

            value.Dock = DockStyle.Fill;
            value.Font = new Font("Segoe UI Semibold", 22f);
            value.ForeColor = Color.FromArgb(37, 99, 235);
            value.TextAlign = ContentAlignment.MiddleCenter;
            value.Text = "0";

            card.Controls.Add(value);
            card.Controls.Add(titleLabel);
            return card;
        }

        private Button CreateMenuButton(string text, Action onClick)
        {
            var button = new Button
            {
                Text = text,
                Dock = DockStyle.Top,
                Height = 46,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(31, 41, 55),
                ForeColor = Color.FromArgb(226, 232, 240),
                Font = new Font("Segoe UI", 9f)
            };

            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(55, 65, 81);
            button.Click += (s, e) => onClick();
            return button;
        }

        private static Button CreateFlatButton(string text, EventHandler onClick, int width, bool enabled = true)
        {
            var button = new Button
            {
                Text = text,
                Width = width,
                Height = 30,
                Enabled = enabled,
                FlatStyle = FlatStyle.Flat,
                BackColor = enabled ? Color.FromArgb(59, 130, 246) : Color.FromArgb(148, 163, 184),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9f)
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 99, 235);
            button.Click += onClick;
            return button;
        }

        private static TabPage NewPage(string key)
        {
            return new TabPage { Name = key, BackColor = Color.FromArgb(245, 247, 250), Padding = new Padding(0) };
        }

        private static void ConfigureGrid(DataGridView grid)
        {
            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.White;
            grid.ReadOnly = true;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.AllowUserToOrderColumns = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.RowHeadersVisible = false;
            grid.BorderStyle = BorderStyle.None;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(226, 232, 240);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(30, 41, 59);
            grid.EnableHeadersVisualStyles = false;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(191, 219, 254);
            grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
        }

        private void SwitchModule(string key)
        {
            foreach (TabPage page in _contentTabs.TabPages)
            {
                if (page.Name == key)
                {
                    _contentTabs.SelectedTab = page;
                    break;
                }
            }
        }

        private void LoadAll()
        {
            LoadCitizens();
            LoadEmployees();
            LoadTopics();
            LoadAppeals();
            BuildSummary(false);
            LoadAudit();
            if (_session.IsAdmin) LoadUsers();
            LoadDashboard();
        }

        private void LoadCitizens()
        {
            _citizensRaw = _directoryRepository.GetCitizens();
            ApplyCitizensFilter();
        }

        private void LoadEmployees()
        {
            _employeesRaw = _directoryRepository.GetEmployees();
            PopulateFilterCombo(_employeesDeptFilter, _employeesRaw, "Department", FilterAllDepartments);
            ApplyEmployeesFilter();
        }

        private void LoadTopics()
        {
            _topicsRaw = _directoryRepository.GetTopics();
            ApplyTopicsFilter();
        }

        private void LoadAudit()
        {
            if (!_session.CanViewAudit) return;
            _auditRaw = _directoryRepository.GetAuditLog(500);
            PopulateFilterCombo(_auditEntityFilter, _auditRaw, "EntityName", FilterAllEntities);
            PopulateFilterCombo(_auditActionFilter, _auditRaw, "ActionType", FilterAllActions);
            ApplyAuditFilter();
        }

        private void LoadDashboard()
        {
            var metrics = _appealRepository.GetDashboardMetrics();
            if (metrics.Rows.Count == 0) return;
            var row = metrics.Rows[0];
            _metricTotal.Text = Convert.ToString(row["TotalAppeals"]);
            _metricInProgress.Text = Convert.ToString(row["InProgressAppeals"]);
            _metricClosed.Text = Convert.ToString(row["ClosedAppeals"]);
            _metricOverdue.Text = Convert.ToString(row["OverdueAppeals"]);
            _metricCitizens.Text = Convert.ToString(row["CitizensCount"]);
            _metricEmployees.Text = Convert.ToString(row["ActiveEmployees"]);

            var overdue = Convert.ToInt32(row["OverdueAppeals"]);
            if (overdue > 0)
            {
                _operatorHint.Text = $"Внимание: просроченных обращений - {overdue}. Рекомендуется приоритетная обработка.";
            }
        }

        private void ConfigureAutoRefresh()
        {
            _autoRefreshTimer.Interval = 60000;
            _autoRefreshTimer.Tick += (s, e) =>
            {
                try
                {
                    LoadAppeals();
                    BuildSummary(false);
                    LoadDashboard();
                }
                catch
                {
                    // Silent refresh errors; user-driven actions will display detailed errors.
                }
            };
            _autoRefreshTimer.Start();
        }

        private void LoadAppeals()
        {
            _appealsRaw = _appealRepository.GetAppeals();
            PopulateFilterCombo(_statusFilter, _appealsRaw, "Status", FilterAllStatuses);
            PopulateFilterCombo(_appealsTopicFilter, _appealsRaw, "Topic", FilterAllTopics);
            ApplyAppealsFilter();
        }

        private void ApplyAppealsFilter()
        {
            if (_appealsRaw == null || _appealsRaw.Rows.Count == 0)
            {
                _appealsGrid.DataSource = _appealsRaw?.Clone();
                ApplyGridLocalization();
                return;
            }

            var status = _statusFilter.SelectedItem?.ToString();
            var topic = _appealsTopicFilter.SelectedItem?.ToString();
            var overdueMode = _appealsOverdueFilter.SelectedItem?.ToString();
            var search = GetSearchText(_appealsSearchBox);

            _appealsGrid.DataSource = GridDataFilter.Apply(_appealsRaw, r =>
            {
                if (!GridDataFilter.RowMatchesSearch(r, search,
                    "Citizen", "Topic", "AssignedEmployee", "AppealId", "Status"))
                {
                    return false;
                }

                var statusValue = Convert.ToString(r["Status"]);
                if (!GridDataFilter.IsAllFilterValue(status, FilterAllStatuses) && statusValue != status)
                {
                    return false;
                }

                var topicValue = Convert.ToString(r["Topic"]);
                if (!GridDataFilter.IsAllFilterValue(topic, FilterAllTopics) && topicValue != topic)
                {
                    return false;
                }

                var isOverdue = r.Table.Columns.Contains("IsOverdue") && r["IsOverdue"] != DBNull.Value
                    && Convert.ToBoolean(r["IsOverdue"]);

                if (overdueMode == FilterOverdueOnly && !isOverdue) return false;
                if (overdueMode == FilterNotOverdue && isOverdue) return false;

                return true;
            });
            ApplyGridLocalization();
        }

        private void ApplyCitizensFilter()
        {
            if (_citizensRaw == null) return;
            _citizensGrid.DataSource = GridDataFilter.Apply(_citizensRaw, r =>
                GridDataFilter.RowMatchesSearch(r, GetSearchText(_citizensSearchBox),
                    "FullName", "LastName", "FirstName", "MiddleName", "Phone", "Email", "Address", "PassportNumber"));
            ApplyGridLocalization();
        }

        private void ApplyEmployeesFilter()
        {
            if (_employeesRaw == null) return;
            var dept = _employeesDeptFilter.SelectedItem?.ToString();
            _employeesGrid.DataSource = GridDataFilter.Apply(_employeesRaw, r =>
            {
                if (!GridDataFilter.RowMatchesSearch(r, GetSearchText(_employeesSearchBox),
                    "FullName", "LastName", "FirstName", "MiddleName", "Department", "Position", "WorkPhone", "Email"))
                {
                    return false;
                }

                var department = Convert.ToString(r["Department"]);
                return GridDataFilter.IsAllFilterValue(dept, FilterAllDepartments) || department == dept;
            });
            ApplyGridLocalization();
        }

        private void ApplyTopicsFilter()
        {
            if (_topicsRaw == null) return;
            _topicsGrid.DataSource = GridDataFilter.Apply(_topicsRaw, r =>
                GridDataFilter.RowMatchesSearch(r, GetSearchText(_topicsSearchBox), "Name", "DefaultDueDays", "TopicId"));
            ApplyGridLocalization();
        }

        private void ApplyAuditFilter()
        {
            if (!_session.CanViewAudit || _auditRaw == null) return;
            var entity = _auditEntityFilter.SelectedItem?.ToString();
            var action = _auditActionFilter.SelectedItem?.ToString();

            _auditGrid.DataSource = GridDataFilter.Apply(_auditRaw, r =>
            {
                if (!GridDataFilter.RowMatchesSearch(r, GetSearchText(_auditSearchBox),
                    "UserLogin", "ActionType", "EntityName", "EntityId", "Details"))
                {
                    return false;
                }

                var entityValue = Convert.ToString(r["EntityName"]);
                if (!GridDataFilter.IsAllFilterValue(entity, FilterAllEntities) && entityValue != entity)
                {
                    return false;
                }

                var actionValue = Convert.ToString(r["ActionType"]);
                return GridDataFilter.IsAllFilterValue(action, FilterAllActions) || actionValue == action;
            });
            ApplyGridLocalization();
        }

        private void ApplyUsersFilter()
        {
            if (!_session.IsAdmin || _usersRaw == null) return;
            var role = _usersRoleFilter.SelectedItem?.ToString();
            var activeMode = _usersActiveFilter.SelectedItem?.ToString();

            _usersGrid.DataSource = GridDataFilter.Apply(_usersRaw, r =>
            {
                if (!GridDataFilter.RowMatchesSearch(r, GetSearchText(_usersSearchBox), "Login", "RoleCode"))
                {
                    return false;
                }

                var roleValue = Convert.ToString(r["RoleCode"]);
                if (!GridDataFilter.IsAllFilterValue(role, FilterAllRoles) && roleValue != role)
                {
                    return false;
                }

                var isActive = r["IsActive"] != DBNull.Value && Convert.ToBoolean(r["IsActive"]);
                if (activeMode == FilterActiveOnly && !isActive) return false;
                if (activeMode == FilterInactiveOnly && isActive) return false;
                return true;
            });
            ApplyGridLocalization();
        }

        private void ResetAppealsFilter()
        {
            _appealsSearchBox.Text = _appealsSearchBox.Tag as string ?? string.Empty;
            if (_statusFilter.Items.Count > 0) _statusFilter.SelectedIndex = 0;
            if (_appealsTopicFilter.Items.Count > 0) _appealsTopicFilter.SelectedIndex = 0;
            _appealsOverdueFilter.SelectedIndex = 0;
            ApplyAppealsFilter();
        }

        private void ResetCitizensFilter()
        {
            _citizensSearchBox.Text = _citizensSearchBox.Tag as string ?? string.Empty;
            ApplyCitizensFilter();
        }

        private void ResetEmployeesFilter()
        {
            _employeesSearchBox.Text = _employeesSearchBox.Tag as string ?? string.Empty;
            if (_employeesDeptFilter.Items.Count > 0) _employeesDeptFilter.SelectedIndex = 0;
            ApplyEmployeesFilter();
        }

        private void ResetTopicsFilter()
        {
            _topicsSearchBox.Text = _topicsSearchBox.Tag as string ?? string.Empty;
            ApplyTopicsFilter();
        }

        private void ResetAuditFilter()
        {
            _auditSearchBox.Text = _auditSearchBox.Tag as string ?? string.Empty;
            if (_auditEntityFilter.Items.Count > 0) _auditEntityFilter.SelectedIndex = 0;
            if (_auditActionFilter.Items.Count > 0) _auditActionFilter.SelectedIndex = 0;
            ApplyAuditFilter();
        }

        private void ResetUsersFilter()
        {
            _usersSearchBox.Text = _usersSearchBox.Tag as string ?? string.Empty;
            if (_usersRoleFilter.Items.Count > 0) _usersRoleFilter.SelectedIndex = 0;
            _usersActiveFilter.SelectedIndex = 0;
            ApplyUsersFilter();
        }

        private void WireSearchBox(TextBox box, int width, string cue, Action onChanged)
        {
            box.Width = width;
            box.Font = new Font("Segoe UI", 9f);
            box.Tag = cue;
            box.TextChanged += (s, e) => onChanged();
            box.Enter += (s, e) =>
            {
                if (box.Text == cue) box.Clear();
            };
            box.Leave += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(box.Text)) box.Text = cue;
            };
            if (string.IsNullOrWhiteSpace(box.Text)) box.Text = cue;
        }

        private void WireFilterCombo(ComboBox combo, int width, Action onChanged)
        {
            combo.Width = width;
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.SelectedIndexChanged += (s, e) => onChanged();
        }

        private void PopulateFilterCombo(ComboBox combo, DataTable source, string columnName, string allCaption)
        {
            var previous = combo.SelectedItem?.ToString();
            combo.Items.Clear();
            combo.Items.Add(allCaption);
            foreach (var value in GridDataFilter.GetDistinctValues(source, columnName))
            {
                combo.Items.Add(value);
            }

            if (!string.IsNullOrEmpty(previous) && combo.Items.Contains(previous))
            {
                combo.SelectedItem = previous;
            }
            else
            {
                combo.SelectedIndex = 0;
            }
        }

        private string GetSearchText(TextBox box)
        {
            var cue = box.Tag as string;
            var text = box.Text ?? string.Empty;
            if (!string.IsNullOrEmpty(cue) && text == cue) return string.Empty;
            return text;
        }

        private void ApplyGridLocalization()
        {
            ApplyHeaders(_citizensGrid,
                ("LastName", "Фамилия"),
                ("FirstName", "Имя"),
                ("MiddleName", "Отчество"),
                ("Address", "Адрес"),
                ("Phone", "Телефон"),
                ("Email", "Email"),
                ("BirthDate", "Дата рождения"),
                ("PassportNumber", "Паспорт"));
            ApplyHeaders(_employeesGrid,
                ("LastName", "Фамилия"),
                ("FirstName", "Имя"),
                ("MiddleName", "Отчество"),
                ("Department", "Отдел"),
                ("Position", "Должность"),
                ("WorkPhone", "Раб. телефон"),
                ("Email", "Email"));
            ApplyHeaders(_topicsGrid, ("Name", "Тема обращения"), ("DefaultDueDays", "Срок (дни)"));
            ApplyHeaders(_appealsGrid,
                ("Citizen", "Заявитель"),
                ("Topic", "Тема"),
                ("ReceivedDate", "Дата обращения"),
                ("DueDate", "Срок исполнения"),
                ("Status", "Статус"),
                ("AssignedEmployee", "Исполнитель"),
                ("IsOverdue", "Просрочка"));
            ApplyHeaders(_reportGrid,
                ("Status", "Статус"),
                ("TotalCount", "Количество"),
                ("OverdueCount", "Просрочено"),
                ("TopicName", "Тема"),
                ("TotalAppeals", "Всего"),
                ("AvgProcessingDays", "Средний срок (дни)"),
                ("DepartmentName", "Отдел"),
                ("ClosedAppeals", "Закрыто"),
                ("OverdueAppeals", "Просрочено"),
                ("StatusName", "Статус"),
                ("IsOverdue", "Просрочено"),
                ("CitizenFullName", "Заявитель"),
                ("ReceivedDate", "Дата обращения"),
                ("DueDate", "Срок"),
                ("DelayDays", "Дней просрочки"),
                ("AssignedEmployee", "Исполнитель"),
                ("PeriodMonth", "Период"));
            ApplyHeaders(_auditGrid,
                ("CreatedAt", "Дата/время"),
                ("UserLogin", "Пользователь"),
                ("ActionType", "Действие"),
                ("EntityName", "Сущность"),
                ("EntityId", "ID сущности"),
                ("Details", "Детали"));
            ApplyHeaders(_appealHistoryGrid,
                ("ChangedAt", "Дата изменения"),
                ("StatusName", "Статус"),
                ("ChangedBy", "Кем изменено"),
                ("Comment", "Комментарий"));
            ApplyHeaders(_appealAttachmentsGrid,
                ("FileName", "Файл"),
                ("FilePath", "Путь"),
                ("UploadedAt", "Загружено"));
            ApplyHeaders(_duplicatesGrid,
                ("LastName", "Фамилия"),
                ("FirstName", "Имя"),
                ("MiddleName", "Отчество"),
                ("Address", "Адрес"),
                ("Phone", "Телефон"),
                ("Email", "Email"),
                ("BirthDate", "Дата рождения"),
                ("PassportNumber", "Паспорт"));
            ApplyHeaders(_usersGrid,
                ("Login", "Логин"),
                ("RoleCode", "Роль"),
                ("IsActive", "Активен"),
                ("CreatedAt", "Создан"));

            HideIdColumns(_citizensGrid);
            HideIdColumns(_employeesGrid);
            HideIdColumns(_topicsGrid);
            HideIdColumns(_appealsGrid);
            HideIdColumns(_appealAttachmentsGrid);
            HideIdColumns(_duplicatesGrid);
            HideIdColumns(_usersGrid);
        }

        private static void ApplyHeaders(DataGridView grid, params (string key, string title)[] headers)
        {
            foreach (var header in headers)
            {
                if (grid.Columns.Contains(header.key))
                {
                    grid.Columns[header.key].HeaderText = header.title;
                }
            }
        }

        private static void HideIdColumns(DataGridView grid)
        {
            foreach (DataGridViewColumn column in grid.Columns)
            {
                if (column.Name.EndsWith("Id", StringComparison.OrdinalIgnoreCase))
                {
                    column.Visible = false;
                }
            }
        }

        private void AddCitizen()
        {
            ExecuteSafely(() =>
            {
                using (var dialog = new CitizenEditorForm("Новый гражданин"))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;

                    var duplicates = _directoryRepository.FindCitizenDuplicates(
                        dialog.Phone,
                        dialog.Email,
                        dialog.PassportNumber,
                        null);
                    if (duplicates.Rows.Count > 0)
                    {
                        var first = duplicates.Rows[0];
                        var dupFullName = Convert.ToString(first["FullName"]);
                        var dupAddress = Convert.ToString(first["Address"]);
                        var msg = "Похоже, что такой гражданин уже существует.\n\n" +
                                  "Совпадение: " + dupFullName + "\n" +
                                  "Адрес: " + dupAddress + "\n\n" +
                                  "Создать новую запись всё равно?";
                        if (MessageBox.Show(msg, "Контроль дублей", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                        {
                            return;
                        }
                    }

                    _directoryRepository.AddCitizen(
                        dialog.LastName,
                        dialog.FirstName,
                        dialog.MiddleName,
                        dialog.AddressText,
                        dialog.Phone,
                        dialog.Email,
                        dialog.BirthDate,
                        dialog.PassportNumber,
                        _session.UserId);
                }

                LoadCitizens();
                ApplyGridLocalization();
                LoadDashboard();
            });
        }

        private void UpdateCitizen()
        {
            if (!RequireGridSelection(_citizensGrid, "гражданина")) return;
            ExecuteSafely(() =>
            {
                var citizenId = Convert.ToInt32(_citizensGrid.CurrentRow.Cells["CitizenId"].Value);
                using (var dialog = new CitizenEditorForm("Редактирование гражданина"))
                {
                    dialog.SetData(
                        Convert.ToString(_citizensGrid.CurrentRow.Cells["LastName"].Value),
                        Convert.ToString(_citizensGrid.CurrentRow.Cells["FirstName"].Value),
                        Convert.ToString(_citizensGrid.CurrentRow.Cells["MiddleName"].Value),
                        Convert.ToString(_citizensGrid.CurrentRow.Cells["Address"].Value),
                        Convert.ToString(_citizensGrid.CurrentRow.Cells["Phone"].Value),
                        Convert.ToString(_citizensGrid.CurrentRow.Cells["Email"].Value),
                        _citizensGrid.CurrentRow.Cells["BirthDate"].Value == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(_citizensGrid.CurrentRow.Cells["BirthDate"].Value),
                        Convert.ToString(_citizensGrid.CurrentRow.Cells["PassportNumber"].Value));
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;

                    var duplicates = _directoryRepository.FindCitizenDuplicates(
                        dialog.Phone,
                        dialog.Email,
                        dialog.PassportNumber,
                        citizenId);
                    if (duplicates.Rows.Count > 0)
                    {
                        var first = duplicates.Rows[0];
                        var dupFullName = Convert.ToString(first["FullName"]);
                        var dupAddress = Convert.ToString(first["Address"]);
                        var msg = "Возможное совпадение с другим гражданином.\n\n" +
                                  "Совпадение: " + dupFullName + "\n" +
                                  "Адрес: " + dupAddress + "\n\n" +
                                  "Сохранить изменения всё равно?";
                        if (MessageBox.Show(msg, "Контроль дублей", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                        {
                            return;
                        }
                    }

                    _directoryRepository.UpdateCitizen(
                        citizenId,
                        dialog.LastName,
                        dialog.FirstName,
                        dialog.MiddleName,
                        dialog.AddressText,
                        dialog.Phone,
                        dialog.Email,
                        dialog.BirthDate,
                        dialog.PassportNumber,
                        _session.UserId);
                }

                LoadCitizens();
                ApplyGridLocalization();
            });
        }

        private void DeleteCitizen()
        {
            if (!RequireGridSelection(_citizensGrid, "гражданина")) return;
            var citizenId = Convert.ToInt32(_citizensGrid.CurrentRow.Cells["CitizenId"].Value);
            var name = Convert.ToString(_citizensGrid.CurrentRow.Cells["FullName"].Value);
            if (!ExceptionUi.Confirm(this, $"Удалить гражданина «{name}»?\nСвязанные обращения могут помешать удалению.")) return;
            ExecuteSafely(() =>
            {
                _directoryRepository.DeleteCitizen(citizenId, _session.UserId);
                LoadCitizens();
                ApplyGridLocalization();
                LoadDashboard();
            });
        }

        private void AddEmployee()
        {
            ExecuteSafely(() =>
            {
                var departments = _directoryRepository.GetDepartments();
                var positions = _directoryRepository.GetPositions();
                if (departments.Rows.Count == 0 || positions.Rows.Count == 0)
                {
                    MessageBox.Show("Справочники отделов/должностей пусты.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using (var dialog = new EmployeeEditorForm(departments, positions))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    _directoryRepository.AddEmployee(
                        dialog.LastName,
                        dialog.FirstName,
                        dialog.MiddleName,
                        dialog.DepartmentId,
                        dialog.PositionId,
                        dialog.WorkPhone,
                        dialog.Email,
                        _session.UserId);
                }

                LoadEmployees();
                ApplyGridLocalization();
                LoadDashboard();
            });
        }

        private void UpdateEmployee()
        {
            if (!RequireGridSelection(_employeesGrid, "сотрудника")) return;
            ExecuteSafely(() =>
            {
                var employeeId = Convert.ToInt32(_employeesGrid.CurrentRow.Cells["EmployeeId"].Value);
                var departments = _directoryRepository.GetDepartments();
                var positions = _directoryRepository.GetPositions();
                using (var dialog = new EmployeeEditorForm(departments, positions))
                {
                    dialog.SetData(
                        Convert.ToString(_employeesGrid.CurrentRow.Cells["LastName"].Value),
                        Convert.ToString(_employeesGrid.CurrentRow.Cells["FirstName"].Value),
                        Convert.ToString(_employeesGrid.CurrentRow.Cells["MiddleName"].Value),
                        Convert.ToInt32(_employeesGrid.CurrentRow.Cells["DepartmentId"].Value),
                        Convert.ToInt32(_employeesGrid.CurrentRow.Cells["PositionId"].Value),
                        Convert.ToString(_employeesGrid.CurrentRow.Cells["WorkPhone"].Value),
                        Convert.ToString(_employeesGrid.CurrentRow.Cells["Email"].Value));
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    _directoryRepository.UpdateEmployee(
                        employeeId,
                        dialog.LastName,
                        dialog.FirstName,
                        dialog.MiddleName,
                        dialog.DepartmentId,
                        dialog.PositionId,
                        dialog.WorkPhone,
                        dialog.Email,
                        _session.UserId);
                }

                LoadEmployees();
                ApplyGridLocalization();
            });
        }

        private void DeactivateEmployee()
        {
            if (!RequireGridSelection(_employeesGrid, "сотрудника")) return;
            var employeeId = Convert.ToInt32(_employeesGrid.CurrentRow.Cells["EmployeeId"].Value);
            var name = Convert.ToString(_employeesGrid.CurrentRow.Cells["FullName"].Value);
            if (!ExceptionUi.Confirm(this, $"Деактивировать сотрудника «{name}»?")) return;
            ExecuteSafely(() =>
            {
                _directoryRepository.DeactivateEmployee(employeeId, _session.UserId);
                LoadEmployees();
                ApplyGridLocalization();
                LoadDashboard();
            });
        }

        private void AddTopic()
        {
            using (var dialog = new TopicEditorForm("Новая тема обращения", string.Empty, 30))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                ExecuteSafely(() =>
                {
                    _directoryRepository.AddTopic(dialog.TopicName, dialog.DueDays, _session.UserId);
                    LoadTopics();
                    ApplyGridLocalization();
                });
            }
        }

        private void UpdateTopic()
        {
            if (!RequireGridSelection(_topicsGrid, "тему")) return;
            var topicId = Convert.ToInt32(_topicsGrid.CurrentRow.Cells["TopicId"].Value);
            var existingName = Convert.ToString(_topicsGrid.CurrentRow.Cells["Name"].Value);
            var existingDue = Convert.ToInt32(_topicsGrid.CurrentRow.Cells["DefaultDueDays"].Value);

            using (var dialog = new TopicEditorForm("Редактирование темы", existingName, existingDue))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                ExecuteSafely(() =>
                {
                    _directoryRepository.UpdateTopic(topicId, dialog.TopicName, dialog.DueDays, _session.UserId);
                    LoadTopics();
                    ApplyGridLocalization();
                });
            }
        }

        private void DeleteTopic()
        {
            if (!RequireGridSelection(_topicsGrid, "тему")) return;
            var topicId = Convert.ToInt32(_topicsGrid.CurrentRow.Cells["TopicId"].Value);
            var name = Convert.ToString(_topicsGrid.CurrentRow.Cells["Name"].Value);
            if (!ExceptionUi.Confirm(this, $"Удалить тему «{name}»?")) return;
            ExecuteSafely(() =>
            {
                _directoryRepository.DeleteTopic(topicId, _session.UserId);
                LoadTopics();
                ApplyGridLocalization();
            });
        }

        private void AddAppeal()
        {
            ExecuteSafely(() =>
            {
                var citizens = _directoryRepository.GetCitizens();
                var topics = _directoryRepository.GetTopics();
                var employees = _directoryRepository.GetEmployees();
                if (citizens.Rows.Count == 0 || topics.Rows.Count == 0 || employees.Rows.Count == 0)
                {
                    ExceptionUi.ShowWarning(this, "Необходимо заполнить справочники: граждане, темы и сотрудники.");
                    return;
                }

                using (var dialog = new AppealEditorForm(citizens, topics, employees))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;

                    _appealRepository.RegisterAppeal(
                        dialog.SelectedCitizenId,
                        dialog.SelectedTopicId,
                        dialog.DescriptionText,
                        DateTime.Today,
                        dialog.SelectedEmployeeId,
                        _session.UserId);
                }

                LoadAppeals();
                BuildSummary();
                LoadDashboard();
            });
        }

        private void CloseAppeal()
        {
            if (!RequireGridSelection(_appealsGrid, "обращение")) return;
            ExecuteSafely(() =>
            {
                var appealId = Convert.ToInt32(_appealsGrid.CurrentRow.Cells["AppealId"].Value);
                var signedById = 0;
                var details = _appealRepository.GetAppealDetails(appealId);
                if (details.Rows.Count > 0 && details.Rows[0].Table.Columns.Contains("AssignedEmployeeId")
                    && details.Rows[0]["AssignedEmployeeId"] != DBNull.Value)
                {
                    signedById = Convert.ToInt32(details.Rows[0]["AssignedEmployeeId"]);
                }

                if (signedById <= 0)
                {
                    ExceptionUi.ShowWarning(this, "Не назначен исполнитель. Назначьте исполнителя в карточке обращения, затем закройте обращение.");
                    return;
                }

                using (var dialog = new CloseAppealForm())
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    var responseNumber = string.IsNullOrWhiteSpace(dialog.ResponseNumber)
                        ? $"OUT-{DateTime.Now:yyyyMMddHHmmss}"
                        : dialog.ResponseNumber.Trim();

                    _appealRepository.CloseAppeal(
                        appealId,
                        responseNumber,
                        DateTime.Today,
                        dialog.ResponseText,
                        signedById,
                        _session.UserId);
                }

                LoadAppeals();
                BuildSummary();
                LoadDashboard();
            });
        }

        private void DeleteAppeal()
        {
            if (!RequireGridSelection(_appealsGrid, "обращение")) return;
            var appealId = Convert.ToInt32(_appealsGrid.CurrentRow.Cells["AppealId"].Value);
            if (!ExceptionUi.Confirm(this, $"Удалить обращение №{appealId}? Действие необратимо.")) return;
            ExecuteSafely(() =>
            {
                _appealRepository.DeleteAppeal(appealId, _session.UserId);
                LoadAppeals();
                BuildSummary();
                LoadDashboard();
            });
        }

        private void BuildSummary(bool showNoDataHint = true)
        {
            ExecuteSafely(() =>
            {
                if (_reportFromDate.Value.Date > _reportToDate.Value.Date)
                {
                    MessageBox.Show("Дата начала не может быть больше даты окончания.", "Проверка периода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var option = _reportTypeBox.SelectedItem as ReportOption;
                _activeReportKey = option?.Key ?? "summary";
                var from = _reportFromDate.Value.Date;
                var to = _reportToDate.Value.Date;

                DataTable report;
                switch (_activeReportKey)
                {
                    case "topic":
                        report = _appealRepository.GetReportByTopic(from, to);
                        _printDocumentTitle = "Аналитика по тематикам обращений";
                        break;
                    case "department":
                        report = _appealRepository.GetReportByDepartment(from, to);
                        _printDocumentTitle = "Нагрузка и исполнение по отделам";
                        break;
                    case "overdue":
                        report = _appealRepository.GetReportOverdueDetailed(from, to);
                        _printDocumentTitle = "Детализация просроченных обращений";
                        break;
                    case "trend":
                        report = _appealRepository.GetReportMonthlyTrend(from, to);
                        _printDocumentTitle = "Помесячная динамика обращений";
                        break;
                    case "journal":
                        report = _appealRepository.GetJournal(from, to);
                        _printDocumentTitle = "Журнал регистрации обращений";
                        break;
                    default:
                        report = _appealRepository.GetExecutionSummary(from, to);
                        _printDocumentTitle = "Сводка исполнения по статусам";
                        break;
                }

                _reportGrid.DataSource = report;
                _printReportTable = report.Copy();
                ApplyGridLocalization();
                if (showNoDataHint && report.Rows.Count == 0)
                {
                    MessageBox.Show("За выбранный период данные отсутствуют.", "Отчет", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            });
        }

        private void ExportSummary(string type)
        {
            ExecuteSafely(() =>
            {
                var table = _reportGrid.DataSource as DataTable;
                if (table == null || table.Rows.Count == 0)
                {
                    ExceptionUi.ShowInfo(this, "Сначала сформируйте отчёт.");
                    return;
                }

                var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                using (var dialog = new SaveFileDialog())
                {
                    dialog.Title = "Сохранить отчет как...";
                    switch (type)
                    {
                        case "excel":
                            dialog.Filter = "CSV файл (*.csv)|*.csv";
                            dialog.FileName = $"report_{stamp}.csv";
                            break;
                        case "word":
                            dialog.Filter = "Word RTF (*.rtf)|*.rtf";
                            dialog.FileName = $"report_{stamp}.rtf";
                            break;
                        default:
                            dialog.Filter = "PDF файл (*.pdf)|*.pdf";
                            dialog.FileName = $"report_{stamp}.pdf";
                            break;
                    }

                    if (dialog.ShowDialog(this) != DialogResult.OK) return;

                    var path = dialog.FileName;
                    switch (type)
                    {
                        case "excel":
                            _reportExportService.ExportToExcelLikeCsv(table, path);
                            break;
                        case "word":
                            _reportExportService.ExportToWordRtf(table, path);
                            break;
                        default:
                            ExportPdfToPath(path);
                            break;
                    }

                    ExceptionUi.ShowInfo(this, $"Файл сформирован:\n{path}");
                    try
                    {
                        Process.Start(path);
                    }
                    catch (Exception ex)
                    {
                        ExceptionUi.ShowWarning(this, "Файл сохранён, но не удалось открыть его автоматически:\n" + ex.Message);
                    }
                }
            });
        }

        private void PrintSummary()
        {
            ExecuteSafely(() =>
            {
                if (_printReportTable.Rows.Count == 0)
                {
                    ExceptionUi.ShowInfo(this, "Нет данных для печати. Сначала сформируйте отчёт.");
                    return;
                }
                var printDoc = new PrintDocument();
                printDoc.DefaultPageSettings.Landscape = true;
                printDoc.PrintPage += OnPrintPage;

                using (var dialog = new PrintDialog())
                {
                    dialog.Document = printDoc;
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        printDoc.Print();
                    }
                }
            });
        }

        private void ExportPdfToPath(string outputPath)
        {
            var printDoc = new PrintDocument();
            printDoc.DefaultPageSettings.Landscape = true;
            printDoc.PrintPage += OnPrintPage;

            // Экспортируем в строгий печатный PDF через системный драйвер.
            var printer = new PrinterSettings();
            printer.PrinterName = "Microsoft Print to PDF";
            if (!printer.IsValid)
            {
                throw new InvalidOperationException("Принтер 'Microsoft Print to PDF' не найден. Установите его в системе.");
            }

            printer.PrintToFile = true;
            printer.PrintFileName = outputPath;
            printDoc.PrinterSettings = printer;
            printDoc.PrintController = new StandardPrintController();
            printDoc.Print();
        }

        private void PrintAppealCard()
        {
            ExecuteSafely(() =>
            {
                var details = _appealRepository.GetAppealDetails(_currentAppealId);
                if (details.Rows.Count == 0)
                {
                    MessageBox.Show("Не удалось получить данные карточки обращения.", "Печать", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var history = _appealRepository.GetAppealStatusHistory(_currentAppealId);
                var attachments = _appealRepository.GetAppealAttachments(_currentAppealId);

                var row = details.Rows[0];
                var citizen = SafeCell(row, "CitizenFullName", "Заявитель");
                var topic = SafeCell(row, "TopicName", "Тема");
                var received = SafeDateCell(row, "ReceivedDate");
                var due = SafeDateCell(row, "DueDate");
                var statusName = SafeCell(row, "StatusName", "Статус");
                var executor = SafeCell(row, "AssignedEmployeeFullName", "Исполнитель");

                var responseNumber = row.Table.Columns.Contains("ResponseNumber") ? Convert.ToString(row["ResponseNumber"]) : string.Empty;
                var responseDate = row.Table.Columns.Contains("ResponseDate") && row["ResponseDate"] != DBNull.Value ? SafeDateCell(row, "ResponseDate") : string.Empty;
                var responseText = row.Table.Columns.Contains("ResponseText") ? Convert.ToString(row["ResponseText"]) : string.Empty;

                var printDoc = new PrintDocument();
                printDoc.DefaultPageSettings.Landscape = false;
                printDoc.PrintPage += (s, e) =>
                {
                    var g = e.Graphics;
                    var fontHeader = new Font("Segoe UI", 11f, FontStyle.Bold);
                    var fontBody = new Font("Segoe UI", 9f);
                    var x = 30;
                    var y = 30;
                    var lineHeight = 20;
                    var docNo = "КАРТ-" + DateTime.Now.ToString("yyyyMMdd") + "-" + _currentAppealId;

                    y = DrawOfficialHeader(g, e.MarginBounds, "Карточка обращения", docNo, y);

                    g.DrawString("Заявитель: " + citizen, fontBody, Brushes.Black, x, y); y += lineHeight;
                    g.DrawString("Тема: " + topic, fontBody, Brushes.Black, x, y); y += lineHeight;
                    g.DrawString("Дата обращения: " + received + "   Срок: " + due, fontBody, Brushes.Black, x, y); y += lineHeight;
                    g.DrawString("Статус: " + statusName + "   Исполнитель: " + executor, fontBody, Brushes.Black, x, y); y += lineHeight;

                    y += 8;
                    g.DrawString("История статусов", fontHeader, Brushes.Black, x, y);
                    y += lineHeight;

                    foreach (DataRow h in history.Rows)
                    {
                        var changedAt = h.Table.Columns.Contains("ChangedAt") ? SafeDateCell(h, "ChangedAt") : string.Empty;
                        var sName = h.Table.Columns.Contains("StatusName") ? Convert.ToString(h["StatusName"]) : string.Empty;
                        var comment = h.Table.Columns.Contains("Comment") && h["Comment"] != DBNull.Value ? Convert.ToString(h["Comment"]) : string.Empty;
                        var changedBy = h.Table.Columns.Contains("ChangedBy") ? Convert.ToString(h["ChangedBy"]) : string.Empty;

                        g.DrawString("- " + changedAt + ": " + sName + " (" + changedBy + ")", fontBody, Brushes.Black, x, y);
                        y += lineHeight;
                        if (!string.IsNullOrWhiteSpace(comment))
                        {
                            g.DrawString("  Комментарий: " + comment, fontBody, Brushes.Black, x, y);
                            y += lineHeight;
                        }

                        if (y > e.MarginBounds.Bottom - 120) break;
                    }

                    if (!string.IsNullOrWhiteSpace(responseText))
                    {
                        y += 6;
                        g.DrawString("Ответ заявителю", fontHeader, Brushes.Black, x, y);
                        y += lineHeight;
                        g.DrawString("Номер: " + responseNumber + "   Дата: " + responseDate, fontBody, Brushes.Black, x, y);
                        y += lineHeight;
                        g.DrawString(responseText, fontBody, Brushes.Black, x, y);
                        y += lineHeight * 2;
                    }

                    if (attachments.Rows.Count > 0)
                    {
                        y += 10;
                        g.DrawString("Вложения (" + attachments.Rows.Count + "):", fontHeader, Brushes.Black, x, y);
                        y += lineHeight;
                        foreach (DataRow a in attachments.Rows)
                        {
                            var fileName = Convert.ToString(a["FileName"]);
                            g.DrawString("- " + fileName, fontBody, Brushes.Black, x, y);
                            y += lineHeight;
                            if (y > e.MarginBounds.Bottom - 40) break;
                        }
                    }

                    DrawSignatureBlock(g, e.MarginBounds, DateTime.Now);
                    e.HasMorePages = false;
                };

                using (var dialog = new PrintDialog())
                {
                    dialog.Document = printDoc;
                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        printDoc.Print();
                    }
                }
            });
        }

        private void OnPrintPage(object sender, PrintPageEventArgs e)
        {
            var g = e.Graphics;
            var fontHeader = new Font("Segoe UI", 11f, FontStyle.Bold);
            var fontBody = new Font("Segoe UI", 9f);
            var x = 30;
            var y = 30;
            var lineHeight = 22;
            var docNo = "ОТЧ-" + DateTime.Now.ToString("yyyyMMddHHmm");
            y = DrawOfficialHeader(g, e.MarginBounds, _printDocumentTitle, docNo, y);

            string[] headers;
            int[] widths;
            string[] keys;

            switch (_activeReportKey)
            {
                case "summary":
                    headers = new[] { "Статус", "Количество", "Просрочено" };
                    widths = new[] { 220, 120, 140 };
                    keys = new[] { "Status", "TotalCount", "OverdueCount" };
                    break;
                case "topic":
                    headers = new[] { "Тема", "Всего", "Средний срок (дни)", "Просрочено" };
                    widths = new[] { 260, 120, 180, 130 };
                    keys = new[] { "TopicName", "TotalAppeals", "AvgProcessingDays", "OverdueCount" };
                    break;
                case "department":
                    headers = new[] { "Отдел", "Всего", "Закрыто", "Просрочено" };
                    widths = new[] { 240, 120, 120, 140 };
                    keys = new[] { "DepartmentName", "TotalAppeals", "ClosedAppeals", "OverdueAppeals" };
                    break;
                case "overdue":
                    headers = new[] { "Заявитель", "Тема", "Дата", "Срок", "Дней просрочки", "Исполнитель" };
                    widths = new[] { 220, 220, 110, 110, 150, 220 };
                    keys = new[] { "CitizenFullName", "TopicName", "ReceivedDate", "DueDate", "DelayDays", "AssignedEmployee" };
                    break;
                case "trend":
                    headers = new[] { "Период", "Всего", "Закрыто", "Просрочено" };
                    widths = new[] { 160, 120, 120, 160 };
                    keys = new[] { "PeriodMonth", "TotalAppeals", "ClosedAppeals", "OverdueAppeals" };
                    break;
                case "journal":
                    headers = new[] { "Дата", "Заявитель", "Тема", "Срок", "Статус", "Исполнитель" };
                    widths = new[] { 110, 220, 220, 110, 120, 220 };
                    keys = new[] { "ReceivedDate", "CitizenFullName", "TopicName", "DueDate", "StatusName", "AssignedEmployee" };
                    break;
                default:
                    headers = new[] { "Заявитель", "Тема", "Дата", "Срок", "Статус", "Исполнитель" };
                    widths = new[] { 220, 220, 110, 110, 120, 220 };
                    keys = new[] { "CitizenFullName", "TopicName", "ReceivedDate", "DueDate", "StatusName", "AssignedEmployee" };
                    break;
            }

            var currentX = x;
            for (var i = 0; i < headers.Length; i++)
            {
                g.DrawRectangle(Pens.Black, currentX, y, widths[i], lineHeight);
                g.DrawString(headers[i], fontBody, Brushes.Black, currentX + 4, y + 4);
                currentX += widths[i];
            }
            y += lineHeight;

            foreach (DataRow row in _printReportTable.Rows)
            {
                currentX = x;
                var values = new string[keys.Length];
                for (var i = 0; i < keys.Length; i++)
                {
                    var key = keys[i];
                    if (key == "ReceivedDate" || key == "DueDate")
                        values[i] = SafeDateCell(row, key);
                    else if (key == "DelayDays")
                        values[i] = SafeCell(row, "DelayDays", "Дней");
                    else
                        values[i] = SafeCell(row, key, key);
                }

                for (var i = 0; i < values.Length; i++)
                {
                    g.DrawRectangle(Pens.Black, currentX, y, widths[i], lineHeight);
                    g.DrawString(values[i], fontBody, Brushes.Black, currentX + 4, y + 4);
                    currentX += widths[i];
                }

                y += lineHeight;
                if (y > e.MarginBounds.Bottom - 110)
                {
                    e.HasMorePages = false;
                    break;
                }
            }

            DrawSignatureBlock(g, e.MarginBounds, DateTime.Now);
        }

        private void LoadAppealCardFromSelection()
        {
            ExecuteSafely(() =>
            {
                if (_appealsGrid.CurrentRow == null)
                {
                    // Не показываем лишнее модальное окно, чтобы не мешать оператору при переключениях.
                    return;
                }

                var appealId = Convert.ToInt32(_appealsGrid.CurrentRow.Cells["AppealId"].Value);
                _currentAppealId = appealId;

                _appealHistoryGrid.DataSource = _appealRepository.GetAppealStatusHistory(appealId);
                _appealAttachmentsGrid.DataSource = _appealRepository.GetAppealAttachments(appealId);

                var details = _appealRepository.GetAppealDetails(appealId);
                if (details.Rows.Count > 0)
                {
                    var row = details.Rows[0];
                    var citizen = SafeCell(row, "CitizenFullName", "Заявитель");
                    var topic = SafeCell(row, "TopicName", "Тема");
                    var statusName = SafeCell(row, "StatusName", "Статус");
                    var statusCode = SafeCell(row, "StatusCode", "StatusCode");

                    var received = row.Table.Columns.Contains("ReceivedDate") && row["ReceivedDate"] != DBNull.Value
                        ? Convert.ToDateTime(row["ReceivedDate"]).ToString("dd.MM.yyyy")
                        : string.Empty;
                    var due = row.Table.Columns.Contains("DueDate") && row["DueDate"] != DBNull.Value
                        ? Convert.ToDateTime(row["DueDate"]).ToString("dd.MM.yyyy")
                        : string.Empty;

                    _currentAssignedEmployeeId = row.Table.Columns.Contains("AssignedEmployeeId") && row["AssignedEmployeeId"] != DBNull.Value
                        ? Convert.ToInt32(row["AssignedEmployeeId"])
                        : 0;

                    _appealDetailTitle.Text = $"Карточка обращения №{appealId}";
                    _appealDetailLine1.Text = "Заявитель: " + citizen;
                    _appealDetailLine2.Text = "Тема: " + topic;
                    _appealDetailLine3.Text = "Дата: " + received + " | Срок: " + due;
                    _appealDetailLine4.Text = "Статус: " + statusName + " | Исполнитель: " + SafeCell(row, "AssignedEmployeeFullName", "Исполнитель");

                    _appealExecutorCombo.DataSource = _directoryRepository.GetEmployees();
                    _appealExecutorCombo.DisplayMember = "FullName";
                    _appealExecutorCombo.ValueMember = "EmployeeId";

                    if (_currentAssignedEmployeeId > 0)
                    {
                        try { _appealExecutorCombo.SelectedValue = _currentAssignedEmployeeId; } catch { /* ignore */ }
                    }

                    var isClosed = string.Equals(statusCode, "CLOSED", StringComparison.OrdinalIgnoreCase);
                    _btnSetInProgress.Enabled = !isClosed;
                    _btnCloseAppeal.Enabled = !isClosed;
                }

                ApplyGridLocalization();
            });
        }

        private void AddAttachmentToSelectedAppeal()
        {
            ExecuteSafely(() =>
            {
                if (_appealsGrid.CurrentRow == null)
                {
                    MessageBox.Show("Выберите обращение в модуле 'Обращения'.", "Вложения", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var appealId = Convert.ToInt32(_appealsGrid.CurrentRow.Cells["AppealId"].Value);
                using (var dialog = new OpenFileDialog())
                {
                    dialog.Title = "Выберите файл вложения";
                    dialog.CheckFileExists = true;
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    var fileInfo = new FileInfo(dialog.FileName);
                    if (fileInfo.Length > InputValidators.MaxAttachmentBytes)
                    {
                        ExceptionUi.ShowWarning(this,
                            $"Файл слишком большой (максимум {InputValidators.MaxAttachmentBytes / (1024 * 1024)} МБ).");
                        return;
                    }
                    _appealRepository.AddAttachment(appealId, fileInfo.Name, fileInfo.FullName, _session.UserId);
                }

                _appealAttachmentsGrid.DataSource = _appealRepository.GetAppealAttachments(appealId);
                ApplyGridLocalization();
            });
        }

        private void OpenSelectedAttachment()
        {
            if (_appealAttachmentsGrid.CurrentRow == null)
            {
                ExceptionUi.ShowInfo(this, "Выберите вложение в списке.");
                return;
            }
            ExecuteSafely(() =>
            {
                var path = Convert.ToString(_appealAttachmentsGrid.CurrentRow.Cells["FilePath"].Value);
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    ExceptionUi.ShowWarning(this, "Файл не найден по указанному пути.");
                    return;
                }
                Process.Start(path);
            });
        }

        private int DrawOfficialHeader(Graphics g, Rectangle margin, string title, string docNo, int startY)
        {
            var fontOrg = new Font("Segoe UI", 10f, FontStyle.Bold);
            var fontSub = new Font("Segoe UI", 8.5f);
            var fontTitle = new Font("Segoe UI", 11f, FontStyle.Bold);
            var x = margin.Left;
            var y = startY;

            g.DrawString(OrgName, fontOrg, Brushes.Black, x, y);
            y += 18;
            g.DrawString(OrgAddress + ", " + OrgPhone, fontSub, Brushes.Black, x, y);
            y += 16;
            g.DrawLine(Pens.Black, x, y, margin.Right, y);
            y += 8;
            g.DrawString(title, fontTitle, Brushes.Black, x, y);
            y += 20;
            g.DrawString("№ документа: " + docNo + "    Дата: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"), fontSub, Brushes.Black, x, y);
            y += 22;
            return y;
        }

        private void DrawSignatureBlock(Graphics g, Rectangle margin, DateTime printedAt)
        {
            var font = new Font("Segoe UI", 9f);
            var y = margin.Bottom - 70;
            var x = margin.Left;
            g.DrawString("Исполнитель: ____________________", font, Brushes.Black, x, y);
            g.DrawString("Согласовано: _____________________", font, Brushes.Black, x + 280, y);
            g.DrawString("Утверждаю: ______________________", font, Brushes.Black, x + 560, y);
            y += 20;
            g.DrawString("Дата печати: " + printedAt.ToString("dd.MM.yyyy HH:mm"), font, Brushes.Black, x, y);
        }

        private static string SafeCell(DataRow row, string key, string fallbackKey)
        {
            if (row.Table.Columns.Contains(key)) return Convert.ToString(row[key]);
            if (row.Table.Columns.Contains(fallbackKey)) return Convert.ToString(row[fallbackKey]);
            return string.Empty;
        }

        private static string SafeDateCell(DataRow row, string key)
        {
            if (!row.Table.Columns.Contains(key) || row[key] == DBNull.Value) return string.Empty;
            return Convert.ToDateTime(row[key]).ToString("dd.MM.yyyy");
        }

        private void ExecuteSafely(Action action)
        {
            ExceptionUi.Execute(this, action);
        }

        private bool RequireGridSelection(DataGridView grid, string entityName)
        {
            if (grid.CurrentRow != null) return true;
            ExceptionUi.ShowInfo(this, $"Выберите запись в таблице: {entityName}.");
            return false;
        }

        private sealed class ReportOption
        {
            public string Key { get; }
            public string Title { get; }
            public ReportOption(string key, string title)
            {
                Key = key;
                Title = title;
            }
            public override string ToString() { return Title; }
        }
    }
}
