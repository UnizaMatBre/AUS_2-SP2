namespace AppBackend.External;

// this was originally a struct - but C# handles structs in stupid way, so i am forced to use class
public class FixedString {
    private readonly int _maxLength;
    private string _characters;
    
    
    public static int ByteSize(int maxLength) {
        return sizeof(int) + maxLength * sizeof(char);
    }
    
    public FixedString(int maxLength, string characters = "") {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, 1, nameof(maxLength));        
        ArgumentOutOfRangeException.ThrowIfGreaterThan(characters.Length, maxLength, nameof(characters));
        
        this._maxLength = maxLength;
        this._characters = characters;
    }
    

    
    public bool Set(string characters) {
        ArgumentNullException.ThrowIfNull(characters);
        if (characters.Length > this._maxLength) {
            return false;
        }
        
        this._characters = characters;
        return true;
    }
    
    public void SetOrThrow(String characters) {
        var wasSuccess = this.Set(characters);
        if (wasSuccess == false) {
            throw new ArgumentOutOfRangeException(nameof(characters));
        }
    }
    
    

    public string Get() {
        return this._characters;
    }

    public void FromStream(Stream source) {
        ArgumentNullException.ThrowIfNull(source);

        using var reader = new BinaryReader(source, System.Text.Encoding.UTF8, leaveOpen: true);

        int length = reader.ReadInt32();
        if (length < 0 || length > _maxLength) {
            throw new InvalidDataException("Stored string length is invalid.");
        }

        var characters = new char[length];

        for (int i = 0; i < _maxLength; i++) {
            char character = (char)reader.ReadUInt16();
            if (i < length) {
                characters[i] = character;
            }
        }

        this._characters = new string(characters);
    }

    public void ToStream(Stream destination) {
        ArgumentNullException.ThrowIfNull(destination);

        using var writer = new BinaryWriter(destination, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write(_characters.Length);

        for (int i = 0; i < _maxLength; i++) {
            char character = i < _characters.Length ? _characters[i] : '\0';
            writer.Write((ushort)character);
        }
    }


}