// =============================================================================
// PHD Manual ASCOM Rotator V2 — Driver.cs
//
// A virtual ASCOM IRotatorV2 driver for PHD2 guiding software. Instead of
// controlling physical hardware, this driver provides a persistent UI window
// where the user manually enters the camera's rotation angle. PHD2 (or any
// ASCOM client) reads the angle via the standard IRotatorV2 interface to
// adjust guiding calibration.
//
// V2 adds:
//   - Short-path rotation (always take the shorter arc, ≤180°)
//   - Simulated rotation speed (animate position changes at configurable °/sec)
//   - Night mode (red-on-black theme for preserving dark adaptation)
//
// Structural foundation based on:
//   https://github.com/manojkoushik/USB_Focus_Rotator
//
// Developed by Brian Valente with Claude Code (Anthropic) as an AI-assisted coding tool.
// =============================================================================

using System;
using System.Collections;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using ASCOM;
using ASCOM.DeviceInterface;
using ASCOM.Utilities;

namespace ASCOM.PHDManualV2
{
    [Guid("c3d4e5f6-a7b8-9012-cdef-3456789abcde")]
    [ProgId(Rotator.DriverId)]
    [ClassInterface(ClassInterfaceType.None)]
    [ComVisible(true)]
    public class Rotator : IRotatorV2, IDisposable
    {
        internal const string DriverId = "ASCOM.PHDManualV2.Rotator";
        private const string DriverDescription = "PHD Manual ASCOM Rotator V2";

        // ASCOM Profile key names and defaults
        private const string RotatorNameKey = "RotatorName";
        private const string RotatorNameDefault = "PHD Manual Rotator V2";
        private const string ReverseKey = "Reverse";
        private const string ReverseDefault = "false";
        private const string TraceLevelKey = "TraceLevel";
        private const string TraceLevelDefault = "false";
        private const string PositionKey = "Position";
        private const string PositionDefault = "0.0";
        private const string ShortPathKey = "ShortPathEnabled";
        private const string ShortPathDefault = "true";
        private const string SimSpeedEnabledKey = "SimulatedSpeedEnabled";
        private const string SimSpeedEnabledDefault = "false";
        private const string SimSpeedKey = "SimulatedSpeed";
        private const string SimSpeedDefault = "3.0";
        private const string NightModeKey = "NightMode";
        private const string NightModeDefault = "false";

        private readonly object _lock = new object();

        // Driver state
        private bool _connectedState;
        private float _position;
        private float _targetPosition;
        private bool _reverse;
        private string _rotatorName = RotatorNameDefault;

        // V2 feature state
        private bool _shortPathEnabled = true;
        private bool _simulatedSpeedEnabled;
        private float _simulatedSpeed = 3.0f;
        private bool _nightMode;

        // Simulated movement state
        private System.Threading.Timer _moveTimer;
        private DateTime _lastTickTime;
        private float _moveDirection;
        private float _remainingDelta;
        private bool _isMoving;

        // UI form and thread
        private RotatorControlForm _controlForm;
        private Thread _formThread;
        private readonly ManualResetEvent _formReady = new ManualResetEvent(false);

        // ASCOM Platform utilities
        private TraceLogger _tl;
        private Util _utilities;

        public Rotator()
        {
            _tl = new TraceLogger("", "PHDManualRotatorV2");
            ReadProfile();
            _tl.LogMessage("Rotator", "Starting initialization");
            _utilities = new Util();
            _tl.LogMessage("Rotator", "Completed initialization");
        }

        // =====================================================================
        // IRotatorV2 — Common ASCOM device members
        // =====================================================================

        public bool Connected
        {
            get
            {
                LogMessage("Connected Get", _connectedState.ToString());
                return _connectedState;
            }
            set
            {
                LogMessage("Connected Set", value.ToString());
                if (value == _connectedState)
                    return;

                if (value)
                {
                    _connectedState = true;
                    StartControlForm();
                }
                else
                {
                    StopMovement();
                    WriteProfile();
                    StopControlForm();
                    _connectedState = false;
                }
            }
        }

        public string Description
        {
            get
            {
                LogMessage("Description Get", DriverDescription);
                return DriverDescription;
            }
        }

        public string DriverInfo
        {
            get
            {
                string info = DriverDescription + " v" + DriverVersion;
                LogMessage("DriverInfo Get", info);
                return info;
            }
        }

        public string DriverVersion
        {
            get
            {
                var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                string ver = version.Major + "." + version.Minor;
                LogMessage("DriverVersion Get", ver);
                return ver;
            }
        }

        public short InterfaceVersion
        {
            get
            {
                LogMessage("InterfaceVersion Get", "2");
                return 2;
            }
        }

