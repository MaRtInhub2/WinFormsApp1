using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Drawing.Drawing2D;

namespace WinFormsApp1
{
    public partial class EditorForm : Form
    {
        private const int EDITOR_WIDTH = 15;
        private const int EDITOR_HEIGHT = 10;
        private const int TILE_SIZE = 32;

        private char[,] levelMap;
        private char currentBrush = '#';

        private Panel editorPanel;
        private Panel toolboxPanel;
        private Button btnSave;
        private Button btnClear;
        private Button btnOpen;
        private Label lblCurrentBrush;
        private Label lblHint;

        private PictureBox[,] editorTiles;

        private Image floorSprite, wallSprite, boxSprite, playerSprite, targetSprite;
        private readonly Dictionary<char, Image> tileCache = new Dictionary<char, Image>();

        public EditorForm()
        {
            InitializeComponent();
            InitializeEditorUI();
            InitEditorGrid();
            ClearMap();
        }

        private void InitializeEditorUI()
        {
            this.Text = "Редактор уровней";
            this.Size = new Size(EDITOR_WIDTH * TILE_SIZE + 200, EDITOR_HEIGHT * TILE_SIZE + 120);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;

            // панель инструментов справа
            toolboxPanel = new Panel
            {
                Location = new Point(EDITOR_WIDTH * TILE_SIZE + 20, 10),
                Size = new Size(140, 360),
                BorderStyle = BorderStyle.Fixed3D
            };
            this.Controls.Add(toolboxPanel);

            lblCurrentBrush = new Label
            {
                Location = new Point(5, 5),
                Text = "Кисть: #",
                AutoSize = true
            };
            toolboxPanel.Controls.Add(lblCurrentBrush);

            lblHint = new Label
            {
                Location = new Point(5, 230),
                Text = "ЛКМ — поставить\nПКМ — стереть",
                AutoSize = true
            };
            toolboxPanel.Controls.Add(lblHint);

            AddBrushButton('#', "Sprites/wall.png", new Point(10, 30));
            AddBrushButton('.', "Sprites/floor.png", new Point(60, 30));
            AddBrushButton('P', "Sprites/player.png", new Point(10, 80));
            AddBrushButton('B', "Sprites/box.png", new Point(60, 80));
            AddBrushButton('X', "Sprites/target.png", new Point(10, 130));

            editorPanel = new Panel
            {
                Location = new Point(10, 10),
                Size = new Size(EDITOR_WIDTH * TILE_SIZE, EDITOR_HEIGHT * TILE_SIZE),
                BackColor = Color.DarkGray,
                BorderStyle = BorderStyle.Fixed3D
            };
            this.Controls.Add(editorPanel);

            int buttonsY = EDITOR_HEIGHT * TILE_SIZE + 20;

            btnSave = new Button
            {
                Text = "Сохранить",
                Location = new Point(10, buttonsY)
            };
            btnSave.Click += BtnSave_Click;
            this.Controls.Add(btnSave);

            btnClear = new Button
            {
                Text = "Очистить",
                Location = new Point(120, buttonsY)
            };
            btnClear.Click += BtnClear_Click;
            this.Controls.Add(btnClear);

            btnOpen = new Button
            {
                Text = "Открыть",
                Location = new Point(230, buttonsY)
            };
            btnOpen.Click += BtnOpen_Click;
            this.Controls.Add(btnOpen);
        }

        private void InitEditorGrid()
        {
            editorPanel.Controls.Clear();
            editorTiles = new PictureBox[EDITOR_HEIGHT, EDITOR_WIDTH];

            for (int y = 0; y < EDITOR_HEIGHT; y++)
            {
                for (int x = 0; x < EDITOR_WIDTH; x++)
                {
                    PictureBox tile = new PictureBox
                    {
                        Size = new Size(TILE_SIZE, TILE_SIZE),
                        Location = new Point(x * TILE_SIZE, y * TILE_SIZE),
                        SizeMode = PictureBoxSizeMode.StretchImage,
                        BorderStyle = BorderStyle.FixedSingle,
                        Tag = new Point(x, y)
                    };
                    tile.MouseDown += Tile_MouseDown;
                    editorPanel.Controls.Add(tile);
                    editorTiles[y, x] = tile;
                }
            }
        }

        private void AddBrushButton(char brushChar, string imagePath, Point location)
        {
            PictureBox brush = new PictureBox
            {
                Size = new Size(TILE_SIZE, TILE_SIZE),
                Location = location,
                SizeMode = PictureBoxSizeMode.StretchImage,
                BorderStyle = BorderStyle.FixedSingle,
                Tag = brushChar
            };

            try { brush.Image = Image.FromFile(imagePath); } catch { }

            brush.Click += Brush_Click;
            toolboxPanel.Controls.Add(brush);
        }

        // --- логика карты ---

