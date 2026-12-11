using System;
using System.IO;
using System.Text;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day11;

public class AccumulatorTask : Microsoft.Build.Utilities.Task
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

        long accumulator = InitialAccumulator;
        for (int i = 0; i < instructions.Length; i++)
        {
            var instruction = instructions[i];
            switch (instruction)
            {
                case Add add:
                    accumulator = accumulator + add.Value;
                    break;
                case Subtract sub:
                    accumulator = sub.Value - accumulator;
                    break;
                case LessThan lt:
                    if (!(accumulator < lt.Value)) i++;
                    break;
                case GreaterThan gt:
                    if (!(accumulator > gt.Value)) i++;
                    break;
            }
        }

        Log.LogMessage(MessageImportance.High, $"Accumulator value: {accumulator}");
        return true;
    }

    private static string GetInstructions(Instruction[] instructions)
    {
        StringBuilder sb = new();
        for (int i = 0; i < instructions.Length; i++)
        {
            var instruction = instructions[i];

            if (instruction is LessThan or GreaterThan)
            {
                sb.Append(GetInstruction(instructions[i + 1]));
                sb.Append(' ');
                sb.AppendLine(GetInstruction(instruction));
                i++;
            }
            else
            {
                sb.AppendLine(GetInstruction(instruction));
            }
        }

        return sb.ToString();
    }

    private static string GetInstruction(Instruction instruction)
    => instruction switch
    {
        Add add => $"acc = acc + {add.Value}",
        Subtract sub => $"acc = {sub.Value} - acc",
        LessThan lt => $"if acc < {lt.Value}",
        GreaterThan gt => $"if acc > {gt.Value}",
    };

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
}
