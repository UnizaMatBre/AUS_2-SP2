using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using AppBackend;
using AppBackend.External;
using AppFrontend.Components.LocationListComponent;
using AppFrontend.Foundation;

namespace AppFrontend.ViewModels.Components.LocationListComponent;

public class LocationListViewModel : INotifyPropertyChanged {

    public ObservableCollection<LocationDisplay> LocationDisplays { get; }

    private LocationDisplay? _selectedLocationDisplay;

    public LocationDisplay? SelectedLocationDisplay {
        
        get => this._selectedLocationDisplay;
        set {
            if (this._selectedLocationDisplay == value) {
                return;
            }
            
            this._selectedLocationDisplay = value;
            this.OnPropertyChanged(nameof(SelectedLocationDisplay));
        }
    }
    
    
    private readonly ICommand _selectionCallback;
    public ICommand SelectCommand { get; }


    public LocationListViewModel(IEnumerable<Location> locations, ICommand selectionCallback) {

        this.LocationDisplays = new(
            locations.Select((oneLocation) => new LocationDisplay(oneLocation))
        );

        this._selectionCallback = selectionCallback;
        this.SelectCommand = new RelayCommand(
            this.Select,
            parameter => parameter is LocationDisplay || this.SelectedLocationDisplay is not null
        );
    }
    
    
    private void Select(object? parameter) {
        var selectedLocation = parameter as LocationDisplay ?? this.SelectedLocationDisplay;

        if (selectedLocation is null) {
            return;
        }

        this.SelectedLocationDisplay = selectedLocation;
        this._selectionCallback.Execute(selectedLocation);
    }
    

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) {
        
        PropertyChanged?.Invoke( 
            this, new PropertyChangedEventArgs(propertyName)
        );
    }
}