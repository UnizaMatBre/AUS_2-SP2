using System.Buffers.Binary;
using System.Collections;
using Filestorage;

namespace FilestorageTests;

public class TestValue
{

    private readonly int _identifier;
    private readonly int _payload;
    private readonly int _type;

    private readonly BitArray _hash;

    public TestValue(int identifier, int payload, int type) {
        this._identifier = identifier;
        this._payload = payload;
        this._type = type;
        
        var hash = new HashCode();
        hash.Add(this._identifier);
        hash.Add(this._payload);
        hash.Add(this._type);

        int hashInt = hash.ToHashCode();

        this._hash = new BitArray(BitConverter.GetBytes(hashInt));
    }

    public int GetIdentifier() => this._identifier;

    public int GetPayload() => this._payload;

    public override string ToString()
    {
        return $"[{this._identifier}; {this._payload}]";
    }

    public class TestValueSerializer : IStreamSerializer<TestValue> {
        
        public int ByteSize() => sizeof(int) * 3;

        public TestValue Deserialize(Stream source) {
            Span<byte> intBuffer = stackalloc byte[sizeof(int)];
            
            source.ReadExactly(intBuffer);
            int identifier = BinaryPrimitives.ReadInt32LittleEndian(intBuffer);
            
            source.ReadExactly(intBuffer);
            int payload = BinaryPrimitives.ReadInt32LittleEndian(intBuffer);

            source.ReadExactly(intBuffer);
            int type = BinaryPrimitives.ReadInt32LittleEndian(intBuffer);
            
            return new(identifier, payload, type);
        }

        public void Serialize(TestValue value, Stream destination) {
            Span<byte> intBuffer = stackalloc byte[sizeof(int)];

            BinaryPrimitives.WriteInt32LittleEndian(intBuffer, value._identifier);
            destination.Write(intBuffer);
            
            BinaryPrimitives.WriteInt32LittleEndian(intBuffer, value._payload);
            destination.Write(intBuffer);
            
            BinaryPrimitives.WriteInt32LittleEndian(intBuffer, value._type);
            destination.Write(intBuffer);
        }
    }

    public class TestValueEqualityHasher : IEqualityHasher<TestValue> {
        
        public int MaxHashLength() => sizeof(int) * 8; // 32 bits

        public BitArray GetHashCode(TestValue value) {

            return value._hash;
        }

        public bool AreEqual(TestValue a, TestValue b) {

            return a._identifier == b._identifier && a._payload == b._payload && a._type == b._type;
        }
    }
    
}