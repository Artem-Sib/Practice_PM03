using System;
using System.Windows.Forms;

namespace Poputchiki
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                Db.EnsureDatabase();

                // Автосоздание администратора (admin / admin123), если его ещё нет в БД
                if (Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM Users WHERE UserLogin = 'admin'")) == 0)
                {
                    string salt = Guid.NewGuid().ToString("N").Substring(0, 16);
                    string hash = Db.Hash(salt, "admin123");
                    Db.Exec("INSERT INTO Users (UserLogin, PasswordHash, Salt, FullName, Phone, Email, RoleId, RegisteredAt, IsBlocked) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)",
                        "admin", hash, salt, "Администратор Системы", "+79000000000", "admin@mail.ru", Db.RoleAdmin, DateTime.Now, false);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            while (true)
            {
                UserInfo user;
                using (var login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK) return;
                    user = login.User;
                }
                using (var main = new MainForm(user))
                {
                    Application.Run(main);
                    if (!main.LoggedOut) return; 
                }
            }
        }
    }
}
