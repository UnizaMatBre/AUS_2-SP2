using System.Collections;

namespace Filestorage;

/// <summary>
/// Represents hashing and equality machinery for specific type.
///
/// TODO: Is this the best name for the type
/// </summary>
/// <typeparam name="TValue">Value whose hash and equality will be computed.</typeparam>
public interface IEqualityHasher<TValue> { 
    
    public BitArray GetHashCode(TValue value);
    
    public bool Equals(TValue a, TValue b);
 }