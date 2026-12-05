using System.Globalization;
using System.Windows.Input;
using AppBackend;
using AppFrontend.Foundation;
using AppFrontend.Pages.LocationsBasePage;
using AppFrontend.ViewModels;

namespace AppFrontend.Pages.LocationsDisplayPage;

public class LocationsUpdateCoordsViewModel : LocationsBaseViewModel {

    private string _latitude = string.Empty;
    public string Latitude {
        get => this._latitude;
        set {
            if (this._latitude == value) {
                return;
            }

            this._latitude = value;
            this.OnPropertyChanged();
            this._updateCommand.RaiseCanExecuteChanged();
        }
    }

    private string _longitude = string.Empty;
    public string Longitude {
        get => this._longitude;
        set {
            if (this._longitude == value) {
                return;
            }

            this._longitude = value;
            this.OnPropertyChanged();
            this._updateCommand.RaiseCanExecuteChanged();
        }
    }

    private readonly RelayCommand _updateCommand;
    public ICommand UpdateCommand => this._updateCommand;

    public LocationsUpdateCoordsViewModel(INavigationInterface navigation, Model model, IEnumerable<Location> locations) 
        : base(navigation, model, locations) {
        
        
        this._updateCommand = new RelayCommand(
            this._OnUpdate,
            () => this.SelectedLocationDisplay is not null
        );
    }



    private void _OnUpdate()
    {
        GeoCoordinates coords = default;
        try {
            var lan = double.Parse(this.Latitude, CultureInfo.InvariantCulture);
            var lon = double.Parse(this.Longitude, CultureInfo.InvariantCulture);

            coords = new(lan, lon);
        }
        catch (Exception exc) {
            this.Navigation.StatusDisplay = $"Coordinate failure: {exc}";
            
            return;
        }
        
        
        var location = this.SelectedLocationDisplay!.Location;
        var success = this.Model.DoEditLocationCoordinates(location, coords);
        this.Navigation.NavigateToMainWorkingView();

        if (!success) {
            throw new InvalidOperationException($"Update of coordinates in {location} failed");
        }

        this.Navigation.StatusDisplay = "Coordinate Update operation performed successfully";
    }

    protected override void OnSelected(Location location) {
        this.Latitude = location.Coordinates.GetLatitude().ToString("G", CultureInfo.InvariantCulture);
        this.Longitude = location.Coordinates.GetLongitude().ToString("G", CultureInfo.InvariantCulture);
        this.Navigation.StatusDisplay = $"Selected location: {location.Id}";
    }
}