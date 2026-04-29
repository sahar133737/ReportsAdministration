using System;
using System.Windows.Forms;

namespace VLADIK.Forms
{
    public static class PromptDialog
    {
        public static string Show(string title, string fieldName)
        {
            using (var form = new Form())
            using (var textBox = new TextBox())
            using (var buttonOk = new Button())
            using (var buttonCancel = new Button())
            {
                form.Text = title;
                form.Width = 420;
                form.Height = 150;
                form.StartPosition = FormStartPosition.CenterParent;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MinimizeBox = false;
                form.MaximizeBox = false;

                var label = new Label { Left = 12, Top = 14, Width = 380, Text = fieldName };
                textBox.Left = 12;
                textBox.Top = 36;
                textBox.Width = 380;

                buttonOk.Text = "ОК";
                buttonOk.Left = 236;
                buttonOk.Top = 68;
                buttonOk.DialogResult = DialogResult.OK;

                buttonCancel.Text = "Отмена";
                buttonCancel.Left = 317;
                buttonCancel.Top = 68;
                buttonCancel.DialogResult = DialogResult.Cancel;

                form.Controls.Add(label);
                form.Controls.Add(textBox);
                form.Controls.Add(buttonOk);
                form.Controls.Add(buttonCancel);
                form.AcceptButton = buttonOk;
                form.CancelButton = buttonCancel;

                return form.ShowDialog() == DialogResult.OK ? textBox.Text : null;
            }
        }
    }
}
