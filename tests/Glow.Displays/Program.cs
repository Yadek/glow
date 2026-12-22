using Glow.Monitors;
using Hardware = Glow.Native.NativeMethods;

var timeout = TimeSpan.FromSeconds(5);
await CheckDiscoveryAndWrites();
await CheckProbeError();
await CheckConcurrentChanges();

static void Check(bool success, string reason)
{
    if (!success) throw new Exception(reason);
}

static void CheckHandles()
{
    Check(Hardware.OpenHandles == 0, "A physical handle leaked.");
    Check(Hardware.Errors == 0, "A native call timed out, overlapped or used a closed handle.");
}

async Task CheckDiscoveryAndWrites()
{
    var manager = new DisplayManager();
    Check(manager.IsStale && manager.Displays.Count == 0, "Invalid initial snapshot.");

    Hardware.AllowRead.Reset();
    Task first = manager.RefreshAsync();
    Check(Hardware.Reading.Wait(timeout), "Discovery did not start.");
    Check(manager.IsStale && !first.IsCompleted && manager.Displays.Count == 0, "Partial scan published.");
    Check(manager.RefreshAsync(true) == first && manager.RefreshAsync() == first, "Concurrent scans started.");
    manager.Invalidate();
    Hardware.AllowRead.Set();
    await first.WaitAsync(timeout);

    Check(!manager.IsStale && manager.Displays.Count == 2, "Fresh snapshot missing.");
    Check(DisplayCatalog.Scans == 2 && Hardware.OpenHandles == 1, "Invalidated scan survived.");
    await manager.RefreshAsync();
    Check(DisplayCatalog.Scans == 2, "Cached snapshot unexpectedly refreshed.");
    Check(!manager.Displays[1].SupportsBrightness, "Internal display incorrectly exposes DDC.");
    var monitor = manager.Displays[0].Brightness!;
    Check(monitor.Percent == 30 && monitor.Current == 70, "Non-zero range normalization failed.");

    int failures = 0;
    var failed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    monitor.WriteFailed += () =>
    {
        Interlocked.Increment(ref failures);
        failed.TrySetResult();
    };

    Hardware.AllowWrite.Reset();
    monitor.RequestPercent(13); // Simulate a failure followed by a newer request.
    Check(Hardware.Writing.Wait(timeout), "Write did not start.");
    monitor.RequestPercent(75);
    monitor.RequestPercent(69);
    Check(monitor.Percent == 69 && monitor.Current == 70, "Pending value lost.");
    Hardware.AllowWrite.Set();
    Check(SpinWait.SpinUntil(() => monitor.Current == 148, timeout), "Last request never applied.");
    Check(Hardware.Writes.SequenceEqual(new uint[] { 36, 148 }), "Intermediate request sent.");
    Check(failures == 0, "Superseded failure surfaced.");
    monitor.RequestPercent(13);
    await failed.Task.WaitAsync(timeout);
    Check(failures == 1 && monitor.Current == 148 && monitor.Percent == 69, "Final write did not roll back.");

    Hardware.AllowWrite.Reset();
    Hardware.Writing.Reset();
    monitor.RequestPercent(-14);
    Check(Hardware.Writing.Wait(timeout), "Second write did not start.");
    monitor.RequestPercent(105);
    Task forced = manager.RefreshAsync(true);
    Check(manager.IsStale && monitor.Percent == 100 && !forced.IsCompleted, "Refresh skipped pending write.");
    monitor.RequestPercent(22); // The retired target must reject new requests.
    Check(DisplayCatalog.Scans == 2 && Hardware.OpenHandles == 1, "Premature release or read.");
    Hardware.AllowWrite.Set();
    await forced.WaitAsync(timeout);
    Check(manager.Displays[0].Brightness!.Percent == 100, "New scan read stale hardware state.");
    Check(Hardware.Writes.TakeLast(2).SequenceEqual(new uint[] { 10, 210 }), "Final clamped values lost.");

    Hardware.AllowRead.Reset();
    Hardware.Reading.Reset();
    manager.Invalidate();
    Task refresh = manager.RefreshAsync();
    Check(Hardware.Reading.Wait(timeout), "Rescan did not start.");
    manager.Dispose();
    manager.Invalidate();
    Task cleanup = manager.DisposeAsync();
    Check(!cleanup.IsCompleted && manager.Displays.Count == 0, "Shutdown did not wait for discovery.");
    Hardware.AllowRead.Set();
    await Task.WhenAll(refresh, cleanup).WaitAsync(timeout);
    await manager.RefreshAsync(true);
    Check(manager.Displays.Count == 0 && !manager.IsStale, "Disposed manager republished targets.");
    CheckHandles();
    Console.WriteLine("PASS  Discovery, hot-plug, coalescing, write rollback and disposal");
}

async Task CheckProbeError()
{
    var manager = new DisplayManager();
    Hardware.ThrowOnRead = true;
    try
    {
        await manager.RefreshAsync();
        throw new Exception("Probe exception was hidden.");
    }
    catch (InvalidOperationException ex) when (ex.Message == "Simulated probe error")
    {
        Hardware.ThrowOnRead = false;
    }

    Check(manager.IsStale, "Failed probe marked cache fresh.");
    CheckHandles();
    await manager.RefreshAsync();
    Check(!manager.IsStale && manager.Displays.Count == 2, "Retry after failed probe failed.");
    await manager.DisposeAsync();
    CheckHandles();
    Console.WriteLine("PASS  Probe error cleanup and retry");
}

async Task CheckConcurrentChanges()
{
    for (int round = 0; round < 100; round++)
    {
        var manager = new DisplayManager();
        await manager.RefreshAsync();
        var original = manager.Displays[0].Brightness!;
        var operations = Enumerable.Range(0, 100).Select(i => Task.Run(async () =>
        {
            if (i % 5 == 1) manager.Invalidate();
            if (i % 7 == 3) await manager.RefreshAsync(force: i % 3 == 1);
            original.RequestPercent(i);
            foreach (var display in manager.Displays) display.Brightness?.RequestPercent(i);
            if (i == 63) manager.Dispose();
        }));
        await Task.WhenAll(operations).WaitAsync(timeout);
        await manager.DisposeAsync().WaitAsync(timeout);
        CheckHandles();
    }
    Console.WriteLine("PASS  100 rounds of 100 concurrent display operations");
}
