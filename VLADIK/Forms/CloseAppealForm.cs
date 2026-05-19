using System;
using System.Drawing;
using System.Windows.Forms;
using VLADIK.Application;

namespace VLADIK.Forms
{
    public sealed class CloseAppealForm : Form
    {
        private readonly TextBox _responseNumber = new TextBox();
        private readonly TextBox _responseText = new TextBox();

        public string ResponseNumber => _responseNumber.Text.Trim();
        public string ResponseText => _responseText.Text.Trim();

        public CloseAppealForm()
        {
            Text = "Закрытие обращения и ответ заявителю";
            Width = 720;
            Height = 420;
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
                RowCount = 5,
                Padding = new Padding(16)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70f));

            layout.Controls.Add(new Label { Text = "Номер ответа (необязательно)", AutoSize = true }, 0, 0);
            _responseNumber.MaxLength = InputValidators.MaxResponseNumberLength;
            layout.Controls.Add(_responseNumber, 1, 0);

            _responseText.Multiline = true;
            _responseText.MaxLength = InputValidators.MaxResponseTextLength;
            _responseText.ScrollBars = ScrollBars.Vertical;
            _responseText.Height = 220;
            layout.Controls.Add(new Label { Text = "Текст ответа", AutoSize = true }, 0, 1);
            layout.Controls.Add(_responseText, 1, 1);
            layout.SetColumnSpan(_responseText, 1);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var save = new Button
            {
                Text = "Закрыть",
                DialogResult = DialogResult.OK,
                Width = 140,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(244, 63, 94),
                ForeColor = Color.White
            };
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
            save.FlatAppearance.BorderSize = 0;
            cancel.FlatAppearance.BorderSize = 0;

            save.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(ResponseText))
                {
                    ExceptionUi.ShowWarning(this, "Введите текст ответа.");
                    DialogResult = DialogResult.None;
                }
            };

            buttons.Controls.Add(save);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 0, 4);
            layout.SetColumnSpan(buttons, 2);

            Controls.Add(layout);
            AcceptButton = save;
            CancelButton = cancel;
        }
    }
}

