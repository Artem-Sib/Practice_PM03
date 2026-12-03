using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Poputchiki
{
    /// <summary>Небольшие помощники для построения интерфейса без дизайнера.</summary>
    public static class Ui
    {
        static readonly string[] Hidden =
            { "Id", "DriverId", "TripId", "StatusId", "OwnerId", "TargetUserId", "CarId", "FromCityId", "ToCityId", "RoleId" };

        public static DataGridView Grid()
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false, MultiSelect = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,
                BackgroundColor = SystemColors.Window
            };
        }

        public static void Bind(DataGridView g, DataTable t)
        {
            g.DataSource = t;
            foreach (DataGridViewColumn col in g.Columns)
            {
                if (Array.IndexOf(Hidden, col.Name) >= 0) { col.Visible = false; continue; }
                if (col.Name == "FullName") col.HeaderText = "ФИО";
                else if (col.Name == "Phone") col.HeaderText = "Телефон";
                Type vt = col.ValueType;
                if (vt == typeof(DateTime)) col.DefaultCellStyle.Format = "dd.MM.yyyy HH:mm";
                else if (vt == typeof(decimal)) col.DefaultCellStyle.Format = "N2";
                else if (vt == typeof(double)) col.DefaultCellStyle.Format = "N1";
            }
        }

        /// <summary>Значение целочисленного столбца выбранной строки (или -1).</summary>
        public static int SelectedId(DataGridView g, string col = "Id")
        {
            if (g.CurrentRow == null) return -1;
            object v = g.CurrentRow.Cells[col].Value;
            return (v == null || v == DBNull.Value) ? -1 : Convert.ToInt32(v);
        }

        public static ComboBox Combo(int width)
        {
            return new ComboBox { Width = width, DropDownStyle = ComboBoxStyle.DropDownList };
        }

        public static void BindCombo(ComboBox cb, DataTable t, string display)
        {
            cb.DataSource = t; cb.DisplayMember = display; cb.ValueMember = "Id";
        }

        public static NumericUpDown Num(int width, decimal min, decimal max, decimal val, int decimals = 0)
        {
            return new NumericUpDown { Width = width, Minimum = min, Maximum = max, Value = val, DecimalPlaces = decimals };
        }

        public static FlowLayoutPanel Row(int height, DockStyle dock = DockStyle.Bottom)
        {
            return new FlowLayoutPanel { Dock = dock, Height = height, Padding = new Padding(6), WrapContents = true };
        }

        public static void Add(FlowLayoutPanel p, string label, Control c)
        {
            p.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(6, 6, 0, 0) });
            p.Controls.Add(c);
        }

        public static Button Btn(string text) { return new Button { Text = text, AutoSize = true }; }

        public static void Warn(string text) { MessageBox.Show(text, "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        public static void Info(string text) { MessageBox.Show(text, "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        public static bool Confirm(string text) { return MessageBox.Show(text, "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes; }

        public static void Run(Action a)
        {
            try { a(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
