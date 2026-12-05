using System.Windows.Input;
using System.Windows.Media.Animation;
using AppBackend;
using AppBackend.External;
using AppFrontend.Foundation;
using AppFrontend.Pages.LocationsBasePage;

namespace AppFrontend.Pages.LocationsRemovePage;

public class LocationsRemoveViewModel : LocationsBaseViewModel {
    
    public ICommand RemoveCommand { get; }


    public LocationsRemoveViewModel(INavigationInterface navigation, Model model, IEnumerable<Location> locations)
        : base(navigation, model, locations)
    {

        this.RemoveCommand = new RelayCommand(this._OnRemove, () => this.SelectedLocationDisplay is not null);
    }



    private void _OnRemove() {
        if (this.SelectedLocationDisplay is null) {
            return;
        }

        var location = this.SelectedLocationDisplay.Location;

        var success = this.Model.DoRemoveLocationByIdentifier(location.Id);
        this.Navigation.NavigateToMainWorkingView();
        
        if (success == false) {
            throw new InvalidOperationException($"Removal of value {location} failed");
        }
        else {
            this.Navigation.StatusDisplay = "Removal operation performed successfully";
        }
    }

    protected override void OnSelected(Location location) {
        
        this.Navigation.StatusDisplay = $"Selected location: {location.Id}";
    }
}