using System.Buffers.Binary;

namespace AppBackend.External;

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

    public static GeoCoordinates FromStream(Stream source) {
        Span<byte> doubleBuffer = stackalloc byte[sizeof(double)];

        source.ReadExactly(doubleBuffer);
        double latitude = BinaryPrimitives.ReadDoubleLittleEndian(doubleBuffer);

        source.ReadExactly(doubleBuffer);
        double longitude = BinaryPrimitives.ReadDoubleLittleEndian(doubleBuffer);

        return new GeoCoordinates(latitude, longitude);
    }

    public void SerializeInto(Stream destination) {
        Span<byte> doubleBuffer = stackalloc byte[sizeof(double)];
            
        BinaryPrimitives.WriteDoubleLittleEndian(
            doubleBuffer, this._latitude
        );
        destination.Write(doubleBuffer);
            
        BinaryPrimitives.WriteDoubleLittleEndian(
            doubleBuffer, this._longitude
        );
        destination.Write(doubleBuffer);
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
