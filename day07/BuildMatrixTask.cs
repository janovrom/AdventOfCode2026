using System.Text.Json;
using Microsoft.Build.Framework;

namespace day07;

public sealed class BuildMatrixTask : Microsoft.Build.Utilities.Task
{
    [Required]
    public string[] Instructions { get; set; } = [];

    [Required]
    public string OutputFile { get; set; } = string.Empty;

    public override bool Execute()
    {
        var rows = new List<MatrixRow>();
        var names = new HashSet<string>(StringComparer.Ordinal);

        foreach (var text in Instructions)
        {
            ReduceTask.Instruction instruction;
            try
            {
                instruction = ReduceTask.ParseInstruction(text);
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
            {
                Log.LogError("Invalid instruction '{0}': {1}", text, ex.Message);
                return false;
            }

            var coefficients = new Dictionary<string, int>(StringComparer.Ordinal);
            void Add(string name, int coefficient)
            {
                names.Add(name);
                coefficients.TryGetValue(name, out var current);
                coefficients[name] = current + coefficient;
            }

            int x = 0, y = 0;
            switch (instruction)
            {
                case ReduceTask.Place place:
                    Add(place.Name, 1);
                    x = place.X;
                    y = place.Y;
                    break;
                case ReduceTask.Move move:
                    Add(move.Name, 1);
                    Add(move.From, -1);
                    x = move.DX;
                    y = move.DY;
                    break;
                case ReduceTask.InBetween between:
                    Add(between.Name, 2);
                    Add(between.X, -1);
                    Add(between.Y, -1);
                    break;
            }
            rows.Add(new MatrixRow(coefficients, x, y));
        }

        if (!names.Contains("X"))
        {
            Log.LogError("The instructions do not reference X.");
            return false;
        }

        var matrix = new MatrixData(names.Order(StringComparer.Ordinal).ToArray(), rows);
        File.WriteAllText(OutputFile, JsonSerializer.Serialize(matrix));
        return true;
    }

    private sealed record MatrixRow(Dictionary<string, int> Coefficients, int X, int Y);
    private sealed record MatrixData(string[] Names, List<MatrixRow> Rows);
}
