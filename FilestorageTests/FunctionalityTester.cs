using System.Reflection;
using Filestorage;

namespace FilestorageTests;

public class FunctionalityTester {
    
    public struct OperationRatios {

        private readonly double _insertsChance;
        private readonly double _removeChance;
        private readonly double _findChance;



        public OperationRatios(double insertsChance, double removeChance, double findChance) {
            var sum = insertsChance + findChance + removeChance;
            if (Math.Abs(sum - 1.0) > 0.01) {
                throw new ArgumentException("Chances must sum to roughly 1.0.");
            }

            this._insertsChance = insertsChance;
            this._removeChance = removeChance;
            this._findChance = findChance;
        }

        public (double chance, Action operation)[] MakeWeights(
            Action checkInsert, Action checkRemove, Action checkFind
        ) {
            return [
                (this._insertsChance, checkInsert),
                (this._removeChance, checkRemove),
                (this._findChance, checkFind),
            ];
        }
    }

    private readonly string _name;
    private readonly Random _masterRandom;
    private Random _valueRandom;
    private readonly HashFile<TestValue> _hashFile;
    private readonly List<TestValue> _insertedValues;
    
    private int _idCounter;
    private Dictionary<string, int> _counters;
    private int _mainCounter;
    
    private void _CheckInsert() {
        this._counters["Insert"]++;

        var newTestValue = new TestValue(
            this._idCounter++,
            this._valueRandom.Next(),
            0
        );
        
        if (this._hashFile.Insert(newTestValue) != HashFileInsertResult.Success) {
            
            throw new InvalidDataException($"[{this._mainCounter}] {this._name} Insert Failed for data {newTestValue}");
        }
        
        this._insertedValues.Add(newTestValue);
    }

    private void _CheckRemove() {
        if (this._insertedValues.Count < 1) {
            this._CheckInsert();
            return;
        }
                
        this._counters["Remove"]++;
        
        var valueToRemoveIndex = this._valueRandom.Next(this._insertedValues.Count);
        var valueToRemove = this._insertedValues[valueToRemoveIndex];

        var wasRemoved = this._hashFile.Remove(valueToRemove);
        if (wasRemoved == false) {
            throw new InvalidDataException($"[{this._mainCounter}] {this._name} Remove failed => Data {valueToRemove} was not removed");
        }
        
        this._insertedValues.RemoveAt(valueToRemoveIndex);
    }

    private void _CheckFind() {
        if (this._insertedValues.Count < 1) {
            this._CheckInsert();
            return;
        }
        
        this._counters["Find"]++;

        // first check valid find
        var valueToFindIndex = this._valueRandom.Next(this._insertedValues.Count);
        var valueToFind = this._insertedValues[valueToFindIndex];

        var wasFound = this._hashFile.TryFind(valueToFind, out TestValue? result);
        if (!wasFound) {
            throw new InvalidDataException(
                $"[{this._mainCounter}] {this._name} Find failed => Data {valueToFind} was not found"
            );

        }

        if (result is null) {
            throw new InvalidDataException(
                $"[{this._mainCounter}] {this._name} Find failed => Data {valueToFind} was not found despite status saying otherwise."
            );

        }


        if (result.GetIdentifier() != valueToFind.GetIdentifier()) {
            throw new InvalidDataException(
                $"[{this._mainCounter}] {this._name} Find failed => Data {valueToFind} was not found, data {result} was found instead."
            );

        }

        
        // then check invalid find
        var invalidValueToFind = new TestValue(
            valueToFind.GetIdentifier(),
            valueToFind.GetPayload(),
            1
        );
        
        wasFound = this._hashFile.TryFind(invalidValueToFind, out var _);
        if (wasFound) {
            throw new InvalidDataException(
                $"[{this._mainCounter}] {this._name} Find failed => Invalid Data {invalidValueToFind} was found"
            );
        }



    }
    
    
     public void Run(int iterationCount, OperationRatios operationRatios) {
        // initialize random generators
        this._valueRandom = new Random(this._masterRandom.Next());
        
        // initialize counters
        this._counters = new() {
            ["Insert"] = 0,
            ["Find"] = 0,
            ["Remove"] = 0,
        };
        
        Console.WriteLine("");
        
        var weights = operationRatios.MakeWeights(
            checkInsert: this._CheckInsert,
            checkRemove: this._CheckRemove,
            checkFind: this._CheckFind
        );
        
        var actionRandom = new Random(this._masterRandom.Next());

        for (var counter = 0; counter < iterationCount; ++counter) {
            this._mainCounter = counter;
            
            
            var chance = actionRandom.NextDouble();

            if (counter % 20 == 0) {
                if (this._hashFile.Debug_IsTrieValid() == false) {
                    throw new InvalidDataException($"[{this._mainCounter}] {this._name} Validity failed => Validation of trie tree of hashfile failed");
                }
                
                if (this._hashFile.Debug_IsFreeIndexValid() == false) {
                    throw new InvalidDataException($"[{this._mainCounter}] {this._name} Validity failed => Index of free blocks is no valid");
                }
            }
            
            if (counter % (iterationCount / 100) == 0) {
                Console.WriteLine($"Iteration: {counter}");
            }

            double cummulativeChance = 0.0;
            
            foreach (var weight in weights) {
                cummulativeChance += weight.chance;
                
                if (chance < cummulativeChance) {
                    weight.operation();
                    break;
                }

                
            }

        }
        Console.WriteLine($"Iteration: {iterationCount}");

        
        Console.WriteLine();
        Console.WriteLine("== TEST DONE ==");
        Console.WriteLine($"> Name: {this._name}");
        foreach (var keyValue in this._counters) {
            Console.WriteLine($"> {keyValue.Key}: {keyValue.Value}");
        }
        Console.WriteLine("===============");
        Console.WriteLine();
    }
    

    public FunctionalityTester(String name, HashFile<TestValue> testedHashFile, Random masterRandom, List<TestValue>? insertedValues = null) {
        this._name = name;
        this._masterRandom = masterRandom;
        this._hashFile = testedHashFile;

        this._insertedValues = insertedValues ?? new();
        this._idCounter = 0;
    }
    
}