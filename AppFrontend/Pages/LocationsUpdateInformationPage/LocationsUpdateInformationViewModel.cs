using System.Windows.Input;
using AppBackend;
using AppFrontend.Foundation;
using AppFrontend.Pages.LocationsBasePage;
using AppFrontend.ViewModels;
using AppFrontend.ViewModels.Components;
using AppBackend.External;

namespace AppFrontend.Pages.LocationsDisplayPage;

public class LocationsUpdateInformationViewModel : LocationsBaseViewModel
{
    private string _name = string.Empty;
    public string Name {
        get => this._name;
        set {
            if (this._name == value) {
                return;
            }

            this._name = value;
            this.OnPropertyChanged();
        }
    }

    private string _address = string.Empty;
    public string Address {
        get => this._address;
        set {
            if (this._address == value) {
                return;
            }

            this._address = value;
            this.OnPropertyChanged();
        }
    }

    private string _description = string.Empty;
    public string Description {
        get => this._description;
        set {
            if (this._description == value) {
                return;
            }

            this._description = value;
            this.OnPropertyChanged();
        }
    }

    public ICommand UpdateCommand { get; }


    public LocationsUpdateInformationViewModel(INavigationInterface navigation, Model model,
        IEnumerable<Location> locations)
        : base(navigation, model, locations)
    {

        this.UpdateCommand = new RelayCommand(
            this._OnUpdate, () => this.SelectedLocationDisplay is not null && this.Name != String.Empty
        );
    }

    private void _OnUpdate() {
        InformationDiff diff = new(
            this.Name, this.Description, this.Address
        );
        
        var location = this.SelectedLocationDisplay!.Location;
        
        var success = this.Model.DoEditLocationInformation(location, diff);
        this.Navigation.NavigateToMainWorkingView();
        
        this.Navigation.HandleBoolResult(
            success, $"Update of information in {location} failed"
        );
    }

    protected override void OnSelected(Location location) {
        var info = location.Information!;
        
        this.Name = info.Name.Get();
        this.Address = info.Address.Get();
        this.Description = info.Description.Get();
        this.Navigation.StatusDisplay = $"Selected location: {location.Id}";
    }
}