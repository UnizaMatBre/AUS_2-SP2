

using System.Windows.Input;

namespace AppFrontend.Foundation;


public class RelayCommand : ICommand {
    private readonly Action? _action;
    private readonly Action<object?>? _actionWithParameter;
    private readonly Func<bool>? _canExecute;
    private readonly Func<object?, bool>? _canExecuteWithParameter;

    public RelayCommand(Action action, Func<bool> canExecute) {
        this._action = action;
        this._canExecute = canExecute;
    }

    public RelayCommand(Action<object?> action, Func<object?, bool> canExecute) {
        this._actionWithParameter = action;
        this._canExecuteWithParameter = canExecute;
    }

    public bool CanExecute(object? parameter) {
        if (this._canExecuteWithParameter is not null) {
            return this._canExecuteWithParameter(parameter);
        }

        return this._canExecute?.Invoke() ?? true;
    }

    public void Execute(object? parameter) {
        if (this._actionWithParameter is not null) {
            this._actionWithParameter(parameter);
            return;
        }

        this._action?.Invoke();
    }
    
    public event EventHandler CanExecuteChanged {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }
    
    public void RaiseCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();
}