using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace F1TicketHub
{
    public sealed class BookingForm : Form
    {
        private static readonly Color F1Red = Color.FromArgb(225, 6, 0);
        private static readonly Color Canvas = Color.FromArgb(244, 245, 247);
        private static readonly Color Ink = Color.FromArgb(27, 31, 38);

        private readonly int preselectedRaceId;
        private readonly string preselectedFanZone;
        private ComboBox raceComboBox;
        private ComboBox categoryComboBox;
        private ComboBox fanZoneComboBox;
        private NumericUpDown quantityInput;
        private TextBox spectatorNameInput;
        private ComboBox paymentComboBox;
        private TextBox promoCodeInput;
        private Label promoStatusLabel;
        private Label totalPriceLabel;
        private FlowLayoutPanel seatGridPanel;
        private Label selectedSeatLabel;

        private decimal basePrice;
        private decimal discountRate;
        private readonly List<string> selectedSeats = new List<string>();
        private readonly HashSet<string> occupiedSeats = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public BookingForm(int preselectedRaceId = 1, string preselectedFanZone = null)
        {
            this.preselectedRaceId = preselectedRaceId;
            this.preselectedFanZone = preselectedFanZone;
            InitializeComponent();
            Load += BookingForm_Load;
        }

        private void InitializeComponent()
        {
            Text = "F1 Ticket Hub | Book a ticket";
            StartPosition = FormStartPosition.CenterParent;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(960, 740);
            BackColor = Canvas;
            Font = new Font("Segoe UI", 10F);

            var wrapper = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Canvas,
                Padding = new Padding(32, 24, 32, 24)
            };
            wrapper.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            wrapper.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));

            var card = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 17,
                Padding = new Padding(28),
                BackColor = Color.White,
                Margin = new Padding(0, 0, 14, 0)
            };
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            for (int i = 0; i < 7; i++)
            {
                card.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
                card.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            }
            card.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));

            card.Controls.Add(new Label
            {
                Text = "Book your race weekend",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 19F, FontStyle.Bold),
                ForeColor = Ink,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            raceComboBox = CreateComboBox();

            categoryComboBox = CreateComboBox();
            categoryComboBox.Items.Add(new PassCategory("General Admission", 1.0m));
            categoryComboBox.Items.Add(new PassCategory("Grandstand Sector A", 1.8m));
            categoryComboBox.Items.Add(new PassCategory("Main Straight Grandstand", 2.5m));
            categoryComboBox.Items.Add(new PassCategory("Paddock Club VIP", 5.0m));
            categoryComboBox.SelectedIndex = 0;

            fanZoneComboBox = CreateComboBox();
            fanZoneComboBox.Items.AddRange(new object[]
            {
                "General Grandstand",
                "Carlos Sainz #55 (Williams)",
                "Charles Leclerc #16 (Ferrari)",
                "Lewis Hamilton #44 (Ferrari)",
                "Max Verstappen #1 (Red Bull)",
                "Lando Norris #4 (McLaren)",
                "Oscar Piastri #81 (McLaren)",
                "Alexander Albon #23 (Williams)",
                "Liam Lawson #30 (Red Bull)"
            });
            fanZoneComboBox.SelectedIndex = 0;
            if (!string.IsNullOrWhiteSpace(preselectedFanZone))
            {
                for (int i = 0; i < fanZoneComboBox.Items.Count; i++)
                {
                    if (fanZoneComboBox.Items[i].ToString().IndexOf(preselectedFanZone, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        fanZoneComboBox.SelectedIndex = i;
                        break;
                    }
                }
            }

            quantityInput = new NumericUpDown
            {
                Dock = DockStyle.Fill,
                Minimum = 1,
                Maximum = 10,
                Value = 1,
                Font = new Font("Segoe UI", 10F)
            };

            spectatorNameInput = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10F)
            };

            paymentComboBox = CreateComboBox();
            paymentComboBox.Items.AddRange(new object[] { "Card", "Apple Pay", "Cash" });
            paymentComboBox.SelectedIndex = 0;

            var promoRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.White
            };
            promoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
            promoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            promoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));

            promoCodeInput = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10F),
                CharacterCasing = CharacterCasing.Upper
            };
            var applyPromoButton = new Button
            {
                Text = "APPLY",
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(45, 50, 58),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(6, 0, 8, 0)
            };
            applyPromoButton.FlatAppearance.BorderSize = 0;
            applyPromoButton.Click += ApplyPromo_Click;

            promoStatusLabel = new Label
            {
                Text = "Try: F1STUDENT or BAKU2026",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(107, 114, 128),
                TextAlign = ContentAlignment.MiddleLeft
            };

            promoRow.Controls.Add(promoCodeInput, 0, 0);
            promoRow.Controls.Add(applyPromoButton, 1, 0);
            promoRow.Controls.Add(promoStatusLabel, 2, 0);

            AddField(card, "GRAND PRIX", raceComboBox, 1, 2);
            AddField(card, "PASS CATEGORY", categoryComboBox, 3, 4);
            AddField(card, "DRIVER FAN ZONE", fanZoneComboBox, 5, 6);
            AddField(card, "QUANTITY · 1–10", quantityInput, 7, 8);
            AddField(card, "SPECTATOR NAME", spectatorNameInput, 9, 10);
            AddField(card, "PAYMENT METHOD", paymentComboBox, 11, 12);
            AddField(card, "PROMO CODE", promoRow, 13, 14);

            var footer = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.White,
                Padding = new Padding(0, 6, 0, 0)
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            totalPriceLabel = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 16.5F, FontStyle.Bold),
                ForeColor = Ink,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var submit = new Button
            {
                Text = "CONFIRM BOOKING",
                Dock = DockStyle.Fill,
                BackColor = F1Red,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            submit.FlatAppearance.BorderSize = 0;
            submit.FlatAppearance.MouseOverBackColor = Color.FromArgb(190, 5, 0);
            submit.Click += ConfirmBooking_Click;

            footer.Controls.Add(totalPriceLabel, 0, 0);
            footer.Controls.Add(submit, 1, 0);
            card.Controls.Add(footer, 0, 16);

            wrapper.Controls.Add(card, 0, 0);
            wrapper.Controls.Add(BuildSeatMapCard(), 1, 0);
            Controls.Add(wrapper);

            categoryComboBox.SelectedIndexChanged += (s, e) => UpdateTotalPrice();
            quantityInput.ValueChanged += (s, e) =>
            {
                SyncSeatCountToQuantity();
                UpdateTotalPrice();
            };
            raceComboBox.SelectedIndexChanged += (s, e) =>
            {
                var selected = raceComboBox.SelectedItem as RaceOption;
                basePrice = selected == null ? 0m : selected.BasePrice;
                LoadOccupiedSeats();
                UpdateTotalPrice();
            };
            AcceptButton = submit;
        }

        private Control BuildSeatMapCard()
        {
            var seatCard = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(24),
                Margin = new Padding(14, 0, 0, 0)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = Color.White
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));

            layout.Controls.Add(new Label
            {
                Text = "GRANDSTAND SEAT MAP",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Ink,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            var trackBanner = new Label
            {
                Text = "═════════  MAIN STRAIGHT & PIT LANE  ═════════",
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(31, 35, 42),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };
            layout.Controls.Add(trackBanner, 0, 1);

            layout.Controls.Add(new Label
            {
                Text = "White = Available   |   Red = Selected   |   Gray = Booked",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(107, 114, 128),
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 2);

            seatGridPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(249, 250, 251),
                Padding = new Padding(14),
                AutoScroll = true
            };
            layout.Controls.Add(seatGridPanel, 0, 3);

            selectedSeatLabel = new Label
            {
                Text = "SELECTED SEATS: A1",
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(255, 241, 240),
                ForeColor = F1Red,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };
            layout.Controls.Add(selectedSeatLabel, 0, 4);

            seatCard.Controls.Add(layout);
            return seatCard;
        }

        private void SyncSeatCountToQuantity()
        {
            int targetCount = (int)quantityInput.Value;
            while (selectedSeats.Count > targetCount)
                selectedSeats.RemoveAt(selectedSeats.Count - 1);

            if (selectedSeats.Count == 1 && targetCount > 1)
                TryAutoSelectAdjacentSeats(selectedSeats[0], targetCount);

            RenderSeatButtons();
        }

        private void HandleSeatClick(string clickedSeat)
        {
            int targetCount = (int)quantityInput.Value;

            if (selectedSeats.Contains(clickedSeat))
            {
                selectedSeats.Remove(clickedSeat);
                RenderSeatButtons();
                return;
            }

            if (targetCount == 1)
            {
                selectedSeats.Clear();
                selectedSeats.Add(clickedSeat);
                RenderSeatButtons();
                return;
            }

            if (selectedSeats.Count == 0 || selectedSeats.Count >= targetCount)
            {
                selectedSeats.Clear();
                selectedSeats.Add(clickedSeat);
                TryAutoSelectAdjacentSeats(clickedSeat, targetCount);
            }
            else
            {
                selectedSeats.Add(clickedSeat);
            }

            RenderSeatButtons();
        }

        private void TryAutoSelectAdjacentSeats(string startSeat, int targetCount)
        {
            SplitSeatCode(startSeat, out string rowPrefix, out int startNum);
            if (startNum <= 0)
                return;

            for (int n = startNum + 1; n <= 5 && selectedSeats.Count < targetCount; n++)
            {
                string candidate = rowPrefix + n;
                if (occupiedSeats.Contains(candidate))
                    break;
                if (!selectedSeats.Contains(candidate))
                    selectedSeats.Add(candidate);
            }

            for (int n = startNum - 1; n >= 1 && selectedSeats.Count < targetCount; n--)
            {
                string candidate = rowPrefix + n;
                if (occupiedSeats.Contains(candidate))
                    break;
                if (!selectedSeats.Contains(candidate))
                    selectedSeats.Insert(0, candidate);
            }
        }

        private static void SplitSeatCode(string code, out string rowPrefix, out int number)
        {
            int i = 0;
            while (i < code.Length && !char.IsDigit(code[i]))
                i++;
            rowPrefix = code.Substring(0, i);
            int.TryParse(code.Substring(i), out number);
        }

        private void RenderSeatButtons()
        {
            seatGridPanel.Controls.Clear();
            string[] rows = { "A", "B", "C", "VIP" };
            int targetCount = (int)quantityInput.Value;

            if (selectedSeats.Count == 0 && occupiedSeats.Count < 20)
            {
                foreach (var r in rows)
                {
                    for (int num = 1; num <= 5; num++)
                    {
                        string candidate = r + num;
                        if (!occupiedSeats.Contains(candidate))
                        {
                            selectedSeats.Add(candidate);
                            if (targetCount > 1)
                                TryAutoSelectAdjacentSeats(candidate, targetCount);
                            break;
                        }
                    }
                    if (selectedSeats.Count > 0)
                        break;
                }
            }

            foreach (var r in rows)
            {
                for (int num = 1; num <= 5; num++)
                {
                    string code = r + num;
                    bool isBooked = occupiedSeats.Contains(code);
                    bool isSelected = !isBooked && selectedSeats.Contains(code);

                    var btn = new Button
                    {
                        Text = code,
                        Width = 68,
                        Height = 46,
                        Margin = new Padding(6),
                        FlatStyle = FlatStyle.Flat,
                        Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                        Enabled = !isBooked,
                        Cursor = isBooked ? Cursors.No : Cursors.Hand,
                        BackColor = isBooked
                            ? Color.FromArgb(209, 213, 219)
                            : (isSelected ? F1Red : Color.White),
                        ForeColor = isBooked
                            ? Color.FromArgb(107, 114, 128)
                            : (isSelected ? Color.White : Ink),
                        Tag = code
                    };
                    btn.FlatAppearance.BorderColor = isSelected ? F1Red : Color.FromArgb(209, 213, 219);
                    btn.FlatAppearance.BorderSize = 1;

                    btn.Click += (s, e) => HandleSeatClick((string)((Button)s).Tag);
                    seatGridPanel.Controls.Add(btn);
                }
            }

            string seatText = selectedSeats.Count > 0 ? string.Join(", ", selectedSeats) : "NONE";
            selectedSeatLabel.Text = string.Format("SELECTED SEATS ({0}/{1}): {2}",
                selectedSeats.Count, targetCount, seatText);
        }

        private void LoadOccupiedSeats()
        {
            occupiedSeats.Clear();
            selectedSeats.Clear();
            var race = raceComboBox.SelectedItem as RaceOption;
            if (race == null)
            {
                RenderSeatButtons();
                return;
            }

            try
            {
                using (var connection = DatabaseHelper.OpenConnection())
                using (var command = connection.CreateCommand())
                {
                    command.CommandText =
                        "SELECT SeatNumber FROM Tickets WHERE RaceId = @raceId AND Status = 'Active' AND SeatNumber IS NOT NULL";
                    command.Parameters.Add("@raceId", SqlDbType.Int).Value = race.Id;
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var rawSeats = Convert.ToString(reader["SeatNumber"]);
                            if (string.IsNullOrWhiteSpace(rawSeats) || rawSeats.Equals("AUTO", StringComparison.OrdinalIgnoreCase))
                                continue;

                            foreach (var part in rawSeats.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                            {
                                var clean = part.Trim();
                                if (!string.IsNullOrEmpty(clean))
                                    occupiedSeats.Add(clean);
                            }
                        }
                    }
                }
            }
            catch { }

            RenderSeatButtons();
        }

        private void ApplyPromo_Click(object sender, EventArgs e)
        {
            var code = promoCodeInput.Text.Trim().ToUpperInvariant();
            if (code == "F1STUDENT")
            {
                discountRate = 0.15m;
                promoStatusLabel.Text = "✓ 15% Student Discount applied!";
                promoStatusLabel.ForeColor = Color.FromArgb(22, 163, 74);
            }
            else if (code == "BAKU2026")
            {
                discountRate = 0.20m;
                promoStatusLabel.Text = "✓ 20% Baku GP Promo applied!";
                promoStatusLabel.ForeColor = Color.FromArgb(22, 163, 74);
            }
            else if (string.IsNullOrEmpty(code))
            {
                discountRate = 0m;
                promoStatusLabel.Text = "Try: F1STUDENT or BAKU2026";
                promoStatusLabel.ForeColor = Color.FromArgb(107, 114, 128);
            }
            else
            {
                discountRate = 0m;
                promoStatusLabel.Text = "Invalid promo code.";
                promoStatusLabel.ForeColor = F1Red;
            }

            UpdateTotalPrice();
        }

        private static ComboBox CreateComboBox()
        {
            return new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10F),
                IntegralHeight = false
            };
        }

        private static void AddField(TableLayoutPanel layout, string text, Control control, int labelRow, int controlRow)
        {
            layout.Controls.Add(new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(75, 85, 99),
                TextAlign = ContentAlignment.BottomLeft
            }, 0, labelRow);
            layout.Controls.Add(control, 0, controlRow);
        }

        private void BookingForm_Load(object sender, EventArgs e)
        {
            try
            {
                var races = new List<RaceOption>();
                using (var connection = DatabaseHelper.OpenConnection())
                using (var command = connection.CreateCommand())
                {
                    command.CommandText =
                        "SELECT Id, GrandPrixName, CircuitName, RaceDate, BasePrice FROM Races ORDER BY RoundNumber";
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            races.Add(new RaceOption(
                                Convert.ToInt32(reader["Id"]),
                                Convert.ToString(reader["GrandPrixName"]),
                                Convert.ToString(reader["CircuitName"]),
                                reader["RaceDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["RaceDate"]),
                                Convert.ToDecimal(reader["BasePrice"])));
                        }
                    }
                }

                raceComboBox.Items.Clear();
                foreach (var race in races)
                    raceComboBox.Items.Add(race);

                if (races.Count == 0)
                {
                    MessageBox.Show(this, "There are no races available to book.", "No races",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    Close();
                    return;
                }

                var index = races.FindIndex(race => race.Id == preselectedRaceId);
                raceComboBox.SelectedIndex = index >= 0 ? index : 0;
                var selected = (RaceOption)raceComboBox.SelectedItem;
                basePrice = selected.BasePrice;
                LoadOccupiedSeats();
                UpdateTotalPrice();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not load the race list.\n\n" + ex.Message,
                    "Booking error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }

        private void UpdateTotalPrice()
        {
            if (totalPriceLabel == null || quantityInput == null)
                return;
            var category = categoryComboBox.SelectedItem as PassCategory;
            var multiplier = category == null ? 1m : category.Multiplier;
            var rawTotal = basePrice * multiplier * quantityInput.Value;
            var finalTotal = rawTotal * (1m - discountRate);
            totalPriceLabel.Text = "TOTAL " + finalTotal.ToString("C2");
        }

        private void ConfirmBooking_Click(object sender, EventArgs e)
        {
            var race = raceComboBox.SelectedItem as RaceOption;
            var category = categoryComboBox.SelectedItem as PassCategory;
            var name = spectatorNameInput.Text.Trim();
            int qty = (int)quantityInput.Value;

            if (race == null || category == null)
            {
                MessageBox.Show(this, "Choose a Grand Prix and pass category.", "Booking details required",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (name.Length == 0)
            {
                MessageBox.Show(this, "Enter the spectator name.", "Booking details required",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                spectatorNameInput.Focus();
                return;
            }
            if (selectedSeats.Count != qty)
            {
                MessageBox.Show(this,
                    string.Format("Please select {0} seat(s) on the seat map (currently selected: {1}).", qty, selectedSeats.Count),
                    "Seat selection required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var totalPrice = race.BasePrice * category.Multiplier * qty * (1m - discountRate);
            var ticketCode = GenerateTicketCode();
            var fanZone = fanZoneComboBox.SelectedItem.ToString();
            var seatSummary = string.Join(", ", selectedSeats);

            try
            {
                using (var connection = DatabaseHelper.OpenConnection())
                using (var command = connection.CreateCommand())
                {
                    command.CommandText =
                        "INSERT INTO Tickets (TicketCode, SpectatorName, RaceId, PassCategory, Quantity, " +
                        "TotalPrice, PaymentMethod, Status, FanZone, SeatNumber) " +
                        "VALUES (@code, @spectator, @raceId, @category, @quantity, @totalPrice, @payment, @status, @fanZone, @seat)";
                    command.Parameters.Add("@code", SqlDbType.NVarChar, 20).Value = ticketCode;
                    command.Parameters.Add("@spectator", SqlDbType.NVarChar, 150).Value = name;
                    command.Parameters.Add("@raceId", SqlDbType.Int).Value = race.Id;
                    command.Parameters.Add("@category", SqlDbType.NVarChar, 100).Value = category.Name;
                    command.Parameters.Add("@quantity", SqlDbType.Int).Value = qty;
                    var priceParameter = command.Parameters.Add("@totalPrice", SqlDbType.Decimal);
                    priceParameter.Precision = 12;
                    priceParameter.Scale = 2;
                    priceParameter.Value = totalPrice;
                    command.Parameters.Add("@payment", SqlDbType.NVarChar, 50).Value = paymentComboBox.SelectedItem.ToString();
                    command.Parameters.Add("@status", SqlDbType.NVarChar, 30).Value = "Active";
                    command.Parameters.Add("@fanZone", SqlDbType.NVarChar, 100).Value = fanZone;
                    command.Parameters.Add("@seat", SqlDbType.NVarChar, 30).Value = seatSummary;
                    command.ExecuteNonQuery();
                }

                MessageBox.Show(this,
                    "Booking confirmed!\nTicket code: " + ticketCode + "\nSeats: " + seatSummary + "\nFan Zone: " + fanZone,
                    "Booking complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not save the booking.\n\n" + ex.Message,
                    "Booking error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string GenerateTicketCode()
        {
            var bytes = new byte[2];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(bytes);
            return "F1-2026-" + (BitConverter.ToUInt16(bytes, 0) % 10000).ToString("D4");
        }

        private sealed class RaceOption
        {
            public RaceOption(int id, string name, string circuit, DateTime? raceDate, decimal basePrice)
            {
                Id = id;
                Name = name;
                Circuit = circuit;
                RaceDate = raceDate;
                BasePrice = basePrice;
            }

            public int Id { get; private set; }
            public string Name { get; private set; }
            public string Circuit { get; private set; }
            public DateTime? RaceDate { get; private set; }
            public decimal BasePrice { get; private set; }

            public override string ToString()
            {
                var date = RaceDate.HasValue ? " · " + RaceDate.Value.ToString("dd MMM yyyy") : string.Empty;
                return Name + " — " + Circuit + date;
            }
        }

        private sealed class PassCategory
        {
            public PassCategory(string name, decimal multiplier)
            {
                Name = name;
                Multiplier = multiplier;
            }

            public string Name { get; private set; }
            public decimal Multiplier { get; private set; }

            public override string ToString()
            {
                return Name + " (" + Multiplier.ToString("0.0") + "×)";
            }
        }
    }
}