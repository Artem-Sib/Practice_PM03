using System;
using System.Windows.Forms;

namespace Poputchiki
{
    /// <summary>Версия 1: простое приложение без входа. Поездки, брони, участники.</summary>
    public class MainForm : Form
    {
        readonly DataGridView gridTrips = Ui.Grid();
        readonly DataGridView gridBookings = Ui.Grid();
        readonly DataGridView gridPersons = Ui.Grid();

        readonly TextBox txtFrom = new TextBox { Width = 150 };
        readonly TextBox txtTo = new TextBox { Width = 150 };

        readonly ComboBox cbDriver = Ui.Combo(150);
        readonly ComboBox cbFrom = Ui.Combo(120);
        readonly ComboBox cbTo = Ui.Combo(120);
        readonly DateTimePicker dtp = new DateTimePicker
        {
            Width = 140, Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd.MM.yyyy HH:mm", Value = DateTime.Now.AddDays(1)
        };
        readonly NumericUpDown numSeats = Ui.Num(50, 1, 8, 3);
        readonly NumericUpDown numPrice = Ui.Num(80, 0, 1000000, 0);
        readonly TextBox txtNote = new TextBox { Width = 160 };

        readonly ComboBox cbPassenger = Ui.Combo(150);
        readonly NumericUpDown numBook = Ui.Num(50, 1, 8, 1);

        readonly TextBox txtPerson = new TextBox { Width = 180 };
        readonly TextBox txtPhone = new TextBox { Width = 130 };
        readonly TextBox txtCity = new TextBox { Width = 150 };

        public MainForm()
        {
            Text = "Сервис поиска попутчиков — версия 1 (базовая)";
            Width = 1100; Height = 680; StartPosition = FormStartPosition.CenterScreen;

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(BuildTripsTab());
            tabs.TabPages.Add(BuildBookingsTab());
            tabs.TabPages.Add(BuildPersonsTab());
            Controls.Add(tabs);

            Load += (s, e) => Ui.Run(ReloadAll);
        }

        TabPage BuildTripsTab()
        {
            var page = new TabPage("Поездки");

            var top = Ui.Row(40, DockStyle.Top);
            Ui.Add(top, "Откуда:", txtFrom);
            Ui.Add(top, "Куда:", txtTo);
            var bReset = Ui.Btn("Сбросить");
            top.Controls.Add(bReset);

            var add = Ui.Row(75);
            Ui.Add(add, "Водитель:", cbDriver);
            Ui.Add(add, "Откуда:", cbFrom);
            Ui.Add(add, "Куда:", cbTo);
            Ui.Add(add, "Отправление:", dtp);
            Ui.Add(add, "Мест:", numSeats);
            Ui.Add(add, "Цена, ₽:", numPrice);
            Ui.Add(add, "Комментарий:", txtNote);
            var bAdd = Ui.Btn("Добавить поездку");
            var bDel = Ui.Btn("Удалить поездку");
            add.Controls.Add(bAdd);
            add.Controls.Add(bDel);

            var book = Ui.Row(40);
            Ui.Add(book, "Пассажир:", cbPassenger);
            Ui.Add(book, "Мест:", numBook);
            var bBook = Ui.Btn("Забронировать выбранную поездку");
            book.Controls.Add(bBook);

            page.Controls.Add(gridTrips);
            page.Controls.Add(top);
            page.Controls.Add(add);
            page.Controls.Add(book);

            txtFrom.TextChanged += (s, e) => Ui.Run(ReloadTrips);
            txtTo.TextChanged += (s, e) => Ui.Run(ReloadTrips);
            bReset.Click += (s, e) => { txtFrom.Text = ""; txtTo.Text = ""; };

            bAdd.Click += (s, e) => Ui.Run(() =>
            {
                if (cbDriver.SelectedValue == null || cbFrom.SelectedValue == null || cbTo.SelectedValue == null)
                { Ui.Warn("Выберите водителя и города."); return; }
                if (Convert.ToInt32(cbFrom.SelectedValue) == Convert.ToInt32(cbTo.SelectedValue))
                { Ui.Warn("Город отправления и город назначения совпадают."); return; }
                if (dtp.Value < DateTime.Now)
                { Ui.Warn("Время отправления уже прошло."); return; }
                Db.AddTrip(Convert.ToInt32(cbDriver.SelectedValue), Convert.ToInt32(cbFrom.SelectedValue),
                    Convert.ToInt32(cbTo.SelectedValue), dtp.Value, (int)numSeats.Value, numPrice.Value, txtNote.Text.Trim());
                ReloadTrips();
            });

            bDel.Click += (s, e) => Ui.Run(() =>
            {
                int id = Ui.SelectedId(gridTrips);
                if (id < 0) { Ui.Warn("Выберите поездку в таблице."); return; }
                if (!Ui.Confirm("Удалить поездку вместе с бронями?")) return;
                Db.DeleteTrip(id);
                ReloadTrips(); ReloadBookings();
            });

            bBook.Click += (s, e) => Ui.Run(() =>
            {
                int id = Ui.SelectedId(gridTrips);
                if (id < 0) { Ui.Warn("Выберите поездку в таблице."); return; }
                if (cbPassenger.SelectedValue == null) { Ui.Warn("Выберите пассажира."); return; }
                Db.Book(id, Convert.ToInt32(cbPassenger.SelectedValue), (int)numBook.Value);
                ReloadTrips(); ReloadBookings();
                Ui.Info("Место забронировано.");
            });

            return page;
        }

