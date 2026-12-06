using System.Buffers.Binary;
using System.Collections;
using System.Runtime.CompilerServices;

namespace Filestorage;


public enum BlockInsertResult {
    Success,
    DuplicateItem,
    FullBlock
}


/// <summary>
/// Represent interface to one hash block stored in hash file.
/// HashFileBlock's binary has the following structure:
/// <list type="bullet">
///     <item>HashPrefixLength : int</item>
///     <item>HashPrefix : BitArray[MaxHashLengthBytes]</item>
///     <item>NextFreeIndex : int</item>
///     <item>ItemCount : int</item>
///     <item>Items: TValue[BlockCapacity]</item>
/// </list>
/// </summary>
/// <typeparam name="TValue">Type stored in block</typeparam>
public class HashFileBlock<TValue> {

    private readonly IEqualityHasher<TValue> _itemEqualityHasher;
    
    private readonly int _itemCapacity;
    private int _itemCount;

    private TValue?[] _items;

    private int? _nextFreeBlockIndex;

    private readonly BitArray _hashPrefix;
    
    private HashFileBlock(TValue?[] items, int itemCount, IEqualityHasher<TValue> equalityHasher, int? nextFreeBlockIndex, BitArray hashPrefix) {
        this._items = items;
        this._itemCapacity = items.Length;
        this._itemCount = itemCount;

        this._itemEqualityHasher = equalityHasher;

        this._nextFreeBlockIndex = nextFreeBlockIndex;

        this._hashPrefix = hashPrefix;
    }
    
    /// <summary>
    /// Returns byte size of hash block in binary
    /// </summary>
    /// <param name="serializer">Serializer used to serialize block's items</param>
    /// <param name="capacity">Capacity of block</param>
    /// <returns></returns>
    public static int GetByteSize(IStreamSerializer<TValue> serializer, IEqualityHasher<TValue> equalityHasher, int capacity) {

        return (3 * sizeof(int)) + (equalityHasher.MaxHashLengthBytes()) + (capacity * serializer.ByteSize());
    }
    

    /// <summary>
    /// Construct block from binary stream
    /// </summary>
    /// <param name="source">Stream containing binary form of block.</param>
    /// <param name="capacity">Number of items that can be stored in block</param>
    /// <param name="itemSerializer">Type that is able to serialize TValue</param>
    /// <param name="itemEqualityHasher">Type that is able to compare and hash TValue</param>
    /// <returns>New instance of HashFileBlock, constructed from binary</returns>
    /// <exception cref="ArgumentNullException">Any reference parameter is null</exception>
    /// <exception cref="ArgumentOutOfRangeException">Capacity is not positive</exception>
    /// <exception cref="InvalidCastException">Item count is negative</exception>
    public static HashFileBlock<TValue> FromBinaryStream(Stream source, int capacity, IStreamSerializer<TValue> itemSerializer, IEqualityHasher<TValue> itemEqualityHasher) {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(itemSerializer);
        ArgumentNullException.ThrowIfNull(itemEqualityHasher);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        
        Span<byte> intBytes = stackalloc byte[sizeof(int)];
        
        
        // read hash prefix
        BitArray hashPrefix;
        {
            // read hash prefix lenght first (in bits, stored as int)
            source.ReadExactly(intBytes);
            var hashPrefixLengthBits = BinaryPrimitives.ReadInt32LittleEndian(intBytes);

            // read hash prefix itself
            var hashPrefixBytes = new byte[itemEqualityHasher.MaxHashLengthBytes()];
            source.ReadExactly(hashPrefixBytes);
            
            // initialize hash prefix
            hashPrefix = new(hashPrefixBytes) {
                Length = hashPrefixLengthBits
            };
        }
        
        // read next free index
        int? nextFreeBlockIndex = null;
        {
            source.ReadExactly(intBytes);
            nextFreeBlockIndex = BinaryPrimitives.ReadInt32LittleEndian(intBytes);

            if (nextFreeBlockIndex < 0 && nextFreeBlockIndex != -1) {
                throw new InvalidDataException("Next free index must either be valid index (>= 0) or empty (== -1)");
            }
            
            if (nextFreeBlockIndex == -1) {
                nextFreeBlockIndex = null;
            }

        }

        // read item count 
        int itemCount = -1;
        {
            source.ReadExactly(intBytes);
            itemCount = BinaryPrimitives.ReadInt32LittleEndian(intBytes);

            if (itemCount < 0 || itemCount > capacity) {
                throw new InvalidDataException("Item count must be in inclusive between 0 and capacity");
            }
        }

        // read items
        TValue?[] items = new TValue?[capacity];
        for (int index = 0; index < itemCount; ++index) {
            items[index] = itemSerializer.Deserialize(source);
        }
        
        // skip over empty slots
        int emptySlotsCount = capacity - itemCount;
        source.Seek(emptySlotsCount * itemSerializer.ByteSize(), SeekOrigin.Current);

        // create new instance
        return new HashFileBlock<TValue>(
            items: items,
            itemCount: itemCount,
            equalityHasher: itemEqualityHasher,
            nextFreeBlockIndex: nextFreeBlockIndex,
            hashPrefix: hashPrefix
        );

    }


