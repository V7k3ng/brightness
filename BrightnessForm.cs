using System;
using System.Drawing;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Windows.Forms;

namespace Brightness
{
    public partial class BrightnessForm : Form
    {
        private const int WmSettingChange = 0x001A;
        private const uint DwmwaUseImmersiveDarkMode = 20;
        private const uint DwmwaUseImmersiveDarkModeBefore20H1 = 19;

        [DllImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute")]
        private static extern int DwmSetWindowAttribute(
            IntPtr window, uint attribute, ref int value, uint valueSize);

        private BrightnessController brightnessController;
        private ContextMenuStrip trayContextMenu;
        private NotifyIcon trayIcon;
        private Timer brightnessUpdateTimer;
        private bool isUpdatingScreenList;
        private bool brightnessUpdatePending;
        private bool exitRequested;

        public BrightnessForm()
        {
            InitializeComponent();
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            screenComboBox.DisplayMember = "DisplayName";
            brightnessUpdateTimer = new Timer(components);
            brightnessUpdateTimer.Interval = 100;
            brightnessUpdateTimer.Tick += brightnessUpdateTimer_Tick;
            ApplyWindowsTheme();
            InitializeTrayIcon();
            RefreshScreenList(Screen.PrimaryScreen == null ? null : Screen.PrimaryScreen.DeviceName);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyTitleBarTheme();
        }

        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);
            if (message.Msg == WmSettingChange)
                ApplyWindowsTheme();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!exitRequested && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }

            base.OnFormClosing(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized)
                Hide();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            brightnessUpdateTimer.Stop();
            if (brightnessController != null)
            {
                brightnessController.Dispose();
                brightnessController = null;
            }

