using Filestorage;

namespace FilestorageTests;

class Program
{
    static void Main(string[] args) {
        
        
        int iterationCount = 10_000;

        var insertedValues = new List<TestValue>();
            
        using (var filestream = new FileStream("hashfile.bin", FileMode.Create)) {
            var testHashFile = HashFile<TestValue>.FromUninitializedStream(
                filestream, 6, new TestValue.TestValueSerializer(), new TestValue.TestValueEqualityHasher()
            );
            
            (new FunctionalityTester("Hash File", testHashFile, new Random(1234), insertedValues))
                .Run(iterationCount, new FunctionalityTester.OperationRatios(0.3, 0.2, 0.5));
        }

        using (var filestream = new FileStream("hashfile.bin", FileMode.Open)) {
            var testHashFile = HashFile<TestValue>.FromHashFileStream(
                filestream, new TestValue.TestValueSerializer(), new TestValue.TestValueEqualityHasher()
            );
            
            (new FunctionalityTester("Hash File", testHashFile, new Random(1234), insertedValues))
                .Run(iterationCount, new FunctionalityTester.OperationRatios(0.0, 0.0, 1.0));
            
        }



    }
}