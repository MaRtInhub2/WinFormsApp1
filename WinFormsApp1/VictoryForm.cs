using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace WinFormsApp1
{
    public partial class VictoryForm : Form
    {
        private Label lblTitle;
        private Label lblMoves;
        private Label lblName;
        private TextBox txtName;
        private Button btnOk;
        private Button btnCancel;

        public string PlayerName { get; private set; }

        public VictoryForm(string levelName, int moves)
        {
            InitializeComponentSafe();

            this.Text = "Победа!";
            this.Size = new Size(420, 260);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.DoubleBuffered = true;

            // загрузка фонового изображения
            try
            {
                string bgPath = Path.Combine(Application.StartupPath, "Sprites", "win_bg.png");
                if (File.Exists(bgPath))
                {
                    this.BackgroundImage = Image.FromFile(bgPath);
                    this.BackgroundImageLayout = ImageLayout.Stretch;
                }
            }
            catch { }

            lblTitle = new Label
            {
                Text = "УРОВЕНЬ ПРОЙДЕН!",
                Font = new Font("Arial", 14, FontStyle.Bold),
                AutoSize = true,
                BackColor = Color.FromArgb(200, Color.Beige),
                Location = new Point(20, 20)
            };

            lblMoves = new Label
            {
                Text = $"Уровень: {levelName}    Ходов: {moves}",
                Font = new Font("Arial", 11, FontStyle.Regular),
                AutoSize = true,
                BackColor = Color.FromArgb(200, Color.Beige),
                Location = new Point(20, 60)
            };

            lblName = new Label
            {
                Text = "Введите ваше имя:",
                Font = new Font("Arial", 11),
                AutoSize = true,
                BackColor = Color.FromArgb(200, Color.Beige),
                Location = new Point(20, 100)
            };

            txtName = new TextBox
            {
                Font = new Font("Arial", 11),
                Location = new Point(20, 130),
                Width = 360
            };

            btnOk = new Button
            {
                Text = "Сохранить",
                Font = new Font("Arial", 10, FontStyle.Bold),
                Size = new Size(120, 35),
                Location = new Point(80, 180),
                DialogResult = DialogResult.OK
            };
            btnOk.Click += BtnOk_Click;

            btnCancel = new Button
            {
                Text = "Пропустить",
                Font = new Font("Arial", 10),
                Size = new Size(120, 35),
                Location = new Point(220, 180),
                DialogResult = DialogResult.Cancel
            };

            this.Controls.Add(lblTitle);
            this.Controls.Add(lblMoves);
            this.Controls.Add(lblName);
            this.Controls.Add(txtName);
            this.Controls.Add(btnOk);
            this.Controls.Add(btnCancel);

            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;
        }

        // безопасная заглушка, чтобы partial не требовал Designer-файла
        private void InitializeComponentSafe() { }

        private void BtnOk_Click(object sender, EventArgs e)
        {
            PlayerName = txtName.Text;

            if (string.IsNullOrWhiteSpace(PlayerName))
                PlayerName = "Неизвестный";

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
