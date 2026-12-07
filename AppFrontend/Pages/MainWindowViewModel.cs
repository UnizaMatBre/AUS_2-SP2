using System.ComponentModel;
using System.Runtime.CompilerServices;
using AppBackend;
using AppFrontend.ViewModels;

namespace AppFrontend.Pages;

public interface INavigationInterface {
    public object CurrentViewModel { get; set; }

    public string StatusDisplay { set; }

    public void NavigateToMainWorkingView();
    
    public void HandleEnumResult<TValue>(TValue result, TValue correctValue) {
        if (EqualityComparer<TValue>.Default.Equals(result, correctValue)) {
            this.StatusDisplay = "Operation performed successfully.";
            return;
        }
            
        this.StatusDisplay = $"Operation failed with status: {result}";
    }

    public void HandleBoolResult(bool result, String failMessage) {
        
        this.StatusDisplay = result switch {
            true => "Operation performed successfully",
            false => $"Operation failed: {failMessage}"
        };
    }
}


public sealed class MainWindowViewModel : INotifyPropertyChanged, INavigationInterface {


    private Model _model;
    
    private object _currentViewModel;
    public object CurrentViewModel {
        
        get => _currentViewModel;
        set {
            this._currentViewModel = value;
            this.OnPropertyChanged(nameof(CurrentViewModel));
        }
    }

    private string _statusDisplay;

    public string StatusDisplay {
        get => _statusDisplay;
        set {
            this._statusDisplay = value;
            this.OnPropertyChanged(nameof(StatusDisplay));
        }
    }

    public MainWindowViewModel() {
        this._model = new();
        this.CurrentViewModel = new WorkingViewModel(this, this._model);
        this.StatusDisplay = ".......";
    }
    
    public void NavigateToMainWorkingView() {
        
        this.CurrentViewModel = new WorkingViewModel(this, this._model!);

    }
    
    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) {
        
        PropertyChanged?.Invoke( 
            this, new PropertyChangedEventArgs(propertyName)
        );
    }
    
}