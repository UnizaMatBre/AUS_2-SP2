using System.Buffers.Binary;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.ComTypes;
using CollectionsTests;

namespace Filestorage;

public enum HashFileInsertResult {
    Success,
    DuplicateItem,
    Conflict
}

/// <summary>
/// Represents interface into binary hashfile stored in persistent memory
///
/// HashFile's binary has the following structure:
/// <list type="bullet">
///     <item>BlockCapacity : int</item>
///     <item>FirstFreeBlock : int</item>
///     <item>Blocks : HashFileBlock[]</item>
/// </list>
/// </summary>
/// <typeparam name="TValue">Type stored in hash file.</typeparam>
public class HashFile<TValue> {

    // "HashFile"
    private static readonly byte[] MagicHeader = { 0x48, 0x61, 0x73, 0x68, 0x46, 0x69, 0x6C, 0x65 }; 
    
    private readonly IStreamSerializer<TValue> _serializer;
    private readonly IEqualityHasher<TValue> _equalityHasher;
    
    private readonly Stream _sourceStream;
    private readonly int _blockItemCapacity;
    private readonly int _blockFixedSize;
    
    
    private int _blockCount;
    
    private TrieIndexNode _root;

    private int? _firstFreeBlockIndex;
    
    private HashFile(Stream sourceStream, int blockItemCapacity, int blockCount, int? firstFreeBlockIndex, TrieIndexNode rootNode, IStreamSerializer<TValue> serializer, IEqualityHasher<TValue> equalityHasher) {
        this._sourceStream = sourceStream;
        this._blockItemCapacity = blockItemCapacity;
        this._serializer = serializer;
        this._equalityHasher = equalityHasher;

        this._blockFixedSize = HashFileBlock<TValue>.GetByteSize(serializer, equalityHasher, blockItemCapacity);
        
        this._root = rootNode;

        this._blockCount = blockCount;
        this._firstFreeBlockIndex = firstFreeBlockIndex;
    }

    /// <summary>
    /// TODO: I donpt like this approach, but better than nothing
    /// </summary>
    private void _InitializeTrie() {
        this._root = new LeafTrieIndexNode() {
            Parent = null,
            Depth = 0,
            BlockItemCount = -1,
            BlockIndex = -1,
        };
        
        for (int blockIndex = 0; blockIndex < this._blockCount; ++blockIndex) {

            // read current block
            var currentBlock = this._ReadBlockAt(blockIndex);

            // get important values
            var currentBlockHashPrefix = currentBlock.GetHashPrefix();

            var currentNode = this._root;
            
            foreach (bool isOne in currentBlockHashPrefix) {
                // is leaf? split it and travel deeeper
                if (currentNode is LeafTrieIndexNode leafNode) {
                    currentNode = leafNode.Split();

                    // handle case of root being split
                    if (currentNode.Position == TrieNodePosition.InRoot) {
                        this._root = currentNode;
                    }
                }
                
                // is internal node? just travel deeper
                if (currentNode is InternalTrieIndexNode internalNode) {
                    currentNode = isOne ? internalNode.One : internalNode.Zero;
                    continue;
                }

                throw new InvalidOperationException("Unexpected node type encountered");
            }
            
            // set leaf to the values
            if (currentNode is LeafTrieIndexNode finalLeafNode) {
                finalLeafNode.BlockIndex = blockIndex;
                finalLeafNode.BlockItemCount = currentBlock.GetItemCount();
            }
            else {
                throw new InvalidOperationException("Unexpected node type encountered - after iteration, current node must be leaf");

            }
            
        }
        
        
    }

    public static readonly int HeaderSize = HashFile<TValue>.MagicHeader.Length + (sizeof(int) * 2);

    private static void _InitializeStream(Stream stream, int blockItemCapacity) {
        // clear stream
        stream.SetLength(0);
        stream.Position = 0;
        
        // write header into stream
        // write all values into the stream
        stream.SetLength(HashFile<TValue>.HeaderSize);
        
        // write magical header
        stream.Write(HashFile<TValue>.MagicHeader);
        
        // write values
        {
            Span<byte> intBytes = stackalloc byte[sizeof(int)];
            
            // block capacity
            BinaryPrimitives.WriteInt32LittleEndian(intBytes, blockItemCapacity);
            stream.Write(intBytes);
            
            // first free block - "empty" for now
            BinaryPrimitives.WriteInt32LittleEndian(intBytes, -1);
            stream.Write(intBytes);
        }
    } 

    
    