        private void ClearMap()
        {
            levelMap = new char[EDITOR_HEIGHT, EDITOR_WIDTH];
            for (int y = 0; y < EDITOR_HEIGHT; y++)
                for (int x = 0; x < EDITOR_WIDTH; x++)
                    levelMap[y, x] = '.';

            tileCache.Clear();
            RefreshAllTiles();
        }

        private void RefreshAllTiles()
        {
            for (int y = 0; y < EDITOR_HEIGHT; y++)
                for (int x = 0; x < EDITOR_WIDTH; x++)
                    editorTiles[y, x].Image = GetComposedTile(levelMap[y, x]);
        }

        private void EnsureSpritesLoaded()
        {
            if (floorSprite != null) return;

            try { floorSprite = Image.FromFile("Sprites/floor.png"); } catch { }
            try { wallSprite = Image.FromFile("Sprites/wall.png"); } catch { }
            try { boxSprite = Image.FromFile("Sprites/box.png"); } catch { }
            try { playerSprite = Image.FromFile("Sprites/player.png"); } catch { }
            try { targetSprite = Image.FromFile("Sprites/target.png"); } catch { }
        }

        private Image GetComposedTile(char c)
        {
            EnsureSpritesLoaded();

            if (tileCache.TryGetValue(c, out Image cached))
                return cached;

            Bitmap bmp = new Bitmap(TILE_SIZE, TILE_SIZE);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;

                if (floorSprite != null)
                    g.DrawImage(floorSprite, new Rectangle(0, 0, TILE_SIZE, TILE_SIZE));

                switch (c)
                {
                    case '#':
                        if (wallSprite != null)
                            g.DrawImage(wallSprite, new Rectangle(0, 0, TILE_SIZE, TILE_SIZE));
                        break;
                    case 'P':
                        if (playerSprite != null)
                            g.DrawImage(playerSprite, new Rectangle(0, 0, TILE_SIZE, TILE_SIZE));
                        break;
                    case 'B':
                        if (boxSprite != null)
                            g.DrawImage(boxSprite, new Rectangle(0, 0, TILE_SIZE, TILE_SIZE));
                        break;
                    case 'X':
                        if (targetSprite != null)
                            g.DrawImage(targetSprite, new Rectangle(0, 0, TILE_SIZE, TILE_SIZE));
                        break;
                }
            }

            tileCache[c] = bmp;
            return bmp;
        }

        // --- события ---

        private void Brush_Click(object sender, EventArgs e)
        {
            PictureBox brush = (PictureBox)sender;
            currentBrush = (char)brush.Tag;
            lblCurrentBrush.Text = "Кисть: " + currentBrush;
        }

        private void Tile_MouseDown(object sender, MouseEventArgs e)
        {
            PictureBox tile = (PictureBox)sender;
            Point p = (Point)tile.Tag;

            if (e.Button == MouseButtons.Left)
                levelMap[p.Y, p.X] = currentBrush;
            else if (e.Button == MouseButtons.Right)
                levelMap[p.Y, p.X] = '.';

            tile.Image = GetComposedTile(levelMap[p.Y, p.X]);
        }

        private void BtnClear_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Очистить карту полностью?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                ClearMap();
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Filter = "Файл уровня (*.txt)|*.txt",
                Title = "Сохранить уровень"
            };

            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string[] lines = new string[EDITOR_HEIGHT];
                    for (int y = 0; y < EDITOR_HEIGHT; y++)
                    {
                        char[] chars = new char[EDITOR_WIDTH];
                        for (int x = 0; x < EDITOR_WIDTH; x++)
                            chars[x] = levelMap[y, x];

                        lines[y] = new string(chars);
                    }

                    File.WriteAllLines(saveDialog.FileName, lines);
                    MessageBox.Show("Уровень успешно сохранён!", "Сохранено");
                    this.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка сохранения: " + ex.Message, "Ошибка");
                }
            }
        }

        private void BtnOpen_Click(object sender, EventArgs e)
        {
            OpenFileDialog openDialog = new OpenFileDialog
            {
                Filter = "Файл уровня (*.txt)|*.txt",
                Title = "Открыть уровень"
            };

            if (openDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string[] lines = File.ReadAllLines(openDialog.FileName);

                    // сначала заполняем всё полом
                    for (int y = 0; y < EDITOR_HEIGHT; y++)
                        for (int x = 0; x < EDITOR_WIDTH; x++)
                            levelMap[y, x] = '.';

                    for (int y = 0; y < EDITOR_HEIGHT && y < lines.Length; y++)
                    {
                        string line = lines[y];
                        for (int x = 0; x < EDITOR_WIDTH && x < line.Length; x++)
                        {
                            char c = line[x];
                            if (c == '#' || c == '.' || c == 'P' || c == 'B' || c == 'X')
                                levelMap[y, x] = c;
                            else
                                levelMap[y, x] = '.';
                        }
                    }

                    tileCache.Clear();
                    RefreshAllTiles();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка загрузки уровня: " + ex.Message, "Ошибка");
                }
            }
        }
    }
}
