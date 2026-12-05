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

public record InformationDiff(String? Name, String? Description, String? Address);
