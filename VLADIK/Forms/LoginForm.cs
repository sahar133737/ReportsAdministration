using System;
using System.Windows.Forms;
using VLADIK.Application;

namespace VLADIK.Forms
{
    public sealed class LoginForm : Form
    {
        private readonly AuthService _authService;
        private TextBox _loginBox;
        private TextBox _passwordBox;
        public SessionContext Session { get; private set; }

        public LoginForm(AuthService authService)
        {
            _authService = authService;
            InitializeUi();
        }

        private void InitializeUi()
        {
            Text = "Авторизация";
            Width = 420;
            Height = 250;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = System.Drawing.Color.FromArgb(245, 247, 250);

            var lblLogin = new Label { Left = 28, Top = 30, Width = 140, Text = "Логин", Font = new System.Drawing.Font("Segoe UI", 9f) };
            _loginBox = new TextBox { Left = 28, Top = 52, Width = 350, Text = "admin", Font = new System.Drawing.Font("Segoe UI", 10f) };

            var lblPassword = new Label { Left = 28, Top = 92, Width = 140, Text = "Пароль", Font = new System.Drawing.Font("Segoe UI", 9f) };
            _passwordBox = new TextBox { Left = 28, Top = 114, Width = 350, UseSystemPasswordChar = true, Text = "admin123", Font = new System.Drawing.Font("Segoe UI", 10f) };

            var button = new Button
            {
                Left = 28,
                Top = 162,
                Width = 350,
                Height = 34,
                Text = "Войти",
                FlatStyle = FlatStyle.Flat,
                BackColor = System.Drawing.Color.FromArgb(59, 130, 246),
                ForeColor = System.Drawing.Color.White
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += OnLoginClick;

            Controls.Add(lblLogin);
            Controls.Add(_loginBox);
            Controls.Add(lblPassword);
            Controls.Add(_passwordBox);
            Controls.Add(button);
        }

        private void OnLoginClick(object sender, EventArgs e)
        {
            var session = _authService.Login(_loginBox.Text.Trim(), _passwordBox.Text);
            if (session == null)
            {
                MessageBox.Show("Неверный логин или пароль.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Session = session;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
