using System;
using System.Data;
using System.Windows.Forms;

namespace Poputchiki
{
    /// <summary>Версия 2: вход и регистрация, роли, личный кабинет, авто, отзывы, админ-панель.</summary>
    public class MainForm : Form
    {
        readonly UserInfo me;
        public bool LoggedOut { get; private set; }

        readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill };
        readonly Label lblWho = new Label { AutoSize = true, Margin = new Padding(6, 8, 20, 0) };

        // --- 1. Поиск поездок ---
        readonly DataGridView gridTrips = Ui.Grid();
        readonly TextBox txtFrom = new TextBox { Width = 110 };
        readonly TextBox txtTo = new TextBox { Width = 110 };
        readonly DateTimePicker dtpFrom = new DateTimePicker { Width = 110, Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };
        readonly NumericUpDown numMax = Ui.Num(80, 0, 1000000, 0);
        readonly CheckBox chkFree = new CheckBox { Text = "Только со свободными местами", AutoSize = true, Checked = true, Margin = new Padding(10, 6, 0, 0) };
        readonly NumericUpDown numBookSeats = Ui.Num(50, 1, 8, 1);

        // --- 2. Мои поездки (я водитель) ---
        readonly DataGridView gridMyTrips = Ui.Grid();
        readonly DataGridView gridPassengers = Ui.Grid();
        readonly ComboBox cbCar = Ui.Combo(200);
        readonly ComboBox cbFrom = Ui.Combo(120);
        readonly ComboBox cbTo = Ui.Combo(120);
        readonly DateTimePicker dtpTrip = new DateTimePicker { Width = 140, Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy HH:mm", Value = DateTime.Now.AddDays(1) };
        readonly NumericUpDown numSeats = Ui.Num(50, 1, 8, 3);
        readonly NumericUpDown numPrice = Ui.Num(80, 0, 1000000, 0);
        readonly TextBox txtNote = new TextBox { Width = 200 };

        // --- 3. Мои бронирования ---
        readonly DataGridView gridMyBookings = Ui.Grid();

        // --- 4. Мои авто ---
        readonly DataGridView gridMyCars = Ui.Grid();
        readonly TextBox txtBrand = new TextBox { Width = 100 };
        readonly TextBox txtModel = new TextBox { Width = 100 };
        readonly TextBox txtColor = new TextBox { Width = 80 };
        readonly TextBox txtPlate = new TextBox { Width = 90 };
        readonly NumericUpDown numCarSeats = Ui.Num(50, 1, 8, 4);

        // --- 5. Профиль ---
        readonly DataGridView gridReviews = Ui.Grid();
        readonly Label lblRating = new Label { Dock = DockStyle.Top, Height = 28, Padding = new Padding(8, 6, 0, 0) };
        readonly TextBox txtName = new TextBox { Width = 200 };
        readonly TextBox txtPhone = new TextBox { Width = 130 };
        readonly TextBox txtEmail = new TextBox { Width = 170 };
        readonly TextBox txtOld = new TextBox { Width = 110, UseSystemPasswordChar = true };
        readonly TextBox txtNew = new TextBox { Width = 110, UseSystemPasswordChar = true };
        readonly TextBox txtNew2 = new TextBox { Width = 110, UseSystemPasswordChar = true };

        // --- админ ---
        readonly DataGridView gridUsers = Ui.Grid();
        readonly DataGridView gridAllTrips = Ui.Grid();
        readonly Label lblStats = new Label { Dock = DockStyle.Top, Height = 28, Padding = new Padding(8, 6, 0, 0) };

        public MainForm(UserInfo user)
        {
            me = user;
            Width = 1200; Height = 720; StartPosition = FormStartPosition.CenterScreen;

            tabs.TabPages.Add(BuildSearchTab());
            if (me.RoleId != 3) // Если не Пассажир (то есть Водитель или Админ) — показываем вкладку создания поездок
                tabs.TabPages.Add(BuildMyTripsTab());
            tabs.TabPages.Add(BuildMyBookingsTab());
            if (me.RoleId != 3) // Если не Пассажир — показываем вкладку добавления авто
                tabs.TabPages.Add(BuildCarsTab());
            tabs.TabPages.Add(BuildProfileTab());
            if (me.IsAdmin)
            {
                tabs.TabPages.Add(BuildAdminUsersTab());
                tabs.TabPages.Add(BuildAdminTripsTab());
            }


            var topBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(4) };
            var bLogout = Ui.Btn("Выйти из аккаунта");
            topBar.Controls.Add(lblWho);
            topBar.Controls.Add(bLogout);
            Controls.Add(tabs);
            Controls.Add(topBar);

            bLogout.Click += (s, e) => { LoggedOut = true; Close(); };
            tabs.SelectedIndexChanged += (s, e) => Ui.Run(ReloadGrids);
            Load += (s, e) => Ui.Run(ReloadAll);
            ShowWho();
        }

