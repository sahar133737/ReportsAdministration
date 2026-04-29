using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace VLADIK.Forms
{
    public sealed class AppealEditorForm : Form
    {
        private readonly ComboBox _citizenBox = new ComboBox();
        private readonly ComboBox _topicBox = new ComboBox();
        private readonly ComboBox _employeeBox = new ComboBox();
        private readonly TextBox _descriptionBox = new TextBox();

        public int SelectedCitizenId => Convert.ToInt32(_citizenBox.SelectedValue);
        public int SelectedTopicId => Convert.ToInt32(_topicBox.SelectedValue);
        public int SelectedEmployeeId => Convert.ToInt32(_employeeBox.SelectedValue);
        public string DescriptionText => _descriptionBox.Text.Trim();

        public AppealEditorForm(DataTable citizens, DataTable topics, DataTable employees)
        {
            Text = "Регистрация обращения";
            Width = 600;
            Height = 420;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(245, 247, 250);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            InitializeUi(citizens, topics, employees);
        }

        private void InitializeUi(DataTable citizens, DataTable topics, DataTable employees)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(16)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));

            layout.Controls.Add(new Label { Text = "Заявитель", AutoSize = true, Font = new Font("Segoe UI", 9f) }, 0, 0);
            _citizenBox.DataSource = citizens;
            _citizenBox.DisplayMember = "FullName";
            _citizenBox.ValueMember = "CitizenId";
            _citizenBox.Dock = DockStyle.Fill;
            layout.Controls.Add(_citizenBox, 1, 0);

            layout.Controls.Add(new Label { Text = "Тема обращения", AutoSize = true, Font = new Font("Segoe UI", 9f) }, 0, 1);
            _topicBox.DataSource = topics;
            _topicBox.DisplayMember = "Name";
            _topicBox.ValueMember = "TopicId";
            _topicBox.Dock = DockStyle.Fill;
            layout.Controls.Add(_topicBox, 1, 1);

            layout.Controls.Add(new Label { Text = "Исполнитель", AutoSize = true, Font = new Font("Segoe UI", 9f) }, 0, 2);
            _employeeBox.DataSource = employees;
            _employeeBox.DisplayMember = "FullName";
            _employeeBox.ValueMember = "EmployeeId";
            _employeeBox.Dock = DockStyle.Fill;
            layout.Controls.Add(_employeeBox, 1, 2);

            layout.Controls.Add(new Label { Text = "Текст обращения", AutoSize = true, Font = new Font("Segoe UI", 9f) }, 0, 3);
            _descriptionBox.Multiline = true;
            _descriptionBox.Height = 120;
            _descriptionBox.Dock = DockStyle.Fill;
            layout.Controls.Add(_descriptionBox, 1, 3);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var save = new Button { Text = "Сохранить", DialogResult = DialogResult.OK, Width = 110 };
            var cancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, Width = 110 };
            save.FlatStyle = FlatStyle.Flat;
            cancel.FlatStyle = FlatStyle.Flat;
            save.FlatAppearance.BorderSize = 0;
            cancel.FlatAppearance.BorderSize = 0;
            save.BackColor = Color.FromArgb(59, 130, 246);
            save.ForeColor = Color.White;
            buttons.Controls.Add(save);
            buttons.Controls.Add(cancel);

            layout.Controls.Add(buttons, 1, 4);
            Controls.Add(layout);

            AcceptButton = save;
            CancelButton = cancel;
        }
    }
}
