using AppBackend;
using AppBackend.External;
using AppFrontend.Pages.LocationsBasePage;
using AppFrontend.ViewModels;

namespace AppFrontend.Pages.LocationsDisplayPage;

public class LocationsDisplayViewModel : LocationsBaseViewModel {
    
    public LocationsDisplayViewModel(INavigationInterface navigation, Model model, IEnumerable<Location> locations) 
        : base(navigation, model, locations) { }


    protected override void OnSelected(Location location) {
        
        this.Navigation.StatusDisplay = $"Selected location: {location.Id}";
    }
}