        void ShowWho()
        {
            Text = "Сервис поиска попутчиков — версия 2";
            string roleName = me.IsAdmin ? "администратор" : (me.RoleId == 3 ? "пассажир" : "водитель");
            lblWho.Text = "Вы вошли как: " + me.FullName + " (" + roleName + ")";
        }


        // ====================================================================
        // 1. ПОИСК ПОЕЗДОК
        // ====================================================================
        TabPage BuildSearchTab()
        {
            var page = new TabPage("Поиск поездок");

            var top = Ui.Row(75, DockStyle.Top);
            Ui.Add(top, "Откуда:", txtFrom);
            Ui.Add(top, "Куда:", txtTo);
            Ui.Add(top, "Не раньше:", dtpFrom);
            Ui.Add(top, "Цена до, ₽ (0 — без лимита):", numMax);
            top.Controls.Add(chkFree);
            var bFind = Ui.Btn("Найти");
            var bReset = Ui.Btn("Сбросить");
            top.Controls.Add(bFind);
            top.Controls.Add(bReset);

            var bottom = Ui.Row(45);
            Ui.Add(bottom, "Мест для брони:", numBookSeats);
            var bBook = Ui.Btn("Забронировать выбранную поездку");
            bottom.Controls.Add(bBook);

            page.Controls.Add(gridTrips);
            page.Controls.Add(top);
            page.Controls.Add(bottom);

            txtFrom.TextChanged += (s, e) => Ui.Run(ReloadTrips);
            txtTo.TextChanged += (s, e) => Ui.Run(ReloadTrips);
            chkFree.CheckedChanged += (s, e) => Ui.Run(ReloadTrips);
            bFind.Click += (s, e) => Ui.Run(ReloadTrips);
            bReset.Click += (s, e) =>
            {
                txtFrom.Text = ""; txtTo.Text = ""; dtpFrom.Checked = false; numMax.Value = 0; chkFree.Checked = true;
                Ui.Run(ReloadTrips);
            };

            bBook.Click += (s, e) => Ui.Run(() =>
            {
                int id = Ui.SelectedId(gridTrips);
                if (id < 0) { Ui.Warn("Выберите поездку в таблице."); return; }
                Db.Book(id, me.Id, (int)numBookSeats.Value);
                ReloadTrips(); ReloadMyBookings();
                Ui.Info("Место забронировано. Список броней — на вкладке «Мои бронирования».");
            });
            return page;
        }

