using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace F1TicketHub
{
    public sealed class ManagementForm : Form
    {
        private static readonly Color F1Red = Color.FromArgb(225, 6, 0);
        private static readonly Color Canvas = Color.FromArgb(244, 245, 247);
        private static readonly Color Ink = Color.FromArgb(27, 31, 38);

        private readonly BindingSource ticketBindingSource = new BindingSource();
        private DataTable ticketsTable;
        private DataGridView ticketsGrid;
        private TextBox searchTextBox;

        private Panel ePassCardPanel;
        private Label passGpLabel;
        private Label passSpectatorLabel;
        private Label passCategoryLabel;
        private Label passFanZoneLabel;
        private Label passSeatQtyLabel;
        private Label passCodeLabel;
        private Label passStatusBadge;
        private Panel barcodePanel;
        private string currentBarcodeCode = "F1-2026-0000";

        public ManagementForm()
        {
            InitializeComponent();
            Load += ManagementForm_Load;
        }

        private void InitializeComponent()
        {
            Text = "F1 Ticket Hub | Manage passes";
            StartPosition = FormStartPosition.CenterParent;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1060, 680);
            BackColor = Canvas;
            Font = new Font("Segoe UI", 9.5F);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(28),
                BackColor = Canvas
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            root.Controls.Add(new Label
            {
                Text = "Manage passes & E-Tickets",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 21F, FontStyle.Bold),
                ForeColor = Ink,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            var toolbar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Canvas,
                Padding = new Padding(0, 4, 0, 10)
            };
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));

            searchTextBox = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10F)
            };
            searchTextBox.TextChanged += (s, e) => ApplySearchFilter();

            var confirmButton = CreateActionButton("CONFIRM PASS", F1Red);
            confirmButton.Click += (s, e) => UpdateSelectedStatus("Active", "confirm");

            var cancelButton = CreateActionButton("CANCEL PASS", Color.FromArgb(45, 50, 58));
            cancelButton.Click += (s, e) => UpdateSelectedStatus("Cancelled", "cancel");

            toolbar.Controls.Add(searchTextBox, 0, 0);
            toolbar.Controls.Add(confirmButton, 1, 0);
            toolbar.Controls.Add(cancelButton, 2, 0);
            root.Controls.Add(toolbar, 0, 1);

            var split = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Canvas
            };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66F));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));

            var gridCard = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(12),
                Margin = new Padding(0, 0, 14, 0)
            };

            ticketsGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                EnableHeadersVisualStyles = false,
                GridColor = Color.FromArgb(232, 234, 237),
                ColumnHeadersHeight = 42,
                RowTemplate = { Height = 36 }
            };
            ticketsGrid.ColumnHeadersDefaultCellStyle.BackColor = F1Red;
            ticketsGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            ticketsGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            ticketsGrid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            ticketsGrid.DefaultCellStyle.ForeColor = Ink;
            ticketsGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 235, 234);
            ticketsGrid.DefaultCellStyle.SelectionForeColor = Ink;
            ticketsGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 251);
            ticketsGrid.SelectionChanged += (s, e) => UpdateTicketPreview();

            gridCard.Controls.Add(ticketsGrid);
            split.Controls.Add(gridCard, 0, 0);
            split.Controls.Add(BuildTicketPreviewColumn(), 1, 0);

            root.Controls.Add(split, 0, 2);
            Controls.Add(root);
        }

        private Control BuildTicketPreviewColumn()
        {
            var container = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Canvas,
                Margin = new Padding(6, 0, 0, 0)
            };
            container.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));

            ePassCardPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            var topBanner = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 64,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = F1Red,
                Padding = new Padding(16, 10, 16, 10)
            };
            topBanner.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58F));
            topBanner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            var logo = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White
            };
            var logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "f1_logo.png");
            if (File.Exists(logoPath))
            {
                using (var img = Image.FromFile(logoPath))
                    logo.Image = new Bitmap(img);
            }
            topBanner.Controls.Add(logo, 0, 0);
            topBanner.Controls.Add(new Label
            {
                Text = "OFFICIAL F1 E-PASS",
                Dock = DockStyle.Fill,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight
            }, 1, 0);

            var details = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 8,
                Padding = new Padding(22, 14, 22, 14),
                BackColor = Color.White
            };
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            details.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 90F));

            passStatusBadge = new Label
            {
                Text = " ACTIVE ",
                AutoSize = true,
                BackColor = Color.FromArgb(22, 163, 74),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Padding = new Padding(8, 4, 8, 4),
                Anchor = AnchorStyles.Left
            };
            details.Controls.Add(passStatusBadge, 0, 0);

            passGpLabel = new Label
            {
                Text = "Select a pass",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = Ink,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };
            details.Controls.Add(passGpLabel, 0, 1);

            passSpectatorLabel = CreatePassFieldLabel("SPECTATOR: —");
            passCategoryLabel = CreatePassFieldLabel("PASS TIER: —");
            passFanZoneLabel = CreatePassFieldLabel("FAN ZONE: —");
            passSeatQtyLabel = CreatePassFieldLabel("SEAT & TOTAL: —");

            details.Controls.Add(passSpectatorLabel, 0, 2);
            details.Controls.Add(passCategoryLabel, 0, 3);
            details.Controls.Add(passFanZoneLabel, 0, 4);
            details.Controls.Add(passSeatQtyLabel, 0, 5);

            var barcodeBox = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.FromArgb(249, 250, 251),
                Padding = new Padding(10, 6, 10, 4)
            };
            barcodeBox.RowStyles.Add(new RowStyle(SizeType.Percent, 72F));
            barcodeBox.RowStyles.Add(new RowStyle(SizeType.Percent, 28F));

            barcodePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            barcodePanel.Paint += BarcodePanel_Paint;

            passCodeLabel = new Label
            {
                Text = "F1-2026-0000",
                Dock = DockStyle.Fill,
                Font = new Font("Consolas", 10.5F, FontStyle.Bold),
                ForeColor = Ink,
                TextAlign = ContentAlignment.MiddleCenter
            };

            barcodeBox.Controls.Add(barcodePanel, 0, 0);
            barcodeBox.Controls.Add(passCodeLabel, 0, 1);
            details.Controls.Add(barcodeBox, 0, 7);

            ePassCardPanel.Controls.Add(details);
            ePassCardPanel.Controls.Add(topBanner);

            var downloadBtn = new Button
            {
                Text = "SAVE E-PASS AS PNG (DESKTOP)",
                Dock = DockStyle.Fill,
                BackColor = F1Red,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 8, 0, 0)
            };
            downloadBtn.FlatAppearance.BorderSize = 0;
            downloadBtn.FlatAppearance.MouseOverBackColor = Color.FromArgb(190, 5, 0);
            downloadBtn.Click += SaveEPassAsPng_Click;

            container.Controls.Add(ePassCardPanel, 0, 0);
            container.Controls.Add(downloadBtn, 0, 1);
            return container;
        }

        private void SaveEPassAsPng_Click(object sender, EventArgs e)
        {
            if (ePassCardPanel.Width <= 0 || ePassCardPanel.Height <= 0)
                return;

            try
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string filePath = Path.Combine(desktop, currentBarcodeCode + "_EPass.png");

                using (var bmp = new Bitmap(ePassCardPanel.Width, ePassCardPanel.Height))
                {
                    ePassCardPanel.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                    bmp.Save(filePath, ImageFormat.Png);
                }

                MessageBox.Show(this, "E-Pass saved to Desktop:\n" + filePath,
                    "E-Pass Exported", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not export E-Pass.\n\n" + ex.Message,
                    "Export error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Label CreatePassFieldLabel(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(55, 65, 81),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };
        }

        private void BarcodePanel_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Color.White);
            int x = 14;
            int maxWidth = barcodePanel.Width - 28;
            int height = barcodePanel.Height - 8;
            if (maxWidth <= 0 || height <= 0) return;

            int hash = Math.Abs(currentBarcodeCode.GetHashCode());
            var rng = new Random(hash);
            while (x < maxWidth)
            {
                int barWidth = rng.Next(1, 5);
                if (rng.Next(0, 2) == 0)
                    g.FillRectangle(Brushes.Black, x, 4, barWidth, height);
                x += barWidth + rng.Next(1, 4);
            }
        }

        private void UpdateTicketPreview()
        {
            if (ticketsGrid.CurrentRow == null || !(ticketsGrid.CurrentRow.DataBoundItem is DataRowView drv))
                return;

            currentBarcodeCode = Convert.ToString(drv["TicketCode"]);
            passCodeLabel.Text = currentBarcodeCode;
            passGpLabel.Text = Convert.ToString(drv["GrandPrixName"]);
            passSpectatorLabel.Text = "SPECTATOR:  " + Convert.ToString(drv["SpectatorName"]);
            passCategoryLabel.Text = "PASS TIER:  " + Convert.ToString(drv["PassCategory"]);
            passFanZoneLabel.Text = "FAN ZONE:  " + Convert.ToString(drv["FanZone"]);
            passSeatQtyLabel.Text = string.Format("SEAT: {0}  |  QTY: {1}  |  {2:C2}",
                drv["SeatNumber"], drv["Quantity"], Convert.ToDecimal(drv["TotalPrice"]));

            var status = Convert.ToString(drv["Status"]);
            passStatusBadge.Text = " " + status.ToUpperInvariant() + " ";
            passStatusBadge.BackColor = status.Equals("Active", StringComparison.OrdinalIgnoreCase)
                ? Color.FromArgb(22, 163, 74)
                : F1Red;

            barcodePanel.Invalidate();
        }

        private static Button CreateActionButton(string text, Color color)
        {
            var button = new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(8, 0, 0, 0)
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = color == F1Red ? Color.FromArgb(190, 5, 0) : Color.FromArgb(30, 34, 40);
            return button;
        }

        private void ManagementForm_Load(object sender, EventArgs e)
        {
            LoadTickets();
        }

        private void LoadTickets()
        {
            try
            {
                using (var connection = DatabaseHelper.OpenConnection())
                using (var command = connection.CreateCommand())
                using (var adapter = new SqlDataAdapter(command))
                {
                    command.CommandText =
                        "SELECT t.Id, t.TicketCode, t.SpectatorName, r.GrandPrixName, t.PassCategory, " +
                        "ISNULL(t.SeatNumber, 'AUTO') AS SeatNumber, " +
                        "ISNULL(t.FanZone, 'General Grandstand') AS FanZone, " +
                        "t.Quantity, t.TotalPrice, t.PaymentMethod, t.Status, t.CreatedDate " +
                        "FROM Tickets t INNER JOIN Races r ON t.RaceId = r.Id ORDER BY t.CreatedDate DESC";
                    ticketsTable = new DataTable();
                    adapter.Fill(ticketsTable);
                }

                ticketBindingSource.DataSource = ticketsTable;
                ticketsGrid.DataSource = ticketBindingSource;
                if (ticketsGrid.Columns["Id"] != null)
                    ticketsGrid.Columns["Id"].Visible = false;
                if (ticketsGrid.Columns["TotalPrice"] != null)
                    ticketsGrid.Columns["TotalPrice"].DefaultCellStyle.Format = "C2";
                if (ticketsGrid.Columns["CreatedDate"] != null)
                    ticketsGrid.Columns["CreatedDate"].DefaultCellStyle.Format = "g";

                ApplySearchFilter();
                UpdateTicketPreview();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not load passes.\n\n" + ex.Message,
                    "Management error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplySearchFilter()
        {
            if (ticketsTable == null)
                return;
            var search = searchTextBox.Text.Trim()
                .Replace("'", "''")
                .Replace("[", "[[]")
                .Replace("%", "[%]")
                .Replace("*", "[*]");
            if (search.Length == 0)
            {
                ticketBindingSource.Filter = string.Empty;
                return;
            }

            var pattern = "'%" + search + "%'";
            ticketBindingSource.Filter =
                "Convert(TicketCode, 'System.String') LIKE " + pattern +
                " OR Convert(SpectatorName, 'System.String') LIKE " + pattern +
                " OR Convert(GrandPrixName, 'System.String') LIKE " + pattern +
                " OR Convert(PassCategory, 'System.String') LIKE " + pattern +
                " OR Convert(SeatNumber, 'System.String') LIKE " + pattern +
                " OR Convert(FanZone, 'System.String') LIKE " + pattern +
                " OR Convert(Status, 'System.String') LIKE " + pattern;
        }

        private void UpdateSelectedStatus(string status, string action)
        {
            if (ticketsGrid.CurrentRow == null || ticketsGrid.CurrentRow.Cells["Id"].Value == null)
            {
                MessageBox.Show(this, "Select a pass first.", "No pass selected",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var id = Convert.ToInt32(ticketsGrid.CurrentRow.Cells["Id"].Value);
            if (MessageBox.Show(this, "Are you sure you want to " + action + " this pass?",
                "Confirm pass update", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                using (var connection = DatabaseHelper.OpenConnection())
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "UPDATE Tickets SET Status = @status WHERE Id = @id";
                    command.Parameters.Add("@status", SqlDbType.NVarChar, 30).Value = status;
                    command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                    command.ExecuteNonQuery();
                }

                LoadTickets();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not update the pass status.\n\n" + ex.Message,
                    "Management error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}