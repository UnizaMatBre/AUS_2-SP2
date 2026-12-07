
using Filestorage;
using AppBackend.External;


namespace AppBackend;

public enum DoCreateResult {
    Success,
    Duplicate,
    Conflict,
}

public class Model : IDisposable {
    
    public const long INVALID_ID = -1;
    
    private long _idCounter = 0;

    private Stream _identifierHashFileStream;
    private Stream _coorinatesHashFileStream;
    
    private HashFile<Location> _hashFileByIdentifier;
    private HashFile<Location> _hashFileByCoordinates;
    
    public Model() {
        this._idCounter = 0;
        
        this._identifierHashFileStream = new FileStream("hashfile_by_identifier.bin", FileMode.OpenOrCreate, FileAccess.ReadWrite);
        this._hashFileByIdentifier = HashFile<Location>.FromStream(
            this._identifierHashFileStream, 1, new Location.LocationSerializer(), new Location.IdentifierEqualityHasher()
            
        );
        
        this._coorinatesHashFileStream = new FileStream("hashfile_by_coordinates.bin", FileMode.OpenOrCreate, FileAccess.ReadWrite);
        this._hashFileByCoordinates = HashFile<Location>.FromStream(
            this._coorinatesHashFileStream, 2, new Location.LocationSerializer(), new Location.CoordinatesEqualityHasher()
        );
        
        this._RecalculateIdCounter();
    }
    
    
    private void _RecalculateIdCounter() {
        var highestId = -1L;
        this._hashFileByIdentifier.ForEachItem((location) => {
            if (location.Id > highestId) {
                highestId = location.Id;
            }
        });
        
        this._idCounter = highestId + 1;
    }


    public bool DoGenerateRandomData(int locationCount) {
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

            if (inserted != DoCreateResult.Success) {
                return false;
            }
        }

        return true;
    }

    public void DoClear() {
        
        this._hashFileByCoordinates.Clear();
        this._hashFileByIdentifier.Clear();
    }
    
    public IEnumerable<String> DoGetCoordHashFileInfo() {
        
        return this._hashFileByCoordinates.EnumerateBlockStringInfo();
    }
    
    public IEnumerable<String> DoGetIdentifierHashFileInfo() {

        return this._hashFileByIdentifier.EnumerateBlockStringInfo();
    }
    
    public bool DoDumpDataIntoFile() {

        this._hashFileByIdentifier.DumpCsv("locations.csv", CsvHelpers.LocationToCsvLine);
        return true;
    }
    
    public bool DoLoadDataFromFile() {
        
        this._hashFileByIdentifier.LoadCsv("locations.csv", CsvHelpers.LocationFromCsvLine);
        this._hashFileByCoordinates.LoadCsv("locations.csv", CsvHelpers.LocationFromCsvLine);
        
        this._RecalculateIdCounter();
        
        return true;
    }

    // 1 - find locations by coordinates
    public IEnumerable<Location> DoGetLocationsByCoordinates(GeoCoordinates coordinates) {
        
        var searchLocation = new Location(Model.INVALID_ID, coordinates);
        
        var foundLocations = this._hashFileByCoordinates.FindAll(
            searchLocation, (location) => location.Coordinates.Equals(coordinates)
        );

        return foundLocations;
    }
    
    // 2 - create new location
    public DoCreateResult DoCreateLocation(GeoCoordinates coordinates, String name, String description, String address) {
        
        var newInfo = LocalInformation.Make(name, description, address);
        
        var newLocation = new Location(
            this._idCounter, coordinates, newInfo
        );
        
        // we are inserting coord first - to check if there is not duplication already
        var coordInsertResult = this._hashFileByCoordinates.Insert(newLocation);
        if (coordInsertResult != HashFileInsertResult.Success) {
            return coordInsertResult switch {
                HashFileInsertResult.DuplicateItem => DoCreateResult.Duplicate,
                HashFileInsertResult.Conflict => DoCreateResult.Conflict,
                _ => throw new InvalidOperationException("Unexpected id hashfile insert result.")
            };
        }

        var idInsertResult = this._hashFileByIdentifier.Insert(newLocation);
        if (idInsertResult != HashFileInsertResult.Success) {
            // remove freshly inserted location from other hash file
            this._hashFileByCoordinates.Remove(newLocation);
            
            return idInsertResult switch {
                HashFileInsertResult.DuplicateItem => DoCreateResult.Duplicate,
                HashFileInsertResult.Conflict => DoCreateResult.Conflict,
                _ => throw new InvalidOperationException("Unexpected coord hashfile insert result.")
            };
        }

        this._idCounter++;
        
        return DoCreateResult.Success;
    }
    
 
    // 3 - edit information of specific location
    public bool DoEditLocationInformation(Location targetLocation, InformationDiff infoDiff) {

        var copyInfo = targetLocation.Information!.Copy();
        copyInfo.UpdateAll(infoDiff);
        
        var updatedLocation = new Location(
            targetLocation.Id,
            targetLocation.Coordinates,
            copyInfo
        );
        
        var wasUpdatedId = this._hashFileByIdentifier.Update(targetLocation, updatedLocation);
        if (wasUpdatedId == false) {
            return false;
        }
        
        // if update passed in identifier hash file, it MUST pass in coordinates hash file as well, because we are not changing coordinates
        // if it doesn't pass, something went wrong
        var wasUpdatedCoord = this._hashFileByCoordinates.Update(targetLocation, updatedLocation);
        if(wasUpdatedCoord == false) { 
            throw new InvalidOperationException("Failed to update location by coordinates.");
        }

        return true;
    }

    
    // 4 - find location by identifier 
    public IEnumerable<Location> DoGetLocationsByIdentifier(long identifier) {
        
        var searchLocation = new Location(identifier, new GeoCoordinates(0, 0));
        
        var wasFound = this._hashFileByIdentifier.TryFind(searchLocation, out var foundLocation);
        if (!wasFound) {
            yield break;
        }

        yield return foundLocation;
    }
    
    // 5 - remove location by identifier
    // (003) - most of this method was made by copilot autocomplete
    public bool DoRemoveLocationByIdentifier(long identifier) {

        // we need  to find the location first
        var searchLocation = new Location(identifier, new GeoCoordinates(0, 0));
        var wasFound = this._hashFileByIdentifier.TryFind(searchLocation, out var targetLocation);
        if (!wasFound) {
            return false;
        }

        // if found, remove from both hash files
        var wasRemovedId = this._hashFileByIdentifier.Remove(targetLocation);
        if (wasRemovedId == false) {
            throw new InvalidOperationException("Failed to remove location by identifier.");
        }

        var wasRemovedCoord = this._hashFileByCoordinates.Remove(targetLocation);
        if (wasRemovedCoord == false) {
            throw new InvalidOperationException("Failed to remove location by coordinates.");
        }

        return true;
    }


    public void Dispose() {
        
       this._coorinatesHashFileStream.Dispose();
       this._identifierHashFileStream.Dispose();
    }
}