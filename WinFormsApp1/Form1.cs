using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace WinFormsApp1
{
    public partial class Form1 : Form
    {
        private ComboBox comboLevels;
        private Button btnStartGame;
        private Button btnLevelEditor;
        private Button btnHighScores;

        private Image background;   // фон меню

        public Form1()
        {
            InitializeComponent();

            // --- Загружаем фон (но не ставим BackgroundImage) ---
            try
            {
                background = Image.FromFile("Sprites/menu_bg.png");
            }
            catch
            {
                background = null;
            }

            // --- Настройка окна ---
            this.ClientSize = new Size(900, 650);       // увеличенное окно
            this.Text = "Сокобан: Главное меню";
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;

            // --- Элементы управления ---
            int centerX = (this.ClientSize.Width - 260) / 2;
            int startY = 150;

            Label lbl = new Label();
            lbl.Text = "Выберите уровень:";
            lbl.Location = new Point(centerX, startY - 25);
            lbl.ForeColor = Color.Black;
            lbl.BackColor = Color.FromArgb(200, Color.Beige); // небольшая подложка
            lbl.Font = new Font("Arial", 11, FontStyle.Bold);
            lbl.AutoSize = true;
            this.Controls.Add(lbl);

            comboLevels = new ComboBox();
            comboLevels.DropDownStyle = ComboBoxStyle.DropDownList;
            comboLevels.Location = new Point(centerX, startY);
            comboLevels.Size = new Size(260, 30);
            comboLevels.Font = new Font("Arial", 11);
            this.Controls.Add(comboLevels);

            btnStartGame = CreateButton("Начать игру", centerX, startY + 70);
            btnStartGame.Click += BtnStartGame_Click;

            btnLevelEditor = CreateButton("Редактор уровней", centerX, startY + 140);
            btnLevelEditor.Click += BtnLevelEditor_Click;

            btnHighScores = CreateButton("Таблица рекордов", centerX, startY + 210);
            btnHighScores.Click += BtnHighScores_Click;

            LoadLevels();
        }

        private Button CreateButton(string text, int x, int y)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Location = new Point(x, y);
            btn.Size = new Size(260, 45);
            btn.Font = new Font("Arial", 11, FontStyle.Bold);
            btn.BackColor = Color.White;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            this.Controls.Add(btn);
            return btn;
        }

        // --- Красивая отрисовка фона ---
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            if (background != null)
            {
                e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;

                // Рисуем фон на всю клиентскую область
                e.Graphics.DrawImage(background, new Rectangle(0, 0, this.ClientSize.Width, this.ClientSize.Height));
            }
        }

        // --- Загрузка уровней в ComboBox ---
        private void LoadLevels()
        {
            comboLevels.Items.Clear();

            string root = Application.StartupPath;
            string levelsFolder = Path.Combine(root, "Levels");

            if (!Directory.Exists(levelsFolder))
                Directory.CreateDirectory(levelsFolder);

            // уровни в папке Levels
            foreach (string file in Directory.GetFiles(levelsFolder, "*.txt"))
            {
                comboLevels.Items.Add(Path.GetFileNameWithoutExtension(file));
            }

            // уровни рядом с exe (например level1.txt)
            foreach (string file in Directory.GetFiles(root, "level*.txt"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                // не дублируем, если уже есть из папки Levels
                if (!comboLevels.Items.Contains(name))
                    comboLevels.Items.Add(name);
            }

            if (comboLevels.Items.Count > 0)
                comboLevels.SelectedIndex = 0;
        }

        private void BtnStartGame_Click(object sender, EventArgs e)
        {
            if (comboLevels.SelectedItem == null)
            {
                MessageBox.Show("Сначала выберите уровень!", "Нет уровня",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string levelName = comboLevels.SelectedItem.ToString();

            // ищем сначала в папке Levels, затем рядом с exe
            string levelPath1 = Path.Combine(Application.StartupPath, "Levels", levelName + ".txt");
            string levelPath2 = Path.Combine(Application.StartupPath, levelName + ".txt");

            string selectedPath = File.Exists(levelPath1) ? levelPath1 : levelPath2;

            if (!File.Exists(selectedPath))
            {
                MessageBox.Show("Файл уровня не найден:\n" + selectedPath,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using (GameForm gameWindow = new GameForm(selectedPath))
            {
                gameWindow.ShowDialog();
            }
        }

        private void BtnLevelEditor_Click(object sender, EventArgs e)
        {
            using (EditorForm editor = new EditorForm())
            {
                editor.ShowDialog();
            }

            // после возможного создания новых уровней обновим список
            LoadLevels();
        }

        private void BtnHighScores_Click(object sender, EventArgs e)
        {
            using (HighScoresForm scores = new HighScoresForm())
            {
                scores.ShowDialog();
            }
        }
    }
}
