using System.Collections;

namespace Filestorage;

/// <summary>
/// Represents hashing and equality machinery for specific type.
///
/// The main constraint is that if two values aare equal (AreEqual(a, b) == true), then their hash codes must be equal (GetHashCode(a) == GetHashCode(b)).
/// </summary>
/// <typeparam name="TValue">Value whose hash and equality will be computed.</typeparam>
public interface IEqualityHasher<TValue> {

    public int MaxHashLengthBytes() => this.MaxHashLength() / 8;
    
    /// <summary>
    /// Returns maximum length of hash code computed by .GetHashCode.
    /// </summary>
    /// <returns>Number of bits in hashcode</returns>
    public int MaxHashLength();
    
    /// <summary>
    /// Computes hash code for given value. The hash code is represented as a BitArray of length MaxHashLength().
    /// </summary>
    /// <param name="value">Value for which to compute hash code.</param>
    /// <returns>BitArray representing the hash code.</returns>
    public BitArray GetHashCode(TValue value);
    
    /// <summary>
    /// Checks whenever two instances of TValue are equal.
    /// </summary>
    /// <param name="a"></param>
    /// <param name="b"></param>
    /// <returns></returns>
    public bool AreEqual(TValue a, TValue b);
 }