    public static HashFile<TValue> FromUninitializedStream(Stream sourceStream, int blockItemCapacity, IStreamSerializer<TValue> serializer, IEqualityHasher<TValue> equalityHasher) {
        ArgumentNullException.ThrowIfNull(sourceStream);
        ArgumentNullException.ThrowIfNull(serializer);
        ArgumentNullException.ThrowIfNull(equalityHasher);
        ArgumentOutOfRangeException.ThrowIfLessThan(blockItemCapacity, 1);
        
        // validate stream - we need read, write and seek
        if (!sourceStream.CanRead || !sourceStream.CanWrite || !sourceStream.CanSeek) {

            throw new ArgumentException("Passed stream doesn't support required operations");
        } 
        
        // initialize stream
        HashFile<TValue>._InitializeStream(sourceStream, blockItemCapacity);
        
        var rootNode = new LeafTrieIndexNode() {
            Parent = null,
            Depth = 0,
            BlockItemCount = -1,
            BlockIndex = -1,
        };

        return new HashFile<TValue>(
            sourceStream: sourceStream,
            blockItemCapacity: blockItemCapacity,
            blockCount: 0,
            firstFreeBlockIndex: null,
            rootNode: rootNode,
            serializer: serializer,
            equalityHasher: equalityHasher
        );
    }


    public static HashFile<TValue> FromInitializedStream(Stream sourceStream, IStreamSerializer<TValue> serializer, IEqualityHasher<TValue> equalityHasher) {
        ArgumentNullException.ThrowIfNull(sourceStream);
        ArgumentNullException.ThrowIfNull(serializer);
        ArgumentNullException.ThrowIfNull(equalityHasher);
        
        // validate stream - we need read, write and seek
        if (!sourceStream.CanRead || !sourceStream.CanWrite || !sourceStream.CanSeek) {

            throw new ArgumentException("Passed stream doesn't support required operations");
        } 
        
        sourceStream.Position = 0;
        
        // check magical header
        {
            Span<byte> magicalHeaderBytes = stackalloc byte[MagicHeader.Length];
            sourceStream.ReadExactly(magicalHeaderBytes);

            for (var index = 0; index < MagicHeader.Length; ++index) {
                if (magicalHeaderBytes[index] != MagicHeader[index]) {
                    
                    throw new InvalidDataException("Magical header is invalid");

                }
            }
        }
        
        
        
        Span<byte> intBytes = stackalloc byte[sizeof(int)];
        
        // block capacity
        int blockItemCapacity = -1; 
        {
            sourceStream.ReadExactly(intBytes);
            blockItemCapacity = BinaryPrimitives.ReadInt32LittleEndian(intBytes);
        }
        
        int? firstFreeBlockIndex = null;
        {
            sourceStream.ReadExactly(intBytes);
            firstFreeBlockIndex = BinaryPrimitives.ReadInt32LittleEndian(intBytes);

            if (firstFreeBlockIndex < 0 && firstFreeBlockIndex != -1) {
                throw new InvalidDataException("Next free index must either be valid index (>= 0) or empty (== -1)");
            }
            
            if (firstFreeBlockIndex == -1) {
                firstFreeBlockIndex = null;
            }

        }
        
        // calculate number of blocks in stream
        var blockSizeSum = sourceStream.Length - HashFile<TValue>.GetHeaderSize();
        var blockCount = blockSizeSum / HashFileBlock<TValue>.GetByteSize(serializer, equalityHasher, blockItemCapacity);

        var rootNode = new LeafTrieIndexNode() {
            Parent = null,
            Depth = 0,
            BlockItemCount = -1,
            BlockIndex = -1,
        };
        
        var newHashFile = new HashFile<TValue>(
            sourceStream: sourceStream,
            blockItemCapacity: blockItemCapacity,
            blockCount: (int)blockCount,
            firstFreeBlockIndex: firstFreeBlockIndex,
            rootNode: rootNode,
            serializer: serializer,
            equalityHasher: equalityHasher
        );
        
        newHashFile._InitializeTrie();

        return newHashFile;
    }

