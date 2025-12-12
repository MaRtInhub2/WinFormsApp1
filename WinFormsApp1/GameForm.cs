using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace WinFormsApp1
{
    public partial class GameForm : Form
    {
        private const int TILE_SIZE = 64;   // размер тайла, спрайты рисуются 1:1
        private const int MARGIN = 64;      // отступ карты от краёв окна

        private char[,] levelMap;
        private int mapWidth;
        private int mapHeight;
        private Panel gamePanel;
        private Point playerPosition;
        private HashSet<Point> targetPositions;
        private int moveCount = 0;

        private string currentLevelName;
        private const string SCORES_FILE = "highscores.txt";

        private PictureBox[,] visualCells;
        private readonly Dictionary<string, Image> spriteCache = new Dictionary<string, Image>();

        public GameForm(string levelPath)
        {
            currentLevelName = levelPath;

            InitializeComponent();
            InitializeGamePanel();

            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.SetStyle(ControlStyles.SupportsTransparentBackColor, true);


            this.Load += GameForm_Load;
            this.KeyDown += GameForm_KeyDown;
            this.StartPosition = FormStartPosition.CenterScreen;
        }

        private void InitializeGamePanel()
        {
            gamePanel = new Panel();
            gamePanel.BackColor = Color.Black;
            gamePanel.TabStop = false;
            this.Controls.Add(gamePanel);
        }

        private void GameForm_Load(object sender, EventArgs e)
        {
            try
            {
                if (!File.Exists(currentLevelName))
                    throw new FileNotFoundException("Файл уровня не найден: " + currentLevelName);

                string[] lines = File.ReadAllLines(currentLevelName);
                ParseLevel(lines);

                // --- НОВОЕ: фон формы берём из цвета пола ---
                Image floorImg = GetSprite("Sprites/floor.png");
                if (floorImg is Bitmap floorBmp)
                {
                    Color floorColor = floorBmp.GetPixel(floorBmp.Width / 2, floorBmp.Height / 2);
                    this.BackColor = floorColor;
                    gamePanel.BackColor = floorColor;   // на случай, если есть отступы
                }
                // -------------------------------------------

                // размер окна и панели (если без отступов – MARGIN убери)
                this.ClientSize = new Size(mapWidth * TILE_SIZE /* + MARGIN * 2 */,
                                           mapHeight * TILE_SIZE /* + MARGIN * 2 */);

                gamePanel.Size = new Size(mapWidth * TILE_SIZE, mapHeight * TILE_SIZE);
                gamePanel.Location = new Point(0, 0);   // или (MARGIN, MARGIN), если хочешь отступ

                InitVisualGrid();
                UpdateVisuals();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки уровня:\n" + ex.Message);
                this.Close();
            }
        }


        private void ParseLevel(string[] lines)
        {
            mapHeight = lines.Length;
            mapWidth = lines[0].Length;
            levelMap = new char[mapHeight, mapWidth];
            targetPositions = new HashSet<Point>();
            moveCount = 0;
            this.Text = $"Уровень: {Path.GetFileName(currentLevelName)} | Ходов: 0";

            for (int y = 0; y < mapHeight; y++)
            {
                for (int x = 0; x < mapWidth; x++)
                {
                    char c = lines[y][x];
                    levelMap[y, x] = c;

                    if (c == 'P')
                        playerPosition = new Point(x, y);
                    else if (c == 'X')
                        targetPositions.Add(new Point(x, y));
                }
            }
        }

        private void InitVisualGrid()
        {
            gamePanel.Controls.Clear();
            visualCells = new PictureBox[mapHeight, mapWidth];

            for (int y = 0; y < mapHeight; y++)
            {
                for (int x = 0; x < mapWidth; x++)
                {
                    PictureBox tile = new PictureBox
                    {
                        Size = new Size(TILE_SIZE, TILE_SIZE),
                        Location = new Point(x * TILE_SIZE, y * TILE_SIZE),
                        SizeMode = PictureBoxSizeMode.StretchImage,
                        BackColor = Color.Transparent,
                        BorderStyle = BorderStyle.None
                    };

                    gamePanel.Controls.Add(tile);
                    visualCells[y, x] = tile;
                }
            }
        }

        private Image GetSprite(string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            if (spriteCache.TryGetValue(path, out Image img))
                return img;

            try
            {
                img = Image.FromFile(path);
                spriteCache[path] = img;
                return img;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Собираем тайл: пол всегда + (цель) + объект (стена/ящик/игрок).
        /// </summary>
        private Image ComposeTile(char c, bool isTarget)
        {
            Image floor = GetSprite("Sprites/floor.png");
            Image wall = GetSprite("Sprites/wall.png");
            Image box = GetSprite("Sprites/box.png");
            Image player = GetSprite("Sprites/player.png");
            Image target = GetSprite("Sprites/target.png");

            Bitmap bmp = new Bitmap(TILE_SIZE, TILE_SIZE);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.SmoothingMode = SmoothingMode.None;

                // 1. пол
                if (floor != null)
                    g.DrawImage(floor, new Rectangle(0, 0, TILE_SIZE, TILE_SIZE));

                // 2. цель
                if (isTarget && target != null)
                    g.DrawImage(target, new Rectangle(0, 0, TILE_SIZE, TILE_SIZE));

                // 3. объект
                switch (c)
                {
                    case '#':
                        if (wall != null)
                            g.DrawImage(wall, new Rectangle(0, 0, TILE_SIZE, TILE_SIZE));
                        break;

                    case 'P':
                        if (player != null)
                            g.DrawImage(player, new Rectangle(0, 0, TILE_SIZE, TILE_SIZE));
                        break;

                    case 'B':
                        if (box != null)
                            g.DrawImage(box, new Rectangle(0, 0, TILE_SIZE, TILE_SIZE));
                        break;
                }
            }

            return bmp;
        }

        private void UpdateVisuals()
        {
            for (int y = 0; y < mapHeight; y++)
            {
                for (int x = 0; x < mapWidth; x++)
                {
                    char c = levelMap[y, x];
                    bool isTarget = targetPositions.Contains(new Point(x, y));
                    PictureBox tile = visualCells[y, x];

                    tile.BackColor = Color.Transparent;
                    tile.Image = ComposeTile(c, isTarget);
                }
            }
        }

        private void GameForm_KeyDown(object sender, KeyEventArgs e)
        {
            int dx = 0, dy = 0;

            switch (e.KeyCode)
            {
                case Keys.W:
                case Keys.Up: dy = -1; break;
                case Keys.S:
                case Keys.Down: dy = 1; break;
                case Keys.A:
                case Keys.Left: dx = -1; break;
                case Keys.D:
                case Keys.Right: dx = 1; break;
                default: return;
            }

            TryMovePlayer(dx, dy);
        }

        private bool IsInside(Point p)
        {
            return p.X >= 0 && p.X < mapWidth &&
                   p.Y >= 0 && p.Y < mapHeight;
        }

        private void TryMovePlayer(int dx, int dy)
        {
            Point oldPos = playerPosition;
            Point newPos = new Point(oldPos.X + dx, oldPos.Y + dy);

            if (!IsInside(newPos))
                return;

            char tileInFront = levelMap[newPos.Y, newPos.X];

            if (tileInFront == '#') return;

            if (tileInFront == '.' || tileInFront == 'X')
            {
                MovePlayer(oldPos, newPos);
                return;
            }

            if (tileInFront == 'B')
            {
                Point posBehindBox = new Point(newPos.X + dx, newPos.Y + dy);
                if (!IsInside(posBehindBox))
                    return;

                char tileBehindBox = levelMap[posBehindBox.Y, posBehindBox.X];
                if (tileBehindBox == '.' || tileBehindBox == 'X')
                {
                    levelMap[posBehindBox.Y, posBehindBox.X] = 'B';
                    MovePlayer(oldPos, newPos);
                }
            }
        }

        private void MovePlayer(Point oldPos, Point newPos)
        {
            levelMap[newPos.Y, newPos.X] = 'P';
            levelMap[oldPos.Y, oldPos.X] = targetPositions.Contains(oldPos) ? 'X' : '.';

            playerPosition = newPos;
            moveCount++;
            this.Text = $"Уровень: {Path.GetFileName(currentLevelName)} | Ходов: {moveCount}";

            UpdateVisuals();
            CheckWinCondition();
        }

        private void CheckWinCondition()
        {
            foreach (Point targetPos in targetPositions)
            {
                if (levelMap[targetPos.Y, targetPos.X] != 'B')
                    return;
            }

            string levelName = Path.GetFileName(currentLevelName);
            using (var win = new VictoryForm(levelName, moveCount))
            {
                var result = win.ShowDialog(this);

                if (result == DialogResult.OK)
                {
                    SaveHighScore(win.PlayerName);
                }
            }

            this.Close();
        }

        private void SaveHighScore(string playerName)
        {
            if (string.IsNullOrWhiteSpace(playerName))
                playerName = "Неизвестный";

            try
            {
                string scoreLine = $"{Path.GetFileName(currentLevelName)};{playerName};{moveCount}";
                File.AppendAllText(SCORES_FILE, scoreLine + Environment.NewLine);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить рекорд: " + ex.Message);
            }
        }
    }
}
