using System;
using System.Windows.Forms;
using VLADIK.Application;

namespace VLADIK.Forms
{
    public static class PromptDialog
    {
        public static string Show(IWin32Window owner, string title, string fieldName, int maxLength = 2000, bool required = false)
        {
            using (var form = new Form())
            using (var textBox = new TextBox())
            using (var buttonOk = new Button())
            using (var buttonCancel = new Button())
            {
                form.Text = title;
                form.Width = 420;
                form.Height = 170;
                form.StartPosition = FormStartPosition.CenterParent;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MinimizeBox = false;
                form.MaximizeBox = false;

                var label = new Label { Left = 12, Top = 14, Width = 380, Text = fieldName };
                textBox.Left = 12;
                textBox.Top = 36;
                textBox.Width = 380;
                textBox.MaxLength = maxLength;

                buttonOk.Text = "ОК";
                buttonOk.Left = 236;
                buttonOk.Top = 68;
                buttonOk.DialogResult = DialogResult.OK;

                buttonCancel.Text = "Отмена";
                buttonCancel.Left = 317;
                buttonCancel.Top = 68;
                buttonCancel.DialogResult = DialogResult.Cancel;

                buttonOk.Click += (s, e) =>
                {
                    if (required && string.IsNullOrWhiteSpace(textBox.Text))
                    {
                        ExceptionUi.ShowWarning(form, "Поле не может быть пустым.");
                        form.DialogResult = DialogResult.None;
                    }
                };

                form.Controls.Add(label);
                form.Controls.Add(textBox);
                form.Controls.Add(buttonOk);
                form.Controls.Add(buttonCancel);
                form.AcceptButton = buttonOk;
                form.CancelButton = buttonCancel;

                return form.ShowDialog(owner) == DialogResult.OK ? textBox.Text.Trim() : null;
            }
        }

        public static string Show(string title, string fieldName)
        {
            return Show(null, title, fieldName);
        }
    }
}
