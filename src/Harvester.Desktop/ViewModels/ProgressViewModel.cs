namespace Harvester.Desktop.ViewModels;

/// <summary>
/// Work that runs in the background, shows how far it is and can be cancelled.
/// </summary>
/// <param name="name">What the work does.</param>
public sealed class ProgressViewModel(string name) : ObservableObject
{
    private CancellationTokenSource? _cancellation;

    /// <summary>
    /// Gets the percentage that is done.
    /// </summary>
    public int Percent
    {
        get;
        private set => Set(ref field, value);
    }

    /// <summary>
    /// Gets whether the work was told to stop.
    /// </summary>
    public bool IsCancelling
    {
        get;
        private set
        {
            Set(ref field, value);
            Notify(nameof(Text));
        }
    }

    /// <summary>
    /// Gets what is happening.
    /// </summary>
    public string Text => IsCancelling ? "Cancelling..." : $"{name}...";

    /// <summary>
    /// Runs the work in the background.
    /// </summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="work">The work, which reports its percentage and stops when cancelled.</param>
    /// <returns>The result of the work.</returns>
    public async Task<T> Run<T>(Func<IProgress<int>, CancellationToken, T> work)
    {
        using var cancellation = new CancellationTokenSource();
        var progress           = new Progress<int>(percent => Percent = percent);
        _cancellation          = cancellation;
        Percent                = 0;
        IsCancelling           = false;
        try
        {
            return await Task.Run(() => work(progress, cancellation.Token));
        }
        finally
        {
            _cancellation = null;
        }
    }

    /// <summary>
    /// Tells the work to stop.
    /// </summary>
    public void Cancel()
    {
        IsCancelling = true;
        _cancellation?.Cancel();
    }
}
