using System;
using System.IO;
using System.Text;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day11;

public class IterativeAccumulatorTask : Microsoft.Build.Utilities.Task
{
    [Required]
    public string InputFile { get; set; } = string.Empty;

    [Required]
    public long InitialAccumulator { get; set; } = 2026;

    public override bool Execute()
    {
        if (!File.Exists(InputFile))
        {
            Log.LogError($"Input file '{InputFile}' does not exist.");
            return false;
        }

        string[] inputInstructions = File.ReadAllLines(InputFile);
        Instruction[] instructions = ParseInstructions(inputInstructions);

        // We have the routine to evaluate accumulator
        // Now we need to find how many inputs will lead to 2026
        // We can't brute force all possible inputs
        // We go from bottom, up
        // Test input
        // 01. acc = acc + 48 if acc < 460
        // 02. acc = 1538 - acc
        // 03. acc = 2109 - acc if acc > 1055
        // 04. acc = acc + 513
        // 05. acc = acc + -8 if acc > 1554
        // 06. acc = 3937 - acc
        // 07. acc = 4773 - acc if acc > 2385
        // 08. acc = acc + 1 if acc > 2380
        // 09. acc = 4765 - acc if acc < 2382
        // 10. acc = acc + -1 if acc < 2384
        // 11. acc = 4769 - acc if acc < 2385
        // 12. acc = acc + -359
        // Bottom-up trace for one valid test input, 412:
        // 12. 2026 = acc - 359, so acc entering step 12 was 2385.
        // 11. acc = 4769 - acc if acc < 2385. Keeping 2385 skips the
        //     instruction because 2385 < 2385 is false, so acc was 2385.
        // 10. acc = acc - 1 if acc < 2384. Keeping 2385 skips the
        //     instruction because 2385 < 2384 is false, so acc was 2385.
        // 09. acc = 4765 - acc if acc < 2382. With acc = 2380, the condition
        //     is true and 4765 - 2380 = 2385, so acc was 2380.
        // 08. acc = acc + 1 if acc > 2380. Keeping 2380 skips the instruction
        //     because 2380 > 2380 is false, so acc was 2380.
        // 07. acc = 4773 - acc if acc > 2385. With acc = 2393, the condition
        //     is true and 4773 - 2393 = 2380, so acc was 2393.
        // 06. acc = 3937 - acc, so 3937 - 2393 = 1544, and acc was 1544.
        // 05. acc = acc - 8 if acc > 1554. Keeping 1544 skips the instruction
        //     because 1544 > 1554 is false, so acc was 1544.
        // 04. acc = acc + 513, so 1544 - 513 = 1031, and acc was 1031.
        // 03. acc = 2109 - acc if acc > 1055. With acc = 1078, the condition
        //     is true and 2109 - 1078 = 1031, so acc was 1078.
        // 02. acc = 1538 - acc, so 1538 - 1078 = 460, and acc was 460.
        // 01. acc = acc + 48 if acc < 460. With acc = 412, the condition is
        //     true and 412 + 48 = 460, so one valid input is 412.
        // The neighboring value 413 is not valid: step 1 produces 461, and
        // the forward trace ultimately produces 2029, not 2026.
        // At every step, we consider the possible accumulator values 
        // that could lead to the desired final accumulator, 
        // working backwards through the instructions. Conditional 
        // instructions add 2 new possible accumulator values for each output interval.
        // From the graph plotting and test input, there will be contiguous regions
        // that we can merge.

        IntegerInterval[] possibleInputs =
            ReverseInstructions(
                instructions,
                [new IntegerInterval(InitialAccumulator, InitialAccumulator)]);

        long inputCount = 0;
        foreach (IntegerInterval interval in possibleInputs)
        {
            inputCount = checked(inputCount + interval.End - interval.Start + 1);
        }

        Log.LogMessage(
            MessageImportance.High,
            $"Initial accumulator values producing {InitialAccumulator}: {inputCount}");

        return true;
    }

    private static IntegerInterval[] ReverseInstructions(
        Instruction[] instructions,
        IntegerInterval[] initialOutputs)
    {
        IntegerInterval[] possibleOutputs = initialOutputs;

        for (int i = instructions.Length - 1; i >= 0;)
        {
            Instruction instruction = instructions[i];
            Instruction? condition = i > 0 ? instructions[i - 1] : null;
            bool hasCondition = condition is LessThan or GreaterThan;

            IntegerInterval[] nextOutputs = [];

            if (instruction is Add add)
            {
                if (hasCondition)
                {
                    nextOutputs = ReverseConditionalAdd(possibleOutputs, add.Value, condition);
                    i -= 2;
                }
                else
                {
                    nextOutputs = ReverseAdd(possibleOutputs, add.Value);
                    i--;
                }
            }
            else if (instruction is Subtract subtract)
            {
                if (hasCondition)
                {
                    nextOutputs = ReverseConditionalSubtract(possibleOutputs, subtract.Value, condition);
                    i -= 2;
                }
                else
                {
                    nextOutputs = ReverseSubtract(possibleOutputs, subtract.Value);
                    i--;
                }
            }
            else
            {
                i--;
            }

            possibleOutputs = MergeIntervals(nextOutputs);
        }

        return possibleOutputs;
    }

