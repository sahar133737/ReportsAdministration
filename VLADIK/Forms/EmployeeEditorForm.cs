using System;
using System.Data;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace VLADIK.Forms
{
    public sealed class EmployeeEditorForm : Form
    {
        private readonly TextBox _lastName = new TextBox();
        private readonly TextBox _firstName = new TextBox();
        private readonly TextBox _middleName = new TextBox();
        private readonly ComboBox _department = new ComboBox();
        private readonly ComboBox _position = new ComboBox();
        private readonly MaskedTextBox _phone = new MaskedTextBox("+7 (000) 000-00-00");
        private readonly TextBox _email = new TextBox();

        public string LastName => _lastName.Text.Trim();
        public string FirstName => _firstName.Text.Trim();
        public string MiddleName => _middleName.Text.Trim();
        public int DepartmentId => Convert.ToInt32(_department.SelectedValue);
        public int PositionId => Convert.ToInt32(_position.SelectedValue);
        public string WorkPhone => _phone.Text.Trim();
        public string Email => _email.Text.Trim();

        public EmployeeEditorForm(DataTable departments, DataTable positions)
        {
            Text = "Сотрудник";
            Width = 620;
            Height = 380;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(245, 247, 250);
            InitializeUi(departments, positions);
        }

        public void SetData(string lastName, string firstName, string middleName, int departmentId, int positionId, string workPhone, string email)
        {
            _lastName.Text = lastName;
            _firstName.Text = firstName;
            _middleName.Text = middleName;
            _department.SelectedValue = departmentId;
            _position.SelectedValue = positionId;
            _phone.Text = workPhone;
            _email.Text = email;
        }

        private void InitializeUi(DataTable departments, DataTable positions)
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 8, Padding = new Padding(16) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));
            AddField(layout, "Фамилия", _lastName, 0);
            AddField(layout, "Имя", _firstName, 1);
            AddField(layout, "Отчество", _middleName, 2);

            _department.DataSource = departments;
            _department.DisplayMember = "Name";
            _department.ValueMember = "DepartmentId";
            AddField(layout, "Отдел", _department, 3);

            _position.DataSource = positions;
            _position.DisplayMember = "Name";
            _position.ValueMember = "PositionId";
            AddField(layout, "Должность", _position, 4);
            AddField(layout, "Рабочий телефон", _phone, 5);
            AddField(layout, "Email", _email, 6);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var save = new Button { Text = "Сохранить", DialogResult = DialogResult.OK, Width = 110, BackColor = Color.FromArgb(59, 130, 246), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            var cancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, Width = 110, FlatStyle = FlatStyle.Flat };
            save.FlatAppearance.BorderSize = 0;
            cancel.FlatAppearance.BorderSize = 0;
            save.Click += ValidateAndClose;
            buttons.Controls.Add(save);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 1, 7);
            Controls.Add(layout);
            AcceptButton = save;
            CancelButton = cancel;
        }

        private void ValidateAndClose(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LastName) || string.IsNullOrWhiteSpace(FirstName))
            {
                MessageBox.Show("Заполните фамилию и имя.", "Проверка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }

            if (!string.IsNullOrWhiteSpace(Email) && !Regex.IsMatch(Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                MessageBox.Show("Некорректный email.", "Проверка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
            }
        }

        private static void AddField(TableLayoutPanel layout, string title, Control control, int row)
        {
            layout.Controls.Add(new Label { Text = title, Font = new Font("Segoe UI", 9f), AutoSize = true }, 0, row);
            control.Dock = DockStyle.Fill;
            control.Font = new Font("Segoe UI", 9f);
            layout.Controls.Add(control, 1, row);
        }
    }
}
