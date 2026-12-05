namespace day05;

public class UnlimitedEvaluateOperationTask : EvaluateOperationTaskBase
{
    public override bool Execute()
    {
        Operation[] operations = ParseOperations();
    
        // 1. Start at 0
        // 2. Keep track of all seen values. Start with 0
        // 3. For each operation, evaluate all in tracked values
        // 4. Apply each operation three times
        var seenValues = CreateSeenValues();
        
        bool changedOne = true;
        while (changedOne)
        {
            changedOne = false;
            foreach (var value in seenValues.ToArray())
            {
                foreach (var operation in operations)
                {
                    int newValue = EvaluateOperation(operation, value);
                    
                    if (!IsAtMostFourDigits(newValue))
                    {
                        continue;
                    }

                    if (seenValues.Add(newValue))
                    {
                        changedOne = true;
                    }
                }
            }
        }
        
        LogDistinctSum(seenValues);

        return !Log.HasLoggedErrors;
    }

    private static bool IsAtMostFourDigits(int value)
    {
        return value >= 0 && value <= 9999;
    }
}
