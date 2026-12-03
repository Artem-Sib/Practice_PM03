using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Poputchiki
{
    public class UserInfo
    {
        public int Id;
        public string Login;
        public string FullName;
        public string Phone;
        public string Email;
        public int RoleId;
        public bool IsAdmin { get { return RoleId == Db.RoleAdmin; } }
    }

    public static class Db
    {
        public const int RoleAdmin = 1;
        public const int RoleUser = 2;
        public const int StatusOpen = 1;
        public const int StatusDone = 2;
        public const int StatusCancelled = 3;

        static string _path;
        static string _prov;
        static readonly string[] Providers = { "Microsoft.ACE.OLEDB.16.0", "Microsoft.ACE.OLEDB.12.0" };

        // ===================== подключение и создание базы =====================
        static string FindUp(string relative)
        {
            var d = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (d != null)
            {
                var f = Path.Combine(d.FullName, relative);
                if (File.Exists(f)) return f;
                d = d.Parent;
            }
            return null;
        }

        /// <summary>Ищет Poputchiki.accdb; если файла нет — создаёт его из database\schema.sql (с таблицами и данными).</summary>
        public static void EnsureDatabase()
        {
            _path = FindUp("Poputchiki.accdb");
            if (_path != null) return;

            string schema = FindUp(Path.Combine("database", "schema.sql"));
            if (schema == null)
                throw new FileNotFoundException("Не найдены Poputchiki.accdb и database\\schema.sql. Распакуй архив целиком и запускай проект из папки решения.");
            string root = Directory.GetParent(Path.GetDirectoryName(schema)).FullName;
            string path = Path.Combine(root, "Poputchiki.accdb");
            CreateDatabase(path, schema);
            _path = path;
        }

        static void CreateDatabase(string path, string schema)
        {
            string prov = null;
            foreach (var p in Providers)
            {
                try
                {
                    Type t = Type.GetTypeFromProgID("ADOX.Catalog");
                    if (t == null) break;
                    object cat = Activator.CreateInstance(t);
                    t.InvokeMember("Create", System.Reflection.BindingFlags.InvokeMethod, null, cat,
                        new object[] { "Provider=" + p + ";Data Source=" + path });
                    Marshal.ReleaseComObject(cat);
                    prov = p;
                    break;
                }
                catch (Exception) { }
            }
            if (prov == null)
                throw new InvalidOperationException("Не удалось создать файл базы данных. Установи Microsoft Access Database Engine " +
                    "(той же разрядности, что и приложение) или запусти database\\create_db.bat.");
            _prov = prov;

            try
            {
                var sb = new StringBuilder();
                foreach (var line in File.ReadAllLines(schema, Encoding.UTF8))
                    if (!line.TrimStart().StartsWith("--")) sb.AppendLine(line);

                using (var c = new OleDbConnection("Provider=" + prov + ";Data Source=" + path))
                {
                    c.Open();
                    foreach (var stmt in sb.ToString().Split(';'))
                    {
                        var s = stmt.Trim();
                        if (s.Length == 0) continue;
                        using (var cmd = new OleDbCommand(s, c)) cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception)
            {
                try { OleDbConnection.ReleaseObjectPool(); GC.Collect(); File.Delete(path); } catch (Exception) { }
                throw;
            }
        }

        static OleDbConnection Open()
        {
            if (_path == null) EnsureDatabase();
            string[] provs = _prov != null ? new[] { _prov } : Providers;
            foreach (var p in provs)
            {
                try
                {
                    var c = new OleDbConnection("Provider=" + p + ";Data Source=" + _path);
                    c.Open();
                    _prov = p;
                    return c;
                }
                catch (InvalidOperationException) { } // драйвер не установлен — пробуем следующий
            }
            throw new InvalidOperationException("Не найден драйвер ACE OLEDB. Установи Microsoft Access Database Engine (той же разрядности, что и приложение: x86 или x64).");
        }

        static OleDbParameter P(object v)
        {
            if (v is string && ((string)v).Length == 0) return new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = DBNull.Value };
            if (v == DBNull.Value) return new OleDbParameter { OleDbType = OleDbType.Integer, Value = DBNull.Value };
            if (v is decimal) return new OleDbParameter { OleDbType = OleDbType.Currency, Value = v };
            if (v is DateTime) return new OleDbParameter { OleDbType = OleDbType.Date, Value = v };
            return new OleDbParameter { Value = v };
        }

        public static DataTable Table(string sql, params object[] args)
        {
            using (var c = Open())
            using (var cmd = new OleDbCommand(sql, c))
            {
                foreach (var a in args) cmd.Parameters.Add(P(a));
                var dt = new DataTable();
                new OleDbDataAdapter(cmd).Fill(dt);
                return dt;
            }
        }

        public static void Exec(string sql, params object[] args)
        {
            using (var c = Open())
            using (var cmd = new OleDbCommand(sql, c))
            {
                foreach (var a in args) cmd.Parameters.Add(P(a));
                cmd.ExecuteNonQuery();
            }
        }

        public static object Scalar(string sql, params object[] args)
        {
            using (var c = Open())
            using (var cmd = new OleDbCommand(sql, c))
            {
                foreach (var a in args) cmd.Parameters.Add(P(a));
                return cmd.ExecuteScalar();
            }
        }

        static bool B(object o) { return o != null && o != DBNull.Value && Convert.ToBoolean(o); }
        static int I(object o) { return (o == null || o == DBNull.Value) ? 0 : Convert.ToInt32(o); }
        static string S(object o) { return (o == null || o == DBNull.Value) ? "" : Convert.ToString(o); }

        // ===================== пароли, вход, регистрация =====================
        public static string Hash(string salt, string password)
        {
            using (var sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(salt + password));
                return BitConverter.ToString(h).Replace("-", "");
            }
        }

        static string NewSalt() { return Guid.NewGuid().ToString("N").Substring(0, 16); }

        public static UserInfo Login(string login, string password)
        {
            var t = Table("SELECT Id, UserLogin, PasswordHash, Salt, FullName, Phone, Email, RoleId, IsBlocked FROM Users WHERE UserLogin = ?", login);
            if (t.Rows.Count == 0) return null;
            var r = t.Rows[0];
            string hash = S(r["PasswordHash"]);
            if (hash.Length == 0 || !string.Equals(hash, Hash(S(r["Salt"]), password), StringComparison.OrdinalIgnoreCase)) return null;
            if (B(r["IsBlocked"])) throw new InvalidOperationException("Аккаунт заблокирован администратором.");
            return new UserInfo
            {
                Id = I(r["Id"]), Login = S(r["UserLogin"]), FullName = S(r["FullName"]),
                Phone = S(r["Phone"]), Email = S(r["Email"]), RoleId = I(r["RoleId"])
            };
        }

        public static void Register(string login, string password, string fullName, string phone, string email)
        {
            if (I(Scalar("SELECT COUNT(*) FROM Users WHERE UserLogin = ?", login)) > 0)
                throw new InvalidOperationException("Пользователь с таким логином уже существует.");
            string salt = NewSalt();
            Exec("INSERT INTO Users (UserLogin, PasswordHash, Salt, FullName, Phone, Email, RoleId, RegisteredAt, IsBlocked) VALUES (?,?,?,?,?,?,?,?,?)",
                login, Hash(salt, password), salt, fullName, phone, email, RoleUser, DateTime.Now, false);
        }

        /// <summary>Участник без аккаунта (для простой версии 1).</summary>
        public static void AddGuest(string fullName, string phone)
        {
            string login = "guest" + DateTime.Now.ToString("yyMMddHHmmssfff");
            Exec("INSERT INTO Users (UserLogin, FullName, Phone, RoleId, RegisteredAt, IsBlocked) VALUES (?,?,?,?,?,?)",
                login, fullName, phone, RoleUser, DateTime.Now, false);
        }

        public static void UpdateProfile(int userId, string fullName, string phone, string email)
        {
            Exec("UPDATE Users SET FullName = ?, Phone = ?, Email = ? WHERE Id = ?", fullName, phone, email, userId);
        }

        public static void ChangePassword(int userId, string oldPass, string newPass)
        {
            var t = Table("SELECT PasswordHash, Salt FROM Users WHERE Id = ?", userId);
            if (t.Rows.Count == 0) throw new InvalidOperationException("Пользователь не найден.");
            if (!string.Equals(S(t.Rows[0]["PasswordHash"]), Hash(S(t.Rows[0]["Salt"]), oldPass), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Старый пароль указан неверно.");
            string salt = NewSalt();
            Exec("UPDATE Users SET PasswordHash = ?, Salt = ? WHERE Id = ?", Hash(salt, newPass), salt, userId);
        }

        // ===================== справочники =====================
        public static DataTable Cities() { return Table("SELECT Id, CityName FROM Cities ORDER BY CityName"); }
        public static void AddCity(string name) { Exec("INSERT INTO Cities (CityName) VALUES (?)", name); }
        public static DataTable UsersBasic() { return Table("SELECT Id, FullName, Phone FROM Users ORDER BY FullName"); }

        // ===================== поездки =====================
        const string TripSelect =
            "SELECT t.Id, t.DriverId, t.FromCityId, t.ToCityId, t.CarId, t.StatusId, " +
            "f.CityName AS [Откуда], c.CityName AS [Куда], t.DepartureTime AS [Отправление], " +
            "u.FullName AS [Водитель], u.Phone AS [Телефон], car.Brand & ' ' & car.Model AS [Авто], " +
            "t.Price AS [Цена], t.Seats AS [Мест всего], " +
            "t.Seats - IIf(IsNull(b.Booked), 0, b.Booked) AS [Свободно], " +
            "s.StatusName AS [Статус], " +
            "(SELECT AVG(r.Rating) FROM Reviews AS r WHERE r.TargetUserId = t.DriverId) AS [Рейтинг], " +
            "t.Note AS [Комментарий] " +
            "FROM (((((Trips AS t INNER JOIN Cities AS f ON t.FromCityId = f.Id) " +
            "INNER JOIN Cities AS c ON t.ToCityId = c.Id) " +
            "INNER JOIN Users AS u ON t.DriverId = u.Id) " +
            "INNER JOIN TripStatuses AS s ON t.StatusId = s.Id) " +
            "LEFT JOIN Cars AS car ON t.CarId = car.Id) " +
            "LEFT JOIN (SELECT TripId, SUM(SeatsCount) AS Booked FROM Bookings GROUP BY TripId) AS b ON b.TripId = t.Id ";

        public static DataTable Trips(string from, string to, DateTime? dateFrom, decimal? maxPrice, bool onlyFree, bool onlyOpen)
        {
            var sql = new StringBuilder(TripSelect);
            sql.Append("WHERE f.CityName LIKE ? AND c.CityName LIKE ?");
            var args = new List<object> { "%" + from + "%", "%" + to + "%" };
            if (dateFrom.HasValue) { sql.Append(" AND t.DepartureTime >= ?"); args.Add(dateFrom.Value.Date); }
            if (maxPrice.HasValue) { sql.Append(" AND t.Price <= ?"); args.Add(maxPrice.Value); }
            if (onlyOpen) sql.Append(" AND t.StatusId = 1");
            if (onlyFree) sql.Append(" AND t.Seats - IIf(IsNull(b.Booked), 0, b.Booked) > 0");
            sql.Append(" ORDER BY t.DepartureTime");
            return Table(sql.ToString(), args.ToArray());
        }

        public static DataTable TripsBasic(string from, string to) { return Trips(from, to, null, null, false, false); }
        public static DataTable TripsOfDriver(int userId) { return Table(TripSelect + "WHERE t.DriverId = ? ORDER BY t.DepartureTime", userId); }
        public static DataTable TripsAll() { return Table(TripSelect + "ORDER BY t.DepartureTime"); }

        static void AssertCanEdit(int tripId, UserInfo by)
        {
            if (by == null) return;
            object d = Scalar("SELECT DriverId FROM Trips WHERE Id = ?", tripId);
            if (d == null) throw new InvalidOperationException("Поездка не найдена.");
            if (I(d) != by.Id && !by.IsAdmin) throw new InvalidOperationException("Это не ваша поездка.");
        }

        public static void AddTrip(int driverId, int fromId, int toId, DateTime dep, int seats, decimal price, string note)
        {
            AddTrip(driverId, DBNull.Value, fromId, toId, dep, seats, price, note);
        }

        public static void AddTrip(int driverId, object carId, int fromId, int toId, DateTime dep, int seats, decimal price, string note)
        {
            Exec("INSERT INTO Trips (DriverId, CarId, FromCityId, ToCityId, DepartureTime, Seats, Price, [Note], StatusId, CreatedAt) VALUES (?,?,?,?,?,?,?,?,?,?)",

                            driverId, carId ?? DBNull.Value, fromId, toId, dep, seats, price, note, StatusOpen, DateTime.Now);
        }

        public static void UpdateTrip(int tripId, UserInfo by, object carId, int fromId, int toId, DateTime dep, int seats, decimal price, string note)
        {
            AssertCanEdit(tripId, by);
            if (I(Scalar("SELECT StatusId FROM Trips WHERE Id = ?", tripId)) != StatusOpen)
                throw new InvalidOperationException("Изменять можно только открытые поездки.");
            int booked = I(Scalar("SELECT SUM(SeatsCount) FROM Bookings WHERE TripId = ?", tripId));
            if (seats < booked) throw new InvalidOperationException("Уже забронировано мест: " + booked + ". Нельзя поставить меньше.");
            Exec("UPDATE Trips SET CarId = ?, FromCityId = ?, ToCityId = ?, DepartureTime = ?, Seats = ?, Price = ?, Note = ? WHERE Id = ?",
                carId ?? DBNull.Value, fromId, toId, dep, seats, price, note, tripId);
        }

        public static void SetTripStatus(int tripId, int status, UserInfo by)
        {
            AssertCanEdit(tripId, by);
            Exec("UPDATE Trips SET StatusId = ? WHERE Id = ?", status, tripId);
        }

        public static void DeleteTrip(int tripId) { DeleteTrip(tripId, null); }

        public static void DeleteTrip(int tripId, UserInfo by)
        {
            AssertCanEdit(tripId, by);
            Exec("DELETE FROM Reviews WHERE TripId = ?", tripId);
            Exec("DELETE FROM Bookings WHERE TripId = ?", tripId);
            Exec("DELETE FROM Trips WHERE Id = ?", tripId);
        }

        public static int FreeSeats(int tripId)
        {
            int total = I(Scalar("SELECT Seats FROM Trips WHERE Id = ?", tripId));
            int booked = I(Scalar("SELECT SUM(SeatsCount) FROM Bookings WHERE TripId = ?", tripId));
            return total - booked;
        }

        // ===================== бронирование =====================
        const string BookingSelect =
            "SELECT b.Id, b.TripId, t.DriverId, t.StatusId, f.CityName AS [Откуда], c.CityName AS [Куда], " +
            "t.DepartureTime AS [Отправление], u.FullName AS [Водитель], p.FullName AS [Пассажир], " +
            "b.SeatsCount AS [Мест], t.Price * b.SeatsCount AS [Сумма], s.StatusName AS [Статус поездки], b.BookingDate AS [Дата брони] " +
            "FROM (((((Bookings AS b INNER JOIN Trips AS t ON b.TripId = t.Id) " +
            "INNER JOIN Cities AS f ON t.FromCityId = f.Id) " +
            "INNER JOIN Cities AS c ON t.ToCityId = c.Id) " +
            "INNER JOIN Users AS u ON t.DriverId = u.Id) " +
            "INNER JOIN Users AS p ON b.PassengerId = p.Id) " +
            "INNER JOIN TripStatuses AS s ON t.StatusId = s.Id ";

        public static DataTable Bookings() { return Table(BookingSelect + "ORDER BY b.BookingDate DESC"); }
        public static DataTable BookingsOfPassenger(int userId) { return Table(BookingSelect + "WHERE b.PassengerId = ? ORDER BY b.BookingDate DESC", userId); }

        public static DataTable PassengersOfTrip(int tripId)
        {
            return Table("SELECT p.FullName AS [Пассажир], p.Phone AS [Телефон], b.SeatsCount AS [Мест], b.BookingDate AS [Дата брони] " +
                         "FROM Bookings AS b INNER JOIN Users AS p ON b.PassengerId = p.Id WHERE b.TripId = ? ORDER BY b.BookingDate", tripId);
        }

        public static void Book(int tripId, int passengerId, int seats)
        {
            var t = Table("SELECT DriverId, StatusId, DepartureTime FROM Trips WHERE Id = ?", tripId);
            if (t.Rows.Count == 0) throw new InvalidOperationException("Поездка не найдена.");
            var r = t.Rows[0];
            if (I(r["StatusId"]) != StatusOpen) throw new InvalidOperationException("Поездка недоступна для бронирования.");
            if (I(r["DriverId"]) == passengerId) throw new InvalidOperationException("Водитель не может бронировать место в своей поездке.");
            if (Convert.ToDateTime(r["DepartureTime"]) < DateTime.Now) throw new InvalidOperationException("Эта поездка уже началась.");
            if (I(Scalar("SELECT COUNT(*) FROM Bookings WHERE TripId = ? AND PassengerId = ?", tripId, passengerId)) > 0)
                throw new InvalidOperationException("Вы уже забронировали эту поездку. Отмените бронь, чтобы изменить число мест.");
            if (seats < 1) throw new InvalidOperationException("Укажите хотя бы одно место.");
            int free = FreeSeats(tripId);
            if (seats > free) throw new InvalidOperationException("Недостаточно свободных мест. Осталось: " + free);
            Exec("INSERT INTO Bookings (TripId, PassengerId, SeatsCount, BookingDate) VALUES (?,?,?,?)", tripId, passengerId, seats, DateTime.Now);
        }

        public static void CancelBooking(int bookingId) { CancelBooking(bookingId, null); }

        public static void CancelBooking(int bookingId, UserInfo by)
        {
            if (by != null)
            {
                var t = Table("SELECT b.PassengerId, t.StatusId FROM Bookings AS b INNER JOIN Trips AS t ON b.TripId = t.Id WHERE b.Id = ?", bookingId);
                if (t.Rows.Count == 0) throw new InvalidOperationException("Бронь не найдена.");
                if (I(t.Rows[0]["PassengerId"]) != by.Id && !by.IsAdmin) throw new InvalidOperationException("Это не ваша бронь.");
                if (I(t.Rows[0]["StatusId"]) == StatusDone) throw new InvalidOperationException("Нельзя отменить бронь завершённой поездки.");
            }
            Exec("DELETE FROM Bookings WHERE Id = ?", bookingId);
        }

        // ===================== автомобили =====================
        public static DataTable CarsOf(int ownerId)
        {
            return Table("SELECT Id, OwnerId, Brand AS [Марка], Model AS [Модель], Color AS [Цвет], PlateNumber AS [Госномер], SeatsCount AS [Мест] " +
                         "FROM Cars WHERE OwnerId = ? ORDER BY Brand", ownerId);
        }

        public static DataTable CarLookup(int ownerId)
        {
            return Table("SELECT Id, Brand & ' ' & Model & ' ' & PlateNumber AS CarName FROM Cars WHERE OwnerId = ? ORDER BY Brand", ownerId);
        }

        public static void AddCar(int ownerId, string brand, string model, string color, string plate, int seats)
        {
            Exec("INSERT INTO Cars (OwnerId, Brand, Model, Color, PlateNumber, SeatsCount) VALUES (?,?,?,?,?,?)",
                ownerId, brand, model, color, plate, seats);
        }

        public static void DeleteCar(int carId, int ownerId)
        {
            Exec("UPDATE Trips SET CarId = ? WHERE CarId = ?", DBNull.Value, carId);
            Exec("DELETE FROM Cars WHERE Id = ? AND OwnerId = ?", carId, ownerId);
        }

        // ===================== отзывы =====================
        public static DataTable ReviewsAbout(int userId)
        {
            return Table("SELECT r.Id, a.FullName AS [Автор], r.Rating AS [Оценка], r.ReviewText AS [Текст], r.CreatedAt AS [Дата] " +
                         "FROM Reviews AS r INNER JOIN Users AS a ON r.AuthorId = a.Id WHERE r.TargetUserId = ? ORDER BY r.CreatedAt DESC", userId);
        }

        public static void RatingInfo(int userId, out double avg, out int count)
        {
            count = I(Scalar("SELECT COUNT(*) FROM Reviews WHERE TargetUserId = ?", userId));
            object a = Scalar("SELECT AVG(Rating) FROM Reviews WHERE TargetUserId = ?", userId);
            avg = (a == null || a == DBNull.Value) ? 0 : Convert.ToDouble(a);
        }

        static bool Participated(int tripId, int userId)
        {
            return I(Scalar("SELECT COUNT(*) FROM Trips WHERE Id = ? AND DriverId = ?", tripId, userId)) > 0
                || I(Scalar("SELECT COUNT(*) FROM Bookings WHERE TripId = ? AND PassengerId = ?", tripId, userId)) > 0;
        }

        public static void AddReview(int tripId, int authorId, int targetId, int rating, string text)
        {
            if (rating < 1 || rating > 5) throw new InvalidOperationException("Оценка должна быть от 1 до 5.");
            if (authorId == targetId) throw new InvalidOperationException("Нельзя оставить отзыв самому себе.");
            if (I(Scalar("SELECT StatusId FROM Trips WHERE Id = ?", tripId)) != StatusDone)
                throw new InvalidOperationException("Отзыв можно оставить только после завершения поездки.");
            if (!Participated(tripId, authorId) || !Participated(tripId, targetId))
                throw new InvalidOperationException("Отзыв можно оставить только участнику этой поездки.");
            if (I(Scalar("SELECT COUNT(*) FROM Reviews WHERE TripId = ? AND AuthorId = ? AND TargetUserId = ?", tripId, authorId, targetId)) > 0)
                throw new InvalidOperationException("Вы уже оставили отзыв по этой поездке.");
            Exec("INSERT INTO Reviews (TripId, AuthorId, TargetUserId, Rating, ReviewText, CreatedAt) VALUES (?,?,?,?,?,?)",
                tripId, authorId, targetId, rating, text, DateTime.Now);
        }

        // ===================== администратор =====================
        public static DataTable AllUsers()
        {
            return Table("SELECT u.Id, u.UserLogin AS [Логин], u.FullName AS [ФИО], u.Phone AS [Телефон], u.Email AS [Email], " +
                         "r.RoleName AS [Роль], u.RegisteredAt AS [Регистрация], u.IsBlocked AS [Заблокирован] " +
                         "FROM Users AS u INNER JOIN Roles AS r ON u.RoleId = r.Id ORDER BY u.Id");
        }

        public static void SetBlocked(int userId, bool blocked) { Exec("UPDATE Users SET IsBlocked = ? WHERE Id = ?", blocked, userId); }
        public static void SetRole(int userId, int roleId) { Exec("UPDATE Users SET RoleId = ? WHERE Id = ?", roleId, userId); }

        public static string Stats()
        {
            return "Пользователей: " + I(Scalar("SELECT COUNT(*) FROM Users")) +
                   "   Поездок: " + I(Scalar("SELECT COUNT(*) FROM Trips")) +
                   " (открытых: " + I(Scalar("SELECT COUNT(*) FROM Trips WHERE StatusId = 1")) + ")" +
                   "   Броней: " + I(Scalar("SELECT COUNT(*) FROM Bookings")) +
                   "   Отзывов: " + I(Scalar("SELECT COUNT(*) FROM Reviews")) +
                   "   Автомобилей: " + I(Scalar("SELECT COUNT(*) FROM Cars"));
        }
    }
}
