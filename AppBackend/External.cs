using System.Buffers.Binary;
using System.Collections;
using System.Globalization;
using System.Security.AccessControl;
using Filestorage;

namespace AppBackend;


public readonly record struct GeoCoordinates {
    public const double METERS_PER_DEGREE = 111320.0;
    
    private readonly double _latitude;
    private readonly double _longitude;
    
    public GeoCoordinates(double latitude, double longitude) {
        if (!double.IsFinite(latitude) || latitude < -90 || latitude > 90) {
            throw new ArgumentOutOfRangeException(nameof(latitude), $"Invalid latitude: {latitude}");
        }

        if (!double.IsFinite(longitude) ||longitude < -180 || longitude > 180) {
            throw new ArgumentOutOfRangeException(nameof(longitude),  $"Invalid longitude: {longitude}");
        }

        this._latitude = latitude;
        this._longitude = longitude;
    }

    public GeoCoordinates(ref GeoCoordinates other) {
        this._latitude = other._latitude;
        this._longitude = other._longitude;
    }
    
    public double GetLatitude() => this._latitude;
    public double GetLongitude() => this._longitude;

    public bool IsInsideCircle(ref GeoCoordinates center, double radius) {
        
        if (!double.IsFinite(radius) || radius < 0) {
            throw new ArgumentOutOfRangeException(nameof(radius));
        }

        // NOTE: We are allowed to completely ignore earth's curvature
        double deltaLat = (this._latitude - center._latitude) * GeoCoordinates.METERS_PER_DEGREE;
        double deltaLon = (this._longitude - center._longitude) * GeoCoordinates.METERS_PER_DEGREE;

        double deltaLatSquared = (deltaLat * deltaLat);
        double deltaLonSquared = (deltaLon * deltaLon);
        double radiusSquared = (radius * radius);
        
        // calculate circle using formula
        return deltaLatSquared + deltaLonSquared <= radiusSquared;
    }
    
    public GeoCoordinates MoveTo(double deltaLatMetres, double deltaLonMetres) {

        double newLat = this._latitude + (deltaLatMetres / GeoCoordinates.METERS_PER_DEGREE);
        double newLon = this._longitude + (deltaLonMetres / GeoCoordinates.METERS_PER_DEGREE);

        return new GeoCoordinates(newLat, newLon);
    }

    public override string ToString() {
        return $"({this.GetLatitude():F3} : {this.GetLongitude():F3})";
    }
}

public record InformationDiff(String? Name, String? Description, String? Address);

/// <summary>
/// Represents informations about specific locations.
///
/// The fields have following constraints
/// + Name: max 10 characters, cannot be empty
/// + Description: max 12 characters, can be empty
/// + Address: max 10 characters, can be empty
/// </summary>
public class LocalInformation {
    private String _name;
    public String Name {
        get => this._name;
        set {
            if (value == String.Empty) {
                throw new ArgumentException("Name cannot be empty");
            }

            this._name = value;
        }
    }
    public String Description;
    public String Address;

    public DateTime CreatedAt = DateTime.Now;
    public DateTime UpdatedAt = DateTime.Now;



    public LocalInformation Copy()
    {
        return new LocalInformation {
            Name = this.Name,
            Description = this.Description,
            Address = this.Address,
            
            CreatedAt = this.CreatedAt,
            UpdatedAt = this.UpdatedAt
        };
    }
    
    public void UpdateAll(InformationDiff infoDiff) {
        if (infoDiff.Name is not null) {
            this.Name = infoDiff.Name;
        }

        if (infoDiff.Description is not null) {
            this.Description = infoDiff.Description;
        }

        if (infoDiff.Address is not null) {
            this.Address = infoDiff.Address;
        }

        this.UpdatedAt = DateTime.Now;
    }
    
    public void UpdateName(String newName) {
        this.Name = newName;
        this.UpdatedAt = DateTime.Now;
    }
    
    public void UpdateDescription(String? newDescription) {
        this.Description = newDescription;
        this.UpdatedAt = DateTime.Now;
    }
    
    public void UpdateAddress(String? newAddress) {
        this.Address = newAddress;
        this.UpdatedAt = DateTime.Now;
    }
}



public struct Location {
    public long Id;
    
    public GeoCoordinates Coordinates;
    public LocalInformation? Information;

    
    public Location(ref Location other) {
        this.Id = other.Id;
        this.Coordinates = other.Coordinates;
        this.Information = null;
        
        if (other.Information is not null) {
            this.Information = other.Information.Copy();
        }
    }
    
    public Location(long id, GeoCoordinates coordinates, LocalInformation? information = null) {
        this.Id = id;
        this.Coordinates = coordinates;
        this.Information = information;
    }
    
    public Location(long id, double latitude, double longitude, LocalInformation? information = null) {
        this.Id = id;
        this.Coordinates = new GeoCoordinates(latitude, longitude);
        this.Information = information;
    }
    

    public bool HasInformation() => this.Information is not null;

    public override string ToString() {

        var coordStr = this.Coordinates.ToString();

        var info = this.Information!;

        var infoStr = $"{info.Name};{info.Address};{info.Description}";

        return $"[{this.Id}  ({coordStr})] => {infoStr}";
    }