    private static IntegerInterval[] ReverseAdd(
        IntegerInterval[] outputs,
        long value)
    {
        List<IntegerInterval> inputs = [];
        foreach (IntegerInterval output in outputs)
        {
            inputs.Add(new IntegerInterval(output.Start - value, output.End - value));
        }
        return [.. inputs];
    }

    private static IntegerInterval[] ReverseSubtract(
        IntegerInterval[] outputs,
        long value)
    {
        List<IntegerInterval> inputs = [];
        foreach (IntegerInterval output in outputs)
        {
            inputs.Add(new IntegerInterval(value - output.End, value - output.Start));
        }
        return [.. inputs];
    }

    private static IntegerInterval[] ReverseConditionalAdd(
        IntegerInterval[] outputs,
        long value,
        Instruction? condition)
    {
        IntegerInterval[] executed = ReverseAdd(outputs, value);
        IntegerInterval[] skipped = [.. outputs];
        return MergeIntervals([
            .. IntersectIntervals(executed, GetConditionInterval(condition, executed: true)),
            .. IntersectIntervals(skipped, GetConditionInterval(condition, executed: false))
        ]);
    }

    private static IntegerInterval[] ReverseConditionalSubtract(
        IntegerInterval[] outputs,
        long value,
        Instruction? condition)
    {
        IntegerInterval[] executed = ReverseSubtract(outputs, value);
        IntegerInterval[] skipped = [.. outputs];
        return MergeIntervals([
            .. IntersectIntervals(executed, GetConditionInterval(condition, executed: true)),
            .. IntersectIntervals(skipped, GetConditionInterval(condition, executed: false))
        ]);
    }

    private static IntegerInterval GetConditionInterval(Instruction? condition, bool executed)
    {
        return condition switch
        {
            LessThan less => executed
                ? new IntegerInterval(
                    less.Value == long.MinValue ? 1 : long.MinValue,
                    less.Value == long.MinValue ? 0 : less.Value - 1)
                : new IntegerInterval(less.Value, long.MaxValue),
            GreaterThan greater => executed
                ? new IntegerInterval(
                    greater.Value == long.MaxValue ? 1 : greater.Value + 1,
                    greater.Value == long.MaxValue ? 0 : long.MaxValue)
                : new IntegerInterval(long.MinValue, greater.Value),
            _ => new IntegerInterval(long.MinValue, long.MaxValue)
        };
    }

    private static IntegerInterval[] IntersectIntervals(
        IntegerInterval[] left,
        IntegerInterval right)
    {
        List<IntegerInterval> intersections = [];
        foreach (IntegerInterval interval in left)
        {
            long start = Math.Max(interval.Start, right.Start);
            long end = Math.Min(interval.End, right.End);
            if (start <= end)
            {
                intersections.Add(new IntegerInterval(start, end));
            }
        }
        return [.. intersections];
    }

    private static IntegerInterval[] MergeIntervals(IEnumerable<IntegerInterval> intervals)
    {
        IntegerInterval[] sorted = intervals
            .OrderBy(static interval => interval.Start)
            .ThenBy(static interval => interval.End)
            .ToArray();

        List<IntegerInterval> merged = [];
        foreach (IntegerInterval interval in sorted)
        {
            if (merged.Count == 0)
            {
                merged.Add(interval);
                continue;
            }

            IntegerInterval previous = merged[^1];
            if (previous.End == long.MaxValue ||
                interval.Start <= previous.End + 1)
            {
                merged[^1] = new IntegerInterval(
                    previous.Start,
                    Math.Max(previous.End, interval.End));
            }
            else
            {
                merged.Add(interval);
            }
        }
        return [.. merged];
    }

    private static Instruction[] ParseInstructions(string[] inputInstructions)
    {
        // Only two instructions - add, subtract
        // acc = acc + +-X
        // acc = +-X - acc
        // Each instruction can have condition
        // ... acc < +- Y
        // ... acc > +- Y

        // Represent the condition as a separate instruction
        // before the actual add or subtract instruction.
        // If we pass, we execute and if not we skip the instruction.
        List<Instruction> instructions = [];
        for (int i = 0; i < inputInstructions.Length; i++)
        {
            // Detect the condition first
            string line = inputInstructions[i];
            if (line.Contains('<'))
            {
                // Parse LessThan condition
                var parts = line.Split('<');
                long value = long.Parse(parts[1].Trim());
                instructions.Add(new Instruction(new LessThan(value)));
            }
            else if (line.Contains('>'))
            {
                // Parse GreaterThan condition
                var parts = line.Split('>');
                long value = long.Parse(parts[1].Trim());
                instructions.Add(new Instruction(new GreaterThan(value)));
            }

            if (line.StartsWith("acc = acc"))
            {
                // Parse add instruction
                var parts = line.Split(' ');
                long value = long.Parse(parts[4].Trim());
                instructions.Add(new Instruction(new Add(value)));
            }
            else
            {
                // Parse subtract instruction
                var parts = line.Split(' ');
                long value = long.Parse(parts[2].Trim());
                instructions.Add(new Instruction(new Subtract(value)));
            }
        }

        return [.. instructions];
    }


    private readonly union Instruction(Add, Subtract, LessThan, GreaterThan);

    private readonly record struct Add(long Value);
    private readonly record struct Subtract(long Value);
    private readonly record struct LessThan(long Value);
    private readonly record struct GreaterThan(long Value);
    private readonly record struct IntegerInterval(long Start, long End);
}