        public string Name
        {
            get
            {
                LogMessage("Name Get", _rotatorName);
                return _rotatorName;
            }
        }

        public void SetupDialog()
        {
            if (_connectedState)
                throw new ASCOM.DriverException("Cannot show setup dialog while connected");

            using (var form = new SetupDialogForm(this))
            {
                if (form.ShowDialog() == DialogResult.OK)
                {
                    WriteProfile();
                }
            }
        }

        public string Action(string actionName, string actionParameters)
        {
            LogMessage("Action", "Not implemented: " + actionName);
            throw new ActionNotImplementedException("Action " + actionName + " is not implemented by this driver");
        }

        public ArrayList SupportedActions
        {
            get
            {
                LogMessage("SupportedActions Get", "Returning empty list");
                return new ArrayList();
            }
        }

        public void CommandBlind(string command, bool raw) { throw new MethodNotImplementedException("CommandBlind"); }
        public bool CommandBool(string command, bool raw) { throw new MethodNotImplementedException("CommandBool"); }
        public string CommandString(string command, bool raw) { throw new MethodNotImplementedException("CommandString"); }

        public void Dispose()
        {
            if (_connectedState)
            {
                Connected = false;
            }

            if (_moveTimer != null)
            {
                _moveTimer.Dispose();
                _moveTimer = null;
            }

            if (_tl != null)
            {
                _tl.Enabled = false;
                _tl.Dispose();
                _tl = null;
            }

            if (_utilities != null)
            {
                _utilities.Dispose();
                _utilities = null;
            }

            _formReady.Dispose();
        }

        // =====================================================================
        // IRotatorV2 — Rotator-specific members
        // =====================================================================

        public bool CanReverse
        {
            get
            {
                LogMessage("CanReverse Get", "true");
                return true;
            }
        }

        public bool Reverse
        {
            get
            {
                lock (_lock)
                {
                    LogMessage("Reverse Get", _reverse.ToString());
                    return _reverse;
                }
            }
            set
            {
                lock (_lock)
                {
                    _reverse = value;
                    LogMessage("Reverse Set", value.ToString());
                }
                UpdateControlFormDisplay();
            }
        }

        public float Position
        {
            get
            {
                CheckConnected("Position");
                lock (_lock)
                {
                    LogMessage("Position Get", _position.ToString(CultureInfo.InvariantCulture));
                    return _position;
                }
            }
        }

        public float TargetPosition
        {
            get
            {
                CheckConnected("TargetPosition");
                lock (_lock)
                {
                    LogMessage("TargetPosition Get", _targetPosition.ToString(CultureInfo.InvariantCulture));
                    return _targetPosition;
                }
            }
        }

        public float StepSize
        {
            get
            {
                LogMessage("StepSize Get", "1.0");
                return 1.0f;
            }
        }

        public bool IsMoving
        {
            get
            {
                lock (_lock)
                {
                    LogMessage("IsMoving Get", _isMoving.ToString());
                    return _isMoving;
                }
            }
        }

        public void Move(float relativePosition)
        {
            CheckConnected("Move");
            LogMessage("Move", relativePosition.ToString(CultureInfo.InvariantCulture));

            float offset = relativePosition;
            if (_reverse)
                offset = -offset;

            float target;
            lock (_lock)
            {
                target = NormalizeAngle(_position + offset);
            }

            StartMove(target);
            LogMessage("Move", "Target position: " + target.ToString(CultureInfo.InvariantCulture));
        }

        public void MoveAbsolute(float position)
        {
            CheckConnected("MoveAbsolute");
            LogMessage("MoveAbsolute", position.ToString(CultureInfo.InvariantCulture));

            if (position < 0.0f || position >= 360.0f)
                throw new InvalidValueException("MoveAbsolute", position.ToString(), "0 to 359.999");

            StartMove(NormalizeAngle(position));
            LogMessage("MoveAbsolute", "Target position: " + position.ToString(CultureInfo.InvariantCulture));
        }

        public void Halt()
        {
            LogMessage("Halt", "Stopping movement");
            StopMovement();
        }

        // =====================================================================
        // Internal methods — used by UI forms
        // =====================================================================

        internal void SetPositionFromUI(float angle)
        {
            float normalized = NormalizeAngle(angle);

            if (_simulatedSpeedEnabled)
            {
                StartMove(normalized);
            }
            else
            {
                lock (_lock)
                {
                    _position = normalized;
                    _targetPosition = normalized;
                }
            }
            LogMessage("SetPositionFromUI", "Position set to " + normalized.ToString(CultureInfo.InvariantCulture));
        }

        internal string RotatorName
        {
            get { return _rotatorName; }
            set { _rotatorName = value; }
        }

