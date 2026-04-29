using System;
using System.Drawing;
using System.Windows.Forms;

namespace VLADIK.Forms
{
    public sealed class UserEditorForm : Form
    {
        private readonly TextBox _login = new TextBox();
        private readonly TextBox _password = new TextBox();
        private readonly ComboBox _role = new ComboBox();

        public string Login => _login.Text.Trim();
        public string Password => _password.Text;
        public string RoleCode => _role.SelectedItem is RoleItem item ? item.Code : "STAFF";

        public UserEditorForm()
        {
            Text = "Новый пользователь";
            Width = 520;
            Height = 290;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(245, 247, 250);

            InitializeUi();
        }

        private void InitializeUi()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 4,
                Padding = new Padding(16)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));

            layout.Controls.Add(new Label { Text = "Логин", AutoSize = true, Font = new Font("Segoe UI", 9f) }, 0, 0);
            _login.Dock = DockStyle.Fill;
            _login.Font = new Font("Segoe UI", 10f);
            _login.Text = "operator";
            layout.Controls.Add(_login, 1, 0);

            layout.Controls.Add(new Label { Text = "Пароль", AutoSize = true, Font = new Font("Segoe UI", 9f) }, 0, 1);
            _password.Dock = DockStyle.Fill;
            _password.Font = new Font("Segoe UI", 10f);
            _password.UseSystemPasswordChar = true;
            _password.Text = "operator123";
            layout.Controls.Add(_password, 1, 1);

            layout.Controls.Add(new Label { Text = "Роль", AutoSize = true, Font = new Font("Segoe UI", 9f) }, 0, 2);
            _role.Dock = DockStyle.Fill;
            _role.DropDownStyle = ComboBoxStyle.DropDownList;
            _role.Font = new Font("Segoe UI", 10f);
            _role.Items.Add(new RoleItem("ADMIN", "Администратор"));
            _role.Items.Add(new RoleItem("STAFF", "Оператор"));
            _role.SelectedIndex = 1;
            layout.Controls.Add(_role, 1, 2);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var save = new Button
            {
                Text = "Создать",
                DialogResult = DialogResult.OK,
                Width = 160,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White
            };
            save.FlatAppearance.BorderSize = 0;
            var cancel = new Button
            {
                Text = "Отмена",
                DialogResult = DialogResult.Cancel,
                Width = 160,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(148, 163, 184),
                ForeColor = Color.White
            };
            cancel.FlatAppearance.BorderSize = 0;

            save.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(Login))
                {
                    MessageBox.Show("Введите логин.", "Проверка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                    return;
                }
                if (string.IsNullOrWhiteSpace(Password) || Password.Length < 4)
                {
                    MessageBox.Show("Введите пароль (минимум 4 символа).", "Проверка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                    return;
                }
                if (_role.SelectedItem == null)
                {
                    MessageBox.Show("Выберите роль.", "Проверка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                    return;
                }
            };

            buttons.Controls.Add(save);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 0, 3);
            layout.SetColumnSpan(buttons, 2);

            Controls.Add(layout);
            AcceptButton = save;
            CancelButton = cancel;
        }

        private sealed class RoleItem
        {
            public string Code { get; }
            private readonly string _label;
            public RoleItem(string code, string label)
            {
                Code = code;
                _label = label;
            }
            public override string ToString() { return _label; }
        }
    }
}