        TabPage BuildBookingsTab()
        {
            var page = new TabPage("Бронирования");
            var bottom = Ui.Row(45);
            var bCancel = Ui.Btn("Отменить выбранную бронь");
            bottom.Controls.Add(bCancel);
            page.Controls.Add(gridBookings);
            page.Controls.Add(bottom);

            bCancel.Click += (s, e) => Ui.Run(() =>
            {
                int id = Ui.SelectedId(gridBookings);
                if (id < 0) { Ui.Warn("Выберите бронь в таблице."); return; }
                Db.CancelBooking(id);
                ReloadBookings(); ReloadTrips();
            });
            return page;
        }

        TabPage BuildPersonsTab()
        {
            var page = new TabPage("Участники и города");
            var bottom = Ui.Row(80);
            Ui.Add(bottom, "ФИО:", txtPerson);
            Ui.Add(bottom, "Телефон:", txtPhone);
            var bPerson = Ui.Btn("Добавить участника");
            bottom.Controls.Add(bPerson);
            Ui.Add(bottom, "Новый город:", txtCity);
            var bCity = Ui.Btn("Добавить город");
            bottom.Controls.Add(bCity);

            page.Controls.Add(gridPersons);
            page.Controls.Add(bottom);

            bPerson.Click += (s, e) => Ui.Run(() =>
            {
                if (txtPerson.Text.Trim() == "") { Ui.Warn("Введите ФИО."); return; }
                Db.AddGuest(txtPerson.Text.Trim(), txtPhone.Text.Trim());
                txtPerson.Text = ""; txtPhone.Text = "";
                ReloadLookups(); ReloadPersons();
            });
            bCity.Click += (s, e) => Ui.Run(() =>
            {
                if (txtCity.Text.Trim() == "") { Ui.Warn("Введите название города."); return; }
                Db.AddCity(txtCity.Text.Trim());
                txtCity.Text = "";
                ReloadLookups();
            });
            return page;
        }

        void ReloadAll() { ReloadLookups(); ReloadTrips(); ReloadBookings(); ReloadPersons(); }

        void ReloadLookups()
        {
            // для каждого ComboBox — отдельная таблица, чтобы выбор не синхронизировался
            Ui.BindCombo(cbDriver, Db.UsersBasic(), "FullName");
            Ui.BindCombo(cbPassenger, Db.UsersBasic(), "FullName");
            Ui.BindCombo(cbFrom, Db.Cities(), "CityName");
            Ui.BindCombo(cbTo, Db.Cities(), "CityName");
        }

        void ReloadTrips() { Ui.Bind(gridTrips, Db.TripsBasic(txtFrom.Text.Trim(), txtTo.Text.Trim())); }
        void ReloadBookings() { Ui.Bind(gridBookings, Db.Bookings()); }
        void ReloadPersons() { Ui.Bind(gridPersons, Db.UsersBasic()); }
    }
}
