using System;
using System.Drawing;
using System.Windows.Forms;
using VLADIK.Application;

namespace VLADIK.Forms
{
    public sealed class PasswordResetForm : Form
    {
        private readonly TextBox _newPassword = new TextBox();
        public string NewPassword => _newPassword.Text;

        public PasswordResetForm()
        {
            Text = "Сброс пароля";
            Width = 520;
            Height = 220;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(245, 247, 250);
            InitializeUi();
        }

        private void InitializeUi()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 3 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));

            layout.Controls.Add(new Label { Text = "Новый пароль", AutoSize = true, Font = new Font("Segoe UI", 9f) }, 0, 0);

            _newPassword.Dock = DockStyle.Fill;
            _newPassword.UseSystemPasswordChar = true;
            _newPassword.Font = new Font("Segoe UI", 10f);
            _newPassword.MaxLength = InputValidators.MaxPasswordLength;
            layout.Controls.Add(_newPassword, 1, 0);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var ok = new Button
            {
                Text = "ОК",
                DialogResult = DialogResult.OK,
                Width = 140,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White
            };
            ok.FlatAppearance.BorderSize = 0;

            var cancel = new Button
            {
                Text = "Отмена",
                DialogResult = DialogResult.Cancel,
                Width = 140,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(148, 163, 184),
                ForeColor = Color.White
            };
            cancel.FlatAppearance.BorderSize = 0;

            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 0, 2);
            layout.SetColumnSpan(buttons, 2);

            ok.Click += (s, e) =>
            {
                if (!InputValidators.ValidatePassword(_newPassword.Text, out var error))
                {
                    ExceptionUi.ShowWarning(this, error);
                    DialogResult = DialogResult.None;
                }
            };

            Controls.Add(layout);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }
}

