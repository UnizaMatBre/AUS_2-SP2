
namespace AppBackend;



public class Model {
    public const long INVALID_ID = -1;
    
    private long _idCounter = 0;
    
    public Model() {

    }
    



    public bool DoGenerateRandomData(int locationCount) {
        throw new NotImplementedException();

        /*
        // AI GENERATED
        if (locationCount < 0) {
            return false;
        }

        const string letters = "abcdefghijklmnopqrstuvwxyz";
        var random = Random.Shared;

        static string GenerateRandomString(Random random, string letters, int length) {
            var characters = new char[length];
            for (var index = 0; index < characters.Length; index++) {
                characters[index] = letters[random.Next(letters.Length)];
            }

            return new string(characters);
        }

        for (var index = 0; index < locationCount; index++) {
            var coordinates = new GeoCoordinates(
                random.NextDouble() * 180 - 90,
                random.NextDouble() * 360 - 180
            );

            var inserted = this.DoCreateLocation(
                coordinates,
                GenerateRandomString(random, letters, 5),
                GenerateRandomString(random, letters, 10),
                GenerateRandomString(random, letters, 10)
            );

            if (!inserted) {
                return false;
            }
        }

        return true;
        */
    }
    
    public bool DoDumpDataIntoFile() {

        throw new NotImplementedException();
    }
    
    public bool DoLoadDataFromFile() {
        
        throw new NotImplementedException();
    }

    // 1
    public IEnumerable<Location> DoGetLocations(GeoCoordinates coordinates) {
        
        throw new NotImplementedException();
    }

    // 2
    public IEnumerable<Location> DoGetLocationsInCircle(GeoCoordinates centerCoord, double radius) {
        
        throw new NotImplementedException();
    }
    
    // 3
    public bool DoCreateLocation(GeoCoordinates coordinates, String name, String? description, String? address) {
        
        throw new NotImplementedException();
    }
    
    
    // 4.1 - non-coordinate edit
    public bool DoEditLocationNonCoordinate(Location targetLocation, InformationDiff infoDiff) {
        
        throw new NotImplementedException();
    }
    
    // 4.2 - coordinate edit
    public bool DoEditLocationCoordinates(Location oldLocation, GeoCoordinates coordinates) {
        
        throw new NotImplementedException();
    }
    
    // 5
    public IEnumerable<Location> DoGetLocationsWithStringInName(GeoCoordinates southWest, GeoCoordinates northEast, String searchedString) {
        
        throw new NotImplementedException();
    }
    
    // 6
    public bool DoRemoveLocation(Location location) {

        throw new NotImplementedException();
    }
    
    
    
    
    
}