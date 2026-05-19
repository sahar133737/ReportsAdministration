using System;
using System.Drawing;
using System.Windows.Forms;
using VLADIK.Application;

namespace VLADIK.Forms
{
    public sealed class RoleChangeForm : Form
    {
        private readonly ComboBox _role = new ComboBox();
        public string RoleCode => _role.SelectedItem is RoleItem item ? item.Code : "STAFF";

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

        public RoleChangeForm()
        {
            Text = "Смена роли";
            Width = 420;
            Height = 240;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(245, 247, 250);
            InitializeUi();
        }

        private void InitializeUi()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 4 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            layout.Controls.Add(new Label { Text = "Выберите роль", AutoSize = true, Font = new Font("Segoe UI", 9f) }, 0, 0);

            _role.Dock = DockStyle.Fill;
            _role.DropDownStyle = ComboBoxStyle.DropDownList;
            _role.Font = new Font("Segoe UI", 10f);
            _role.Items.Add(new RoleItem("ADMIN", "Администратор"));
            _role.Items.Add(new RoleItem("STAFF", "Оператор"));
            _role.SelectedIndex = 1;
            layout.Controls.Add(_role, 0, 1);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var ok = new Button
            {
                Text = "ОК",
                DialogResult = DialogResult.OK,
                Width = 120,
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
                Width = 120,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(148, 163, 184),
                ForeColor = Color.White
            };
            cancel.FlatAppearance.BorderSize = 0;
            ok.Click += (s, e) =>
            {
                if (_role.SelectedItem == null)
                {
                    ExceptionUi.ShowWarning(this, "Выберите роль.");
                    DialogResult = DialogResult.None;
                }
            };

            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 0, 2);

            Controls.Add(layout);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }
}