    /// <summary>
    /// Construct empty block
    /// </summary>
    /// <param name="capacity">Number of items that can be stored in block</param>
    /// <param name="itemEqualityHasher">Type that is able to compare and hash TValue</param>
    /// <returns>New empty instance of HashFileBlock</returns>
    /// <exception cref="ArgumentNullException">itemEqualityHasher is null</exception>
    /// <exception cref="ArgumentOutOfRangeException">Capacity is not positive</exception>
    public static HashFileBlock<TValue> MakeEmpty(int capacity, BitArray hashPrefix, IEqualityHasher<TValue> itemEqualityHasher) {
        ArgumentNullException.ThrowIfNull(itemEqualityHasher);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        
        TValue?[] items = new TValue?[capacity];
        
        // create new instance
        return new HashFileBlock<TValue>(
            items: items,
            itemCount: 0,
            equalityHasher: itemEqualityHasher,
            nextFreeBlockIndex: null,
            hashPrefix: hashPrefix
        );
    }
    
    
    public void SerializeIntoStream(Stream destination, IStreamSerializer<TValue> itemSerializer) {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(itemSerializer);
        
        Span<byte> intBytes = stackalloc byte[sizeof(int)];
        
        // write hash prefix length
        BinaryPrimitives.WriteInt32LittleEndian(intBytes, this._hashPrefix.Length);
        destination.Write(intBytes);
        
        // write hash prefix itself
        var hashPrefixBytes = new byte[this._itemEqualityHasher.MaxHashLengthBytes()];
        this._hashPrefix.CopyTo(hashPrefixBytes, 0);
        destination.Write(hashPrefixBytes);
        
        // write next index
        BinaryPrimitives.WriteInt32LittleEndian(intBytes, this._nextFreeBlockIndex ?? -1);
        destination.Write(intBytes);
        
        // write item count
        BinaryPrimitives.WriteInt32LittleEndian(intBytes, this._itemCount);
        destination.Write(intBytes);

        // Write items
        for (int index = 0; index < this._itemCount; ++index) {
            itemSerializer.Serialize(this._items[index]!, destination);
        }
        
        // Write empty slots
        int emptySlotsCount = this._itemCapacity - this._itemCount;
        
        Span<byte> emptySlot = stackalloc byte[itemSerializer.ByteSize()];
        emptySlot.Clear();

        for (int counter = 0; counter < emptySlotsCount; ++counter) {
            destination.Write(emptySlot);
        }
    }
    
    
    /// <summary>
    /// Tries to find value inside block using equality comparision and retrieve it.
    /// </summary>
    /// <param name="valueToFind">Value we are searching for</param>
    /// <param name="result">Value if it was found, null otherwise</param>
    /// <returns>True if value was found, false otherwise</returns>
    /// <exception cref="ArgumentNullException">valueToFind is null</exception>
    public bool TryFind(TValue valueToFind, out TValue? result) {
        ArgumentNullException.ThrowIfNull(valueToFind);
        
        for (int index = 0; index < this._itemCount; ++index) {
            var currentItem = this._items[index]!;

            if (this._itemEqualityHasher.AreEqual(valueToFind, currentItem)) {
                result = currentItem;
                return true;
            }
        }


        result = default;
        return false;
    }
    
    public IEnumerable<TValue> FindBy(Predicate<TValue> predicate) {
        for (int index = 0; index < this._itemCount; ++index) {
            var currentItem = this._items[index]!;

            if (predicate(currentItem)) {
                yield return currentItem;
            }
        }
    }