        internal bool ReverseState
        {
            get { lock (_lock) { return _reverse; } }
            set { lock (_lock) { _reverse = value; } }
        }

        internal bool TraceEnabled
        {
            get { return _tl.Enabled; }
            set { _tl.Enabled = value; }
        }

        internal bool ShortPathEnabled
        {
            get { lock (_lock) { return _shortPathEnabled; } }
            set { lock (_lock) { _shortPathEnabled = value; } }
        }

        internal bool SimulatedSpeedEnabled
        {
            get { lock (_lock) { return _simulatedSpeedEnabled; } }
            set { lock (_lock) { _simulatedSpeedEnabled = value; } }
        }

        internal float SimulatedSpeed
        {
            get { lock (_lock) { return _simulatedSpeed; } }
            set { lock (_lock) { _simulatedSpeed = value; } }
        }

        internal bool NightMode
        {
            get { lock (_lock) { return _nightMode; } }
            set { lock (_lock) { _nightMode = value; } }
        }

        // =====================================================================
        // Movement logic
        // =====================================================================

        private void StartMove(float target)
        {
            StopMovement();

            float currentPos;
            bool useShortPath;
            bool useSimSpeed;
            float speed;

            lock (_lock)
            {
                currentPos = _position;
                _targetPosition = target;
                useShortPath = _shortPathEnabled;
                useSimSpeed = _simulatedSpeedEnabled;
                speed = _simulatedSpeed;
            }

            // Compute the movement delta
            float delta = target - currentPos;

            // Apply short-path: ensure |delta| <= 180
            if (useShortPath)
            {
                if (delta > 180.0f) delta -= 360.0f;
                if (delta < -180.0f) delta += 360.0f;
            }

            if (Math.Abs(delta) < 0.001f)
            {
                // Already at target
                lock (_lock)
                {
                    _position = target;
                }
                UpdateControlFormDisplay();
                return;
            }

            if (!useSimSpeed || speed <= 0.0f)
            {
                // Instant move
                lock (_lock)
                {
                    _position = target;
                }
                UpdateControlFormDisplay();
                LogMessage("StartMove", "Instant move to " + target.ToString(CultureInfo.InvariantCulture));
                return;
            }

            // Simulated movement — start timer
            lock (_lock)
            {
                _moveDirection = Math.Sign(delta);
                _remainingDelta = Math.Abs(delta);
                _isMoving = true;
                _lastTickTime = DateTime.UtcNow;
            }

            LogMessage("StartMove", "Simulated move: delta=" + delta.ToString(CultureInfo.InvariantCulture)
                + " speed=" + speed.ToString(CultureInfo.InvariantCulture));

            _moveTimer = new System.Threading.Timer(OnMoveTick, null, 0, 33);
        }

        private void OnMoveTick(object state)
        {
            DateTime now = DateTime.UtcNow;
            float speed;
            float direction;
            float remaining;
            float pos;
            float target;

            lock (_lock)
            {
                if (!_isMoving)
                    return;

                double elapsedSeconds = (now - _lastTickTime).TotalSeconds;
                _lastTickTime = now;

                speed = _simulatedSpeed;
                direction = _moveDirection;
                remaining = _remainingDelta;
                target = _targetPosition;
                pos = _position;

                float step = speed * (float)elapsedSeconds;

                if (step >= remaining)
                {
                    // Arrived at target
                    _position = target;
                    _remainingDelta = 0;
                    _isMoving = false;
                }
                else
                {
                    _position = NormalizeAngle(pos + direction * step);
                    _remainingDelta = remaining - step;
                }
            }

            // Stop timer if we've arrived (do this outside the lock)
            bool stillMoving;
            lock (_lock) { stillMoving = _isMoving; }

            if (!stillMoving)
            {
                var timer = _moveTimer;
                _moveTimer = null;
                timer?.Dispose();
                LogMessage("OnMoveTick", "Arrived at target");
            }

            UpdateControlFormDisplay();
        }

        private void StopMovement()
        {
            lock (_lock)
            {
                _isMoving = false;
                _targetPosition = _position;
            }

            var timer = _moveTimer;
            _moveTimer = null;
            timer?.Dispose();
        }

        // =====================================================================
        // UI thread management
        // =====================================================================

        private void StartControlForm()
        {
            _formReady.Reset();

            _formThread = new Thread(() =>
            {
                _controlForm = new RotatorControlForm(this);
                _controlForm.Show();
                _formReady.Set();
                Application.Run(_controlForm);
            });
            _formThread.SetApartmentState(ApartmentState.STA);
            _formThread.IsBackground = true;
            _formThread.Name = "RotatorControlFormThread";
            _formThread.Start();

            _formReady.WaitOne(5000);
        }

