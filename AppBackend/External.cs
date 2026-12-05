using System.Buffers.Binary;
using System.Collections;
using System.Globalization;
using System.Security.AccessControl;
using AppBackend.External;
using Filestorage;

namespace AppBackend;










public struct BlockInfo {
    // TODO: Add necessary fields in future
}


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
        
        // CSV: id,name,description,latitude,longitude,address,createdAt,updatedAt
        return $"{location.Id},{info.Name},{info.Description},{latProper},{lonProper},{info.Address},{createdAtProper},{updatedAtProper}";
    }
    
    public static Location LocationFromCsvLine(string csvLine) {
        var parts = csvLine.Split(',');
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
        
        var info = new LocalInformation {
            Name = parts[1],
            
            Description = parts[2],
            Address = parts[5],
            
            CreatedAt = createdAtParsed,
            UpdatedAt = updatedAtParsed
        };
        
        var coordinates = new GeoCoordinates(
            double.Parse(parts[3], CultureInfo.InvariantCulture), 
            double.Parse(parts[4], CultureInfo.InvariantCulture)
        );

        
        var id = long.Parse(parts[0]);
        
        return new Location(id, coordinates, info);
    }
    
    
    
    
}