        // ====================================================================
        // 2. МОИ ПОЕЗДКИ (ВОДИТЕЛЬ)
        // ====================================================================
        TabPage BuildMyTripsTab()
        {
            var page = new TabPage("Мои поездки (я водитель)");

            var p1 = Ui.Row(45);
            Ui.Add(p1, "Авто:", cbCar);
            Ui.Add(p1, "Откуда:", cbFrom);
            Ui.Add(p1, "Куда:", cbTo);
            Ui.Add(p1, "Отправление:", dtpTrip);

            var p2 = Ui.Row(80);
            Ui.Add(p2, "Мест:", numSeats);
            Ui.Add(p2, "Цена, ₽:", numPrice);
            Ui.Add(p2, "Комментарий:", txtNote);
            var bAdd = Ui.Btn("Добавить поездку");
            var bSave = Ui.Btn("Сохранить изменения");
            var bDone = Ui.Btn("Завершить");
            var bCancel = Ui.Btn("Отменить поездку");
            var bDel = Ui.Btn("Удалить");
            p2.Controls.AddRange(new Control[] { bAdd, bSave, bDone, bCancel, bDel });

            var gb = new GroupBox { Text = "Пассажиры выбранной поездки", Dock = DockStyle.Bottom, Height = 140 };
            gb.Controls.Add(gridPassengers);

            page.Controls.Add(gridMyTrips);
            page.Controls.Add(gb);
            page.Controls.Add(p1);
            page.Controls.Add(p2);

            gridMyTrips.SelectionChanged += (s, e) => FillTripFields();

            bAdd.Click += (s, e) => Ui.Run(() =>
            {
                if (!ReadTripForm()) return;
                if (dtpTrip.Value < DateTime.Now) { Ui.Warn("Время отправления уже прошло."); return; }
                Db.AddTrip(me.Id, SelectedCar(), Convert.ToInt32(cbFrom.SelectedValue), Convert.ToInt32(cbTo.SelectedValue),
                    dtpTrip.Value, (int)numSeats.Value, numPrice.Value, txtNote.Text.Trim());
                ReloadMyTrips(); ReloadTrips();
            });

            bSave.Click += (s, e) => Ui.Run(() =>
            {
                int id = Ui.SelectedId(gridMyTrips);
                if (id < 0) { Ui.Warn("Выберите поездку в таблице."); return; }
                if (!ReadTripForm()) return;
                Db.UpdateTrip(id, me, SelectedCar(), Convert.ToInt32(cbFrom.SelectedValue), Convert.ToInt32(cbTo.SelectedValue),
                    dtpTrip.Value, (int)numSeats.Value, numPrice.Value, txtNote.Text.Trim());
                ReloadMyTrips(); ReloadTrips();
            });

            bDone.Click += (s, e) => Ui.Run(() => ChangeStatus(Db.StatusDone, "Отметить поездку как завершённую?"));
            bCancel.Click += (s, e) => Ui.Run(() => ChangeStatus(Db.StatusCancelled, "Отменить поездку?"));

            bDel.Click += (s, e) => Ui.Run(() =>
            {
                int id = Ui.SelectedId(gridMyTrips);
                if (id < 0) { Ui.Warn("Выберите поездку в таблице."); return; }
                if (!Ui.Confirm("Удалить поездку вместе с бронями и отзывами?")) return;
                Db.DeleteTrip(id, me);
                ReloadMyTrips(); ReloadTrips(); ReloadMyBookings();
            });
            return page;
        }

        void ChangeStatus(int status, string question)
        {
            int id = Ui.SelectedId(gridMyTrips);
            if (id < 0) { Ui.Warn("Выберите поездку в таблице."); return; }
            if (!Ui.Confirm(question)) return;
            Db.SetTripStatus(id, status, me);
            ReloadMyTrips(); ReloadTrips(); ReloadMyBookings();
        }

        bool ReadTripForm()
        {
            if (cbFrom.SelectedValue == null || cbTo.SelectedValue == null) { Ui.Warn("Выберите города."); return false; }
            if (Convert.ToInt32(cbFrom.SelectedValue) == Convert.ToInt32(cbTo.SelectedValue))
            { Ui.Warn("Город отправления и город назначения совпадают."); return false; }
            return true;
        }

        object SelectedCar()
        {
            object v = cbCar.SelectedValue;
            return (v == null || v == DBNull.Value) ? (object)DBNull.Value : v;
        }

