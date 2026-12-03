using System.Collections;

namespace Filestorage;

/// <summary>
/// Represents hashing and equality machinery for specific type.
/// </summary>
/// <typeparam name="TValue">Value whose hash and equality will be computed.</typeparam>
public interface IEqualityHasher<TValue> {

    public int MaxHashLengthBytes() => this.MaxHashLength() / 8;
    
    public int MaxHashLength();
    
    public BitArray GetHashCode(TValue value);
    
    public bool AreEqual(TValue a, TValue b);
 }