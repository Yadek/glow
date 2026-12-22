using System.Collections.Concurrent;

namespace Glow.Monitors
{
    public record DisplayInfo(string Key, string Name, string DeviceName, IntPtr HMonitor);

    public static class DisplayCatalog
    {
        public static int Scans;

        public static List<DisplayInfo> Enumerate()
        {
            Interlocked.Increment(ref Scans);
            return new()
            {
                new("a", "External", "DISPLAY1", 1),
                new("b", "Internal", "DISPLAY2", 2)
            };
        }
    }
}

namespace Glow.Native
{
    // Match the native calls used by DisplayManager. Each read or write can be
    // held in progress while the test changes topology or closes the manager.
    internal static class NativeMethods
    {
        public record struct PHYSICAL_MONITOR(IntPtr hPhysicalMonitor);

        public static readonly ManualResetEventSlim AllowRead = new(true);
        public static readonly ManualResetEventSlim AllowWrite = new(true);
        public static readonly ManualResetEventSlim Reading = new(false);
        public static readonly ManualResetEventSlim Writing = new(false);
        public static readonly ConcurrentQueue<uint> Writes = new();
        public static bool ThrowOnRead;
        public static int OpenHandles => Handles.Count;
        public static int Errors;

        private static readonly ConcurrentDictionary<IntPtr, bool> Handles = new();
        private static int _sequence;
        private static uint _level = 70;

        public static bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr monitor, out uint count)
        {
            // Only the middle handle on the external display supports brightness.
            count = monitor == 1 ? 3u : 0u;
            return true;
        }

        public static bool GetPhysicalMonitorsFromHMONITOR(IntPtr monitor, uint count, PHYSICAL_MONITOR[] array)
        {
            int id = Interlocked.Increment(ref _sequence) * 3;
            for (int i = 0; i < array.Length; i++)
            {
                array[i] = new(id + i);
                Handles[id + i] = false;
            }
            return true;
        }

        public static bool GetMonitorBrightness(IntPtr handle, out uint min, out uint current, out uint max)
        {
            SimulateCall(handle, Reading, AllowRead);
            if (ThrowOnRead) throw new InvalidOperationException("Simulated probe error");
            min = 10;
            current = _level;
            max = 210;
            return handle % 3 == 1;
        }

        public static bool SetMonitorBrightness(IntPtr handle, uint value)
        {
            SimulateCall(handle, Writing, AllowWrite);
            Writes.Enqueue(value);
            if (value == 36) return false; // 13% in the simulated 10–210 hardware range
            _level = value;
            return true;
        }

        private static void SimulateCall(IntPtr handle, ManualResetEventSlim entered, ManualResetEventSlim gate)
        {
            if (!Handles.TryUpdate(handle, true, false)) Interlocked.Increment(ref Errors);
            entered.Set();
            if (!gate.Wait(TimeSpan.FromSeconds(10))) Interlocked.Increment(ref Errors);
            if (!Handles.TryUpdate(handle, false, true)) Interlocked.Increment(ref Errors);
        }

        public static bool DestroyPhysicalMonitors(uint count, PHYSICAL_MONITOR[] array)
        {
            foreach (var item in array)
            {
                if (!Handles.TryRemove(item.hPhysicalMonitor, out bool busy) || busy)
                    Interlocked.Increment(ref Errors);
            }
            return true;
        }
    }
}