        void FillTripFields()
        {
            try
            {
                var row = gridMyTrips.CurrentRow;
                if (row == null) { gridPassengers.DataSource = null; return; }
                var c = row.Cells;
                cbFrom.SelectedValue = Convert.ToInt32(c["FromCityId"].Value);
                cbTo.SelectedValue = Convert.ToInt32(c["ToCityId"].Value);
                object car = c["CarId"].Value;
                if (car == null || car == DBNull.Value) cbCar.SelectedIndex = 0;
                else cbCar.SelectedValue = Convert.ToInt32(car);
                dtpTrip.Value = Convert.ToDateTime(c["Отправление"].Value);
                numSeats.Value = Math.Min(8, Math.Max(1, Convert.ToInt32(c["Мест всего"].Value)));
                object price = c["Цена"].Value;
                numPrice.Value = (price == null || price == DBNull.Value) ? 0 : Convert.ToDecimal(price);
                txtNote.Text = (c["Комментарий"].Value as string) ?? "";
                Ui.Bind(gridPassengers, Db.PassengersOfTrip(Convert.ToInt32(c["Id"].Value)));
            }
            catch (Exception) { /* строка могла обновиться — игнорируем */ }
        }

        // ====================================================================
        // 3. МОИ БРОНИРОВАНИЯ
        // ====================================================================
        TabPage BuildMyBookingsTab()
        {
            var page = new TabPage("Мои бронирования");
            var bottom = Ui.Row(45);
            var bCancel = Ui.Btn("Отменить бронь");
            var bReview = Ui.Btn("Оставить отзыв водителю");
            bottom.Controls.Add(bCancel);
            bottom.Controls.Add(bReview);
            page.Controls.Add(gridMyBookings);
            page.Controls.Add(bottom);

            bCancel.Click += (s, e) => Ui.Run(() =>
            {
                int id = Ui.SelectedId(gridMyBookings);
                if (id < 0) { Ui.Warn("Выберите бронь в таблице."); return; }
                if (!Ui.Confirm("Отменить бронь?")) return;
                Db.CancelBooking(id, me);
                ReloadMyBookings(); ReloadTrips();
            });

            bReview.Click += (s, e) => Ui.Run(() =>
            {
                int tripId = Ui.SelectedId(gridMyBookings, "TripId");
                if (tripId < 0) { Ui.Warn("Выберите бронь в таблице."); return; }
                if (Ui.SelectedId(gridMyBookings, "StatusId") != Db.StatusDone)
                { Ui.Warn("Отзыв можно оставить только о завершённой поездке."); return; }
                int driverId = Ui.SelectedId(gridMyBookings, "DriverId");
                using (var f = new ReviewForm())
                {
                    if (f.ShowDialog(this) != DialogResult.OK) return;
                    Db.AddReview(tripId, me.Id, driverId, f.Rating, f.ReviewText);
                }
                Ui.Info("Спасибо за отзыв!");
            });
            return page;
        }

        // ====================================================================
        // 4. МОИ АВТО
        // ====================================================================
        TabPage BuildCarsTab()
        {
            var page = new TabPage("Мои авто");
            var bottom = Ui.Row(80);
            Ui.Add(bottom, "Марка:", txtBrand);
            Ui.Add(bottom, "Модель:", txtModel);
            Ui.Add(bottom, "Цвет:", txtColor);
            Ui.Add(bottom, "Госномер:", txtPlate);
            Ui.Add(bottom, "Мест:", numCarSeats);
            var bAdd = Ui.Btn("Добавить авто");
            var bDel = Ui.Btn("Удалить выбранное");
            bottom.Controls.Add(bAdd);
            bottom.Controls.Add(bDel);
            page.Controls.Add(gridMyCars);
            page.Controls.Add(bottom);

            bAdd.Click += (s, e) => Ui.Run(() =>
            {
                if (txtBrand.Text.Trim() == "") { Ui.Warn("Укажите марку автомобиля."); return; }
                Db.AddCar(me.Id, txtBrand.Text.Trim(), txtModel.Text.Trim(), txtColor.Text.Trim(), txtPlate.Text.Trim(), (int)numCarSeats.Value);
                txtBrand.Text = ""; txtModel.Text = ""; txtColor.Text = ""; txtPlate.Text = "";
                ReloadMyCars(); ReloadLookups();
            });

            bDel.Click += (s, e) => Ui.Run(() =>
            {
                int id = Ui.SelectedId(gridMyCars);
                if (id < 0) { Ui.Warn("Выберите автомобиль в таблице."); return; }
                if (!Ui.Confirm("Удалить автомобиль? В ваших поездках он будет снят.")) return;
                Db.DeleteCar(id, me.Id);
                ReloadMyCars(); ReloadLookups(); ReloadMyTrips();
            });
            return page;
        }

