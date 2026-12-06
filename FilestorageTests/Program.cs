using System.Diagnostics;
using Filestorage;

namespace FilestorageTests;

class Program
{
    static void CheckOverflow() {
        using (var filestream = new FileStream("hashfile.bin", FileMode.Create)) {
            var testHashFile = HashFile<TestValue>.FromUninitializedStream(
                filestream, 2, new TestValue.TestValueSerializer(), new TestValue.TestValueEqualityHasher()
            );
            
            Debug.Assert(
                testHashFile.Insert(new TestValue(0, 0,0)) == HashFileInsertResult.Success
            );
            Debug.Assert(
                testHashFile.Insert(new TestValue(1, 0,0)) == HashFileInsertResult.Success
            );
            Debug.Assert(
                testHashFile.Insert(new TestValue(2, 0,0)) == HashFileInsertResult.Conflict
            );
            Debug.Assert(
                testHashFile.Insert(new TestValue(3, 1,0)) == HashFileInsertResult.Success
            );

            
        }

    }

    static void CheckFunctionality() {
        var masterRandom = new Random(1234);
        
        int iterationCount = 10_000;

        var insertedValues = new List<TestValue>();
            
        using (var filestream = new FileStream("hashfile.bin", FileMode.Create)) {
            var testHashFile = HashFile<TestValue>.FromUninitializedStream(
                filestream, 6, new TestValue.TestValueSerializer(), new TestValue.TestValueEqualityHasher()
            );
            
            (new FunctionalityTester("Hash File", testHashFile, masterRandom, insertedValues))
                .Run(iterationCount, new FunctionalityTester.OperationRatios(0.3, 0.2, 0.5));
        }

        using (var filestream = new FileStream("hashfile.bin", FileMode.Open)) {
            var testHashFile = HashFile<TestValue>.FromInitializedStream(
                filestream, new TestValue.TestValueSerializer(), new TestValue.TestValueEqualityHasher()
            );
            
            (new FunctionalityTester("Hash File", testHashFile, masterRandom, insertedValues))
                .Run(iterationCount, new FunctionalityTester.OperationRatios(0.0, 0.0, 1.0));
            
        }

    }
    
    static void Main(string[] args) {

        CheckOverflow();
        CheckFunctionality();
    }
}