    /// <summary>
    /// Inserts value into the block.
    /// </summary>
    /// <param name="valueToInsert">Value we want to insert</param>
    /// <returns></returns>
    /// <exception cref="ArgumentNullException">valueToInsert is null</exception>
    /// <exception cref="InvalidOperationException">block is full</exception>
    public BlockInsertResult Insert(TValue valueToInsert) {
        ArgumentNullException.ThrowIfNull(valueToInsert);
        

        
        // check duplications and return false if yes
        var isDuplicate = this.TryFind(valueToInsert,  out _);
        if (isDuplicate) {
            return BlockInsertResult.DuplicateItem;
        }

        // check if block is full
        if (this.IsFull()) {
            return BlockInsertResult.FullBlock;
        }
        
        // insert item at the end
        this._items[this._itemCount] = valueToInsert;
        this._itemCount++;

        return BlockInsertResult.Success;
    }

    /// <summary>
    /// Update existing value in block
    /// </summary>
    /// <param name="valueToUpdate">Value we want to update.</param>
    /// <param name="newVersion">New version of value we want to update</param>
    /// <returns></returns>
    /// <exception cref="ArgumentNullException">valueToUpdate or newVersion are null</exception>
    /// <exception cref="ArgumentException">valueToUpdate and newVersion are not equal</exception>
    public bool Update(TValue valueToUpdate, TValue newVersion) {
        ArgumentNullException.ThrowIfNull(valueToUpdate);
        ArgumentNullException.ThrowIfNull(newVersion);

        if (this._itemEqualityHasher.AreEqual(valueToUpdate, newVersion) == false) {
            throw new ArgumentException("New version must be equal with old version we update.");
        }

        for (int index = 0; index < this._itemCount; ++index) {
            var currentItem = this._items[index]!;

            if (this._itemEqualityHasher.AreEqual(valueToUpdate, currentItem)) {
                this._items[index] = newVersion;
                return true;

            }
        }

        return false;
    }

    /// <summary>
    /// Removes value from block. If 
    /// </summary>
    /// <param name="valueToRemove">Value we want to remove</param>
    /// <returns>True if value was removed, false if value was not found</returns>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    public bool Remove(TValue valueToRemove) {
        ArgumentNullException.ThrowIfNull(valueToRemove);

        if (this.IsEmpty()) {
            throw new InvalidOperationException("Block is empty.");
        }

        for (int index = 0; index < this._itemCount; ++index) {
            var currentItem = this._items[index]!;

            if (this._itemEqualityHasher.AreEqual(valueToRemove, currentItem)) {
                // if not last, shift all items leftward
                if (index != this._itemCount - 1) {
                    
                    for (int shiftIndex = index; shiftIndex < this._itemCount - 1; ++shiftIndex) {
                        this._items[shiftIndex] = this._items[shiftIndex + 1];
                    }
                    
                }
                
                --this._itemCount;
                this._items[this._itemCount] = default!;
                return true;
            }
        }

        return false;
    }


    public bool IsFull() => this._itemCount >= this._itemCapacity;

    public bool IsEmpty() => this._itemCount == 0;

    public int GetItemCount() => this._itemCount;

    public TValue?[] GetItems() => this._items;

    public BitArray GetHashPrefix() => this._hashPrefix;
    
    public int? GetNextFreeBlockIndex() => this._nextFreeBlockIndex;

    public void SetNextFreeBlockIndex(int? nextIndex) => this._nextFreeBlockIndex = nextIndex;
    
    



    public void PrintInto(Action<String> writeLine) {
        string nextFree = this._nextFreeBlockIndex is null ? "-1" : $"{this._nextFreeBlockIndex:D4}";
        
        writeLine($"Capac:: {this._itemCapacity}");
        writeLine($"Count:: {this._itemCount}");
        writeLine($"NextFree :: {nextFree}");
        writeLine("Items:");
        
        for (int index = 0; index < this._itemCount; ++index) {
            var currentItem = this._items[index]!;

            writeLine($"-> [{index:D4}] :: {currentItem}");
        }
    }

    
    public override String ToString() {
        var sb = new System.Text.StringBuilder();
        
        this.PrintInto(line => sb.AppendLine(line));
        
        return sb.ToString();
    }
}