using System;
using System.Drawing;
using System.Windows.Forms;
using VLADIK.Application;

namespace VLADIK.Forms
{
    public sealed class CitizenEditorForm : Form
    {
        private readonly TextBox _lastName = new TextBox();
        private readonly TextBox _firstName = new TextBox();
        private readonly TextBox _middleName = new TextBox();
        private readonly TextBox _address = new TextBox();
        private readonly MaskedTextBox _phone = new MaskedTextBox();
        private readonly TextBox _email = new TextBox();
        private readonly DateTimePicker _birthDate = new DateTimePicker();
        private readonly MaskedTextBox _passport = new MaskedTextBox();

        public string LastName => _lastName.Text.Trim();
        public string FirstName => _firstName.Text.Trim();
        public string MiddleName => _middleName.Text.Trim();
        public string AddressText => _address.Text.Trim();
        public string Phone => InputValidators.NormalizePhone(_phone.Text);
        public string Email => _email.Text.Trim();
        public DateTime? BirthDate => _birthDate.Checked ? _birthDate.Value.Date : (DateTime?)null;
        public string PassportNumber => InputValidators.NormalizePassport(_passport.Text);

        public CitizenEditorForm(string title)
        {
            Text = title;
            Width = 620;
            Height = 450;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(245, 247, 250);
            InitializeUi();
        }

        public void SetData(string lastName, string firstName, string middleName, string address, string phone, string email, DateTime? birthDate, string passport)
        {
            _lastName.Text = lastName;
            _firstName.Text = firstName;
            _middleName.Text = middleName;
            _address.Text = address;
            if (!string.IsNullOrWhiteSpace(phone)) _phone.Text = phone;
            _email.Text = email;
            _birthDate.Checked = birthDate.HasValue;
            _birthDate.Value = birthDate ?? DateTime.Today;
            if (!string.IsNullOrWhiteSpace(passport)) _passport.Text = passport;
        }

        private void InitializeUi()
        {
            InputValidators.ConfigurePersonNameTextBox(_lastName);
            InputValidators.ConfigurePersonNameTextBox(_firstName);
            InputValidators.ConfigurePersonNameTextBox(_middleName);
            InputValidators.ConfigureAddressTextBox(_address);
            InputValidators.ConfigureEmailTextBox(_email);
            InputValidators.ConfigurePhoneMask(_phone);
            InputValidators.ConfigurePassportMask(_passport);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 9, Padding = new Padding(16) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));

            AddField(layout, "Фамилия *", _lastName, 0);
            AddField(layout, "Имя *", _firstName, 1);
            AddField(layout, "Отчество", _middleName, 2);
            AddField(layout, "Адрес *", _address, 3);
            AddField(layout, "Телефон", _phone, 4);
            AddField(layout, "Email", _email, 5);
            _birthDate.Format = DateTimePickerFormat.Short;
            _birthDate.ShowCheckBox = true;
            _birthDate.MaxDate = DateTime.Today;
            AddField(layout, "Дата рождения", _birthDate, 6);
            AddField(layout, "Паспорт", _passport, 7);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var save = new Button { Text = "Сохранить", DialogResult = DialogResult.OK, Width = 110, BackColor = Color.FromArgb(59, 130, 246), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            var cancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, Width = 110, FlatStyle = FlatStyle.Flat };
            save.FlatAppearance.BorderSize = 0;
            cancel.FlatAppearance.BorderSize = 0;
            save.Click += ValidateAndClose;
            buttons.Controls.Add(save);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 1, 8);
            Controls.Add(layout);
            AcceptButton = save;
            CancelButton = cancel;
        }

        private void ValidateAndClose(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LastName) || string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(AddressText))
            {
                ExceptionUi.ShowWarning(this, "Заполните обязательные поля: фамилия, имя, адрес.");
                DialogResult = DialogResult.None;
                return;
            }

            if (!InputValidators.ValidatePhoneOptional(_phone, out var phoneError))
            {
                ExceptionUi.ShowWarning(this, phoneError);
                DialogResult = DialogResult.None;
                return;
            }

            if (!InputValidators.ValidatePassportOptional(_passport, out var passportError))
            {
                ExceptionUi.ShowWarning(this, passportError);
                DialogResult = DialogResult.None;
                return;
            }

            if (!InputValidators.ValidateEmailOptional(Email, out var emailError))
            {
                ExceptionUi.ShowWarning(this, emailError);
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