    public static HashFile<TValue> FromStream(Stream sourceStream, int blockItemCapacity, IStreamSerializer<TValue> serializer, IEqualityHasher<TValue> equalityHasher) {
        try {
            return HashFile<TValue>.FromInitializedStream(sourceStream, serializer, equalityHasher);
        }
        catch (InvalidDataException) {
            return HashFile<TValue>.FromUninitializedStream(sourceStream, blockItemCapacity, serializer, equalityHasher);
        }
    }

    public static int GetHeaderSize() {
        
        return HashFile<TValue>.MagicHeader.Length + (3 * sizeof(int));
    }

    private void _StoreNextFreeIndex() {
        Span<byte> intBytes = stackalloc byte[sizeof(int)];
        
        BinaryPrimitives.WriteInt32LittleEndian(intBytes, this._firstFreeBlockIndex ?? -1);
        
        this._sourceStream.Seek( MagicHeader.Length + sizeof(int), SeekOrigin.Begin);
        this._sourceStream.Write(intBytes);
    }


    //* Transform block index into byte offset in stream
    private int _CalculateBlockOffset(int index) {
        var headSize = HashFile<TValue>.GetHeaderSize();
        
        var offset = headSize + (index * this._blockFixedSize);

        return offset;
    }

    //* Reads block from specified index in stream
    private HashFileBlock<TValue> _ReadBlockAt(int index) {
        // calculate real offset
        var offset = this._CalculateBlockOffset(index);
        this._sourceStream.Seek(offset, SeekOrigin.Begin);
        
        // load block
        var block = HashFileBlock<TValue>.FromBinaryStream(
            this._sourceStream,
            this._blockItemCapacity,
            this._serializer,
            this._equalityHasher
        );

        return block;
    }
    
    //* Writes block at specified index in stream
    private void _WriteBlockAt(int index, HashFileBlock<TValue> block) {
        // calculate real offset
        var offset = this._CalculateBlockOffset(index);
        this._sourceStream.Seek(offset, SeekOrigin.Begin);

        // dump block
        block.SerializeIntoStream(this._sourceStream, this._serializer);
    }
    
    //* Writes block into first free space it finds and returns its new index
    private int _WriteBlockIntoFreeSpace(HashFileBlock<TValue> block) {
        // if there are no free blocks, create raw new block at the end of stream
        if (this._firstFreeBlockIndex is null) {
            var newBlockIndex = this._blockCount;
        
            // expand stream to accomodate new block
            this._sourceStream.SetLength(this._sourceStream.Length + this._blockFixedSize);
            this._blockCount++;
        
            // write block there
            this._WriteBlockAt(newBlockIndex, block);

            return newBlockIndex;
        }

        var firstFreeIndexNotNull = (int)this._firstFreeBlockIndex;
        
        // fetch first free block and use it
        var firstFreeBlock = this._ReadBlockAt( firstFreeIndexNotNull );
        this._firstFreeBlockIndex = firstFreeBlock.GetNextFreeBlockIndex();
        firstFreeBlock.SetNextFreeBlockIndex(null);
        
        this._StoreNextFreeIndex();
        this._WriteBlockAt(firstFreeIndexNotNull, block);

        return firstFreeIndexNotNull;
    }
    
    /// <summary>
    /// Clears the hash file, removing all items and resetting the structure to its initial state.
    /// </summary>
    public void Clear() {
        HashFile<TValue>._InitializeStream(this._sourceStream, this._blockItemCapacity);
        this._blockCount = 0;
        this._firstFreeBlockIndex = null;
        
        this._root = new LeafTrieIndexNode() {
            Parent = null,
            Depth = 0,
            BlockItemCount = -1,
            BlockIndex = -1,
        };
    }
    
