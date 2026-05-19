using System;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace VLADIK.Application
{
    public static class InputValidators
    {
        public const int MaxPersonNameLength = 80;
        public const int MaxAddressLength = 300;
        public const int MaxEmailLength = 120;
        public const int MaxLoginLength = 50;
        public const int MinPasswordLength = 4;
        public const int MaxPasswordLength = 128;
        public const int MaxTopicNameLength = 200;
        public const int MaxAppealDescriptionLength = 8000;
        public const int MaxResponseTextLength = 8000;
        public const int MaxResponseNumberLength = 50;
        public const long MaxAttachmentBytes = 25L * 1024 * 1024;

        private static readonly Regex EmailRegex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
        private static readonly Regex LoginRegex = new Regex(@"^[a-zA-Z0-9._-]{2,50}$", RegexOptions.Compiled);

        public const string PhoneMask = "+7 (000) 000-00-00";
        public const string PassportMask = "0000 000000";

        public static void ConfigurePhoneMask(MaskedTextBox box)
        {
            box.Mask = PhoneMask;
            box.PromptChar = '_';
            box.BeepOnError = true;
            box.HidePromptOnLeave = true;
        }

        public static void ConfigurePassportMask(MaskedTextBox box)
        {
            box.Mask = PassportMask;
            box.PromptChar = '_';
            box.BeepOnError = true;
            box.HidePromptOnLeave = true;
        }

        public static void ConfigurePersonNameTextBox(TextBox box)
        {
            box.MaxLength = MaxPersonNameLength;
        }

        public static void ConfigureAddressTextBox(TextBox box)
        {
            box.MaxLength = MaxAddressLength;
        }

        public static void ConfigureEmailTextBox(TextBox box)
        {
            box.MaxLength = MaxEmailLength;
        }

        public static void ConfigureLoginTextBox(TextBox box)
        {
            box.MaxLength = MaxLoginLength;
        }

        public static bool IsMaskEmptyOrComplete(MaskedTextBox box)
        {
            var text = box.Text.Trim();
            if (string.IsNullOrEmpty(text)) return true;
            return box.MaskFull;
        }

        public static string NormalizePhone(string maskedPhone)
        {
            if (string.IsNullOrWhiteSpace(maskedPhone)) return string.Empty;
            var digits = Regex.Replace(maskedPhone, @"\D", string.Empty);
            return digits;
        }

        public static string NormalizePassport(string maskedPassport)
        {
            if (string.IsNullOrWhiteSpace(maskedPassport)) return string.Empty;
            return Regex.Replace(maskedPassport, @"\s", string.Empty);
        }

        public static bool ValidateEmailOptional(string email, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(email)) return true;
            if (email.Length > MaxEmailLength)
            {
                error = $"Email не длиннее {MaxEmailLength} символов.";
                return false;
            }
            if (!EmailRegex.IsMatch(email))
            {
                error = "Некорректный формат email.";
                return false;
            }
            return true;
        }

        public static bool ValidateLogin(string login, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(login))
            {
                error = "Введите логин.";
                return false;
            }
            if (!LoginRegex.IsMatch(login))
            {
                error = "Логин: 2–50 символов — латиница, цифры, точка, дефис, подчёркивание.";
                return false;
            }
            return true;
        }

        public static bool ValidatePassword(string password, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
            {
                error = $"Пароль не короче {MinPasswordLength} символов.";
                return false;
            }
            if (password.Length > MaxPasswordLength)
            {
                error = $"Пароль не длиннее {MaxPasswordLength} символов.";
                return false;
            }
            return true;
        }

        public static bool ValidatePhoneOptional(MaskedTextBox box, out string error)
        {
            error = null;
            if (IsMaskEmptyOrComplete(box)) return true;
            error = "Введите телефон полностью или очистите поле.";
            return false;
        }

        public static bool ValidatePassportOptional(MaskedTextBox box, out string error)
        {
            error = null;
            if (IsMaskEmptyOrComplete(box)) return true;
            error = "Введите паспорт полностью (серия и номер) или очистите поле.";
            return false;
        }

        public static bool TryGetComboInt(ComboBox combo, out int value, out string error)
        {
            value = 0;
            error = null;
            if (combo.SelectedValue == null || combo.SelectedIndex < 0)
            {
                error = "Выберите значение в списке.";
                return false;
            }
            try
            {
                value = Convert.ToInt32(combo.SelectedValue);
                if (value <= 0)
                {
                    error = "Выберите корректное значение в списке.";
                    return false;
                }
                return true;
            }
            catch
            {
                error = "Не удалось определить выбранное значение.";
                return false;
            }
        }

        public static bool HasDuplicateSearchCriteria(string phone, string email, string passport)
        {
            var phoneDigits = NormalizePhone(phone);
            return !string.IsNullOrWhiteSpace(phoneDigits)
                || !string.IsNullOrWhiteSpace(email)
                || !string.IsNullOrWhiteSpace(NormalizePassport(passport));
        }
    }
}
