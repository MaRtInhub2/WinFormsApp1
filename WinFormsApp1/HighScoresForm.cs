using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.ComponentModel;
using System.Collections.Generic;

namespace WinFormsApp1
{
    public partial class HighScoresForm : Form
    {
        private const string SCORES_FILE = "highscores.txt";

        private DataGridView scoresGrid;
        private Button btnClearScores;

        public HighScoresForm()
        {
            InitializeComponent();

            // Таблица
            scoresGrid = new DataGridView();
            scoresGrid.Dock = DockStyle.None;
            scoresGrid.Size = new Size(520, 320);
            scoresGrid.BackgroundColor = Color.Beige;
            scoresGrid.BorderStyle = BorderStyle.None;
            scoresGrid.AutoGenerateColumns = false;
            scoresGrid.EnableHeadersVisualStyles = false;
            scoresGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(230, 200, 140);
            scoresGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Arial", 12, FontStyle.Bold);
            scoresGrid.DefaultCellStyle.Font = new Font("Arial", 11);
            scoresGrid.GridColor = Color.FromArgb(180, 150, 90);
            scoresGrid.RowHeadersVisible = false;
            scoresGrid.ReadOnly = true;
            scoresGrid.AllowUserToAddRows = false;
            scoresGrid.AllowUserToDeleteRows = false;
            scoresGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            this.Controls.Add(scoresGrid);

            // Кнопка очистки
            btnClearScores = new Button();
            btnClearScores.Text = "Очистить рекорды";
            btnClearScores.Size = new Size(160, 30);
            btnClearScores.Click += BtnClearScores_Click;
            this.Controls.Add(btnClearScores);

            // Фон
            string bgPath = Path.Combine(Application.StartupPath, "Sprites", "win_bg.png");
            if (File.Exists(bgPath))
            {
                this.BackgroundImage = Image.FromFile(bgPath);
                this.BackgroundImageLayout = ImageLayout.Stretch;
            }
            else
            {
                this.BackColor = Color.Beige;
            }

            InitializeGrid();
            this.Load += HighScoresForm_Load;

            this.Size = new Size(600, 520);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "Таблица рекордов";
        }

        private void InitializeGrid()
        {
            scoresGrid.Columns.Clear();
            scoresGrid.Columns.Add("Level", "Уровень");
            scoresGrid.Columns.Add("Player", "Игрок");

            var movesCol = new DataGridViewTextBoxColumn
            {
                Name = "Moves",
                HeaderText = "Ходы",
                ValueType = typeof(int)
            };
            scoresGrid.Columns.Add(movesCol);
        }

        private void HighScoresForm_Load(object sender, EventArgs e)
        {
            LoadScores();

            scoresGrid.Location = new Point(
                (this.ClientSize.Width - scoresGrid.Width) / 2,
                40
            );

            btnClearScores.Location = new Point(
                (this.ClientSize.Width - btnClearScores.Width) / 2,
                scoresGrid.Bottom + 15
            );
        }

        private void LoadScores()
        {
            scoresGrid.Rows.Clear();

            if (!File.Exists(SCORES_FILE))
                return;

            string[] lines = File.ReadAllLines(SCORES_FILE);

            var bestResults = new Dictionary<(string level, string player), int>();

            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string[] parts = line.Split(';');
                if (parts.Length < 3)
                    continue;

                try
                {
                    string level = parts[0];
                    string player = parts[1];
                    int moves = int.Parse(parts[2]);

                    var key = (level, player);
                    if (bestResults.TryGetValue(key, out int existing))
                    {
                        if (moves < existing)
                            bestResults[key] = moves;
                    }
                    else
                    {
                        bestResults[key] = moves;
                    }
                }
                catch
                {
                    // пропускаем битые строки
                }
            }

            var list = new List<(string level, string player, int moves)>();
            foreach (var kv in bestResults)
            {
                list.Add((kv.Key.level, kv.Key.player, kv.Value));
            }

            list.Sort((a, b) =>
            {
                int cmp = a.moves.CompareTo(b.moves);
                if (cmp != 0) return cmp;
                cmp = string.Compare(a.level, b.level, StringComparison.OrdinalIgnoreCase);
                if (cmp != 0) return cmp;
                return string.Compare(a.player, b.player, StringComparison.OrdinalIgnoreCase);
            });

            foreach (var entry in list)
            {
                scoresGrid.Rows.Add(entry.level, entry.player, entry.moves);
            }
        }

        private void BtnClearScores_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show(
                "Удалить все рекорды?\nЭта операция необратима.",
                "Очистка таблицы",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                try
                {
                    if (File.Exists(SCORES_FILE))
                        File.Delete(SCORES_FILE);

                    scoresGrid.Rows.Clear();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка при очистке рекордов: " + ex.Message);
                }
            }
        }
    }
}