        private void StopControlForm()
        {
            if (_controlForm != null && _controlForm.IsHandleCreated)
            {
                try
                {
                    _controlForm.BeginInvoke(new Action(() =>
                    {
                        _controlForm.AllowClose = true;
                        _controlForm.Close();
                    }));
                }
                catch (ObjectDisposedException) { }

                _formThread.Join(3000);
            }

            _controlForm = null;
            _formThread = null;
        }

        private void UpdateControlFormDisplay()
        {
            if (_controlForm != null && _controlForm.IsHandleCreated)
            {
                float pos;
                bool rev;
                lock (_lock)
                {
                    pos = _position;
                    rev = _reverse;
                }

                try
                {
                    _controlForm.BeginInvoke(new Action(() =>
                    {
                        _controlForm.UpdateDisplay(pos, rev);
                    }));
                }
                catch (ObjectDisposedException) { }
            }
        }

        // =====================================================================
        // Helper methods
        // =====================================================================

        private static float NormalizeAngle(float angle)
        {
            angle = angle % 360.0f;
            if (angle < 0) angle += 360.0f;
            return angle;
        }

        private void CheckConnected(string message)
        {
            if (!_connectedState)
                throw new NotConnectedException(message);
        }

        private void LogMessage(string identifier, string message)
        {
            if (_tl != null)
                _tl.LogMessage(identifier, message);
        }

        // =====================================================================
        // ASCOM Profile persistence
        // =====================================================================

        internal void ReadProfile()
        {
            using (Profile driverProfile = new Profile())
            {
                driverProfile.DeviceType = "Rotator";
                _tl.Enabled = Convert.ToBoolean(driverProfile.GetValue(DriverId, TraceLevelKey, string.Empty, TraceLevelDefault));
                _rotatorName = driverProfile.GetValue(DriverId, RotatorNameKey, string.Empty, RotatorNameDefault);
                _reverse = Convert.ToBoolean(driverProfile.GetValue(DriverId, ReverseKey, string.Empty, ReverseDefault));
                _shortPathEnabled = Convert.ToBoolean(driverProfile.GetValue(DriverId, ShortPathKey, string.Empty, ShortPathDefault));
                _simulatedSpeedEnabled = Convert.ToBoolean(driverProfile.GetValue(DriverId, SimSpeedEnabledKey, string.Empty, SimSpeedEnabledDefault));
                _nightMode = Convert.ToBoolean(driverProfile.GetValue(DriverId, NightModeKey, string.Empty, NightModeDefault));

                string speedStr = driverProfile.GetValue(DriverId, SimSpeedKey, string.Empty, SimSpeedDefault);
                if (float.TryParse(speedStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float spd))
                    _simulatedSpeed = spd;
                else
                    _simulatedSpeed = 3.0f;

                string posStr = driverProfile.GetValue(DriverId, PositionKey, string.Empty, PositionDefault);
                if (float.TryParse(posStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float pos))
                    _position = NormalizeAngle(pos);
                else
                    _position = 0.0f;

                _targetPosition = _position;
            }
        }

        internal void WriteProfile()
        {
            using (Profile driverProfile = new Profile())
            {
                driverProfile.DeviceType = "Rotator";
                driverProfile.WriteValue(DriverId, TraceLevelKey, _tl.Enabled.ToString());
                driverProfile.WriteValue(DriverId, RotatorNameKey, _rotatorName);
                driverProfile.WriteValue(DriverId, ReverseKey, _reverse.ToString());
                driverProfile.WriteValue(DriverId, PositionKey, _position.ToString(CultureInfo.InvariantCulture));
                driverProfile.WriteValue(DriverId, ShortPathKey, _shortPathEnabled.ToString());
                driverProfile.WriteValue(DriverId, SimSpeedEnabledKey, _simulatedSpeedEnabled.ToString());
                driverProfile.WriteValue(DriverId, SimSpeedKey, _simulatedSpeed.ToString(CultureInfo.InvariantCulture));
                driverProfile.WriteValue(DriverId, NightModeKey, _nightMode.ToString());
            }
        }

        // =====================================================================
        // COM Registration
        // =====================================================================

        [ComRegisterFunction]
        public static void RegisterASCOM(Type t)
        {
            RegUnregASCOM(true);
        }

        [ComUnregisterFunction]
        public static void UnregisterASCOM(Type t)
        {
            RegUnregASCOM(false);
        }

        private static void RegUnregASCOM(bool register)
        {
            using (var profile = new Profile())
            {
                profile.DeviceType = "Rotator";
                if (register)
                    profile.Register(DriverId, DriverDescription);
                else
                    profile.Unregister(DriverId);
            }
        }
    }
}
