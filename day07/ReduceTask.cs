using System;
using System.Text.RegularExpressions;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day07;

public partial class ReduceTask : Microsoft.Build.Utilities.Task
{
    [Required]
    public string[] Instructions { get; set; } = [];

    [Output]
    public string[] ReducedInstructions { get; set; } = [];

    public override bool Execute()
    {
        Instruction[] parsedInstructions = [.. Instructions.Select(ParseInstruction)];

        if (!parsedInstructions.Any(i => AsName(i) == "X"))
        {
            Log.LogError("Missing instruction for X.");
            return false;
        }

        if (!ReduceInstructions(parsedInstructions))
            return false;

        ReducedInstructions = [.. parsedInstructions.Select(AsStringInstruction)];
        return true;
    }

    private static string AsStringInstruction(Instruction instruction)
        => instruction switch
        {
            Place p => $"{p.Name} is at {p.X},{p.Y}",
            Move m => $"{m.Name} is {m.DX},{m.DY} from {m.From}",
            InBetween i => $"{i.Name} is between {i.X} and {i.Y}",
            _ => throw new ArgumentException($"Unknown instruction type: {instruction.GetType().Name}")
        };

    private bool ReduceInstructions(Instruction[] instructions)
    {
        var positions = new Dictionary<string, (int X, int Y)>();
        foreach (var instruction in instructions)
        {
            if (instruction is Place place && !AddPosition(positions, place))
                return false;
        }

        bool reducedAny;
        do
        {
            reducedAny = false;
            for (int i = 0; i < instructions.Length; i++)
            {
                Place place;
                if (instructions[i] is Move move && positions.TryGetValue(move.From, out var from))
                {
                    place = new Place(move.Name, checked(from.X + move.DX), checked(from.Y + move.DY));
                }
                else if (instructions[i] is InBetween between &&
                         positions.TryGetValue(between.X, out var x) &&
                         positions.TryGetValue(between.Y, out var y))
                {
                    place = new Place(between.Name, (int)(((long)x.X + y.X) / 2), (int)(((long)x.Y + y.Y) / 2));
                }
                else
                {
                    continue;
                }

                if (!AddPosition(positions, place))
                    return false;

                instructions[i] = new Instruction(place);
                reducedAny = true;
            }
        }
        while (reducedAny);

        return true;
    }

    private bool AddPosition(Dictionary<string, (int X, int Y)> positions, Place place)
    {
        var position = (place.X, place.Y);
        if (positions.TryGetValue(place.Name, out var existing) && existing != position)
        {
            Log.LogError("Conflicting positions for {0}: ({1},{2}) and ({3},{4}).",
                place.Name, existing.X, existing.Y, place.X, place.Y);
            return false;
        }

        positions[place.Name] = position;
        return true;
    }
        

    internal static string AsName(Instruction instruction)
        => instruction switch
        {
            Place p => p.Name,
            Move m => m.Name,
            InBetween i => i.Name,
        };

    internal static Instruction ParseInstruction(string instruction)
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

    [GeneratedRegex(@"^(?<X>\w+) is at (?<x>[+-]?\d+),(?<y>[+-]?\d+)$")]
    private static partial Regex PlaceRegex { get; }

    [GeneratedRegex(@"^(?<Y>\w+) is (?<dx>[+-]?\d+),(?<dy>[+-]?\d+) from (?<X>\w+)$")]
    private static partial Regex MoveRegex { get; }

    [GeneratedRegex(@"^(?<Z>\w+) is between (?<Y>\w+) and (?<X>\w+)$")]
    private static partial Regex InBetweenRegex { get; }

    internal readonly union Instruction(Place, Move, InBetween);

    internal readonly record struct Place(string Name, int X, int Y);
    internal readonly record struct Move(string Name, int DX, int DY, string From);
    internal readonly record struct InBetween(string Name, string X, string Y);
}
