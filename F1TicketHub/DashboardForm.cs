using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace F1TicketHub
{
    public sealed class DashboardForm : Form
    {
        private static readonly Color F1Red = Color.FromArgb(225, 6, 0);
        private static readonly Color Canvas = Color.FromArgb(244, 245, 247);
        private static readonly Color Ink = Color.FromArgb(27, 31, 38);

        private readonly string username;
        private Panel contentHost;
        private Panel dashboardView;

        private Button btnDashboard;
        private Button btnBook;
        private Button btnManage;
        private Button btnDrivers;
        private Button btnAnalytics;

        private Label clockLabel;
        private Label totalTicketsValue;
        private Label totalRevenueValue;
        private Label activePassesValue;
        private Label featuredName;
        private Label featuredCircuit;
        private Label featuredWeekend;
        private Label countdownLabel;
        private Label featuredQualifying;
        private Label featuredRace;
        private Label featuredPrice;
        private DataGridView calendarGrid;
        private PictureBox carPicture;
        private int selectedRaceId;
        private DateTime? selectedRaceDate;
        private decimal selectedBasePrice;
        private Timer clockTimer;

        public DashboardForm(string username = "aydan")
        {
            this.username = username;
            InitializeComponent();
            Load += DashboardForm_Load;
        }

        private void InitializeComponent()
        {
            Text = "F1 Ticket Hub | Control Center";
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1120, 760);
            BackColor = Canvas;
            Font = new Font("Segoe UI", 9.5F);

            var sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 220,
                BackColor = Color.White,
                Padding = new Padding(16, 20, 16, 18)
            };

            var brand = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 68,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.White,
                Margin = Padding.Empty
            };
            brand.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60F));
            brand.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            var logo = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 8, 0)
            };
            LoadOptionalImage(logo, "f1_logo.png");
            brand.Controls.Add(logo, 0, 0);
            brand.Controls.Add(new Label
            {
                Text = "F1TICKETHUB",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
                ForeColor = Ink,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            }, 1, 0);

            var nav = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 380,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.White,
                Padding = new Padding(0, 28, 0, 0)
            };

            btnDashboard = CreateNavButton("Dashboard", true, (s, e) => ShowDashboardView());
            btnBook = CreateNavButton("Book Ticket", false, (s, e) => OpenEmbeddedPage(new BookingForm(selectedRaceId > 0 ? selectedRaceId : 1), btnBook));
            btnManage = CreateNavButton("Manage Passes", false, (s, e) => OpenEmbeddedPage(new ManagementForm(), btnManage));
            btnDrivers = CreateNavButton("Drivers", false, (s, e) => OpenEmbeddedPage(new DriversForm(), btnDrivers));
            btnAnalytics = CreateNavButton("Analytics", false, (s, e) => OpenEmbeddedPage(new AnalyticsForm(), btnAnalytics));
            var btnLogout = CreateNavButton("Logout", false, (s, e) => Close());

            nav.Controls.Add(btnDashboard);
            nav.Controls.Add(btnBook);
            nav.Controls.Add(btnManage);
            nav.Controls.Add(btnDrivers);
            nav.Controls.Add(btnAnalytics);
            nav.Controls.Add(btnLogout);

            sidebar.Controls.Add(nav);
            sidebar.Controls.Add(brand);

            contentHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Canvas
            };

            dashboardView = BuildDashboardView();
            contentHost.Controls.Add(dashboardView);

            Controls.Add(contentHost);
            Controls.Add(sidebar);

            clockTimer = new Timer { Interval = 1000 };
            clockTimer.Tick += (s, e) =>
            {
                UpdateClock();
                UpdateCountdown();
            };
            clockTimer.Start();
            FormClosed += (s, e) => clockTimer.Dispose();
        }

        private void SetActiveNav(Button activeButton)
        {
            Button[] all = { btnDashboard, btnBook, btnManage, btnDrivers, btnAnalytics };
            foreach (var btn in all)
            {
                bool isActive = btn == activeButton;
                btn.BackColor = isActive ? F1Red : Color.White;
                btn.ForeColor = isActive ? Color.White : Color.FromArgb(75, 85, 99);
                btn.Font = new Font("Segoe UI", 9.5F, isActive ? FontStyle.Bold : FontStyle.Regular);
            }
        }

        private void ShowDashboardView()
        {
            ClearEmbeddedForms();
            dashboardView.Visible = true;
            SetActiveNav(btnDashboard);
            LoadMetrics();
        }

        private void OpenEmbeddedPage(Form childForm, Button navButton)
        {
            ClearEmbeddedForms();
            dashboardView.Visible = false;
            SetActiveNav(navButton);

            childForm.TopLevel = false;
            childForm.FormBorderStyle = FormBorderStyle.None;
            childForm.WindowState = FormWindowState.Normal;
            childForm.Dock = DockStyle.Fill;
            childForm.FormClosed += (s, e) => ShowDashboardView();

            contentHost.Controls.Add(childForm);
            childForm.Show();
        }

        private void ClearEmbeddedForms()
        {
            for (int i = contentHost.Controls.Count - 1; i >= 0; i--)
            {
                if (contentHost.Controls[i] is Form f)
                {
                    contentHost.Controls.Remove(f);
                    f.Dispose();
                }
            }
        }

        private Panel BuildDashboardView()
        {
            var content = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(28, 20, 28, 24),
                BackColor = Canvas
            };

            var header = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Canvas };
            header.Controls.Add(new Label
            {
                Text = "2026 GRAND PRIX TICKET HUB",
                Dock = DockStyle.Left,
                Width = 600,
                Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                ForeColor = Ink,
                TextAlign = ContentAlignment.MiddleLeft
            });

            var headerRight = new Panel { Dock = DockStyle.Right, Width = 310, BackColor = Canvas };
            clockLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 35,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(75, 85, 99),
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 8, 0)
            };
            headerRight.Controls.Add(clockLabel);
            headerRight.Controls.Add(new Label
            {
                Text = "Welcome, " + username,
                Dock = DockStyle.Bottom,
                Height = 30,
                ForeColor = Color.FromArgb(107, 114, 128),
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 8, 0)
            });
            header.Controls.Add(headerRight);

            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Canvas,
                Padding = new Padding(0, 10, 0, 0)
            };
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 116F));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var metrics = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Canvas
            };
            for (var i = 0; i < 3; i++)
                metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));

            totalTicketsValue = new Label();
            totalRevenueValue = new Label();
            activePassesValue = new Label();
            metrics.Controls.Add(CreateMetricCard("TOTAL TICKETS", totalTicketsValue, "▤"), 0, 0);
            metrics.Controls.Add(CreateMetricCard("TOTAL REVENUE", totalRevenueValue, "$"), 1, 0);
            metrics.Controls.Add(CreateMetricCard("ACTIVE PASSES", activePassesValue, "✓"), 2, 0);
            body.Controls.Add(metrics, 0, 0);

            var lower = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Canvas,
                Padding = new Padding(0, 16, 0, 0)
            };
            lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56F));
            lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
            lower.Controls.Add(BuildFeaturedCard(), 0, 0);
            lower.Controls.Add(BuildCalendarCard(), 1, 0);
            body.Controls.Add(lower, 0, 1);

            content.Controls.Add(body);
            content.Controls.Add(header);
            return content;
        }

        private Control BuildFeaturedCard()
        {
            var card = CreateCard();
            card.Margin = new Padding(0, 0, 10, 0);
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 7,
                Padding = new Padding(20),
                BackColor = Color.White
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 68F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));

            var badge = new Label
            {
                Text = " NEXT GRAND PRIX ",
                AutoSize = true,
                BackColor = F1Red,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = new Padding(8, 4, 8, 4),
                Anchor = AnchorStyles.Left
            };
            layout.Controls.Add(badge, 0, 0);

            featuredName = new Label
            {
                Text = "Loading race calendar…",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 18.5F, FontStyle.Bold),
                ForeColor = Ink,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };
            layout.Controls.Add(featuredName, 0, 1);

            var venue = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.White
            };
            venue.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            venue.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            featuredCircuit = CreateSubtleLabel();
            featuredWeekend = CreateSubtleLabel();
            venue.Controls.Add(featuredCircuit, 0, 0);
            venue.Controls.Add(featuredWeekend, 0, 1);
            layout.Controls.Add(venue, 0, 2);

            countdownLabel = new Label
            {
                Text = "STARTS IN: —",
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(255, 241, 240),
                ForeColor = F1Red,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 10, 0),
                Margin = new Padding(0, 2, 0, 2)
            };
            layout.Controls.Add(countdownLabel, 0, 3);

            carPicture = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(249, 250, 251),
                Margin = new Padding(0, 6, 0, 8)
            };
            LoadOptionalImage(carPicture, "f1_car.png");
            layout.Controls.Add(carPicture, 0, 4);

            var timeStrip = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.FromArgb(31, 35, 42),
                Margin = new Padding(0, 0, 0, 8),
                Padding = new Padding(10, 4, 10, 4)
            };
            timeStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
            timeStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
            timeStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.334F));
            featuredQualifying = CreateStripLabel("QUALIFYING", "—");
            featuredRace = CreateStripLabel("RACE", "—");
            featuredPrice = CreateStripLabel("STARTING FROM", "—");
            timeStrip.Controls.Add(featuredQualifying, 0, 0);
            timeStrip.Controls.Add(featuredRace, 1, 0);
            timeStrip.Controls.Add(featuredPrice, 2, 0);
            layout.Controls.Add(timeStrip, 0, 5);

            var bookButton = new Button
            {
                Text = "BOOK TICKET FOR THIS GP →",
                Dock = DockStyle.Fill,
                BackColor = F1Red,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(0)
            };
            bookButton.FlatAppearance.BorderSize = 0;
            bookButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(190, 5, 0);
            bookButton.Click += (s, e) =>
            {
                int raceId = selectedRaceId > 0 ? selectedRaceId : 1;
                OpenEmbeddedPage(new BookingForm(raceId), btnBook);
            };
            layout.Controls.Add(bookButton, 0, 6);

            card.Controls.Add(layout);
            return card;
        }

        private Control BuildCalendarCard()
        {
            var card = CreateCard();
            card.Margin = new Padding(10, 0, 0, 0);
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(18),
                BackColor = Color.White
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(new Label
            {
                Text = "2026 RACE CALENDAR",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Ink,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            calendarGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                EnableHeadersVisualStyles = false,
                GridColor = Color.FromArgb(235, 237, 240),
                ColumnHeadersHeight = 38,
                RowTemplate = { Height = 38 }
            };
            calendarGrid.ColumnHeadersDefaultCellStyle.BackColor = F1Red;
            calendarGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            calendarGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            calendarGrid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            calendarGrid.DefaultCellStyle.ForeColor = Ink;
            calendarGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 235, 234);
            calendarGrid.DefaultCellStyle.SelectionForeColor = Ink;
            calendarGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 251);

            calendarGrid.Columns.Add(CreateGridColumn("Round", "RoundNumber", 52));
            calendarGrid.Columns.Add(CreateGridColumn("Grand Prix", "GrandPrixName", 150));
            calendarGrid.Columns.Add(CreateGridColumn("Date", "RaceDate", 105));
            var priceColumn = CreateGridColumn("Price", "BasePrice", 82);
            priceColumn.DefaultCellStyle.Format = "C0";
            calendarGrid.Columns.Add(priceColumn);

            calendarGrid.SelectionChanged += CalendarGrid_SelectionChanged;
            layout.Controls.Add(calendarGrid, 0, 1);
            card.Controls.Add(layout);
            return card;
        }

        private static DataGridViewTextBoxColumn CreateGridColumn(string header, string property, float fillWeight)
        {
            return new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                DataPropertyName = property,
                Name = property,
                FillWeight = fillWeight,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
        }

        private static Panel CreateMetricCard(string title, Label value, string iconText)
        {
            var card = CreateCard();
            card.Margin = new Padding(0, 0, 14, 0);
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(18, 12, 14, 10),
                BackColor = Color.White
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            layout.Controls.Add(new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(107, 114, 128),
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            layout.Controls.Add(new Label
            {
                Text = iconText,
                Dock = DockStyle.Fill,
                ForeColor = F1Red,
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            }, 1, 0);

            value.Text = "—";
            value.Dock = DockStyle.Fill;
            value.Font = new Font("Segoe UI", 23F, FontStyle.Bold);
            value.ForeColor = Ink;
            value.TextAlign = ContentAlignment.MiddleLeft;
            layout.Controls.Add(value, 0, 1);

            card.Controls.Add(layout);
            return card;
        }

        private static Panel CreateCard()
        {
            return new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(1)
            };
        }

        private static Button CreateNavButton(string text, bool active, EventHandler click)
        {
            var button = new Button
            {
                Text = text,
                Width = 186,
                Height = 46,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(14, 0, 0, 0),
                BackColor = active ? F1Red : Color.White,
                ForeColor = active ? Color.White : Color.FromArgb(75, 85, 99),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, active ? FontStyle.Bold : FontStyle.Regular),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 0, 8)
            };
            button.FlatAppearance.BorderSize = 0;
            if (click != null)
                button.Click += click;
            return button;
        }

        private static Label CreateSubtleLabel()
        {
            return new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(90, 98, 109),
                Font = new Font("Segoe UI", 9.5F),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };
        }

        private static Label CreateStripLabel(string title, string value)
        {
            return new Label
            {
                Dock = DockStyle.Fill,
                Text = title + Environment.NewLine + value,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Padding = new Padding(3, 0, 2, 0),
                Tag = title
            };
        }

        private static void LoadOptionalImage(PictureBox pictureBox, string fileName)
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);
            if (!File.Exists(path))
                return;

            try
            {
                using (var source = Image.FromFile(path))
                    pictureBox.Image = new Bitmap(source);
            }
            catch { }
        }

        private void DashboardForm_Load(object sender, EventArgs e)
        {
            UpdateClock();
            LoadMetrics();
            LoadRaceCalendar();
        }

        private void UpdateClock()
        {
            if (clockLabel != null)
                clockLabel.Text = DateTime.Now.ToString("ddd, dd MMM yyyy | HH:mm:ss");
        }

        private void UpdateCountdown()
        {
            if (countdownLabel == null)
                return;

            if (!selectedRaceDate.HasValue)
            {
                countdownLabel.Text = "STARTS IN: SCHEDULE TBA";
                return;
            }

            var diff = selectedRaceDate.Value - DateTime.Now;
            if (diff.TotalSeconds <= 0)
            {
                countdownLabel.Text = "STATUS: RACE WEEKEND COMPLETED";
                return;
            }

            countdownLabel.Text = string.Format(
                "STARTS IN: {0}D  {1:D2}H  {2:D2}M  {3:D2}S",
                (int)diff.TotalDays, diff.Hours, diff.Minutes, diff.Seconds);
        }

        private void LoadMetrics()
        {
            try
            {
                using (var connection = DatabaseHelper.OpenConnection())
                using (var command = connection.CreateCommand())
                {
                    command.CommandText =
                        "SELECT COALESCE(SUM(Quantity),0) AS TotalTickets, " +
                        "COALESCE(SUM(TotalPrice),0) AS TotalRevenue, " +
                        "COALESCE(SUM(CASE WHEN Status='Active' THEN Quantity ELSE 0 END),0) AS ActivePasses " +
                        "FROM Tickets";
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            totalTicketsValue.Text = Convert.ToInt64(reader["TotalTickets"]).ToString("N0");
                            totalRevenueValue.Text = Convert.ToDecimal(reader["TotalRevenue"]).ToString("C0");
                            activePassesValue.Text = Convert.ToInt64(reader["ActivePasses"]).ToString("N0");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not load ticket metrics.\n\n" + ex.Message,
                    "Dashboard error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadRaceCalendar()
        {
            try
            {
                using (var connection = DatabaseHelper.OpenConnection())
                using (var command = connection.CreateCommand())
                using (var adapter = new SqlDataAdapter(command))
                {
                    command.CommandText =
                        "SELECT Id, RoundNumber, GrandPrixName, CircuitName, WeekendDates, " +
                        "QualifyingTime, RaceTime, RaceDate, BasePrice FROM Races ORDER BY RoundNumber";
                    var races = new DataTable();
                    adapter.Fill(races);
                    calendarGrid.DataSource = races;
                    if (races.Rows.Count == 0)
                    {
                        selectedRaceId = 0;
                        selectedRaceDate = null;
                        featuredName.Text = "No races found";
                        featuredCircuit.Text = "Add races to the Races table to populate this card.";
                        featuredWeekend.Text = string.Empty;
                        featuredQualifying.Text = "QUALIFYING" + Environment.NewLine + "—";
                        featuredRace.Text = "RACE" + Environment.NewLine + "—";
                        featuredPrice.Text = "STARTING FROM" + Environment.NewLine + "—";
                        UpdateCountdown();
                        return;
                    }

                    calendarGrid.ClearSelection();
                    calendarGrid.Rows[0].Selected = true;
                    calendarGrid.CurrentCell = calendarGrid.Rows[0].Cells["GrandPrixName"];
                    ShowRace(calendarGrid.Rows[0]);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not load the 2026 race calendar.\n\n" + ex.Message,
                    "Dashboard error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CalendarGrid_SelectionChanged(object sender, EventArgs e)
        {
            if (calendarGrid.SelectedRows.Count > 0)
                ShowRace(calendarGrid.SelectedRows[0]);
        }

        private void ShowRace(DataGridViewRow row)
        {
            if (row == null || !(row.DataBoundItem is DataRowView drv))
                return;

            selectedRaceId = Convert.ToInt32(drv["Id"]);
            int round = Convert.ToInt32(drv["RoundNumber"]);
            featuredName.Text = Convert.ToString(drv["GrandPrixName"]);
            featuredCircuit.Text = Convert.ToString(drv["CircuitName"]);

            var weekend = Convert.ToString(drv["WeekendDates"]);
            if (drv["RaceDate"] != DBNull.Value)
            {
                var dt = Convert.ToDateTime(drv["RaceDate"]);
                selectedRaceDate = dt.Date.AddHours(15);
                weekend = dt.ToString("dddd, dd MMMM yyyy");
            }
            else
            {
                selectedRaceDate = null;
            }
            featuredWeekend.Text = weekend;
            UpdateCountdown();

            featuredQualifying.Text = "QUALIFYING" + Environment.NewLine + FormatTime(drv["QualifyingTime"]);
            featuredRace.Text = "RACE" + Environment.NewLine + FormatTime(drv["RaceTime"]);
            selectedBasePrice = Convert.ToDecimal(drv["BasePrice"]);
            featuredPrice.Text = "STARTING FROM" + Environment.NewLine + selectedBasePrice.ToString("C0");

            string raceImg = "f1_car.png";
            if (round == 1) raceImg = "baku_race.jpg";
            else if (round == 2) raceImg = "monaco_race.jpg";
            else if (round == 3) raceImg = "monza_race.jpg";

            string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, raceImg);
            LoadOptionalImage(carPicture, File.Exists(fullPath) ? raceImg : "f1_car.png");
        }

        private static string FormatTime(object value)
        {
            if (value == null || value == DBNull.Value)
                return "TBA";
            var time = Convert.ToString(value);
            return string.IsNullOrWhiteSpace(time) ? "TBA" : time;
        }
    }
}