    /// <summary>
    /// Inserts value into the heap file
    ///
    /// AI (001): Ai helped fix bugs in this method
    /// </summary>
    /// <param name="valueToInsert">Value to be inserted</param>
    /// <returns>True if value was inserted, false if duplicate was found</returns>
    /// <exception cref="InvalidOperationException">Impossible load of newly allocated block that was full happened</exception>
    public HashFileInsertResult Insert(TValue valueToInsert) {
        var valueToInsertHash = this._equalityHasher.GetHashCode(valueToInsert);
        
        // get trie leaf for valueToInsert hash
        var valueToInsertLeaf = this._root.GetLeafFor(valueToInsertHash);

        // handle non-allocated block
        if (valueToInsertLeaf.BlockIndex == -1) {

            // create hash prefix
            var initialHashPrefix = valueToInsertHash.MakeRange(
                0, valueToInsertLeaf.Depth
            );
            
            // create new block 
            var newBlock = HashFileBlock<TValue>.MakeEmpty(
                this._blockItemCapacity, initialHashPrefix, this._equalityHasher
            );

            // insert value into it
            if (newBlock.Insert(valueToInsert) != BlockInsertResult.Success) {
                throw new InvalidOperationException("This is impossible");
            }

            // write it into the first free space and initialize its leaf to proper values
            var newBlockIndex = this._WriteBlockIntoFreeSpace(newBlock);
            valueToInsertLeaf.BlockIndex = newBlockIndex;
            valueToInsertLeaf.BlockItemCount = 1;

            return HashFileInsertResult.Success;
        }

        // handle allocated block
        var valueToInsertBlock = this._ReadBlockAt(valueToInsertLeaf.BlockIndex);
        var insertResult = valueToInsertBlock.Insert(valueToInsert);

        // if successfully inserted, write block and return true
        if (insertResult == BlockInsertResult.Success) {
            valueToInsertLeaf.BlockItemCount++;
            this._WriteBlockAt(valueToInsertLeaf.BlockIndex, valueToInsertBlock);
            return HashFileInsertResult.Success;
        }

        // if duplicate, just return false
        if (insertResult == BlockInsertResult.DuplicateItem) {
            return HashFileInsertResult.DuplicateItem;
        }

        // handle block by spliting it into two
        // first goes to space of block we split, second one goes into free space left 
        // if split still did not create space for valueToInsert, split further until it does
        var currentLeaf = valueToInsertLeaf;

        while (true) {
            // TODO: i am not 100% sure if this is correct
            // If we reach maximum depth, we are over - we can't split anymore
            if(currentLeaf.Depth >= this._equalityHasher.MaxHashLength()) {
                if (valueToInsertLeaf.Parent is null) {
                    this._root = valueToInsertLeaf;
                }
                else if (valueToInsertLeaf.Position == TrieNodePosition.OnZero) {
                    valueToInsertLeaf.Parent.Zero = valueToInsertLeaf;
                }
                else {
                    valueToInsertLeaf.Parent.One = valueToInsertLeaf;
                }

                return HashFileInsertResult.Conflict;
            }
            
            var newInternalNode = currentLeaf.Split();
            var newZeroLeaf = (LeafTrieIndexNode)newInternalNode.Zero;
            var newOneLeaf = (LeafTrieIndexNode)newInternalNode.One;
            var currentDepth = newInternalNode.Depth;

            // handle case where currentLeaf was root
            if (currentLeaf.Parent is null) {
                this._root = newInternalNode;
            }

            // construct new potential prefixes
            var zeroBlockPrefix = valueToInsertHash
                .MakeRange(0, currentDepth)
                .MakeAppend(false);

            var oneBlockPrefix = valueToInsertHash
                .MakeRange(0, currentDepth)
                .MakeAppend(true);
            
            // construct new potential blocks (one for 0 bit, other for 1 bit)
            var zeroBlock = HashFileBlock<TValue>.MakeEmpty(this._blockItemCapacity, zeroBlockPrefix, this._equalityHasher);
            var oneBlock = HashFileBlock<TValue>.MakeEmpty(this._blockItemCapacity, oneBlockPrefix, this._equalityHasher);

            // insert all items from existing block into new blocks
            for (int index = 0; index < valueToInsertBlock.GetItemCount(); ++index) {
                var currentItem = valueToInsertBlock.GetItems()[index]!;
                var currentItemHash = this._equalityHasher.GetHashCode(currentItem);
                
                // true = 1; false = 0
                var targetBlock = currentItemHash[currentDepth] ? oneBlock : zeroBlock;
                targetBlock.Insert(currentItem);
            }

            // try to insert the value we want to insert from the start
            var isOne = valueToInsertHash[currentDepth];
            var valueToInsertTargetBlock = isOne ? oneBlock : zeroBlock;
            var valueToInsertTargetLeaf = isOne ? newOneLeaf : newZeroLeaf;
            insertResult = valueToInsertTargetBlock.Insert(valueToInsert);

            switch (insertResult) {
                
                // if success, just write blocks into the memory and save
                case BlockInsertResult.Success: {
                    // put "zero" block into the place of original block that was split
                    this._WriteBlockAt(valueToInsertLeaf.BlockIndex, zeroBlock);
                    newZeroLeaf.BlockIndex = valueToInsertLeaf.BlockIndex;
                    newZeroLeaf.BlockItemCount = zeroBlock.GetItemCount();

                    // put "one" block into first free space we find
                    var oneBlockIndex = this._WriteBlockIntoFreeSpace(oneBlock);
                    newOneLeaf.BlockIndex = oneBlockIndex;
                    newOneLeaf.BlockItemCount = oneBlock.GetItemCount();
                
                    return HashFileInsertResult.Success;
                }
                
                // if duplicate, what
                case BlockInsertResult.DuplicateItem: {
                    throw new InvalidOperationException("This is impossible");
                }
                
                
                // if full block, split it further
                case BlockInsertResult.FullBlock: {
                    currentLeaf = valueToInsertTargetLeaf;
                    continue;
                }
                
                default: {
                    throw new InvalidOperationException($"Enum value {insertResult} is not supported");
                }
            }
        }
        
    }

