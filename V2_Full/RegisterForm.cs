using System;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Poputchiki
{
    public class RegisterForm : Form
    {
        readonly TextBox txtLogin = new TextBox();
        readonly TextBox txtPass = new TextBox { UseSystemPasswordChar = true };
        readonly TextBox txtPass2 = new TextBox { UseSystemPasswordChar = true };
        readonly TextBox txtName = new TextBox();
        readonly TextBox txtPhone = new TextBox();
        readonly TextBox txtEmail = new TextBox();
        readonly ComboBox cbRole = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        public string Login { get; private set; }

        public RegisterForm()
        {
            Text = "Регистрация";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(340, 460);

            Field("Логин (латиница, цифры, _; от 3 символов)", txtLogin, 10);
            Field("Пароль (от 6 символов)", txtPass, 60);
            Field("Повторите пароль", txtPass2, 110);
            Field("ФИО", txtName, 160);
            Field("Телефон", txtPhone, 210);
            Field("Email", txtEmail, 260);

            Controls.Add(new Label { Text = "Кем вы регистрируетесь?", AutoSize = true, Left = 20, Top = 310 });
            cbRole.Left = 20; cbRole.Top = 328; cbRole.Width = 295;
            cbRole.Items.AddRange(new string[] { "Пассажир (поиск и бронь поездок)", "Водитель (создание поездок и авто)" });
            cbRole.SelectedIndex = 0; // По умолчанию выбран Пассажир
            Controls.Add(cbRole);

            var bOk = new Button { Text = "Зарегистрироваться", Left = 20, Top = 385, Width = 170 };
            var bCancel = new Button { Text = "Отмена", Left = 205, Top = 385, Width = 110, DialogResult = DialogResult.Cancel };
            AcceptButton = bOk; CancelButton = bCancel;
            Controls.Add(bOk); Controls.Add(bCancel);

            bOk.Click += (s, e) => Ui.Run(Submit);
        }

        void Field(string label, TextBox tb, int top)
        {
            Controls.Add(new Label { Text = label, AutoSize = true, Left = 20, Top = top });
            tb.Left = 20; tb.Top = top + 18; tb.Width = 295;
            Controls.Add(tb);
        }

        void Submit()
        {
            string login = txtLogin.Text.Trim();
            string phone = txtPhone.Text.Trim();
            string email = txtEmail.Text.Trim();

            if (!Regex.IsMatch(login, "^[A-Za-z0-9_]{3,30}$")) { Ui.Warn("Логин: 3–30 символов, только латиница, цифры и _."); return; }
            if (txtPass.Text.Length < 6) { Ui.Warn("Пароль должен быть не короче 6 символов."); return; }
            if (txtPass.Text != txtPass2.Text) { Ui.Warn("Пароли не совпадают."); return; }
            if (txtName.Text.Trim().Length < 3) { Ui.Warn("Введите ФИО."); return; }
            if (phone.Length > 0 && Regex.Replace(phone, "[^0-9]", "").Length < 10) { Ui.Warn("Телефон должен содержать не меньше 10 цифр."); return; }
            if (email.Length > 0 && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) { Ui.Warn("Некорректный email."); return; }

            // Вызываем стандартную регистрацию
            Db.Register(login, txtPass.Text, txtName.Text.Trim(), phone, email);

            // Если выбран "Пассажир" (индекс 0) — ставим RoleId = 3, если "Водитель" (индекс 1) — остаётся RoleId = 2
            if (cbRole.SelectedIndex == 0)
            {
                // Гарантируем, что в таблице Roles есть запись с Id = 3
                if (Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM Roles WHERE Id = 3")) == 0)
                    Db.Exec("INSERT INTO Roles (Id, RoleName) VALUES (3, 'Пассажир')");

                Db.Exec("UPDATE Users SET RoleId = 3 WHERE UserLogin = ?", login);
            }

            Ui.Info("Регистрация прошла успешно! Теперь войдите в систему под своим логином и паролем.");
            Login = login;
            DialogResult = DialogResult.OK;
        }
    }
}