        // ====================================================================
        // 5. ПРОФИЛЬ
        // ====================================================================
        TabPage BuildProfileTab()
        {
            var page = new TabPage("Профиль и отзывы");

            var pData = Ui.Row(45, DockStyle.Top);
            Ui.Add(pData, "ФИО:", txtName);
            Ui.Add(pData, "Телефон:", txtPhone);
            Ui.Add(pData, "Email:", txtEmail);
            var bSave = Ui.Btn("Сохранить профиль");
            pData.Controls.Add(bSave);

            var pPass = Ui.Row(45, DockStyle.Top);
            Ui.Add(pPass, "Старый пароль:", txtOld);
            Ui.Add(pPass, "Новый:", txtNew);
            Ui.Add(pPass, "Ещё раз:", txtNew2);
            var bPass = Ui.Btn("Сменить пароль");
            pPass.Controls.Add(bPass);

            page.Controls.Add(gridReviews);
            page.Controls.Add(lblRating);
            page.Controls.Add(pPass);
            page.Controls.Add(pData);

            txtName.Text = me.FullName; txtPhone.Text = me.Phone; txtEmail.Text = me.Email;

            bSave.Click += (s, e) => Ui.Run(() =>
            {
                string name = txtName.Text.Trim();
                if (name.Length < 3) { Ui.Warn("Введите ФИО."); return; }
                if (txtEmail.Text.Trim().Length > 0 &&
                    !System.Text.RegularExpressions.Regex.IsMatch(txtEmail.Text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                { Ui.Warn("Некорректный email."); return; }
                Db.UpdateProfile(me.Id, name, txtPhone.Text.Trim(), txtEmail.Text.Trim());
                me.FullName = name; me.Phone = txtPhone.Text.Trim(); me.Email = txtEmail.Text.Trim();
                ShowWho();
                Ui.Info("Профиль сохранён.");
            });

            bPass.Click += (s, e) => Ui.Run(() =>
            {
                if (txtNew.Text.Length < 6) { Ui.Warn("Новый пароль должен быть не короче 6 символов."); return; }
                if (txtNew.Text != txtNew2.Text) { Ui.Warn("Новые пароли не совпадают."); return; }
                Db.ChangePassword(me.Id, txtOld.Text, txtNew.Text);
                txtOld.Text = ""; txtNew.Text = ""; txtNew2.Text = "";
                Ui.Info("Пароль изменён.");
            });
            return page;
        }

        // ====================================================================
        // АДМИНИСТРАТОР
        // ====================================================================
        TabPage BuildAdminUsersTab()
        {
            var page = new TabPage("Админ: пользователи");
            var bottom = Ui.Row(45);
            var bBlock = Ui.Btn("Заблокировать");
            var bUnblock = Ui.Btn("Разблокировать");
            var bMakeAdmin = Ui.Btn("Сделать администратором");
            var bMakeUser = Ui.Btn("Сделать обычным пользователем");
            bottom.Controls.AddRange(new Control[] { bBlock, bUnblock, bMakeAdmin, bMakeUser });
            page.Controls.Add(gridUsers);
            page.Controls.Add(lblStats);
            page.Controls.Add(bottom);

            Action<Action<int>> withUser = act => Ui.Run(() =>
            {
                int id = Ui.SelectedId(gridUsers);
                if (id < 0) { Ui.Warn("Выберите пользователя."); return; }
                if (id == me.Id) { Ui.Warn("Нельзя менять собственную учётную запись."); return; }
                act(id);
                ReloadAdmin();
            });

            bBlock.Click += (s, e) => withUser(id => Db.SetBlocked(id, true));
            bUnblock.Click += (s, e) => withUser(id => Db.SetBlocked(id, false));
            bMakeAdmin.Click += (s, e) => withUser(id => Db.SetRole(id, Db.RoleAdmin));
            bMakeUser.Click += (s, e) => withUser(id => Db.SetRole(id, Db.RoleUser));
            return page;
        }

        TabPage BuildAdminTripsTab()
        {
            var page = new TabPage("Админ: все поездки");
            var bottom = Ui.Row(45);
            var bCancel = Ui.Btn("Отменить поездку");
            var bDel = Ui.Btn("Удалить поездку");
            bottom.Controls.Add(bCancel);
            bottom.Controls.Add(bDel);
            page.Controls.Add(gridAllTrips);
            page.Controls.Add(bottom);

            bCancel.Click += (s, e) => Ui.Run(() =>
            {
                int id = Ui.SelectedId(gridAllTrips);
                if (id < 0) { Ui.Warn("Выберите поездку."); return; }
                if (!Ui.Confirm("Отменить выбранную поездку?")) return;
                Db.SetTripStatus(id, Db.StatusCancelled, me);
                ReloadAdmin();
            });
            bDel.Click += (s, e) => Ui.Run(() =>
            {
                int id = Ui.SelectedId(gridAllTrips);
                if (id < 0) { Ui.Warn("Выберите поездку."); return; }
                if (!Ui.Confirm("Удалить поездку вместе с бронями и отзывами?")) return;
                Db.DeleteTrip(id, me);
                ReloadAdmin();
            });
            return page;
        }

        // ====================================================================
        // ЗАГРУЗКА ДАННЫХ
        // ====================================================================
        void ReloadAll() { ReloadLookups(); ReloadGrids(); }

        void ReloadGrids()
        {
            ReloadTrips(); ReloadMyTrips(); ReloadMyBookings(); ReloadMyCars(); ReloadProfile();
            if (me.IsAdmin) ReloadAdmin();
        }

        void ReloadLookups()
        {
            Ui.BindCombo(cbFrom, Db.Cities(), "CityName");
            Ui.BindCombo(cbTo, Db.Cities(), "CityName");

            DataTable cars = Db.CarLookup(me.Id);
            DataRow none = cars.NewRow();
            none["Id"] = DBNull.Value;
            none["CarName"] = "(без автомобиля)";
            cars.Rows.InsertAt(none, 0);
            Ui.BindCombo(cbCar, cars, "CarName");
        }

        void ReloadTrips()
        {
            DateTime? from = dtpFrom.Checked ? (DateTime?)dtpFrom.Value.Date : null;
            decimal? max = numMax.Value > 0 ? (decimal?)numMax.Value : null;
            Ui.Bind(gridTrips, Db.Trips(txtFrom.Text.Trim(), txtTo.Text.Trim(), from, max, chkFree.Checked, true));
        }

        void ReloadMyTrips() { Ui.Bind(gridMyTrips, Db.TripsOfDriver(me.Id)); FillTripFields(); }
        void ReloadMyBookings() { Ui.Bind(gridMyBookings, Db.BookingsOfPassenger(me.Id)); }
        void ReloadMyCars() { Ui.Bind(gridMyCars, Db.CarsOf(me.Id)); }

        void ReloadProfile()
        {
            double avg; int count;
            Db.RatingInfo(me.Id, out avg, out count);
            lblRating.Text = count == 0
                ? "Отзывов о вас пока нет."
                : "Ваш рейтинг: " + avg.ToString("0.0") + " из 5 (отзывов: " + count + ")";
            Ui.Bind(gridReviews, Db.ReviewsAbout(me.Id));
        }

        void ReloadAdmin()
        {
            Ui.Bind(gridUsers, Db.AllUsers());
            Ui.Bind(gridAllTrips, Db.TripsAll());
            lblStats.Text = Db.Stats();
        }
    }
}