    public bool Update(TValue valueToUpdate, TValue newVersion) {
        if (this._equalityHasher.AreEqual(valueToUpdate, newVersion) == false) {
            throw new ArgumentException($"The value {valueToUpdate} is not equal to the newer version {newVersion}");
        }
        
        var hash = this._equalityHasher.GetHashCode(valueToUpdate);

        // get trie leaf
        var leaf = this._root.GetLeafFor(hash);
        if (leaf.BlockItemCount < 1) {
            return false;
        }

        var block = this._ReadBlockAt(leaf.BlockIndex);

        var wasUpdated = block.Update(valueToUpdate, newVersion);
        if (wasUpdated) {
            this._WriteBlockAt(leaf.BlockIndex, block);
        }

        return wasUpdated;
    }

    
    public bool Remove(TValue valueToRemove) {
        var valueToRemoveHash = this._equalityHasher.GetHashCode(valueToRemove);
        
        var valueToRemoveLeaf = this._root.GetLeafFor(valueToRemoveHash);
        if (valueToRemoveLeaf.BlockItemCount < 1) {
            return false;
        }

        var valueToRemoveBlockIndex = valueToRemoveLeaf.BlockIndex;
        
        var block = this._ReadBlockAt(valueToRemoveBlockIndex);

        var removeResult = block.Remove(valueToRemove);
        if (removeResult == false) {
            return false;
        }
        
        // if block is not empty yet, we are done
        if (block.IsEmpty() == false) {
            this._WriteBlockAt(valueToRemoveBlockIndex, block);
            return true;
        }
        
        // set leaf as "deallocated"
        valueToRemoveLeaf.BlockIndex = -1;
        valueToRemoveLeaf.BlockItemCount = -1;

             
        // if this is last block, just shrink stream
        if (valueToRemoveBlockIndex + 1 == this._blockCount) {
            this._sourceStream.SetLength(
                this._sourceStream.Length - this._blockFixedSize    
            );
            this._blockCount--;
            return true;
        }
        
        // if there isn't any other free block, set this one as "first"
        if (this._firstFreeBlockIndex is null) {
            this._firstFreeBlockIndex = valueToRemoveBlockIndex;
            this._StoreNextFreeIndex();
            this._WriteBlockAt(valueToRemoveBlockIndex, block);
            return true;
        }
        
        // if there is already free block index, BUT this one is before it, replace it
        if (this._firstFreeBlockIndex > valueToRemoveBlockIndex) {
            var oldFirst = (int)this._firstFreeBlockIndex!;
            this._firstFreeBlockIndex = valueToRemoveBlockIndex;
            this._StoreNextFreeIndex();
            
            block.SetNextFreeBlockIndex(oldFirst);
            this._WriteBlockAt(valueToRemoveBlockIndex, block);

            return true;
        }
        
        // if there are free blocks that preceed this one, iterate until we find end
        var currFreeIndex = (int)this._firstFreeBlockIndex;
        
        while (true) {
            var currentFreeBlock = this._ReadBlockAt(currFreeIndex);
            var nextFreeIndex = currentFreeBlock.GetNextFreeBlockIndex();
            
            
            if (nextFreeIndex is null || nextFreeIndex > valueToRemoveBlockIndex) {
                block.SetNextFreeBlockIndex(nextFreeIndex);
                currentFreeBlock.SetNextFreeBlockIndex(valueToRemoveBlockIndex);

                
                this._WriteBlockAt(currFreeIndex, currentFreeBlock);
                this._WriteBlockAt(valueToRemoveBlockIndex, block);

                return true;
            }

            currFreeIndex = (int)nextFreeIndex;
        }
    }

