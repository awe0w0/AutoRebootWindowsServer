namespace AutoRebootWindowsServer.Core;

public sealed class SingleInstanceGuard : IDisposable
{
    public const string DefaultMutexName = @"Global\AutoRebootWindowsServer_5C5FA68E_89BC_47DF_BA61_EF0BFEA47035";

    private readonly Mutex? _mutex;
    private bool _disposed;

    private SingleInstanceGuard(Mutex? mutex, bool hasOwnership)
    {
        _mutex = mutex;
        HasOwnership = hasOwnership;
    }

    public bool HasOwnership { get; }

    public static SingleInstanceGuard Acquire(string mutexName = DefaultMutexName)
    {
        try
        {
            var mutex = new Mutex(initiallyOwned: true, mutexName, out var createdNew);
            return new SingleInstanceGuard(mutex, createdNew);
        }
        catch (UnauthorizedAccessException)
        {
            return new SingleInstanceGuard(null, hasOwnership: false);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (HasOwnership)
        {
            _mutex?.ReleaseMutex();
        }

        _mutex?.Dispose();
        _disposed = true;
    }
}
