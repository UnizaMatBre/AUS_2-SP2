using System.Collections;
using System.ComponentModel;

namespace Filestorage;

public static class BitArrayExtension {

    public static BitArray MakeRange(this BitArray me, int start, int count) {
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, me.Count - start);

        var newBitArray = new BitArray(count);
        for (var index = 0; index < count; ++index) {

            newBitArray[index] = me[start + index];
        }

        return newBitArray;
    }

    
    public static BitArray PutAt(this BitArray me, int index, byte value) {
        ArgumentOutOfRangeException.ThrowIfNegative(index);

        me[index] = value switch {
            0 => false,
            1 => true,
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
        return me;
    }
    
    public static BitArray MakeAppend(this BitArray me, bool value) {
        var newBitArray = new BitArray(me) {
            Length = me.Length + 1
        };

        newBitArray[me.Length] = value;

        return newBitArray;
    }
    
}