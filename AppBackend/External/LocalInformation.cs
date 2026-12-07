using System.Buffers.Binary;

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
    public static readonly int MaxNameLength = 10;
    public static readonly int MaxDescriptionLength = 12;
    public static readonly int MaxAddressLength = 10;

    public static int ByteSize() {
        return 0 
             + FixedString.ByteSize(MaxNameLength)
             + FixedString.ByteSize(MaxDescriptionLength)
             + FixedString.ByteSize(MaxAddressLength)
             + sizeof(long) * 2; // CreatedAt and UpdatedAt
    }
    
    private readonly FixedString _name = new FixedString(MaxNameLength);
    private readonly FixedString _description = new FixedString(MaxDescriptionLength);
    private readonly FixedString _address = new FixedString(MaxAddressLength);

    public DateTime CreatedAt = DateTime.UtcNow;
    public DateTime UpdatedAt = DateTime.UtcNow;


    public FixedString Name => _name;
    public FixedString Description => _description;
    public FixedString Address => _address;


    private LocalInformation(String name, String description, String address) {
        this._name.SetOrThrow(name);
        this._description.SetOrThrow(description);
        this._address.SetOrThrow(address);
    }

    public static LocalInformation Make(String name, String description, String address) {
        if (name == String.Empty) {
            throw new ArgumentException("Name cannot be empty");
        }

        return new LocalInformation(
            name, description, address
        );
    }

    public static LocalInformation FromStream(Stream source) {
        ArgumentNullException.ThrowIfNull(source);

        var name = new FixedString(10);
        var description = new FixedString(12);
        var address = new FixedString(10);

        // read name, description, address
        name.FromStream(source);
        description.FromStream(source);
        address.FromStream(source);

        Span<byte> longBuffer = stackalloc byte[sizeof(long)];
        
        // read createdAt
        source.ReadExactly(longBuffer);
        long createdAtBinary = BinaryPrimitives.ReadInt64LittleEndian(longBuffer);
        var createdAt = DateTime.FromBinary(createdAtBinary);
            
        // read updatedAt
        source.ReadExactly(longBuffer);
        long updatedAtBinary = BinaryPrimitives.ReadInt64LittleEndian(longBuffer);
        var updatedAt = DateTime.FromBinary(updatedAtBinary);
        
        var newInfo = new LocalInformation(
            name.Get(), description.Get(), address.Get()
        ) {
            CreatedAt = createdAt,
            UpdatedAt = updatedAt
        };

        return newInfo;
    }

    
    public void SerializeInto(Stream destination) {
        ArgumentNullException.ThrowIfNull(destination);

        // write name, description, address
        this._name.ToStream(destination);
        this._description.ToStream(destination);
        this._address.ToStream(destination);

        // write createdAt and updatedAt
        using var writer = new BinaryWriter(destination, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write(this.CreatedAt.ToBinary());
        writer.Write(this.UpdatedAt.ToBinary());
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
            this._name.SetOrThrow(infoDiff.Name);
        }

        if (infoDiff.Description is not null) {
            this._description.SetOrThrow(infoDiff.Description); 
        }

        if (infoDiff.Address is not null) {
            this._address.SetOrThrow(infoDiff.Address);
        }

        this.UpdatedAt = DateTime.Now;
    }
}

public record InformationDiff(String? Name, String? Description, String? Address);
