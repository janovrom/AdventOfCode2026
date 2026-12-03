using System;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;
using System.IO;

namespace day03;

public class SlidingSquareTask : Microsoft.Build.Utilities.Task
{
    [Required]
    public string InputFile { get; set; } = default!;

    private int? _expectedSquareCount;
    public int ExpectedSquareCount
    {
        get => _expectedSquareCount.GetValueOrDefault(-1);
        set => _expectedSquareCount = value;
    }

    public bool GenerateImages { get; set; } = false;

    public override bool Execute()
    {
        if (!Path.Exists(InputFile))
        {
            Log.LogError($"Input file '{InputFile}' does not exist.");
            return false;
        }

        string[] lines = File.ReadAllLines(InputFile);
        bool[,] trees = ParseInput(lines);

        // Count squares
        // 1. Find a tree
        // 2. Check the whole diagonal
        // 3. For each tree on diagonal, check if it forms a square with the initial tree
        // 4. Square is if all corners are trees
        int squareCount = 0;
        int rows = trees.GetLength(0);
        int cols = trees.GetLength(1);
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                if (!trees[r, c]) continue;
                for (int size = 1; r + size < rows && c + size < cols; size++)
                {
                    if (trees[r + size, c] && trees[r, c + size] && trees[r + size, c + size])
                    {
                        squareCount++;
                        // Output square as image and save as file
                        if (GenerateImages)
                            DrawSquare(trees, r, c, size);
                    }
                }
            }
        }

        if (_expectedSquareCount.HasValue && squareCount != _expectedSquareCount.Value)
        {
            Log.LogError($"Expected {ExpectedSquareCount} squares, but found {squareCount}.");
            return false;
        }

        Log.LogMessage(MessageImportance.High, $"Found {squareCount} squares.");

        return true;
    }

    private static bool[,] ParseInput(string[] lines)
    {
        int rows = lines.Length;
        int cols = lines[0].Length;
        bool[,] grid = new bool[rows, cols];
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                grid[r, c] = lines[r][c] == '#';
            }
        }
        return grid;
    }
    private void DrawSquare(bool[,] trees, int r, int c, int size)
    {
        int rows = trees.GetLength(0);
        int cols = trees.GetLength(1);
        // Draw as ascii file
        Directory.CreateDirectory("generated");
        using var writer = new StreamWriter($"generated/square_{r}_{c}_{size}.txt");
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                if (y >= r && y <= r + size && x >= c && x <= c + size)
                    writer.Write('X');
                else
                    writer.Write(trees[y, x] ? '#' : '.');
            }
            writer.WriteLine();
        }
    }
}
