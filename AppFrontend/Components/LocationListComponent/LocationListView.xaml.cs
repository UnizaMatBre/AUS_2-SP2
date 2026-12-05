using System.Windows.Controls;
using System.Windows.Input;
using AppBackend;
using AppBackend.External;
using AppFrontend.ViewModels.Components.LocationListComponent;

namespace AppFrontend.Components.LocationListComponent;

public partial class LocationListView : UserControl
{
    public LocationListView( IEnumerable<Location> locations, ICommand selectionCallback) {
        
        InitializeComponent();

        this.DataContext = new LocationListViewModel(
            locations, selectionCallback
        );
    }
}