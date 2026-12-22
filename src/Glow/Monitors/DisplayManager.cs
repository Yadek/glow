using Glow.Native;

namespace Glow.Monitors;

// A display as the UI sees it: always present, with hardware brightness attached
// only when the panel actually speaks DDC/CI. Displays that don't (most laptop
// panels) still appear, because night mode works on them through gamma.
public sealed class DisplayTarget : IDisposable
{
    public DisplayInfo Info { get; }
    public BrightnessMonitor? Brightness { get; }

    public string Key => Info.Key;
    public string Name => Info.Name;
    public string DeviceName => Info.DeviceName;
    public bool SupportsBrightness => Brightness is not null;

    internal DisplayTarget(DisplayInfo info, BrightnessMonitor? brightness)
    {
        Info = info;
        Brightness = brightness;
    }

    public void Dispose() => Brightness?.Dispose();
}

// Expose complete snapshots only. The UI can keep enumerating a previous list
// while Windows reports a topology change on another thread.
public sealed class DisplayManager : IDisposable
{
    private readonly object _gate = new();
    private IReadOnlyList<DisplayTarget> _displays = Array.Empty<DisplayTarget>();
    private bool _stale = true;
    private Task? _refresh;
    private Task? _shutdown;

    public IReadOnlyList<DisplayTarget> Displays { get { lock (_gate) return _displays; } }
    public bool IsStale { get { lock (_gate) return _shutdown is null && (_stale || _refresh is not null); } }

    public void Invalidate()
    {
        lock (_gate) _stale = true;
    }

    /// <summary>Concurrent callers share the current scan, even on a forced refresh.</summary>
    public Task RefreshAsync(bool force = false)
    {
        lock (_gate)
        {
            if (_shutdown is not null) return Task.CompletedTask;
            if (_refresh is not null) return _refresh;
            if (!_stale && !force) return Task.CompletedTask;

            // Wait off-thread for any previous writes before reading new levels.
            Task closed = CloseDisplaysAsync(_displays);
            _displays = Array.Empty<DisplayTarget>();
            return _refresh = Task.Run(() => ScanAsync(closed));
        }
    }

    private async Task ScanAsync(Task closed)
    {
        try
        {
            await closed.ConfigureAwait(false);
            while (true)
            {
                lock (_gate)
                {
                    if (_shutdown is not null) return;
                    _stale = false;
                }

                var next = new List<DisplayTarget>();
                try
                {
                    foreach (var info in DisplayCatalog.Enumerate())
                    {
                        lock (_gate)
                        {
                            if (_stale || _shutdown is not null) break;
                        }
                        next.Add(new DisplayTarget(info, TryAttachBrightness(info.HMonitor)));
                    }
                }
                catch
                {
                    await CloseDisplaysAsync(next).ConfigureAwait(false);
                    throw;
                }

                lock (_gate)
                {
                    if (!_stale && _shutdown is null)
                    {
                        _displays = next;
                        _refresh = null;
                        return;
                    }
                }

                // A hot-plug invalidated the scan. Drop every handle acquired
                // for that topology and retry within the same shared task.
                await CloseDisplaysAsync(next).ConfigureAwait(false);
            }
        }
        catch
        {
            lock (_gate)
            {
                _stale = true;
                _refresh = null;
            }
            throw;
        }
    }

    private static BrightnessMonitor? TryAttachBrightness(IntPtr hMonitor)
    {
        if (!NativeMethods.GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out uint count) || count == 0)
            return null;

        var handles = new NativeMethods.PHYSICAL_MONITOR[count];
        if (!NativeMethods.GetPhysicalMonitorsFromHMONITOR(hMonitor, count, handles))
            return null;

        int kept = -1;
        try
        {
            for (int i = 0; i < handles.Length; i++)
            {
                var monitor = BrightnessMonitor.TryCreate(handles[i]);
                if (monitor is null) continue;
                kept = i;
                return monitor;
            }
            return null;
        }
        finally
        {
            for (int i = 0; i < handles.Length; i++)
            {
                if (i != kept) NativeMethods.DestroyPhysicalMonitors(1, new[] { handles[i] });
            }
        }
    }

    private static Task CloseDisplaysAsync(IReadOnlyList<DisplayTarget> displays) =>
        Task.WhenAll(displays.Select(display => display.Brightness?.CloseAsync() ?? Task.CompletedTask));

    public Task DisposeAsync()
    {
        lock (_gate)
        {
            if (_shutdown is not null) return _shutdown;
            _shutdown = Task.WhenAll(_refresh ?? Task.CompletedTask, CloseDisplaysAsync(_displays));
            _displays = Array.Empty<DisplayTarget>();
            return _shutdown;
        }
    }

    public void Dispose() => _ = DisposeAsync();
}
