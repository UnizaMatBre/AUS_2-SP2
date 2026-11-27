using Filestorage;

namespace FilestorageTests;

class Program
{
    static void Main(string[] args) {
        
        int iterationCount = 10_000;
        var ratios = new FunctionalityTester.OperationRatios(
            0.3, 0.7
        );
        
        using (var filestream = new FileStream("hashfile.bin", FileMode.Create)) {
            var testHashFile = HashFile<TestValue>.FromUninitializedStream(
                filestream, 6, new TestValue.TestValueSerializer(), new TestValue.TestValueEqualityHasher()
            );

             
            (new FunctionalityTester("Hash File", testHashFile, new Random(1234)))
                .Run(iterationCount, ratios);

            //testHashFile.PrintInto(Console.WriteLine);
            
        }
        
    }
}