namespace AppBackend.External;

/// <summary>
/// Represents informations about specific locations.
///
/// The fields have following constraints
/// + Name: max 10 characters, cannot be empty
/// + Description: max 12 characters, can be empty
/// + Address: max 10 characters, can be empty
/// </summary>
public class LocalInformation {
    private readonly FixedString _name = new FixedString(10);
    private readonly FixedString _description = new FixedString(12);
    private readonly FixedString _address = new FixedString(10);

    public DateTime CreatedAt = DateTime.Now;
    public DateTime UpdatedAt = DateTime.Now;


    public FixedString Name => _name;
    public FixedString Description => _description;
    public FixedString Address => _address;


    private LocalInformation(String name, String description, String address) {
        this._name.SetExc(name);
        this._description.SetExc(description);
        this._address.SetExc(address);
    }

    public static LocalInformation Make(String name, String description, String address) {
        if (name == String.Empty) {
            throw new ArgumentException("Name cannot be empty");
        }

        return new LocalInformation(
            name, description, address
        );
    }


    public LocalInformation Copy() {
        var newLocation = new LocalInformation(
            this._name.Get(), this._description.Get(), this._address.Get()
        );
        newLocation.CreatedAt = this.CreatedAt;
        newLocation.UpdatedAt = this.UpdatedAt;
        
        
        return newLocation;
    }
    
    public void UpdateAll(InformationDiff infoDiff) {
        if (infoDiff.Name is not null) {
            this._name.SetExc(infoDiff.Name);
        }

        if (infoDiff.Description is not null) {
            this._description.SetExc(infoDiff.Description); 
        }

        if (infoDiff.Address is not null) {
            this._address.SetExc(infoDiff.Address);
        }

        this.UpdatedAt = DateTime.Now;
    }
}

public record InformationDiff(String? Name, String? Description, String? Address);