    public bool TryFind(TValue valueToFind, out TValue? result) {
        var hash = this._equalityHasher.GetHashCode(valueToFind);

        // get trie leaf
        var leaf = this._root.GetLeafFor(hash);
        if (leaf.BlockItemCount < 1) {
            result = default;
            return false;
        }

        var block = this._ReadBlockAt(leaf.BlockIndex);
        
        // find item there
        return block.TryFind(valueToFind, out result);
    }

    public IEnumerable<TValue> FindAll(TValue valueToFind, Predicate<TValue> predicate) {
        var hash = this._equalityHasher.GetHashCode(valueToFind);

        // get trie leaf
        var leaf = this._root.GetLeafFor(hash);
        if (leaf.BlockItemCount < 1) {
            yield break;
        }

        var block = this._ReadBlockAt(leaf.BlockIndex);
        
        // find item there
        foreach (var item in block.FindBy(predicate)) {
            yield return item;
        }
    }

    public void PrintInto(Action<String> writeLine) {
        writeLine($"---------------------------------------");
        writeLine($"== HashFile at {this._sourceStream} ==");
        
        Span<byte> intBuffer = new byte[sizeof(int)];
        this._sourceStream.Seek(0, SeekOrigin.Begin);
        this._sourceStream.ReadExactly(intBuffer);
        var nextFree = BinaryPrimitives.ReadInt32LittleEndian(intBuffer);

        writeLine($"First Free Index: {nextFree}");
        writeLine("");
        writeLine("BLOCKS:");
        for (int blockIndex = 0; blockIndex < this._blockCount; ++blockIndex) {
            writeLine("---------------");
            writeLine($"= BLOCK {blockIndex:D4}# =");
            
            var block = this._ReadBlockAt(blockIndex);
            block.PrintInto(writeLine);

            writeLine("");
        }

    }

    public IEnumerable<String> EnumerateBlockStringInfo() {
        for (var index = 0; index < this._blockCount; ++index) {
            var currentBlock = this._ReadBlockAt(index);
            
            var blockResult = $"[{index:D8}] \n{currentBlock.ToString()}";
            
            
            yield return blockResult;
        }
    }
    
