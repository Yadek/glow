using Glow.Native;

namespace Glow.Monitors;

// One worker per physical monitor. Native calls may stall, so no thread holds
// the state lock during a DDC/CI call or waits for a handle on the UI thread.
public sealed class BrightnessMonitor : IDisposable
{
    private readonly NativeMethods.PHYSICAL_MONITOR _physical;
    private readonly object _gate = new();
    private uint _current;
    private int? _requested;
    private bool _pending;
    private Task? _writer;
    private Task? _closing;

    public uint Minimum { get; }
    public uint Maximum { get; }
    public uint Current { get { lock (_gate) return _current; } }

    /// <summary>Raised on the writer thread if the final requested setting failed.</summary>
    public event Action? WriteFailed;

    private BrightnessMonitor(NativeMethods.PHYSICAL_MONITOR physical, uint min, uint current, uint max)
    {
        _physical = physical;
        Minimum = min;
        _current = current;
        Maximum = max;
    }

    // Ownership transfers only on success. The enumerator releases unused handles.
    internal static BrightnessMonitor? TryCreate(NativeMethods.PHYSICAL_MONITOR physical)
    {
        if (!NativeMethods.GetMonitorBrightness(
                physical.hPhysicalMonitor, out uint min, out uint cur, out uint max)
            || max <= min || cur < min || cur > max)
        {
            return null;
        }
        return new BrightnessMonitor(physical, min, cur, max);
    }

    // Reopening mid-drag should show the latest request, even while the worker
    // is still applying an earlier one. A failed final write restores the last
    // successfully applied value, normalized to the monitor's actual range.
    public int Percent
    {
        get
        {
            lock (_gate)
            {
                return _requested ?? (int)Math.Round((_current - Minimum) * 100.0 / (Maximum - Minimum));
            }
        }
    }

    public void RequestPercent(int percent)
    {
        lock (_gate)
        {
            if (_closing is not null) return;
            _requested = Math.Clamp(percent, 0, 100);
            _pending = true;
            _writer ??= Task.Run(DrainWrites);
        }
    }

    private void DrainWrites()
    {
        while (true)
        {
            int percent;
            lock (_gate)
            {
                percent = _requested!.Value;
                _pending = false;
            }

            uint value = (uint)Math.Round(Minimum + (Maximum - Minimum) * (percent / 100.0));
            bool applied = NativeMethods.SetMonitorBrightness(_physical.hPhysicalMonitor, value);

            Action? failed;
            lock (_gate)
            {
                if (applied) _current = value;
                if (_pending) continue;

                _requested = null;
                _writer = null;
                failed = applied || _closing is not null ? null : WriteFailed;
            }
            failed?.Invoke();
            return;
        }
    }

    // Stop accepting requests immediately. Finish all accepted work, including
    // the last pending value, before freeing the handle exactly once.
    internal Task CloseAsync()
    {
        lock (_gate)
        {
            return _closing ??= (_writer ?? Task.CompletedTask).ContinueWith(
                _ => NativeMethods.DestroyPhysicalMonitors(1, new[] { _physical }),
                TaskScheduler.Default);
        }
    }

    public void Dispose() => _ = CloseAsync();
}
