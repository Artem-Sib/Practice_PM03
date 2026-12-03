using System;
using System.Drawing;
using System.Windows.Forms;

namespace Poputchiki
{
    public class ReviewForm : Form
    {
        readonly NumericUpDown numRating = Ui.Num(60, 1, 5, 5);
        readonly TextBox txtText = new TextBox { Multiline = true, Width = 300, Height = 80, MaxLength = 250 };
        public int Rating { get { return (int)numRating.Value; } }
        public string ReviewText { get { return txtText.Text.Trim(); } }

        public ReviewForm()
        {
            Text = "Отзыв о водителе";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(340, 230);

            Controls.Add(new Label { Text = "Оценка (1–5):", AutoSize = true, Left = 20, Top = 20 });
            numRating.Left = 120; numRating.Top = 17;
            Controls.Add(numRating);
            Controls.Add(new Label { Text = "Комментарий:", AutoSize = true, Left = 20, Top = 55 });
            txtText.Left = 20; txtText.Top = 75;
            Controls.Add(txtText);

            var bOk = new Button { Text = "Отправить", Left = 20, Top = 175, Width = 120, DialogResult = DialogResult.OK };
            var bCancel = new Button { Text = "Отмена", Left = 160, Top = 175, Width = 100, DialogResult = DialogResult.Cancel };
            AcceptButton = bOk; CancelButton = bCancel;
            Controls.Add(bOk); Controls.Add(bCancel);
        }
    }
}