    public void ForEachItem(Action<TValue> action) {
        for (var index = 0; index < this._blockCount; ++index) {
            var currentBlock = this._ReadBlockAt(index);
            
            for (var itemIndex = 0; itemIndex < currentBlock.GetItemCount(); ++itemIndex) {
                var currentItem = currentBlock.GetItems()[itemIndex]!;
                action(currentItem);
            }
        }
    }
    
    
    //* AI (002): AI generated this method
    public bool Debug_IsTrieValid() {
        bool IsValidNode(TrieIndexNode node, BitArray prefix) {
            if (node.Depth != prefix.Length) {
                return false;
            }

            if (node is LeafTrieIndexNode leaf) {
                // if leaf doesn't have allocated block - nothing to check, return success
                if (leaf.BlockIndex == -1) {
                    return true;
                }

                // if block index is outside valid range, return failure
                if (leaf.BlockIndex < 0 || leaf.BlockIndex >= this._blockCount) {
                    return false;
                }

                // read block prefix from block
                var blockPrefix = this._ReadBlockAt(leaf.BlockIndex).GetHashPrefix();
                
                // is block prefix lenght different from requrie one? Failure
                if (blockPrefix.Length != prefix.Length) {
                    return false;
                }

                // check if all bites are correct
                for (var index = 0; index < prefix.Length; ++index) {
                    if (blockPrefix[index] != prefix[index]) {
                        return false;
                    }
                }

                // if everything passed, congrats
                return true;
            }

            if (node is not InternalTrieIndexNode internalNode) {
                return false;
            }

            var zeroBranchFine = IsValidNode(internalNode.Zero, prefix.MakeAppend(false));
            var oneBranchFine = IsValidNode(internalNode.One, prefix.MakeAppend(true));
            
            return zeroBranchFine && oneBranchFine;
        }

        return IsValidNode(this._root, new BitArray(0));
    }

    public bool Debug_IsFreeIndexValid() {
        var currentFreeIndex = int.MaxValue;
        if (this._firstFreeBlockIndex is int firstFreeBlockIndex) {
            if (firstFreeBlockIndex < 0 || firstFreeBlockIndex >= this._blockCount) {
                return false;
            }

            currentFreeIndex = firstFreeBlockIndex;
        }
        
        
        for (var index = 0; index < this._blockCount; ++index) {
            var currentBlock = this._ReadBlockAt(index);

            if (currentFreeIndex != index) {
                if (currentBlock.IsEmpty()) {
                    return false;
                }

                continue;
            }
           

            if (currentBlock.IsEmpty() == false) {
                return false;
            }

            var nextFreeIndex = int.MaxValue;
            if (currentBlock.GetNextFreeBlockIndex() is int nextFreeActualInt) {
                if (nextFreeActualInt < 0 || nextFreeActualInt >= this._blockCount) {
                    return false;
                }
                
                nextFreeIndex = nextFreeActualInt;
            }
            
            
            if (currentFreeIndex >= nextFreeIndex) {
                return false;
            }

            currentFreeIndex = nextFreeIndex;
        }


        return true;
    }
    
    
    /// <summary>
    /// Loads values from CSV file and inserts them into the hashfile.
    /// </summary>
    /// <param name="fileName">Path to the CSV file</param>
    /// <param name="fromCsvString">Function to convert CSV line into TValue</param>
    public void LoadCsv(string fileName, Func<string, TValue> fromCsvString) {
        this.Clear();
        
        using (var reader = new StreamReader(fileName)) {
			
            string? line;
            while((line = reader.ReadLine()) is not null) {
                if (string.IsNullOrWhiteSpace(line)) {
                    continue;
                }
				
                this.Insert(fromCsvString(line));
            }
        }
    }

    /// <summary>
    /// Saves all values from the hashfile to a CSV file.
    /// </summary>
    /// <param name="fileName">Path to the CSV file</param>
    /// <param name="toCsvString">Function to convert TValue into CSV line</param>
    public void DumpCsv(string fileName, Func<TValue, string> toCsvString) {
        if (this._blockCount == 0) {
            return;
        }
        
        using (var writer = new StreamWriter(fileName)) {


            // iterate over all blocks and dump their items into CSV file
            for (var index = 0; index < this._blockCount; ++index) {
                var currentBlock = this._ReadBlockAt(index);

                // dodge empty blocks
                if (currentBlock.IsEmpty()) {
                    continue;
                }
                
                // write all items from non-empty blocks into CSV
                for(var itemIndex = 0; itemIndex < currentBlock.GetItemCount(); ++itemIndex) {
                    var currentItem = currentBlock.GetItems()[itemIndex]!;
                    
                    writer.WriteLine(toCsvString(currentItem));
                }



            }


        }
    }
}