using System;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day05;

public abstract class EvaluateOperationTaskBase : Microsoft.Build.Utilities.Task
{
    [Required]
    public ITaskItem[] Operations { get; set; } = null!;

    protected Operation[] ParseOperations()
    {
        return Operations.Select(op => TryParseOperation(op, out Operation? parsedOp) && parsedOp.HasValue ? parsedOp.Value : throw new InvalidOperationException($"Invalid operation: {op.ItemSpec}")).ToArray();
    }

    protected static HashSet<int> CreateSeenValues()
    {
        return [0];
    }

    protected static int EvaluateOperation(Operation operation, int value)
    {
        return operation switch
        {
            Octal => Convert.ToInt32(Convert.ToString(value, 8)),
            Backspace => ApplyBackspace(value),
            Replace(var oldValue, var newValue) => ApplyReplace(value, oldValue, newValue),
            Multiply(var multiplier) => value * multiplier,
            Divide(var divisor) => value / divisor,
            Append(var appendValue) => int.Parse(value.ToString() + appendValue),
        };
    }

    protected void LogDistinctSum(HashSet<int> seenValues)
    {
        int distinctSum = seenValues.Distinct().Sum();
        Log.LogMessage(MessageImportance.High, $"Sum of distinct seen values: {distinctSum}");
    }

    private static int ApplyBackspace(int value)
    {
        string valueStr = value.ToString();
        if (valueStr.Length <= 1)
        {
            return 0;
        }
        return int.Parse(valueStr[..^1]);
    }

    private static int ApplyReplace(int value, int oldValue, int newValue)
    {
        string replaced = value.ToString().Replace(oldValue.ToString(), newValue.ToString());
        return int.Parse(replaced);
    }

    private bool TryParseOperation(ITaskItem operation, out Operation? op)
    {
        string opString = operation.ItemSpec;

        if (!opString.StartsWith('[') || !opString.EndsWith(']'))
        {
            Log.LogError($"Invalid operation format: {operation}");
            op = default;
            return false;
        }

        opString = opString[1..^1];

        if (opString == "bksp")
        {
            op = new Backspace();
            return true;
        }
        if (opString == "oct")
        {
            op = new Octal();
            return true;
        }
        if (opString.StartsWith('*'))
        {
            if (int.TryParse(opString[1..], out int multiplier))
            {
                op = new Multiply(multiplier);
                return true;
            }
        }
        if (opString.StartsWith('/'))
        {
            if (int.TryParse(opString[1..], out int divisor))
            {
                op = new Divide(divisor);
                return true;
            }
        }
        if (opString.Contains("->"))
        {
            string[] parts = opString.Split("->");
            if (parts.Length == 2 && int.TryParse(parts[0], out int oldValue) && int.TryParse(parts[1], out int newValue))
            {
                op = new Replace(oldValue, newValue);
                return true;
            }
        }
        if (int.TryParse(opString, out int appendValue))
        {
            op = new Append(appendValue);
            return true;
        }

        op = default;
        return false;
    }

    protected readonly union Operation(
        Append,
        Backspace,
        Replace,
        Multiply,
        Divide,
        Octal
    );

    protected record struct Append(int Value);
    protected record struct Backspace();
    protected record struct Replace(int OldValue, int NewValue);
    protected record struct Multiply(int Multiplier);
    protected record struct Divide(int Divisor);
    protected record struct Octal();
}
