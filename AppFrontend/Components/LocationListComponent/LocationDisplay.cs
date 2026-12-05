using System.Runtime.CompilerServices;
using AppBackend;
using AppBackend.External;

namespace AppFrontend.Components.LocationListComponent;

public class LocationDisplay {
    public Location Location { get; init; }

    public String Display { get; init; }

    public long Id
        => this.Location.Id;

    public String Latitude
        => $"{this.Location.Coordinates.GetLatitude():F3}";
    
    public String Longitude
        => $"{this.Location.Coordinates.GetLongitude():F3}";

    public String Name
        => this.Location.Information!.Name.Get();

    public String Description
        => this.Location.Information!.Description.Get();

    public String Address
        => this.Location.Information!.Address.Get();
    
    
    
    public LocationDisplay(Location location) {

        this.Location = location;
        this.Display = location.ToString();
    }
    
}