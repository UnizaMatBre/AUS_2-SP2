namespace Filestorage;

/// <summary>
/// Represents serialization type that is able to convert between object and binary using stream
/// </summary>
/// <typeparam name="TSerializable">Type that is being serialized.</typeparam>
public interface IStreamSerializer<TSerializable> {

    public int GetByteSize();

    public TSerializable Deserialize(Stream source);
    
    public void Serialize(TSerializable value, Stream destination);
    
}