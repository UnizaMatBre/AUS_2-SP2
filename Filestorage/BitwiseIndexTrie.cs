using System.Collections;

namespace CollectionsTests;

public enum TrieNodePosition {
    OnZero, OnOne, InRoot
    
}

public abstract class TrieIndexNode {

    public TrieNodePosition Position { get; init; } = TrieNodePosition.InRoot;
    public InternalTrieIndexNode? Parent { get; set; } = null;
    public int Depth { get; init; }

    public bool IsLeaf() {

        return this is LeafTrieIndexNode;
    }

    public LeafTrieIndexNode GetLeafFor(BitArray bitArray) {
        var current = this;
        
        foreach (bool isOne in bitArray) {
            if (current.IsLeaf()) {
                return (LeafTrieIndexNode)current;
            }

            var internalCurrent = (InternalTrieIndexNode)current;

            current = isOne ? internalCurrent.One : internalCurrent.Zero;
        }

        throw new InvalidOperationException("This should never happen");
    }
}

public sealed class InternalTrieIndexNode : TrieIndexNode {
    public TrieIndexNode Zero { get; set; }
    public TrieIndexNode One { get; set; }

    public TrieIndexNode GetChild(bool isOne) {
        
        return isOne ? this.One : this.Zero;
    }
}

public sealed class LeafTrieIndexNode : TrieIndexNode {
    public int BlockItemCount { get; set; }
    public int BlockIndex { get; set; }

    /// <summary>
    /// Promotes this leaf to internal node by creating two leaf node childs
    /// </summary>
    /// <returns>Internal node to be put in place of this leaf</returns>
    public InternalTrieIndexNode Split() {
        // create all needed node
        var zeroLeaf = new LeafTrieIndexNode() {
            Position = TrieNodePosition.OnZero,
            Depth = this.Depth + 1,
            BlockIndex = -1,
            BlockItemCount = -1
        };
        
        var oneLeaf = new LeafTrieIndexNode() {
            Position = TrieNodePosition.OnOne,
            Depth = this.Depth + 1,
            BlockIndex = -1,
            BlockItemCount = -1
        };

        var promotedLeaf = new InternalTrieIndexNode() {
            Position = this.Position,
            Depth = this.Depth,
            Parent = this.Parent,
            Zero = zeroLeaf,
            One = oneLeaf
        };

        // link leafs to new internal node
        oneLeaf.Parent = promotedLeaf;
        zeroLeaf.Parent = promotedLeaf;

        // replaces 'this' with promoted leaf node in parent
        if (this.Parent is not null) {
            var parent = this.Parent;
            
            if (parent.Zero == this) {
                parent.Zero = promotedLeaf;
            }
            else {
                parent.One = promotedLeaf;
            }
        }
        else {
            promotedLeaf.Parent = null;
        }

        
        
        return promotedLeaf;
    }
}