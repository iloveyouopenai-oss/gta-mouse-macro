using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace GtaMouseMacro
{
    static class NativeMethods
    {
        public const int VK_XBUTTON1 = 0x05;
        public const int VK_XBUTTON2 = 0x06;
        public const int VK_F6 = 0x75;
        public const int VK_F7 = 0x76;
        public const int VK_F8 = 0x77;
        public const int VK_F9 = 0x78;
        public const int VK_F10 = 0x79;

        public const uint INPUT_MOUSE = 0;
        public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        public const uint MOUSEEVENTF_LEFTUP = 0x0004;

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public InputUnion u;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion
        {
            [FieldOffset(0)]
            public MOUSEINPUT mi;
            [FieldOffset(0)]
            public KEYBDINPUT ki;
            [FieldOffset(0)]
            public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("winmm.dll")]
        public static extern uint timeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll")]
        public static extern uint timeEndPeriod(uint uPeriod);

        public static bool IsKeyDown(int vKey)
        {
            return (GetAsyncKeyState(vKey) & 0x8000) != 0;
        }

        public static void SendLeftMouseEvent(uint flag)
        {
            INPUT[] inputs = new INPUT[1];
            inputs[0].type = INPUT_MOUSE;
            inputs[0].u.mi.dx = 0;
            inputs[0].u.mi.dy = 0;
            inputs[0].u.mi.mouseData = 0;
            inputs[0].u.mi.dwFlags = flag;
            inputs[0].u.mi.time = 0;
            inputs[0].u.mi.dwExtraInfo = IntPtr.Zero;
            SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT)));
        }
    }

    public class MacroConfig
    {
        // 0 = Any side button, 1 = Side Button 1 (Back / XButton1), 2 = Side Button 2 (Forward / XButton2)
        public int TriggerButton;
        // 0 = Hold to click, 1 = Toggle on/off
        public int TriggerMode;
        // Clicks per second (5 ~ 30)
        public int Cps;
        // 0 = F8, 1 = F6, 2 = F7, 3 = F9, 4 = F10, 5 = None
        public int HotkeyIndex;
        public bool RandomJitter;
        public bool PlaySound;
        public bool AlwaysOnTop;
        public bool MinimizeToTray;

        public MacroConfig()
        {
            TriggerButton = 0;
            TriggerMode = 0;
            Cps = 15;
            HotkeyIndex = 0;
            RandomJitter = true;
            PlaySound = true;
            AlwaysOnTop = false;
            MinimizeToTray = true;
        }

        private static string GetConfigPath()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(exeDir, "config.ini");
        }

        public static MacroConfig Load()
        {
            MacroConfig cfg = new MacroConfig();
            string path = GetConfigPath();
            if (!File.Exists(path)) return cfg;

            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                foreach (string rawLine in lines)
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();

                    int intVal;
                    bool boolVal;
                    if (key == "TriggerButton" && int.TryParse(val, out intVal))
                        cfg.TriggerButton = Clamp(intVal, 0, 2);
                    else if (key == "TriggerMode" && int.TryParse(val, out intVal))
                        cfg.TriggerMode = Clamp(intVal, 0, 1);
                    else if (key == "Cps" && int.TryParse(val, out intVal))
                        cfg.Cps = Clamp(intVal, 5, 30);
                    else if (key == "HotkeyIndex" && int.TryParse(val, out intVal))
                        cfg.HotkeyIndex = Clamp(intVal, 0, 5);
                    else if (key == "RandomJitter" && bool.TryParse(val, out boolVal))
                        cfg.RandomJitter = boolVal;
                    else if (key == "PlaySound" && bool.TryParse(val, out boolVal))
                        cfg.PlaySound = boolVal;
                    else if (key == "AlwaysOnTop" && bool.TryParse(val, out boolVal))
                        cfg.AlwaysOnTop = boolVal;
                    else if (key == "MinimizeToTray" && bool.TryParse(val, out boolVal))
                        cfg.MinimizeToTray = boolVal;
                }
            }
            catch
            {
                // Ignore corrupt config and use defaults
            }

            return cfg;
        }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# GTA Mouse Macro Configuration");
                sb.AppendLine("TriggerButton=" + TriggerButton);
                sb.AppendLine("TriggerMode=" + TriggerMode);
                sb.AppendLine("Cps=" + Cps);
                sb.AppendLine("HotkeyIndex=" + HotkeyIndex);
                sb.AppendLine("RandomJitter=" + RandomJitter);
                sb.AppendLine("PlaySound=" + PlaySound);
                sb.AppendLine("AlwaysOnTop=" + AlwaysOnTop);
                sb.AppendLine("MinimizeToTray=" + MinimizeToTray);
                File.WriteAllText(GetConfigPath(), sb.ToString(), Encoding.UTF8);
            }
            catch
            {
                // Ignore write failures (e.g. read-only directory)
            }
        }

        public int GetHotkeyVk()
        {
            switch (HotkeyIndex)
            {
                case 0: return NativeMethods.VK_F8;
                case 1: return NativeMethods.VK_F6;
                case 2: return NativeMethods.VK_F7;
                case 3: return NativeMethods.VK_F9;
                case 4: return NativeMethods.VK_F10;
                default: return 0;
            }
        }

        public string GetHotkeyName()
        {
            switch (HotkeyIndex)
            {
                case 0: return "F8";
                case 1: return "F6";
                case 2: return "F7";
                case 3: return "F9";
                case 4: return "F10";
                default: return "None";
            }
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }

    public class MainForm : Form
    {
        private readonly MacroConfig _config;
        private readonly bool _isAdmin;

        // Runtime state shared with worker thread
        private volatile bool _running = true;
        private volatile bool _macroEnabled = true;
        private volatile bool _toggleLatched = false;
        private volatile bool _isActivelyClicking = false;
        private volatile int _triggerButton;
        private volatile int _triggerMode;
        private volatile int _cps;
        private volatile int _hotkeyVk;
        private volatile bool _randomJitter;
        private volatile bool _playSound;

        private Thread _workerThread;
        private bool _forceExit = false;

        // UI Controls
        private Panel _statusPanel;
        private Label _lblStatus;
        private Label _lblSubStatus;
        private Button _btnToggleEnable;

        private ComboBox _cmbTriggerButton;
        private RadioButton _radHold;
        private RadioButton _radToggle;
        private TrackBar _trkCps;
        private NumericUpDown _numCps;
        private ComboBox _cmbHotkey;
        private CheckBox _chkJitter;
        private CheckBox _chkSound;
        private CheckBox _chkTopMost;
        private CheckBox _chkTray;

        private Button _btnTestArea;
        private Label _lblTestStats;
        private Button _btnResetTest;
        private Label _lblAdminStatus;
        private Button _btnRestartAdmin;

        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _trayToggleItem;
        private Icon _iconReady;
        private Icon _iconClicking;
        private Icon _iconPaused;

        // Test area metrics
        private int _testClickCount = 0;
        private readonly Queue<long> _testClickTimestamps = new Queue<long>();
        private readonly Stopwatch _testWatch = Stopwatch.StartNew();

        private bool _uiSyncing = false;

        public MainForm()
        {
            _config = MacroConfig.Load();
            _isAdmin = CheckIsAdministrator();
            SyncConfigToVolatiles();

            InitializeIcons();
            InitializeUi();
            InitializeTray();
            ApplyConfigToUi();
            UpdateStatusVisuals();

            _workerThread = new Thread(WorkerLoop);
            _workerThread.IsBackground = true;
            _workerThread.Priority = ThreadPriority.AboveNormal;
            _workerThread.Start();
        }

        private static bool CheckIsAdministrator()
        {
            try
            {
                WindowsIdentity identity = WindowsIdentity.GetCurrent();
                WindowsPrincipal principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }

        private void SyncConfigToVolatiles()
        {
            _triggerButton = _config.TriggerButton;
            _triggerMode = _config.TriggerMode;
            _cps = _config.Cps;
            _hotkeyVk = _config.GetHotkeyVk();
            _randomJitter = _config.RandomJitter;
            _playSound = _config.PlaySound;
        }

        private void InitializeIcons()
        {
            _iconReady = CreateStatusIcon(Color.FromArgb(16, 185, 129));    // Emerald Green
            _iconClicking = CreateStatusIcon(Color.FromArgb(245, 101, 45)); // Vivid Orange
            _iconPaused = CreateStatusIcon(Color.FromArgb(148, 163, 184));  // Slate Gray
        }

        private static Icon CreateStatusIcon(Color accentColor)
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (SolidBrush outerBrush = new SolidBrush(Color.FromArgb(30, 41, 59)))
                {
                    g.FillEllipse(outerBrush, 2, 2, 28, 28);
                }
                using (SolidBrush innerBrush = new SolidBrush(accentColor))
                {
                    g.FillEllipse(innerBrush, 7, 7, 18, 18);
                }
                using (Pen ringPen = new Pen(Color.White, 2f))
                {
                    g.DrawEllipse(ringPen, 3, 3, 26, 26);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        private void InitializeUi()
        {
            this.SuspendLayout();
            this.Text = _isAdmin ? "GTA Mouse Macro [Admin]" : "GTA Mouse Macro";
            this.Icon = _iconReady;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(248, 250, 252);
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            // 1. Top Status Banner
            _statusPanel = new Panel();
            _statusPanel.Location = new Point(16, 14);
            _statusPanel.Size = new Size(464, 68);
            _statusPanel.BackColor = Color.FromArgb(236, 253, 245);
            _statusPanel.BorderStyle = BorderStyle.FixedSingle;
            this.Controls.Add(_statusPanel);

            _lblStatus = new Label();
            _lblStatus.Location = new Point(14, 10);
            _lblStatus.Size = new Size(306, 26);
            _lblStatus.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            _lblStatus.ForeColor = Color.FromArgb(6, 95, 70);
            _statusPanel.Controls.Add(_lblStatus);

            _lblSubStatus = new Label();
            _lblSubStatus.Location = new Point(14, 38);
            _lblSubStatus.Size = new Size(306, 20);
            _lblSubStatus.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            _lblSubStatus.ForeColor = Color.FromArgb(71, 85, 105);
            _statusPanel.Controls.Add(_lblSubStatus);

            _btnToggleEnable = new Button();
            _btnToggleEnable.Location = new Point(332, 16);
            _btnToggleEnable.Size = new Size(118, 34);
            _btnToggleEnable.FlatStyle = FlatStyle.Flat;
            _btnToggleEnable.BackColor = Color.White;
            _btnToggleEnable.ForeColor = Color.FromArgb(30, 41, 59);
            _btnToggleEnable.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            _btnToggleEnable.Cursor = Cursors.Hand;
            _btnToggleEnable.Click += OnToggleEnableClicked;
            _statusPanel.Controls.Add(_btnToggleEnable);

            // 2. Settings Card
            GroupBox grpSettings = new GroupBox();
            grpSettings.Text = " Macro Settings ";
            grpSettings.Location = new Point(16, 92);
            grpSettings.Size = new Size(464, 262);
            grpSettings.BackColor = Color.White;
            grpSettings.ForeColor = Color.FromArgb(51, 65, 85);
            this.Controls.Add(grpSettings);

            // Trigger Side Button
            Label lblBtn = new Label();
            lblBtn.Text = "Trigger Key:";
            lblBtn.Location = new Point(16, 30);
            lblBtn.Size = new Size(104, 24);
            grpSettings.Controls.Add(lblBtn);

            _cmbTriggerButton = new ComboBox();
            _cmbTriggerButton.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbTriggerButton.Location = new Point(124, 26);
            _cmbTriggerButton.Size = new Size(324, 26);
            _cmbTriggerButton.Items.Add("Any Side Button (X1 / X2, Recommended)");
            _cmbTriggerButton.Items.Add("Side Button 1 Only (Back / XButton1)");
            _cmbTriggerButton.Items.Add("Side Button 2 Only (Forward / XButton2)");
            _cmbTriggerButton.SelectedIndexChanged += OnSettingChanged;
            grpSettings.Controls.Add(_cmbTriggerButton);

            // Trigger Mode
            Label lblMode = new Label();
            lblMode.Text = "Trigger Mode:";
            lblMode.Location = new Point(16, 66);
            lblMode.Size = new Size(104, 24);
            grpSettings.Controls.Add(lblMode);

            _radHold = new RadioButton();
            _radHold.Text = "Hold to Click";
            _radHold.Location = new Point(124, 64);
            _radHold.Size = new Size(140, 24);
            _radHold.CheckedChanged += OnSettingChanged;
            grpSettings.Controls.Add(_radHold);

            _radToggle = new RadioButton();
            _radToggle.Text = "Toggle On/Off";
            _radToggle.Location = new Point(272, 64);
            _radToggle.Size = new Size(140, 24);
            _radToggle.CheckedChanged += OnSettingChanged;
            grpSettings.Controls.Add(_radToggle);

            // Click Speed (CPS)
            Label lblSpeed = new Label();
            lblSpeed.Text = "Click Speed:";
            lblSpeed.Location = new Point(16, 102);
            lblSpeed.Size = new Size(104, 24);
            grpSettings.Controls.Add(lblSpeed);

            _trkCps = new TrackBar();
            _trkCps.AutoSize = false;
            _trkCps.Minimum = 5;
            _trkCps.Maximum = 30;
            _trkCps.TickFrequency = 5;
            _trkCps.Location = new Point(120, 98);
            _trkCps.Size = new Size(220, 30);
            _trkCps.Scroll += OnTrackBarScrolled;
            grpSettings.Controls.Add(_trkCps);

            _numCps = new NumericUpDown();
            _numCps.Minimum = 5;
            _numCps.Maximum = 30;
            _numCps.Location = new Point(346, 99);
            _numCps.Size = new Size(56, 26);
            _numCps.ValueChanged += OnNumericCpsChanged;
            grpSettings.Controls.Add(_numCps);

            Label lblCpsUnit = new Label();
            lblCpsUnit.Text = "CPS";
            lblCpsUnit.Location = new Point(408, 102);
            lblCpsUnit.Size = new Size(42, 24);
            grpSettings.Controls.Add(lblCpsUnit);

            Label lblCpsTip = new Label();
            lblCpsTip.Text = "Recommended: 12–18 CPS (maxes out GTA Online loot speed)";
            lblCpsTip.Location = new Point(124, 134);
            lblCpsTip.Size = new Size(328, 18);
            lblCpsTip.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
            lblCpsTip.ForeColor = Color.FromArgb(100, 116, 139);
            grpSettings.Controls.Add(lblCpsTip);

            // Global Pause/Resume Hotkey
            Label lblHotkey = new Label();
            lblHotkey.Text = "Toggle Hotkey:";
            lblHotkey.Location = new Point(16, 166);
            lblHotkey.Size = new Size(104, 24);
            grpSettings.Controls.Add(lblHotkey);

            _cmbHotkey = new ComboBox();
            _cmbHotkey.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbHotkey.Location = new Point(124, 162);
            _cmbHotkey.Size = new Size(116, 26);
            _cmbHotkey.Items.Add("F8 (Default)");
            _cmbHotkey.Items.Add("F6");
            _cmbHotkey.Items.Add("F7");
            _cmbHotkey.Items.Add("F9");
            _cmbHotkey.Items.Add("F10");
            _cmbHotkey.Items.Add("Disabled");
            _cmbHotkey.SelectedIndexChanged += OnSettingChanged;
            grpSettings.Controls.Add(_cmbHotkey);

            Label lblHotkeyTip = new Label();
            lblHotkeyTip.Text = "Quickly pause when alt-tabbed";
            lblHotkeyTip.Location = new Point(248, 166);
            lblHotkeyTip.Size = new Size(200, 22);
            lblHotkeyTip.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            lblHotkeyTip.ForeColor = Color.FromArgb(100, 116, 139);
            grpSettings.Controls.Add(lblHotkeyTip);

            // Checkboxes
            _chkJitter = new CheckBox();
            _chkJitter.Text = "Anti-drop timing jitter";
            _chkJitter.Location = new Point(18, 200);
            _chkJitter.Size = new Size(205, 22);
            _chkJitter.CheckedChanged += OnSettingChanged;
            grpSettings.Controls.Add(_chkJitter);

            _chkSound = new CheckBox();
            _chkSound.Text = "Toggle audio beep";
            _chkSound.Location = new Point(248, 200);
            _chkSound.Size = new Size(195, 22);
            _chkSound.CheckedChanged += OnSettingChanged;
            grpSettings.Controls.Add(_chkSound);

            _chkTopMost = new CheckBox();
            _chkTopMost.Text = "Always on top";
            _chkTopMost.Location = new Point(18, 226);
            _chkTopMost.Size = new Size(205, 22);
            _chkTopMost.CheckedChanged += OnSettingChanged;
            grpSettings.Controls.Add(_chkTopMost);

            _chkTray = new CheckBox();
            _chkTray.Text = "Minimize to system tray";
            _chkTray.Location = new Point(248, 226);
            _chkTray.Size = new Size(195, 22);
            _chkTray.CheckedChanged += OnSettingChanged;
            grpSettings.Controls.Add(_chkTray);

            // 3. Test Area
            GroupBox grpTest = new GroupBox();
            grpTest.Text = " Live Test Area ";
            grpTest.Location = new Point(16, 364);
            grpTest.Size = new Size(464, 110);
            grpTest.BackColor = Color.White;
            grpTest.ForeColor = Color.FromArgb(51, 65, 85);
            this.Controls.Add(grpTest);

            _btnTestArea = new Button();
            _btnTestArea.Text = "Hover here and press your mouse side button to test";
            _btnTestArea.Location = new Point(16, 26);
            _btnTestArea.Size = new Size(432, 42);
            _btnTestArea.FlatStyle = FlatStyle.Flat;
            _btnTestArea.BackColor = Color.FromArgb(239, 246, 255);
            _btnTestArea.ForeColor = Color.FromArgb(30, 64, 175);
            _btnTestArea.FlatAppearance.BorderColor = Color.FromArgb(147, 197, 253);
            _btnTestArea.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _btnTestArea.Cursor = Cursors.Hand;
            _btnTestArea.MouseDown += OnTestAreaMouseDown;
            grpTest.Controls.Add(_btnTestArea);

            _lblTestStats = new Label();
            _lblTestStats.Text = "Total Left Clicks: 0   |   Live Speed: 0.0 CPS";
            _lblTestStats.Location = new Point(16, 78);
            _lblTestStats.Size = new Size(348, 22);
            _lblTestStats.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            _lblTestStats.ForeColor = Color.FromArgb(71, 85, 105);
            grpTest.Controls.Add(_lblTestStats);

            _btnResetTest = new Button();
            _btnResetTest.Text = "Reset";
            _btnResetTest.Location = new Point(378, 74);
            _btnResetTest.Size = new Size(70, 26);
            _btnResetTest.FlatStyle = FlatStyle.Flat;
            _btnResetTest.BackColor = Color.FromArgb(248, 250, 252);
            _btnResetTest.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            _btnResetTest.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            _btnResetTest.Click += OnResetTestClicked;
            grpTest.Controls.Add(_btnResetTest);

            // 4. Footer Bar
            _lblAdminStatus = new Label();
            _lblAdminStatus.Location = new Point(16, 488);
            _lblAdminStatus.Size = new Size(338, 28);
            _lblAdminStatus.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            if (_isAdmin)
            {
                _lblAdminStatus.Text = "Privileges: Administrator (works with elevated games)";
                _lblAdminStatus.ForeColor = Color.FromArgb(21, 128, 61);
            }
            else
            {
                _lblAdminStatus.Text = "Standard user (elevate if blocked in-game)";
                _lblAdminStatus.ForeColor = Color.FromArgb(180, 83, 9);
            }
            this.Controls.Add(_lblAdminStatus);

            _btnRestartAdmin = new Button();
            _btnRestartAdmin.Text = "Run as Admin";
            _btnRestartAdmin.Location = new Point(364, 484);
            _btnRestartAdmin.Size = new Size(116, 30);
            _btnRestartAdmin.FlatStyle = FlatStyle.Flat;
            _btnRestartAdmin.BackColor = Color.FromArgb(254, 243, 199);
            _btnRestartAdmin.ForeColor = Color.FromArgb(146, 64, 14);
            _btnRestartAdmin.FlatAppearance.BorderColor = Color.FromArgb(252, 211, 77);
            _btnRestartAdmin.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnRestartAdmin.Cursor = Cursors.Hand;
            _btnRestartAdmin.Visible = !_isAdmin;
            _btnRestartAdmin.Click += OnRestartAdminClicked;
            this.Controls.Add(_btnRestartAdmin);

            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.ClientSize = new Size(496, 534);
            this.Resize += OnFormResize;
            this.FormClosing += OnFormClosing;
            this.ResumeLayout(false);
        }

        private void InitializeTray()
        {
            _trayMenu = new ContextMenuStrip();

            ToolStripMenuItem showItem = new ToolStripMenuItem("Show Window");
            showItem.Click += delegate { RestoreFromTray(); };
            _trayMenu.Items.Add(showItem);

            _trayToggleItem = new ToolStripMenuItem("Pause Macro");
            _trayToggleItem.Click += delegate { ToggleMacroEnabled(false); };
            _trayMenu.Items.Add(_trayToggleItem);

            _trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += delegate
            {
                _forceExit = true;
                this.Close();
            };
            _trayMenu.Items.Add(exitItem);

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _iconReady;
            _trayIcon.Text = "GTA Mouse Macro - Enabled";
            _trayIcon.ContextMenuStrip = _trayMenu;
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate { RestoreFromTray(); };
        }

        private void ApplyConfigToUi()
        {
            _uiSyncing = true;
            try
            {
                _cmbTriggerButton.SelectedIndex = _config.TriggerButton;
                _radHold.Checked = (_config.TriggerMode == 0);
                _radToggle.Checked = (_config.TriggerMode == 1);
                _trkCps.Value = _config.Cps;
                _numCps.Value = _config.Cps;
                _cmbHotkey.SelectedIndex = _config.HotkeyIndex;
                _chkJitter.Checked = _config.RandomJitter;
                _chkSound.Checked = _config.PlaySound;
                _chkTopMost.Checked = _config.AlwaysOnTop;
                _chkTray.Checked = _config.MinimizeToTray;
                this.TopMost = _config.AlwaysOnTop;
            }
            finally
            {
                _uiSyncing = false;
            }
        }

        private void OnTrackBarScrolled(object sender, EventArgs e)
        {
            if (_uiSyncing) return;
            _uiSyncing = true;
            _numCps.Value = _trkCps.Value;
            _uiSyncing = false;
            SaveSettingsFromUi();
        }

        private void OnNumericCpsChanged(object sender, EventArgs e)
        {
            if (_uiSyncing) return;
            _uiSyncing = true;
            _trkCps.Value = (int)_numCps.Value;
            _uiSyncing = false;
            SaveSettingsFromUi();
        }

        private void OnSettingChanged(object sender, EventArgs e)
        {
            if (_uiSyncing) return;
            SaveSettingsFromUi();
        }

        private void SaveSettingsFromUi()
        {
            _config.TriggerButton = Math.Max(0, _cmbTriggerButton.SelectedIndex);
            _config.TriggerMode = _radToggle.Checked ? 1 : 0;
            _config.Cps = (int)_numCps.Value;
            _config.HotkeyIndex = Math.Max(0, _cmbHotkey.SelectedIndex);
            _config.RandomJitter = _chkJitter.Checked;
            _config.PlaySound = _chkSound.Checked;
            _config.AlwaysOnTop = _chkTopMost.Checked;
            _config.MinimizeToTray = _chkTray.Checked;

            this.TopMost = _config.AlwaysOnTop;
            _toggleLatched = false;
            SyncConfigToVolatiles();
            _config.Save();
            UpdateStatusVisuals();
        }

        private void OnToggleEnableClicked(object sender, EventArgs e)
        {
            ToggleMacroEnabled(false);
        }

        private void ToggleMacroEnabled(bool fromHotkey)
        {
            _macroEnabled = !_macroEnabled;
            if (!_macroEnabled)
            {
                _toggleLatched = false;
            }

            if (fromHotkey && _playSound)
            {
                PlayBeepAsync(_macroEnabled ? 880 : 440, 75);
            }

            SafeInvoke(new MethodInvoker(UpdateStatusVisuals));
        }

        private void UpdateStatusVisuals()
        {
            string hotkeyText = _config.GetHotkeyName();
            string hkLabel = hotkeyText == "None" ? "" : " (" + hotkeyText + ")";

            if (!_macroEnabled)
            {
                _statusPanel.BackColor = Color.FromArgb(241, 245, 249);
                _lblStatus.Text = "⏸ Paused";
                _lblStatus.ForeColor = Color.FromArgb(100, 116, 139);
                _lblSubStatus.Text = hotkeyText == "None"
                    ? "Click Resume to re-enable the macro"
                    : "Press " + hotkeyText + " or click Resume to re-enable";
                _btnToggleEnable.Text = "Resume" + hkLabel;
                _trayToggleItem.Text = "Enable Macro";
                _trayIcon.Icon = _iconPaused;
                _trayIcon.Text = "GTA Mouse Macro - Paused";
                this.Icon = _iconPaused;
            }
            else if (_isActivelyClicking)
            {
                _statusPanel.BackColor = Color.FromArgb(255, 247, 237);
                _lblStatus.Text = "⚡ Rapid Clicking Active!";
                _lblStatus.ForeColor = Color.FromArgb(194, 65, 12);
                _lblSubStatus.Text = string.Format("Target: ~{0} CPS | {1}",
                    _config.Cps, _config.TriggerMode == 0 ? "Release side button to stop" : "Press side button to stop");
                _btnToggleEnable.Text = "Pause" + hkLabel;
                _trayToggleItem.Text = "Pause Macro";
                _trayIcon.Icon = _iconClicking;
                _trayIcon.Text = "GTA Mouse Macro - Clicking";
                this.Icon = _iconClicking;
            }
            else
            {
                _statusPanel.BackColor = Color.FromArgb(236, 253, 245);
                _lblStatus.Text = "● Enabled - Standby";
                _lblStatus.ForeColor = Color.FromArgb(6, 95, 70);
                _lblSubStatus.Text = _config.TriggerMode == 0
                    ? "Hold side button to rapid-click left mouse"
                    : "Press side button to toggle rapid-clicking";
                _btnToggleEnable.Text = "Pause" + hkLabel;
                _trayToggleItem.Text = "Pause Macro";
                _trayIcon.Icon = _iconReady;
                _trayIcon.Text = "GTA Mouse Macro - Enabled";
                this.Icon = _iconReady;
            }
        }

        private void OnTestAreaMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;

            long now = _testWatch.ElapsedMilliseconds;
            _testClickCount++;
            _testClickTimestamps.Enqueue(now);

            while (_testClickTimestamps.Count > 0 && now - _testClickTimestamps.Peek() > 1000)
            {
                _testClickTimestamps.Dequeue();
            }

            double cps = _testClickTimestamps.Count;
            _lblTestStats.Text = string.Format("Total Left Clicks: {0}   |   Live Speed: {1:F1} CPS", _testClickCount, cps);
        }

        private void OnResetTestClicked(object sender, EventArgs e)
        {
            _testClickCount = 0;
            _testClickTimestamps.Clear();
            _lblTestStats.Text = "Total Left Clicks: 0   |   Live Speed: 0.0 CPS";
        }

        private void OnRestartAdminClicked(object sender, EventArgs e)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Application.ExecutablePath;
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                _forceExit = true;
                this.Close();
            }
            catch
            {
                MessageBox.Show("Administrator permission was not granted. Continuing with standard privileges.", "Notice",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void OnFormResize(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Minimized && _config.MinimizeToTray)
            {
                this.Hide();
            }
        }

        private void RestoreFromTray()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.Activate();
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_forceExit && e.CloseReason == CloseReason.UserClosing)
            {
                // Clean exit on clicking X (minimize button handles tray)
                _forceExit = true;
            }

            _running = false;
            if (_workerThread != null && _workerThread.IsAlive)
            {
                _workerThread.Join(500);
            }

            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            if (_iconReady != null) _iconReady.Dispose();
            if (_iconClicking != null) _iconClicking.Dispose();
            if (_iconPaused != null) _iconPaused.Dispose();
        }

        private void SafeInvoke(MethodInvoker action)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            try
            {
                this.BeginInvoke(action);
            }
            catch
            {
                // Ignore race during shutdown
            }
        }

        private static void PlayBeepAsync(int freq, int durationMs)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    Console.Beep(freq, durationMs);
                }
                catch
                {
                    // Ignore if no audio device
                }
            });
        }

        private bool IsTriggerSideButtonDown()
        {
            int btn = _triggerButton;
            if (btn == 1) return NativeMethods.IsKeyDown(NativeMethods.VK_XBUTTON1);
            if (btn == 2) return NativeMethods.IsKeyDown(NativeMethods.VK_XBUTTON2);
            return NativeMethods.IsKeyDown(NativeMethods.VK_XBUTTON1) ||
                   NativeMethods.IsKeyDown(NativeMethods.VK_XBUTTON2);
        }

        private bool PollInputStates(ref bool prevHotkeyDown, ref bool prevSideDown)
        {
            // 1. Check global toggle hotkey (rising edge)
            int hk = _hotkeyVk;
            if (hk != 0)
            {
                bool hkDown = NativeMethods.IsKeyDown(hk);
                if (hkDown && !prevHotkeyDown)
                {
                    ToggleMacroEnabled(true);
                }
                prevHotkeyDown = hkDown;
            }
            else
            {
                prevHotkeyDown = false;
            }

            // 2. Determine whether we should click right now
            bool sideDown = IsTriggerSideButtonDown();
            bool shouldClick = false;

            if (_macroEnabled)
            {
                if (_triggerMode == 0)
                {
                    // Hold mode
                    shouldClick = sideDown;
                    _toggleLatched = false;
                }
                else
                {
                    // Toggle mode (rising edge switches state)
                    if (sideDown && !prevSideDown)
                    {
                        _toggleLatched = !_toggleLatched;
                        if (_playSound)
                        {
                            PlayBeepAsync(_toggleLatched ? 1050 : 580, 50);
                        }
                    }
                    shouldClick = _toggleLatched;
                }
            }
            else
            {
                _toggleLatched = false;
            }

            prevSideDown = sideDown;
            return shouldClick;
        }

        private void WorkerLoop()
        {
            Random rng = new Random();
            bool prevHotkeyDown = false;
            bool prevSideDown = false;
            bool timerBoosted = false;
            bool leftIsDown = false;
            bool lastReportedClicking = false;

            try
            {
                while (_running)
                {
                    bool shouldClick = PollInputStates(ref prevHotkeyDown, ref prevSideDown);

                    // Notify UI if clicking state changed
                    if (shouldClick != lastReportedClicking)
                    {
                        lastReportedClicking = shouldClick;
                        _isActivelyClicking = shouldClick;
                        SafeInvoke(new MethodInvoker(UpdateStatusVisuals));
                    }

                    // Execute click or sleep cleanly
                    if (!shouldClick)
                    {
                        if (leftIsDown)
                        {
                            NativeMethods.SendLeftMouseEvent(NativeMethods.MOUSEEVENTF_LEFTUP);
                            leftIsDown = false;
                        }
                        if (timerBoosted)
                        {
                            NativeMethods.timeEndPeriod(1);
                            timerBoosted = false;
                        }
                        Thread.Sleep(8);
                        continue;
                    }

                    if (!timerBoosted)
                    {
                        NativeMethods.timeBeginPeriod(1);
                        timerBoosted = true;
                    }

                    int targetCps = _cps;
                    if (targetCps < 5) targetCps = 5;
                    if (targetCps > 30) targetCps = 30;

                    double periodMs = 1000.0 / targetCps;
                    int holdMs = (int)(periodMs * 0.35);
                    if (holdMs < 14) holdMs = 14;
                    if (holdMs > 25) holdMs = 25;

                    int releaseMs = (int)Math.Round(periodMs - holdMs);
                    if (releaseMs < 14) releaseMs = 14;

                    if (_randomJitter)
                    {
                        int holdDelta = rng.Next(-3, 4);
                        int maxRelDelta = Math.Min(8, Math.Max(3, (int)(periodMs * 0.14)));
                        int relDelta = rng.Next(-maxRelDelta, maxRelDelta + 1);
                        holdMs = Math.Max(12, holdMs + holdDelta);
                        releaseMs = Math.Max(12, releaseMs + relDelta);
                    }

                    // Press left mouse button down
                    NativeMethods.SendLeftMouseEvent(NativeMethods.MOUSEEVENTF_LEFTDOWN);
                    leftIsDown = true;

                    Thread.Sleep(holdMs);

                    // Always release left mouse button
                    NativeMethods.SendLeftMouseEvent(NativeMethods.MOUSEEVENTF_LEFTUP);
                    leftIsDown = false;

                    // Wait remaining period in responsive slices so release/toggle/hotkey feels instant
                    int remaining = releaseMs;
                    while (remaining > 0 && _running)
                    {
                        int step = remaining > 10 ? 10 : remaining;
                        Thread.Sleep(step);
                        remaining -= step;

                        if (!PollInputStates(ref prevHotkeyDown, ref prevSideDown))
                        {
                            break;
                        }
                    }
                }
            }
            finally
            {
                if (leftIsDown)
                {
                    NativeMethods.SendLeftMouseEvent(NativeMethods.MOUSEEVENTF_LEFTUP);
                }
                if (timerBoosted)
                {
                    NativeMethods.timeEndPeriod(1);
                }
            }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            // Prevent running multiple instances simultaneously
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\GtaMouseMacroSingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("GTA Mouse Macro is already running. Check the taskbar or system tray.",
                        "Already Running", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                try { NativeMethods.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }
}