    /// <summary>
    /// Type implementing a stream serializer for Location objects.
    /// </summary>
    public class LocationSerializer : IStreamSerializer<Location> {
        private const int NameBytes = 10 * sizeof(char);
        private const int DescriptionBytes = 12 * sizeof(char);
        private const int AddressBytes = 10 * sizeof(char);
        
        public int ByteSize() {
            return sizeof(long)                       // Id
               + sizeof(double) * 2                 // Coordinates
               + sizeof(byte)                       // Information presence
               + NameBytes
               + DescriptionBytes
               + AddressBytes
               + sizeof(long) * 2;                  // CreatedAt and UpdatedAt
        }

        public Location Deserialize(Stream source) {
            ArgumentNullException.ThrowIfNull(source);
            
            // READ ID
            Span<byte> longBuffer = stackalloc byte[sizeof(long)];

            source.ReadExactly(longBuffer);
            long id = BinaryPrimitives.ReadInt64LittleEndian(longBuffer);

            
            // READ COORDINATES
            Span<byte> doubleBuffer = stackalloc byte[sizeof(double)];

            source.ReadExactly(doubleBuffer);
            double latitude = BinaryPrimitives.ReadDoubleLittleEndian(doubleBuffer);

            source.ReadExactly(doubleBuffer);
            double longitude = BinaryPrimitives.ReadDoubleLittleEndian(doubleBuffer);
            
            // TODO: implement serialization of strings
            source.Seek(NameBytes + DescriptionBytes + AddressBytes, SeekOrigin.Current);
            
            source.ReadExactly(longBuffer);
            long createdAtBinary = BinaryPrimitives.ReadInt64LittleEndian(longBuffer);
            var createdAt = DateTime.FromBinary(createdAtBinary);
            
            source.ReadExactly(longBuffer);
            long updatedAtBinary = BinaryPrimitives.ReadInt64LittleEndian(longBuffer);
            var updatedAt = DateTime.FromBinary(updatedAtBinary);

            return new Location {
                Id = id,
                Coordinates = new GeoCoordinates(latitude, longitude),
                Information = new LocalInformation {
                    Name = "",          // TODO: implement serialization of strings
                    Description = "",   // TODO: implement serialization of strings
                    Address = "",       // TODO: implement serialization of strings
                    CreatedAt = createdAt,
                    UpdatedAt = updatedAt
                }
            };
        }

        public void Serialize(Location value, Stream destination) {
            ArgumentNullException.ThrowIfNull(destination);
            ArgumentNullException.ThrowIfNull(value.Information, nameof(value.Information));
            
            Span<byte> longBuffer = stackalloc byte[ByteSize()];
            
            BinaryPrimitives.WriteInt64LittleEndian(longBuffer, value.Id);
            destination.Write(longBuffer);
            
            Span<byte> doubleBuffer = stackalloc byte[sizeof(double)];
            
            BinaryPrimitives.WriteDoubleLittleEndian(
                doubleBuffer, value.Coordinates.GetLatitude()
            );
            destination.Write(doubleBuffer);
            
            BinaryPrimitives.WriteDoubleLittleEndian(
                doubleBuffer, value.Coordinates.GetLongitude()
            );
            destination.Write(doubleBuffer);
            
            var information = value.Information!;
            
            // TODO: implement serialization of strings
            destination.Seek(NameBytes + DescriptionBytes + AddressBytes, SeekOrigin.Current);

            
            BinaryPrimitives.WriteInt64LittleEndian(
                longBuffer, information.CreatedAt.ToBinary()
            );
            destination.Write(longBuffer);

            BinaryPrimitives.WriteInt64LittleEndian(
                longBuffer, information.UpdatedAt.ToBinary()
            );
            destination.Write(longBuffer);
        }
    }
    
    /// <summary>
    /// Type implementing an equality hasher for Location objects based on their identifiers
    /// </summary>
    public class IdentifierEqualityHasher : IEqualityHasher<Location> {
        public int MaxHashLength() => sizeof(long) * 8;

        public BitArray GetHashCode(Location value) {
            return new BitArray(
                BitConverter.GetBytes(value.Id)
            );
        }

        public bool AreEqual(Location a, Location b) {
            return a.Id == b.Id;
        }
    }
    
    /// <summary>
    /// Type implementing an equality hasher for Location objects based on their coordinates
    /// </summary>
    public class CoordinatesEqualityHasher : IEqualityHasher<Location> {
        public int MaxHashLength() => sizeof(double) * 8 * 2;
        
        public BitArray GetHashCode(Location value) {
            double latitude = value.Coordinates.GetLatitude();
            double longitude = value.Coordinates.GetLongitude();

            // ensure -0.0 and 0.0 produce the same hash.
            if (latitude == 0) {
                latitude = 0d;
            }
            if (longitude == 0) {
                longitude = 0d;
            }

            // cannot be done with stackalloc sadly
            var bytes = new byte[sizeof(double) * 2];
            BitConverter.GetBytes(latitude).CopyTo(bytes, 0);
            BitConverter.GetBytes(longitude).CopyTo(bytes, sizeof(double));

            return new BitArray(bytes);
        }

        public bool AreEqual(Location a, Location b) {
            // we compare identifiers only because multiple locations can have same coordinates
            return a.Id == b.Id;
        }
    }
}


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
