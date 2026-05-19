using System;
using System.Drawing;
using System.Windows.Forms;
using VLADIK.Application;

namespace VLADIK.Forms
{
    public sealed class HelpForm : Form
    {
        public HelpForm(string moduleKey, bool isAdmin)
        {
            Text = HelpTexts.GetTitle(moduleKey);
            Width = 720;
            Height = 560;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            MaximizeBox = true;
            ShowInTaskbar = false;
            Font = new Font("Segoe UI", 10f);
            BackColor = Color.White;
            KeyPreview = true;

            var textBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                Font = new Font("Consolas", 10f),
                ScrollBars = RichTextBoxScrollBars.Vertical,
                Text = HelpTexts.GetBody(moduleKey, isAdmin)
            };

            var bottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                BackColor = Color.FromArgb(248, 250, 252),
                Padding = new Padding(12, 10, 12, 10)
            };

            var hint = new Label
            {
                Text = "Esc — закрыть окно справки",
                AutoSize = true,
                Left = 12,
                Top = 14,
                ForeColor = Color.FromArgb(100, 116, 139),
                Font = new Font("Segoe UI", 9f)
            };

            var closeButton = new Button
            {
                Text = "Закрыть",
                Width = 100,
                Height = 32,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White
            };
            closeButton.FlatAppearance.BorderSize = 0;
            closeButton.Click += (s, e) => Close();

            bottom.Resize += (s, e) => closeButton.Left = bottom.ClientSize.Width - closeButton.Width - 12;
            bottom.Controls.Add(hint);
            bottom.Controls.Add(closeButton);

            var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 8) };
            host.Controls.Add(textBox);

            Controls.Add(host);
            Controls.Add(bottom);

            AcceptButton = closeButton;

            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) Close();
            };
        }

        public static void ShowForModule(IWin32Window owner, string moduleKey, bool isAdmin)
        {
            using (var form = new HelpForm(moduleKey, isAdmin))
            {
                form.ShowDialog(owner);
            }
        }
    }
}