            trayIcon.Visible = false;
            trayIcon.Dispose();
            trayContextMenu.Dispose();
            base.OnFormClosed(e);
        }

        private void screenComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (isUpdatingScreenList)
                return;

            brightnessUpdateTimer.Stop();
            brightnessUpdatePending = false;
            if (brightnessController != null)
            {
                brightnessController.Dispose();
                brightnessController = null;
            }

            ScreenOption option = screenComboBox.SelectedItem as ScreenOption;
            if (option == null)
            {
                SetUnavailable("Select a screen.");
                return;
            }

            try
            {
                brightnessController = new BrightnessController(option.Screen);
                colorSlider.Value = (int)Math.Round(brightnessController.GetBrightnessPercent() * 10);
                UpdatePercentLabel();
                colorSlider.Enabled = true;
                statusLabel.Text = string.Empty;
            }
            catch (InvalidOperationException exception)
            {
                if (brightnessController != null)
                {
                    brightnessController.Dispose();
                    brightnessController = null;
                }
                SetUnavailable(exception.Message);
            }
        }

        private void InitializeTrayIcon()
        {
            trayContextMenu = new ContextMenuStrip(components);
            trayContextMenu.Opening += trayContextMenu_Opening;

            trayIcon = new NotifyIcon(components);
            trayIcon.Text = "Brightness";
            trayIcon.Icon = Icon;
            trayIcon.ContextMenuStrip = trayContextMenu;
            trayIcon.Visible = true;
            trayIcon.MouseClick += trayIcon_MouseClick;
        }

        private void ApplyWindowsTheme()
        {
            bool darkMode = IsWindowsDarkModeEnabled();
            Color backColor = darkMode ? Color.FromArgb(32, 32, 32) : SystemColors.Control;
            Color foreColor = darkMode ? Color.FromArgb(243, 243, 243) : SystemColors.ControlText;
            Color inputBackColor = darkMode ? Color.FromArgb(45, 45, 45) : SystemColors.Window;
            Color inputForeColor = darkMode ? Color.FromArgb(243, 243, 243) : SystemColors.WindowText;

            if (SystemInformation.HighContrast)
            {
                backColor = SystemColors.Control;
                foreColor = SystemColors.ControlText;
                inputBackColor = SystemColors.Window;
                inputForeColor = SystemColors.WindowText;
            }

            BackColor = backColor;
            ForeColor = foreColor;
            screenComboBox.BackColor = inputBackColor;
            screenComboBox.ForeColor = inputForeColor;
            percentLabel.ForeColor = foreColor;
            statusLabel.ForeColor = foreColor;

            ApplyTitleBarTheme();
            Invalidate(true);
        }

        private static bool IsWindowsDarkModeEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                object value = key == null ? null : key.GetValue("AppsUseLightTheme");
                return value is int && (int)value == 0;
            }
        }

        private void ApplyTitleBarTheme()
        {
            if (!IsHandleCreated || SystemInformation.HighContrast)
                return;

            int useDarkMode = IsWindowsDarkModeEnabled() ? 1 : 0;
            int result = DwmSetWindowAttribute(
                Handle, DwmwaUseImmersiveDarkMode, ref useDarkMode, sizeof(int));
            if (result != 0)
            {
                DwmSetWindowAttribute(
                    Handle, DwmwaUseImmersiveDarkModeBefore20H1, ref useDarkMode, sizeof(int));
            }
        }

        private void trayIcon_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                ShowWindow();
        }

        private void trayContextMenu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            trayContextMenu.Items.Clear();
            Screen[] screens = Screen.AllScreens;
            if (screens.Length == 0)
            {
                trayContextMenu.Items.Add("No screens found").Enabled = false;
            }
            else
            {
                foreach (Screen screen in screens)
                {
                    Screen selectedScreen = screen;
                    ToolStripMenuItem screenItem = new ToolStripMenuItem(selectedScreen.DeviceName);
                    screenItem.Click += delegate
                    {
                        RefreshScreenList(selectedScreen.DeviceName);
                        ShowWindow();
                    };
                    trayContextMenu.Items.Add(screenItem);
                }
            }

            trayContextMenu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += delegate
            {
                exitRequested = true;
                Close();
            };
            trayContextMenu.Items.Add(exitItem);
        }

        private void RefreshScreenList(string selectedDeviceName)
        {
            Screen[] screens = Screen.AllScreens;
            isUpdatingScreenList = true;
            screenComboBox.BeginUpdate();
            screenComboBox.Items.Clear();
            int selectedIndex = -1;
            for (int i = 0; i < screens.Length; i++)
            {
                ScreenOption option = new ScreenOption(screens[i]);
                screenComboBox.Items.Add(option);
                if (option.Screen.DeviceName == selectedDeviceName)
                    selectedIndex = i;
            }

            if (selectedIndex < 0 && screenComboBox.Items.Count > 0)
                selectedIndex = 0;
            screenComboBox.SelectedIndex = selectedIndex;
            screenComboBox.EndUpdate();
            isUpdatingScreenList = false;

            if (selectedIndex >= 0)
                screenComboBox_SelectedIndexChanged(screenComboBox, EventArgs.Empty);
            else
                SetUnavailable("No screens were found.");
        }

        private void ShowWindow()
        {
            if (!Visible)
                Show();
            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private void colorSlider_ValueChanged(object sender, EventArgs e)
        {
            UpdatePercentLabel();
            ScheduleBrightnessUpdate();
        }

        private void SetSelectedScreenBrightness()
        {
            if (brightnessController == null)
                return;

            try
            {
                brightnessController.SetBrightnessPercent(colorSlider.Value / 10.0);
                statusLabel.Text = string.Empty;
            }
            catch (InvalidOperationException exception)
            {
                statusLabel.Text = exception.Message;
            }
        }

        private void ScheduleBrightnessUpdate()
        {
            if (brightnessController == null)
                return;

            brightnessUpdatePending = true;
            if (!brightnessUpdateTimer.Enabled)
                brightnessUpdateTimer.Start();
        }

        private void brightnessUpdateTimer_Tick(object sender, EventArgs e)
        {
            brightnessUpdateTimer.Stop();
            if (!brightnessUpdatePending)
                return;

            brightnessUpdatePending = false;
            SetSelectedScreenBrightness();
        }

        private void SetUnavailable(string message)
        {
            brightnessUpdateTimer.Stop();
            brightnessUpdatePending = false;
            colorSlider.Enabled = false;
            percentLabel.Text = "--%";
            statusLabel.Text = message;
        }

        private void UpdatePercentLabel()
        {
            percentLabel.Text = (colorSlider.Value / 10.0).ToString("0.0") + "%";
        }

        private sealed class ScreenOption
        {
            public ScreenOption(Screen screen)
            {
                Screen = screen;
                DisplayName = screen.DeviceName;
            }

            public Screen Screen { get; private set; }
            public string DisplayName { get; private set; }
        }
    }
}