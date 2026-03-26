// =============================================================================
// PHD Manual ASCOM Rotator V2 — SetupDialogForm.cs
//
// Modal configuration dialog shown via the ASCOM SetupDialog() method.
// Allows the user to set the rotator display name, toggle reverse direction,
// enable/disable trace logging, configure short-path rotation, and configure
// simulated rotation speed.
// =============================================================================

using System;
using System.Drawing;
using System.Windows.Forms;

namespace ASCOM.PHDManualV2
{
    public class SetupDialogForm : Form
    {
        private readonly Rotator _driver;

        private Label _lblTitle;
        private Label _lblNameCaption;
        private TextBox _txtRotatorName;
        private CheckBox _chkReverse;
        private CheckBox _chkTrace;
        private CheckBox _chkShortPath;
        private CheckBox _chkSimSpeed;
        private Label _lblSpeedCaption;
        private NumericUpDown _numSpeed;
        private Label _lblSpeedUnit;
        private Button _btnOK;
        private Button _btnCancel;

        public SetupDialogForm(Rotator driver)
        {
            _driver = driver;
            InitializeControls();
            LoadSettings();
        }

        private void InitializeControls()
        {
            Text = "PHD Manual Rotator V2 Setup";
            Size = new Size(370, 340);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            // Title
            _lblTitle = new Label
            {
                Text = "PHD Manual ASCOM Rotator V2",
                Location = new Point(15, 15),
                Size = new Size(330, 22),
                Font = new Font(Font.FontFamily, 11f, FontStyle.Bold)
            };

            // Rotator Name
            _lblNameCaption = new Label
            {
                Text = "Rotator Name:",
                Location = new Point(15, 50),
                Size = new Size(100, 20)
            };

            _txtRotatorName = new TextBox
            {
                Location = new Point(120, 48),
                Size = new Size(220, 24)
            };

            // Reverse
            _chkReverse = new CheckBox
            {
                Text = "Reverse Direction",
                Location = new Point(15, 85),
                Size = new Size(310, 22)
            };

            // Trace logging
            _chkTrace = new CheckBox
            {
                Text = "Enable Trace Logging",
                Location = new Point(15, 115),
                Size = new Size(310, 22)
            };

            // Short-path rotation
            _chkShortPath = new CheckBox
            {
                Text = "Short-path rotation (always take shortest arc)",
                Location = new Point(15, 150),
                Size = new Size(330, 22)
            };

            // Simulated speed
            _chkSimSpeed = new CheckBox
            {
                Text = "Simulate rotation speed",
                Location = new Point(15, 180),
                Size = new Size(330, 22)
            };
            _chkSimSpeed.CheckedChanged += ChkSimSpeed_CheckedChanged;

            _lblSpeedCaption = new Label
            {
                Text = "Speed:",
                Location = new Point(35, 210),
                Size = new Size(50, 20)
            };

            _numSpeed = new NumericUpDown
            {
                Location = new Point(90, 208),
                Size = new Size(80, 24),
                Minimum = 1,
                Maximum = 360,
                DecimalPlaces = 1,
                Increment = 1,
                Value = 3
            };

            _lblSpeedUnit = new Label
            {
                Text = "\u00b0/sec",
                Location = new Point(175, 210),
                Size = new Size(50, 20)
            };

            // OK button
            _btnOK = new Button
            {
                Text = "OK",
                Location = new Point(170, 255),
                Size = new Size(80, 28),
                DialogResult = DialogResult.OK
            };
            _btnOK.Click += BtnOK_Click;

            // Cancel button
            _btnCancel = new Button
            {
                Text = "Cancel",
                Location = new Point(260, 255),
                Size = new Size(80, 28),
                DialogResult = DialogResult.Cancel
            };

            AcceptButton = _btnOK;
            CancelButton = _btnCancel;

            Controls.AddRange(new Control[]
            {
                _lblTitle,
                _lblNameCaption,
                _txtRotatorName,
                _chkReverse,
                _chkTrace,
                _chkShortPath,
                _chkSimSpeed,
                _lblSpeedCaption,
                _numSpeed,
                _lblSpeedUnit,
                _btnOK,
                _btnCancel
            });
        }

        /// <summary>Enables or disables the speed input controls based on the checkbox state.</summary>
        private void ChkSimSpeed_CheckedChanged(object sender, EventArgs e)
        {
            bool enabled = _chkSimSpeed.Checked;
            _numSpeed.Enabled = enabled;
            _lblSpeedCaption.Enabled = enabled;
            _lblSpeedUnit.Enabled = enabled;
        }

        /// <summary>Populates all form controls from the current driver settings.</summary>
        private void LoadSettings()
        {
            _txtRotatorName.Text = _driver.RotatorName;
            _chkReverse.Checked = _driver.ReverseState;
            _chkTrace.Checked = _driver.TraceEnabled;
            _chkShortPath.Checked = _driver.ShortPathEnabled;
            _chkSimSpeed.Checked = _driver.SimulatedSpeedEnabled;
            _numSpeed.Value = (decimal)_driver.SimulatedSpeed;

            // Trigger the enable/disable logic
            ChkSimSpeed_CheckedChanged(null, EventArgs.Empty);
        }

        /// <summary>Writes form values back to the driver when the user clicks OK.</summary>
        private void BtnOK_Click(object sender, EventArgs e)
        {
            _driver.RotatorName = _txtRotatorName.Text.Trim();
            _driver.ReverseState = _chkReverse.Checked;
            _driver.TraceEnabled = _chkTrace.Checked;
            _driver.ShortPathEnabled = _chkShortPath.Checked;
            _driver.SimulatedSpeedEnabled = _chkSimSpeed.Checked;
            _driver.SimulatedSpeed = (float)_numSpeed.Value;
        }
    }
}
