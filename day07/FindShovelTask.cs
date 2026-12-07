using System;
using System.Text.RegularExpressions;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day07;

public partial class FindShovelTask : Microsoft.Build.Utilities.Task
{
    [Required]
    public string[] Instructions { get; set; } = [];

    [Required]
    public string Start { get; set; } = "SHOVEL";

    public override bool Execute()
    {
        Instruction[] parsedInstructions = [.. Instructions.Select(ParseInstruction)];

        Instruction shovel = parsedInstructions.First(i => AsName(i) == Start);

        // Find where the shovel is placed based on instructions
        // 1. Start with the shovel instruction
        // 2. Recursively follow the instructions to determine the final position of the shovel

        var (X, Y) = FindShovelPosition(shovel, parsedInstructions);
        Log.LogMessage(MessageImportance.High, $"Shovel position: ({X},{Y})");
        return true;
    }

    private static (int X, int Y) FindShovelPosition(Instruction shovel, Instruction[] instructions)
    {
        return EvaluatePosition(shovel, instructions);
    }

    private static (int X, int Y) EvaluatePosition(Instruction instruction, Instruction[] instructions)
        => instruction switch
        {
            Place p => EvaluatePlace(p),
            Move m => EvaluateMove(m, instructions),
            InBetween i => EvaluateInBetween(i, instructions),
        };

    private static (int X, int Y) EvaluatePlace(Place p)
        => (p.X, p.Y);

    private static (int X, int Y) EvaluateMove(Move m, Instruction[] instructions)
    {
        var from = instructions.First(i => AsName(i) == m.From);
        var (x, y) = EvaluatePosition(from, instructions);
        return (x + m.DX, y + m.DY);
    }

    private static (int X, int Y) EvaluateInBetween(InBetween i, Instruction[] instructions)
    {
        if (instructions.FirstOrDefault(instr => AsName(instr) == i.X) is null)
            throw new ArgumentException($"Invalid InBetween instruction: {i.Name}. Missing instruction for {i.X}");
        if (instructions.FirstOrDefault(instr => AsName(instr) == i.Y) is null)
            throw new ArgumentException($"Invalid InBetween instruction: {i.Name}. Missing instruction for {i.Y}");

        var xInstr = instructions.First(instr => AsName(instr) == i.X);
        var yInstr = instructions.First(instr => AsName(instr) == i.Y);
        var (x1, y1) = EvaluatePosition(xInstr, instructions);
        var (x2, y2) = EvaluatePosition(yInstr, instructions);
        return ((x1 + x2) / 2, (y1 + y2) / 2);
    }
        

    private static string AsName(Instruction instruction)
        => instruction switch
        {
            Place p => p.Name,
            Move m => m.Name,
            InBetween i => i.Name,
        };

    private static Instruction ParseInstruction(string instruction)
    {
        // We have 3 instruction types: Place, Move, InBetween
        // 1. X is at x,y
        // 2. Y is dx, dy from X
        // 3. Z is between Y and X
        if (PlaceRegex.IsMatch(instruction))
        {
            var match = PlaceRegex.Match(instruction);
            return new Instruction(new Place(match.Groups["X"].Value, int.Parse(match.Groups["x"].Value), int.Parse(match.Groups["y"].Value)));
        }
        if (MoveRegex.IsMatch(instruction))
        {
            var match = MoveRegex.Match(instruction);
            return new Instruction(new Move(match.Groups["Y"].Value, int.Parse(match.Groups["dx"].Value), int.Parse(match.Groups["dy"].Value), match.Groups["X"].Value));
        }
        if (InBetweenRegex.IsMatch(instruction))
        {
            var match = InBetweenRegex.Match(instruction);
            return new Instruction(new InBetween(match.Groups["Z"].Value, match.Groups["X"].Value, match.Groups["Y"].Value));
        }

        throw new ArgumentException("Invalid instruction format", nameof(instruction));
    }

    [GeneratedRegex(@"^(?<X>\w+) is at (?<x>\d+),(?<y>\d+)$")]
    private static partial Regex PlaceRegex { get; }

    [GeneratedRegex(@"^(?<Y>\w+) is (?<dx>[+-]?\d+),(?<dy>[+-]?\d+) from (?<X>\w+)$")]
    private static partial Regex MoveRegex { get; }

    [GeneratedRegex(@"^(?<Z>\w+) is between (?<Y>\w+) and (?<X>\w+)$")]
    private static partial Regex InBetweenRegex { get; }

    private readonly union Instruction(Place, Move, InBetween);

    private readonly record struct Place(string Name, int X, int Y);
    private readonly record struct Move(string Name, int DX, int DY, string From);
    private readonly record struct InBetween(string Name, string X, string Y);
}
