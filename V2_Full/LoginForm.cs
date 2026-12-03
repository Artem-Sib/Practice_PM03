using System;
using System.Drawing;
using System.Windows.Forms;

namespace Poputchiki
{
    public class LoginForm : Form
    {
        readonly TextBox txtLogin = new TextBox { Width = 260 };
        readonly TextBox txtPass = new TextBox { Width = 260, UseSystemPasswordChar = true };
        public UserInfo User { get; private set; }

        public LoginForm()
        {
            Text = "Вход — Сервис поиска попутчиков";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(300, 315);

            var title = new Label { Text = "Поиск попутчиков", Font = new Font(Font.FontFamily, 14, FontStyle.Bold), AutoSize = true, Left = 20, Top = 15 };
            var l1 = new Label { Text = "Логин", AutoSize = true, Left = 20, Top = 55 };
            txtLogin.Left = 20; txtLogin.Top = 73;
            var l2 = new Label { Text = "Пароль", AutoSize = true, Left = 20, Top = 105 };
            txtPass.Left = 20; txtPass.Top = 123;

            var bLogin = new Button { Text = "Войти", Left = 20, Top = 160, Width = 120, Height = 28 };
            var bReg = new Button { Text = "Регистрация", Left = 160, Top = 160, Width = 120, Height = 28 };

            var lblQuick = new Label { Text = "Быстрый вход (автосоздание в БД):", AutoSize = true, Left = 20, Top = 203, ForeColor = Color.DimGray };
            var bQuickAdmin = new Button { Text = "Админ (admin)", Left = 20, Top = 225, Width = 125, Height = 30, BackColor = Color.Lavender };
            var bQuickUser = new Button { Text = "Попутчик (user)", Left = 155, Top = 225, Width = 125, Height = 30, BackColor = Color.Honeydew };

            var hint = new Label
            {
                Text = "Пароли для ручного входа: admin123 / user123",
                AutoSize = true,
                Left = 20,
                Top = 268,
                ForeColor = Color.Gray
            };

            AcceptButton = bLogin;
            Controls.AddRange(new Control[] { title, l1, txtLogin, l2, txtPass, bLogin, bReg, lblQuick, bQuickAdmin, bQuickUser, hint });

            bLogin.Click += (s, e) => Ui.Run(() =>
            {
                var u = Db.Login(txtLogin.Text.Trim(), txtPass.Text);
                if (u == null) { Ui.Warn("Неверный логин или пароль."); return; }
                User = u;
                DialogResult = DialogResult.OK;
            });

            // Быстрый вход под Администратором (RoleId = 1)
            bQuickAdmin.Click += (s, e) => QuickEnter("admin", "admin123", "Сибирёв Артём (Админ)", Db.RoleAdmin);

            // Быстрый вход под обычным пользователем: водитель/пассажир (RoleId = 2)
            bQuickUser.Click += (s, e) => QuickEnter("твой_логин", "1234", "Твоя Фамилия Имя", Db.RoleUser);

            bReg.Click += (s, e) =>
            {
                using (var f = new RegisterForm())
                {
                    if (f.ShowDialog(this) == DialogResult.OK)
                    {
                        txtLogin.Text = f.Login;
                        txtPass.Text = "";
                        txtPass.Focus();
                    }
                }
            };
        }

        private void QuickEnter(string login, string pass, string fullName, int roleId)
        {
            Ui.Run(() =>
            {
                var u = Db.Login(login, pass);
                if (u == null)
                {
                    // Если аккаунта ещё нет в БД — создаём с правильной солью и ролью
                    string salt = Guid.NewGuid().ToString("N").Substring(0, 16);
                    string hash = Db.Hash(salt, pass);
                    Db.Exec("INSERT INTO Users (UserLogin, PasswordHash, Salt, FullName, Phone, Email, RoleId, RegisteredAt, IsBlocked) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)",
                        login, hash, salt, fullName, "+79000000000", login + "@mail.ru", roleId, DateTime.Now, false);
                    u = Db.Login(login, pass);
                }
                User = u;
                DialogResult = DialogResult.OK;
            });
        }
    }
}
