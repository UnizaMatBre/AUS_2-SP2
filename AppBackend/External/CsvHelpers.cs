using System.Globalization;

namespace AppBackend.External;

public static class CsvHelpers {
    public static string LocationToCsvLine(Location location) {
        var coord = location.Coordinates;
        var info = location.Information;

        if (info is null) {
            throw new ArgumentNullException(nameof(location.Information), "Location must have non-null LocalInformation to convert to CSV line.");
        }

        var createdAtProper = info.CreatedAt.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
        var updatedAtProper = info.UpdatedAt.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);

        var latProper = coord.GetLatitude().ToString(CultureInfo.InvariantCulture);
        var lonProper = coord.GetLongitude().ToString(CultureInfo.InvariantCulture);
        
        // CSV: id;name;description;latitude;longitude;address;createdAt;updatedAt
        return $"{location.Id};{info.Name.Get()};{info.Description.Get()};{latProper};{lonProper};{info.Address.Get()};{createdAtProper};{updatedAtProper}";
    }
    
    public static Location LocationFromCsvLine(string csvLine) {
        var parts = csvLine.Split(';');
        if (parts.Length != 8) {
            throw new FormatException($"Invalid CSV line for Location: '{csvLine}'.");
        }

        var createdAtParsed = DateTime.ParseExact(
            parts[6],
            "yyyy-MM-dd'T'HH:mm:ss",
            CultureInfo.InvariantCulture
        );

        var updatedAtParsed = DateTime.ParseExact(
            parts[7],
            "yyyy-MM-dd'T'HH:mm:ss",
            CultureInfo.InvariantCulture
        );
        
        var info = LocalInformation.Make(
            parts[1],
            parts[2],
            parts[5]
        );
        
        info.CreatedAt = createdAtParsed;
        info.UpdatedAt = updatedAtParsed;
        
        var coordinates = new GeoCoordinates(
            double.Parse(parts[3], CultureInfo.InvariantCulture), 
            double.Parse(parts[4], CultureInfo.InvariantCulture)
        );

        
        var id = long.Parse(parts[0]);
        
        return new Location(id, coordinates, info);
    }
    
    
    
    
}