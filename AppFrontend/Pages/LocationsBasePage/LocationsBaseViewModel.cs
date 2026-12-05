using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using AppBackend;
using AppBackend.External;
using AppFrontend.Components.LocationListComponent;
using AppFrontend.Foundation;
using AppFrontend.ViewModels;

namespace AppFrontend.Pages.LocationsBasePage;

public abstract class LocationsBaseViewModel : INotifyPropertyChanged {

    public INavigationInterface Navigation { get; init; }
    public Model Model { get; init; }
    
    private readonly List<Location> _locations;
    
    private LocationDisplay? _selectedLocationDisplay;
    public LocationDisplay? SelectedLocationDisplay {
        get => this._selectedLocationDisplay;
        private set {
            if (this._selectedLocationDisplay == value) {
                return;
            }

            this._selectedLocationDisplay = value;
            this.OnPropertyChanged();
        }
    }
    
    
    public ICommand BackCommand { get; }
    public ICommand SelectLocationCommand { get; }
    
    public LocationListView LocationList { get; }   
    
    public LocationsBaseViewModel(INavigationInterface navigation, Model model, IEnumerable<Location> locations) {
        this.Model = model;
        this.Navigation = navigation;
        this._locations = locations.ToList();
        
        this.BackCommand = new RelayCommand(
            navigation.NavigateToMainWorkingView, () => true
        );
        
        this.SelectLocationCommand = new RelayCommand(
            (parameter) => {
                if (parameter is not LocationDisplay selected) {
                    return;
                }

                this.SelectedLocationDisplay = selected;
                this.OnSelected(selected.Location);
            },
            (parameter) => parameter is LocationDisplay
        );
        
        this.LocationList = new LocationListView(_locations, this.SelectLocationCommand);
        
    }

    protected abstract void OnSelected(Location location);
    
    
    
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) {
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
    
}