namespace Community.PowerToys.Run.Plugin.DeepSeekTranslator;

internal sealed class RequestTracker
{
    private readonly object _syncRoot = new();
    private readonly HashSet<RequestHandle> _requests = [];
    private RequestHandle? _activeRequest;
    private bool _disposed;

    public RequestHandle? BeginRequest()
    {
        var request = new RequestHandle();
        RequestHandle? previousRequest;

        lock (_syncRoot)
        {
            if (_disposed)
            {
                request.Dispose();
                return null;
            }

            previousRequest = _activeRequest;
            _activeRequest = request;
            _requests.Add(request);
        }

        previousRequest?.Cancel();
        return request;
    }

    public void CancelActive()
    {
        RequestHandle? request;
        lock (_syncRoot)
        {
            request = _activeRequest;
            _activeRequest = null;
        }

        request?.Cancel();
    }

    public bool Complete(RequestHandle request)
    {
        bool canDisposeClient;
        lock (_syncRoot)
        {
            if (ReferenceEquals(_activeRequest, request))
            {
                _activeRequest = null;
            }

            _requests.Remove(request);
            canDisposeClient = _disposed && _requests.Count == 0;
        }

        request.Dispose();
        return canDisposeClient;
    }

    public bool CancelAllAndMarkDisposed()
    {
        RequestHandle[] requests;
        lock (_syncRoot)
        {
            if (_disposed)
            {
                return _requests.Count == 0;
            }

            _disposed = true;
            _activeRequest = null;
            requests = [.. _requests];
        }

        foreach (var request in requests)
        {
            request.Cancel();
        }

        lock (_syncRoot)
        {
            return _requests.Count == 0;
        }
    }
}

internal sealed class RequestHandle : IDisposable
{
    private readonly object _syncRoot = new();
    private CancellationTokenSource? _source = new();
    private int _operations;
    private bool _disposeRequested;

    public CancellationToken Token
    {
        get
        {
            lock (_syncRoot)
            {
                return _source?.Token ?? new CancellationToken(canceled: true);
            }
        }
    }

    public bool IsCancellationRequested
    {
        get
        {
            lock (_syncRoot)
            {
                return _source?.IsCancellationRequested ?? true;
            }
        }
    }

    public void Cancel()
    {
        CancellationTokenSource? source;
        lock (_syncRoot)
        {
            source = _source;
            if (source is null)
            {
                return;
            }

            _operations++;
        }

        try
        {
            source.Cancel();
        }
        finally
        {
            lock (_syncRoot)
            {
                _operations--;
                DisposeSourceIfReady();
            }
        }
    }

    public void Dispose()
    {
        lock (_syncRoot)
        {
            _disposeRequested = true;
            DisposeSourceIfReady();
        }
    }

    private void DisposeSourceIfReady()
    {
        if (!_disposeRequested || _operations != 0)
        {
            return;
        }

        _source?.Dispose();
        _source = null;
    }
}

