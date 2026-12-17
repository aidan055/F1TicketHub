using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace F1TicketHub
{
    public sealed class AnalyticsForm : Form
    {
        private static readonly Color F1Red = Color.FromArgb(225, 6, 0);
        private static readonly Color Canvas = Color.FromArgb(244, 245, 247);
        private static readonly Color Ink = Color.FromArgb(27, 31, 38);

        private Panel raceChartHost;
        private Panel driverChartHost;

        public AnalyticsForm()
        {
            InitializeComponent();
            Load += AnalyticsForm_Load;
        }

        private void InitializeComponent()
        {
            Text = "F1 Ticket Hub | Sales & Fan Analytics";
            StartPosition = FormStartPosition.CenterParent;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(980, 680);
            BackColor = Canvas;
            Font = new Font("Segoe UI", 9.5F);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(28),
                BackColor = Canvas
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            root.Controls.Add(new Label
            {
                Text = "2026 TICKET SALES && FAN ZONE ANALYTICS",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Ink,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Canvas
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            raceChartHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(22),
                Margin = new Padding(0, 0, 12, 0),
                AutoScroll = true
            };

            driverChartHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(22),
                Margin = new Padding(12, 0, 0, 0),
                AutoScroll = true
            };

            grid.Controls.Add(raceChartHost, 0, 0);
            grid.Controls.Add(driverChartHost, 1, 0);
            root.Controls.Add(grid, 0, 1);
            Controls.Add(root);
        }

        private void AnalyticsForm_Load(object sender, EventArgs e)
        {
            LoadRaceAnalytics();
            LoadDriverAnalytics();
        }

        private void LoadRaceAnalytics()
        {
            var items = new List<KeyValuePair<string, decimal>>();
            try
            {
                using (var connection = DatabaseHelper.OpenConnection())
                using (var command = connection.CreateCommand())
                {
                    command.CommandText =
                        "SELECT r.GrandPrixName, COALESCE(SUM(t.TotalPrice), 0) AS Revenue " +
                        "FROM Races r LEFT JOIN Tickets t ON r.Id = t.RaceId " +
                        "GROUP BY r.GrandPrixName, r.RoundNumber ORDER BY Revenue DESC, r.RoundNumber";
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(new KeyValuePair<string, decimal>(
                                Convert.ToString(reader["GrandPrixName"]),
                                Convert.ToDecimal(reader["Revenue"])));
                        }
                    }
                }
            }
            catch { }

            RenderBarChart(raceChartHost, "REVENUE BY GRAND PRIX ($)", items, true);
        }

        private void LoadDriverAnalytics()
        {
            var items = new List<KeyValuePair<string, decimal>>();
            try
            {
                using (var connection = DatabaseHelper.OpenConnection())
                using (var command = connection.CreateCommand())
                {
                    command.CommandText =
                        "SELECT ISNULL(FanZone, 'General Grandstand') AS Zone, COALESCE(SUM(Quantity), 0) AS Passes " +
                        "FROM Tickets GROUP BY ISNULL(FanZone, 'General Grandstand') ORDER BY Passes DESC";
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(new KeyValuePair<string, decimal>(
                                Convert.ToString(reader["Zone"]),
                                Convert.ToDecimal(reader["Passes"])));
                        }
                    }
                }
            }
            catch { }

            RenderBarChart(driverChartHost, "TICKETS BY DRIVER FAN ZONE", items, false);
        }

        private void RenderBarChart(Panel host, string title, List<KeyValuePair<string, decimal>> data, bool isCurrency)
        {
            host.Controls.Clear();

            var stack = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.White
            };

            stack.Controls.Add(new Label
            {
                Text = title,
                Width = 520,
                Height = 40,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Ink
            });

            decimal maxVal = 1m;
            foreach (var item in data)
                if (item.Value > maxVal) maxVal = item.Value;

            foreach (var item in data)
            {
                var row = new Panel { Width = 520, Height = 58, Margin = new Padding(0, 6, 0, 6) };
                string valText = isCurrency ? item.Value.ToString("C0") : item.Value.ToString("N0") + " passes";

                row.Controls.Add(new Label
                {
                    Text = item.Key + "   —   " + valText,
                    Dock = DockStyle.Top,
                    Height = 24,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    ForeColor = Ink
                });

                var track = new Panel
                {
                    Dock = DockStyle.Bottom,
                    Height = 20,
                    BackColor = Color.FromArgb(243, 244, 246)
                };

                int fillWidth = (int)(520 * (item.Value / maxVal));
                if (item.Value > 0 && fillWidth < 18) fillWidth = 18;

                track.Controls.Add(new Panel
                {
                    Dock = DockStyle.Left,
                    Width = fillWidth,
                    BackColor = F1Red
                });

                row.Controls.Add(track);
                stack.Controls.Add(row);
            }

            host.Controls.Add(stack);
        }
    }
}