using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace F1TicketHub
{
    public sealed class DriversForm : Form
    {
        private static readonly Color F1Red = Color.FromArgb(225, 6, 0);
        private static readonly Color Canvas = Color.FromArgb(244, 245, 247);
        private static readonly Color Ink = Color.FromArgb(27, 31, 38);

        public DriversForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text = "F1 Ticket Hub | Drivers & Fan Zones";
            StartPosition = FormStartPosition.CenterParent;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1000, 720);
            BackColor = Canvas;
            Font = new Font("Segoe UI", 9.5F);

            var scrollHost = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Canvas,
                Padding = new Padding(32, 24, 32, 32)
            };

            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 9,
                BackColor = Canvas
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            content.Controls.Add(new Label
            {
                Text = "2026 F1 DRIVERS && FAN ZONES",
                Dock = DockStyle.Fill,
                Height = 52,
                Font = new Font("Segoe UI", 21F, FontStyle.Bold),
                ForeColor = Ink,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            AddTeamSection(content, 1, "SCUDERIA FERRARI", Color.FromArgb(220, 0, 0),
               new DriverInfo("Charles Leclerc", "#16", "Scuderia Ferrari", "leclerc.jpg", "Charles Leclerc #16"),
                new DriverInfo("Lewis Hamilton", "#44", "Scuderia Ferrari", "hamilton.jpg", "Lewis Hamilton #44"));

            AddTeamSection(content, 3, "WILLIAMS RACING", Color.FromArgb(0, 90, 255),
                new DriverInfo("Carlos Sainz", "#55", "Williams Racing", "carlos_sainz.jpg", "Carlos Sainz #55"),
                new DriverInfo("Alexander Albon", "#23", "Williams Racing", "albon.jpg", "Alexander Albon #23"));

            AddTeamSection(content, 5, "ORACLE RED BULL RACING", Color.FromArgb(30, 65, 255),
                new DriverInfo("Max Verstappen", "#1", "Oracle Red Bull Racing", "verstappen.jpg", "Max Verstappen #1"),
                new DriverInfo("Liam Lawson", "#30", "Oracle Red Bull Racing", "lawson.jpg", "Liam Lawson #30"));

            AddTeamSection(content, 7, "MCLAREN FORMULA 1 TEAM", Color.FromArgb(255, 128, 0),
                new DriverInfo("Lando Norris", "#4", "McLaren Formula 1 Team", "norris.jpg", "Lando Norris #4"),
                new DriverInfo("Oscar Piastri", "#81", "McLaren Formula 1 Team", "piastri.jpg", "Oscar Piastri #81"));

            scrollHost.Controls.Add(content);
            Controls.Add(scrollHost);
        }

        private void AddTeamSection(TableLayoutPanel parent, int startRow, string teamTitle, Color teamColor, DriverInfo leftDriver, DriverInfo rightDriver)
        {
            parent.Controls.Add(new Label
            {
                Text = teamTitle,
                Dock = DockStyle.Fill,
                Height = 42,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Ink,
                TextAlign = ContentAlignment.BottomLeft,
                Padding = new Padding(0, 12, 0, 4)
            }, 0, startRow);

            var rowPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 368,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Canvas,
                Margin = new Padding(0, 4, 0, 12)
            };
            rowPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            rowPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            rowPanel.Controls.Add(BuildDriverCard(leftDriver, teamColor, new Padding(0, 0, 12, 0)), 0, 0);
            rowPanel.Controls.Add(BuildDriverCard(rightDriver, teamColor, new Padding(12, 0, 0, 0)), 1, 0);

            parent.Controls.Add(rowPanel, 0, startRow + 1);
        }

        private Control BuildDriverCard(DriverInfo driver, Color teamColor, Padding margin)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = margin
            };

            var topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 6,
                BackColor = teamColor
            };

            var bookButton = new Button
            {
                Text = "BOOK FAN ZONE TICKET →",
                Dock = DockStyle.Bottom,
                Height = 44,
                BackColor = F1Red,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            bookButton.FlatAppearance.BorderSize = 0;
            bookButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(190, 5, 0);
            bookButton.Click += (s, e) =>
            {
                using (var booking = new BookingForm(1, driver.FanZoneKey))
                    booking.ShowDialog(this);
            };

            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(18, 12, 18, 12),
                BackColor = Color.White
            };
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            body.Controls.Add(new Label
            {
                Text = driver.Team.ToUpperInvariant(),
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = teamColor,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            var titleRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.White
            };
            titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 75F));
            titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            titleRow.Controls.Add(new Label
            {
                Text = driver.Name,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Ink,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);
            titleRow.Controls.Add(new Label
            {
                Text = driver.Number,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = teamColor,
                TextAlign = ContentAlignment.MiddleRight
            }, 1, 0);
            body.Controls.Add(titleRow, 0, 1);

            var picture = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(249, 250, 251),
                Margin = new Padding(0, 6, 0, 0)
            };
            LoadDriverImage(picture, driver.ImageFile);
            body.Controls.Add(picture, 0, 2);

            card.Controls.Add(body);
            card.Controls.Add(bookButton);
            card.Controls.Add(topBar);
            return card;
        }

        private static void LoadDriverImage(PictureBox pictureBox, string fileName)
        {
            var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var name = Path.GetFileNameWithoutExtension(fileName);
            var exact = Path.Combine(baseDirectory, fileName);
            var jpg = Path.Combine(baseDirectory, name + ".jpg");
            var png = Path.Combine(baseDirectory, name + ".png");

            string chosen = null;
            if (File.Exists(exact)) chosen = exact;
            else if (File.Exists(jpg)) chosen = jpg;
            else if (File.Exists(png)) chosen = png;
            else chosen = Path.Combine(baseDirectory, "f1_car.png");

            if (!File.Exists(chosen))
                return;

            try
            {
                using (var source = Image.FromFile(chosen))
                    pictureBox.Image = new Bitmap(source);
            }
            catch
            {
                var fallback = Path.Combine(baseDirectory, "f1_car.png");
                if (File.Exists(fallback))
                {
                    using (var source = Image.FromFile(fallback))
                        pictureBox.Image = new Bitmap(source);
                }
            }
        }

        private sealed class DriverInfo
        {
            public DriverInfo(string name, string number, string team, string imageFile, string fanZoneKey)
            {
                Name = name;
                Number = number;
                Team = team;
                ImageFile = imageFile;
                FanZoneKey = fanZoneKey;
            }

            public string Name { get; private set; }
            public string Number { get; private set; }
            public string Team { get; private set; }
            public string ImageFile { get; private set; }
            public string FanZoneKey { get; private set; }
        }
    }
}