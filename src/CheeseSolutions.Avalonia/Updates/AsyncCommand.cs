using System.Windows.Input;

namespace CheeseSolutions.Avalonia.Updates;

/// <summary>
/// A command of <see cref="UpdateBannerViewModel"/> (no MVVM toolkit dependency): its work runs once at a time, and
/// <see cref="ExecuteAsync"/> lets app code and tests wait for it.
/// </summary>
public sealed class AsyncCommand(Func<Task> execute, Func<bool>? canExecute = null) : ICommand
{
    private bool _running;

    public AsyncCommand(Action execute, Func<bool>? canExecute = null)
        : this(() => { execute(); return Task.CompletedTask; }, canExecute)
    {
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => !_running && (canExecute?.Invoke() ?? true);

    public async void Execute(object? parameter) => await ExecuteAsync();

    /// <summary>Runs the command, when it can run, and waits for it.</summary>
    public async Task ExecuteAsync()
    {
        if (!CanExecute(null)) return;
        _running = true;
        Changed();
        try
        {
            await execute();
        }
        finally
        {
            _running = false;
            Changed();
        }
    }

    internal void Changed() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
