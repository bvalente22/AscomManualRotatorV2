// =============================================================================
// PHD Manual ASCOM Rotator V2 — RotatorControlForm.cs
//
// Persistent WinForms window that provides the manual angle-entry interface.
// Displays the current rotator angle and allows the user to set a new angle
// via numeric input or quick-set shortcut buttons.
//
// V2 adds night mode (red-on-black) for preserving dark adaptation at the
// telescope.
// =============================================================================

using System;
using System.Drawing;
using System.Windows.Forms;

namespace ASCOM.PHDManualV2
{
    public class RotatorControlForm : Form
    {
        private readonly Rotator _driver;

        private Label _lblCurrentAngleCaption;
        private Label _lblCurrentAngle;
        private Label _lblSetAngleCaption;
        private NumericUpDown _numAngle;
        private Button _btnSetAngle;
        private Label _lblShortcutsCaption;
        private Label _lblStatus;
        private CheckBox _chkReverse;
        private CheckBox _chkNightMode;

        public bool AllowClose { get; set; }

        public RotatorControlForm(Rotator driver)
        {
            _driver = driver;
            AllowClose = false;
            InitializeControls();
            UpdateDisplay(_driver.Position, _driver.ReverseState);
            ApplyTheme(_driver.NightMode);
        }

        private void InitializeControls()
        {
            Text = "PHD Manual Rotator V2";
            Size = new Size(320, 340);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;

            // Current Angle caption
            _lblCurrentAngleCaption = new Label
            {
                Text = "Current Angle:",
                Location = new Point(15, 12),
                Size = new Size(280, 18),
                Font = new Font(Font.FontFamily, 9f)
            };

            // Current Angle display — large bold readout
            _lblCurrentAngle = new Label
            {
                Text = "0.00\u00b0",
                Location = new Point(15, 32),
                Size = new Size(275, 45),
                Font = new Font(Font.FontFamily, 22f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White
            };

            // Set Angle caption
            _lblSetAngleCaption = new Label
            {
                Text = "Set New Angle:",
                Location = new Point(15, 88),
                Size = new Size(280, 18),
                Font = new Font(Font.FontFamily, 9f)
            };

            // Numeric input
            _numAngle = new NumericUpDown
            {
                Location = new Point(15, 108),
                Size = new Size(180, 28),
                Minimum = -359,
                Maximum = 359,
                DecimalPlaces = 2,
                Increment = 1,
                Font = new Font(Font.FontFamily, 11f),
                Value = 0
            };

            // Set Angle button
            _btnSetAngle = new Button
            {
                Text = "Set Angle",
                Location = new Point(205, 107),
                Size = new Size(85, 30)
            };
            _btnSetAngle.Click += BtnSetAngle_Click;

            // Shortcut buttons caption
            _lblShortcutsCaption = new Label
            {
                Text = "Quick Set:",
                Location = new Point(15, 148),
                Size = new Size(280, 18),
                Font = new Font(Font.FontFamily, 9f)
            };

            // Shortcut buttons
            int btnWidth = 60;
            int btnHeight = 26;
            int btnY1 = 168;
            int btnY2 = 198;
            int btnSpacing = 5;
            int btnStartX = 15;

            var shortcutValues = new[] { 0, 90, 180, 270 };
            var negativeValues = new[] { -90, -180, -270 };

            for (int i = 0; i < shortcutValues.Length; i++)
            {
                int val = shortcutValues[i];
                var btn = new Button
                {
                    Text = val + "\u00b0",
                    Location = new Point(btnStartX + i * (btnWidth + btnSpacing), btnY1),
                    Size = new Size(btnWidth, btnHeight),
                    Tag = val
                };
                btn.Click += BtnShortcut_Click;
                Controls.Add(btn);
            }

            for (int i = 0; i < negativeValues.Length; i++)
            {
                int val = negativeValues[i];
                var btn = new Button
                {
                    Text = val + "\u00b0",
                    Location = new Point(btnStartX + i * (btnWidth + btnSpacing), btnY2),
                    Size = new Size(btnWidth, btnHeight),
                    Tag = val
                };
                btn.Click += BtnShortcut_Click;
                Controls.Add(btn);
            }

            // Status label
            _lblStatus = new Label
            {
                Text = "Status: Connected",
                Location = new Point(15, 238),
                Size = new Size(130, 20),
                Font = new Font(Font.FontFamily, 8.5f),
                ForeColor = Color.Green
            };

            // Reverse checkbox
            _chkReverse = new CheckBox
            {
                Text = "Reverse",
                Location = new Point(155, 236),
                Size = new Size(80, 22),
                Font = new Font(Font.FontFamily, 8.5f)
            };
            _chkReverse.CheckedChanged += ChkReverse_CheckedChanged;

            // Night mode checkbox
            _chkNightMode = new CheckBox
            {
                Text = "Night Mode",
                Location = new Point(15, 268),
                Size = new Size(130, 22),
                Font = new Font(Font.FontFamily, 8.5f)
            };
            _chkNightMode.Checked = _driver.NightMode;
            _chkNightMode.CheckedChanged += ChkNightMode_CheckedChanged;

            Controls.AddRange(new Control[]
            {
                _lblCurrentAngleCaption,
                _lblCurrentAngle,
                _lblSetAngleCaption,
                _numAngle,
                _btnSetAngle,
                _lblShortcutsCaption,
                _lblStatus,
                _chkReverse,
                _chkNightMode
            });

            AcceptButton = _btnSetAngle;
        }

        /// <summary>Quick-set button handler — sets the angle to the value stored in the button's Tag.</summary>
        private void BtnShortcut_Click(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            float angle = Convert.ToSingle(btn.Tag);
            _numAngle.Value = (decimal)angle;
            _driver.SetPositionFromUI(angle);
            UpdateAngleDisplay(_driver.Position);
        }

        /// <summary>Syncs the reverse-direction checkbox state back to the driver.</summary>
        private void ChkReverse_CheckedChanged(object sender, EventArgs e)
        {
            _driver.ReverseState = _chkReverse.Checked;
        }

        /// <summary>Toggles night mode on the driver and re-applies the UI theme.</summary>
        private void ChkNightMode_CheckedChanged(object sender, EventArgs e)
        {
            bool nightMode = _chkNightMode.Checked;
            _driver.NightMode = nightMode;
            ApplyTheme(nightMode);
        }

        /// <summary>Reads the numeric input and sends the new angle to the driver.</summary>
        private void BtnSetAngle_Click(object sender, EventArgs e)
        {
            float newAngle = (float)_numAngle.Value;
            _driver.SetPositionFromUI(newAngle);
            UpdateAngleDisplay(_driver.Position);
        }

        /// <summary>Formats and displays the given angle on the main readout label.</summary>
        private void UpdateAngleDisplay(float position)
        {
            _lblCurrentAngle.Text = position.ToString("F2") + "\u00b0";
        }

        /// <summary>Thread-safe display update called by the driver when position or reverse state changes.</summary>
        public void UpdateDisplay(float position, bool reverse)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => UpdateDisplay(position, reverse)));
                return;
            }

            UpdateAngleDisplay(position);
            if (_chkReverse.Checked != reverse)
                _chkReverse.Checked = reverse;
        }

        /// <summary>
        /// Applies the selected color theme to all controls.
        /// Night mode uses a red-on-black scheme to preserve dark adaptation at the telescope.
        /// </summary>
        private void ApplyTheme(bool nightMode)
        {
            if (nightMode)
            {
                // Red-on-black for night vision
                Color bgColor = Color.Black;
                Color fgColor = Color.FromArgb(180, 0, 0);
                Color ctrlBg = Color.FromArgb(32, 32, 32);
                Color displayBg = Color.FromArgb(16, 16, 16);

                BackColor = bgColor;
                ForeColor = fgColor;

                _lblCurrentAngle.BackColor = displayBg;
                _lblCurrentAngle.ForeColor = Color.FromArgb(220, 0, 0);

                _numAngle.BackColor = ctrlBg;
                _numAngle.ForeColor = fgColor;

                _lblStatus.ForeColor = Color.FromArgb(180, 0, 0);

                foreach (Control ctrl in Controls)
                {
                    if (ctrl is Button btn)
                    {
                        btn.BackColor = ctrlBg;
                        btn.ForeColor = fgColor;
                        btn.FlatStyle = FlatStyle.Flat;
                        btn.FlatAppearance.BorderColor = Color.FromArgb(100, 0, 0);
                    }
                    else if (ctrl is Label lbl && lbl != _lblCurrentAngle && lbl != _lblStatus)
                    {
                        lbl.ForeColor = fgColor;
                    }
                    else if (ctrl is CheckBox chk)
                    {
                        chk.ForeColor = fgColor;
                    }
                }
            }
            else
            {
                // Light theme — standard WinForms defaults
                Color bgColor = SystemColors.Control;
                Color fgColor = SystemColors.ControlText;

                BackColor = bgColor;
                ForeColor = fgColor;

                _lblCurrentAngle.BackColor = Color.White;
                _lblCurrentAngle.ForeColor = SystemColors.ControlText;

                _numAngle.BackColor = SystemColors.Window;
                _numAngle.ForeColor = SystemColors.WindowText;

                _lblStatus.ForeColor = Color.Green;

                foreach (Control ctrl in Controls)
                {
                    if (ctrl is Button btn)
                    {
                        btn.BackColor = SystemColors.Control;
                        btn.ForeColor = SystemColors.ControlText;
                        btn.FlatStyle = FlatStyle.Standard;
                    }
                    else if (ctrl is Label lbl && lbl != _lblCurrentAngle && lbl != _lblStatus)
                    {
                        lbl.ForeColor = fgColor;
                    }
                    else if (ctrl is CheckBox chk)
                    {
                        chk.ForeColor = fgColor;
                    }
                }
            }
        }

        /// <summary>
        /// Prevents the user from closing the form while connected — hides it instead.
        /// The driver sets AllowClose = true when disconnecting.
        /// </summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!AllowClose)
            {
                e.Cancel = true;
                Hide();
            }
            base.OnFormClosing(e);
        }
    }
}
