using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace F1TicketHub
{
    public sealed class LoginForm : Form
    {
        private static readonly Color F1Red = Color.FromArgb(225, 6, 0);
        private static readonly Color BackgroundGray = Color.FromArgb(243, 244, 246);
        private TextBox usernameTextBox;
        private TextBox passwordTextBox;
        private Label statusLabel;

        public LoginForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text = "F1 Ticket Hub | Sign in";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1080, 700);
            MinimumSize = new Size(900, 620);
            BackColor = BackgroundGray;
            Font = new Font("Segoe UI", 10F);

            var brandPanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = 430,
                BackColor = F1Red,
                Padding = new Padding(54)
            };
            var brandTitle = new Label
            {
                Text = "F1\nTICKET HUB",
                Dock = DockStyle.Fill,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 32F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };
            var brandTagline = new Label
            {
                Text = "YOUR RACE WEEKEND STARTS HERE",
                Dock = DockStyle.Bottom,
                Height = 64,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };
            brandPanel.Controls.Add(brandTitle);
            brandPanel.Controls.Add(brandTagline);

            var centerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(52),
                BackColor = BackgroundGray
            };
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(42)
            };
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 8,
                BackColor = Color.White
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 80F));

            layout.Controls.Add(new Label
            {
                Text = "Welcome back",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 55),
                TextAlign = ContentAlignment.BottomLeft
            }, 0, 0);
            layout.Controls.Add(new Label
            {
                Text = "Sign in to manage your Grand Prix passes.",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(107, 114, 128),
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 1);

            usernameTextBox = CreateTextBox();
            passwordTextBox = CreateTextBox();
            passwordTextBox.UseSystemPasswordChar = true;
            layout.Controls.Add(CreateFieldLabel("USERNAME"), 0, 2);
            layout.Controls.Add(usernameTextBox, 0, 3);
            layout.Controls.Add(CreateFieldLabel("PASSWORD"), 0, 4);
            layout.Controls.Add(passwordTextBox, 0, 5);

            var signInButton = new Button
            {
                Text = "SIGN IN",
                Dock = DockStyle.Fill,
                BackColor = F1Red,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            signInButton.FlatAppearance.BorderSize = 0;
            signInButton.Click += SignInButton_Click;
            layout.Controls.Add(signInButton, 0, 6);

            statusLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 40,
                ForeColor = F1Red,
                TextAlign = ContentAlignment.MiddleLeft
            };
            layout.Controls.Add(statusLabel, 0, 7);
            card.Controls.Add(layout);
            centerPanel.Controls.Add(card);
            Controls.Add(centerPanel);
            Controls.Add(brandPanel);

            AcceptButton = signInButton;
        }

        private static Label CreateFieldLabel(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(75, 85, 99),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                TextAlign = ContentAlignment.BottomLeft
            };
        }

        private static TextBox CreateTextBox()
        {
            return new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 11F),
                Margin = new Padding(0, 4, 0, 8)
            };
        }

        private void SignInButton_Click(object sender, EventArgs e)
        {
            var username = usernameTextBox.Text.Trim();
            var password = passwordTextBox.Text;
            if (username.Length == 0 || password.Length == 0)
            {
                statusLabel.Text = "Enter both your username and password.";
                return;
            }

            try
            {
                using (var connection = DatabaseHelper.OpenConnection())
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "SELECT COUNT(1) FROM Users WHERE Username=@u AND Password=@p";
                    command.Parameters.Add("@u", SqlDbType.NVarChar, 100).Value = username;
                    command.Parameters.Add("@p", SqlDbType.NVarChar, 256).Value = password;

                    if (Convert.ToInt32(command.ExecuteScalar()) == 1)
                    {
                        Hide();
                        using (var dashboard = new DashboardForm(username))
                            dashboard.ShowDialog();
                        Close();
                        return;
                    }
                }

                statusLabel.Text = "The username or password is incorrect.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Unable to sign in. Check that the database is available.\n\n" + ex.Message,
                    "Sign-in error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
