using System.Windows.Input;

namespace CheeseSolutions.Avalonia.Updates;

/// <summary>A command for the update view model (no MVVM toolkit dependency). Async work runs once at a time.</summary>
internal sealed class Command(Func<Task> execute, Func<bool>? canExecute = null) : ICommand
{
    private bool _running;

    public Command(Action execute, Func<bool>? canExecute = null)
        : this(() => { execute(); return Task.CompletedTask; }, canExecute)
    {
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => !_running && (canExecute?.Invoke() ?? true);

    public async void Execute(object? parameter) => await ExecuteAsync();

    /// <summary>Runs the command and waits for it (tests and app code).</summary>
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

    public void Changed() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
