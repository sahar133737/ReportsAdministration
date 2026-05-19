using System;
using System.Drawing;
using System.Windows.Forms;
using VLADIK.Application;

namespace VLADIK.Forms
{
    public sealed class TopicEditorForm : Form
    {
        private readonly TextBox _name = new TextBox();
        private readonly NumericUpDown _dueDays = new NumericUpDown();

        public string TopicName => _name.Text.Trim();
        public int DueDays => Convert.ToInt32(_dueDays.Value);

        public TopicEditorForm(string title, string existingName, int existingDueDays)
        {
            Text = title;
            Width = 520;
            Height = 250;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(245, 247, 250);

            _dueDays.Minimum = 1;
            _dueDays.Maximum = 365;
            _dueDays.Value = existingDueDays <= 0 ? 30 : existingDueDays;

            _name.Text = existingName ?? string.Empty;

            InitializeUi();
        }

        private void InitializeUi()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 3 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));

            layout.Controls.Add(new Label { Text = "Название темы", AutoSize = true, Font = new Font("Segoe UI", 9f) }, 0, 0);
            _name.Dock = DockStyle.Fill;
            _name.Font = new Font("Segoe UI", 10f);
            _name.MaxLength = InputValidators.MaxTopicNameLength;
            layout.Controls.Add(_name, 1, 0);

            layout.Controls.Add(new Label { Text = "Срок (дни)", AutoSize = true, Font = new Font("Segoe UI", 9f) }, 0, 1);
            _dueDays.Dock = DockStyle.Fill;
            _dueDays.Font = new Font("Segoe UI", 10f);
            layout.Controls.Add(_dueDays, 1, 1);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var ok = new Button
            {
                Text = "Сохранить",
                DialogResult = DialogResult.OK,
                Width = 160,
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
                Width = 160,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(148, 163, 184),
                ForeColor = Color.White
            };
            cancel.FlatAppearance.BorderSize = 0;

            ok.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(TopicName))
                {
                    ExceptionUi.ShowWarning(this, "Введите название темы.");
                    DialogResult = DialogResult.None;
                }
            };

            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);

            layout.Controls.Add(buttons, 0, 2);
            layout.SetColumnSpan(buttons, 2);

            Controls.Add(layout);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }
}

