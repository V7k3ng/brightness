using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Brightness
{
    public sealed class BrightnessController : IDisposable
    {
        private const uint MonitorDefaultToNearest = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct PhysicalMonitor
        {
            public IntPtr Handle;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string Description;
        }

        [DllImport("user32.dll", EntryPoint = "MonitorFromPoint")]
        private static extern IntPtr MonitorFromPoint(NativePoint point, uint flags);

        [DllImport("dxva2.dll", EntryPoint = "GetNumberOfPhysicalMonitorsFromHMONITOR")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(
            IntPtr monitor, ref uint count);

        [DllImport("dxva2.dll", EntryPoint = "GetPhysicalMonitorsFromHMONITOR")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetPhysicalMonitorsFromHMONITOR(
            IntPtr monitor, uint count, [Out] PhysicalMonitor[] physicalMonitors);

        [DllImport("dxva2.dll", EntryPoint = "GetMonitorBrightness")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorBrightness(
            IntPtr monitor, ref uint minimum, ref uint current, ref uint maximum);

        [DllImport("dxva2.dll", EntryPoint = "SetMonitorBrightness")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetMonitorBrightness(IntPtr monitor, uint brightness);

        [DllImport("dxva2.dll", EntryPoint = "DestroyPhysicalMonitors")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyPhysicalMonitors(
            uint count, [In] PhysicalMonitor[] physicalMonitors);

        private PhysicalMonitor[] physicalMonitors;
        private IntPtr brightnessMonitor;
        private uint minimumBrightness;
        private uint maximumBrightness;
        private bool disposed;

        public BrightnessController(Screen screen)
        {
            if (screen == null)
                throw new ArgumentNullException("screen");

            Rectangle bounds = screen.Bounds;
            var center = new NativePoint
            {
                X = bounds.Left + bounds.Width / 2,
                Y = bounds.Top + bounds.Height / 2
            };
            IntPtr monitor = MonitorFromPoint(center, MonitorDefaultToNearest);
            uint count = 0;
            if (monitor == IntPtr.Zero ||
                !GetNumberOfPhysicalMonitorsFromHMONITOR(monitor, ref count) ||
                count == 0)
            {
                throw new InvalidOperationException(
                    "Could not find a controllable physical monitor for this screen.");
            }

            physicalMonitors = new PhysicalMonitor[count];
            if (!GetPhysicalMonitorsFromHMONITOR(monitor, count, physicalMonitors))
            {
                physicalMonitors = null;
                throw new InvalidOperationException(
                    "Could not access the physical monitor for this screen.");
            }

            foreach (PhysicalMonitor physicalMonitor in physicalMonitors)
            {
                uint minimum = 0;
                uint current = 0;
                uint maximum = 0;
                if (GetMonitorBrightness(physicalMonitor.Handle, ref minimum, ref current, ref maximum))
                {
                    brightnessMonitor = physicalMonitor.Handle;
                    minimumBrightness = minimum;
                    maximumBrightness = maximum;
                    return;
                }
            }

            Dispose();
            throw new InvalidOperationException(
                "This screen does not report adjustable hardware brightness. Check that DDC/CI is enabled.");
        }

        public double GetBrightnessPercent()
        {
            ThrowIfDisposed();
            uint minimum = 0;
            uint current = 0;
            uint maximum = 0;
            if (!GetMonitorBrightness(brightnessMonitor, ref minimum, ref current, ref maximum))
                throw new InvalidOperationException("Could not read the selected screen's brightness.");
            if (maximum <= minimum)
                throw new InvalidOperationException("The selected screen reported an invalid brightness range.");
            if (current < minimum)
                current = minimum;
            else if (current > maximum)
                current = maximum;

            return (current - minimum) * 100.0 / (maximum - minimum);
        }

        public void SetBrightnessPercent(double percent)
        {
            ThrowIfDisposed();
            percent = Math.Max(0, Math.Min(100, percent));
            uint brightness = minimumBrightness +
                (uint)Math.Round((maximumBrightness - minimumBrightness) * percent / 100.0);
            if (!SetMonitorBrightness(brightnessMonitor, brightness))
                throw new InvalidOperationException("Could not set the selected screen's brightness.");
        }

        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;
            if (physicalMonitors != null)
            {
                DestroyPhysicalMonitors((uint)physicalMonitors.Length, physicalMonitors);
                physicalMonitors = null;
            }
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
                throw new ObjectDisposedException("BrightnessController");
        }
    }
}
