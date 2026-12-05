namespace day05;

public class EvaluateOperationTask : EvaluateOperationTaskBase
{
    public override bool Execute()
    {
        Operation[] operations = ParseOperations();

        // 1. Start at 0
        // 2. Keep track of all seen values. Start with 0
        // 3. For each operation, evaluate all in tracked values
        // 4. Apply each operation three times
        var seenValues = CreateSeenValues();
        
        for (int i = 0; i < 3; i++)
        {
            foreach (var value in seenValues.ToArray())
            {
                foreach (var operation in operations)
                {
                    int newValue = EvaluateOperation(operation, value);
                    seenValues.Add(newValue);
                }
            }
        }
        
        LogDistinctSum(seenValues);

        return !Log.HasLoggedErrors;
    }
}
