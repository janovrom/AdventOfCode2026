using System;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;
using System.IO;

namespace day03;

public class RotatedSlidingSquareTask : Microsoft.Build.Utilities.Task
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
        var points = LoadAsPoints(lines);
        var pairs = AsPairs(points);
        // Count squares but consider rotated squares as well
        // 1. Each pair of trees can potentially form the diagonal of a rotated square
        // 2. Check if the other two corners exist to form a rotated square
        // 3. The other two corners can be found by rotating the diagonal vector 
        //      90 degrees around one of the endpoints (dr, dc) -> (-dc, dr)
        int squareCount = 0;
        var seen = new System.Collections.Generic.HashSet<(int, int, int, int, int, int, int, int)>(new InvariantPointComparer());
        foreach (var (r1, c1, r2, c2) in pairs)
        {
            int dr = r2 - r1;
            int dc = c2 - c1;
            // The other two corners of the rotated square
            var p3 = (r1 - dc, c1 + dr);
            var p4 = (r2 - dc, c2 + dr);
            if (points.Contains(p3) && points.Contains(p4))
            {
                var pair = (r1, c1, r2, c2, p3.Item1, p3.Item2, p4.Item1, p4.Item2);
                if (!seen.Contains(pair))
                {
                    squareCount++;
                    seen.Add(pair);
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

    private static (int, int)[] LoadAsPoints(string[] lines)
    {
        int rows = lines.Length;
        int cols = lines[0].Length;
        var points = new System.Collections.Generic.List<(int, int)>();
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                if (lines[r][c] == '#')
                    points.Add((r, c));
            }
        }
        return points.ToArray();
    }

    private static (int, int, int, int)[] AsPairs((int, int)[] points)
    {
        var pairs = new System.Collections.Generic.HashSet<(int, int, int, int)>();
        for (int i = 0; i < points.Length; i++)
        {
            for (int j = i + 1; j < points.Length; j++)
            {
                // Order the points consistently for the hash set
                var p1 = points[i];
                var p2 = points[j];
                if (p1.Item1 > p2.Item1 || (p1.Item1 == p2.Item1 && p1.Item2 > p2.Item2))
                {
                    var temp = p1;
                    p1 = p2;
                    p2 = temp;
                }
                pairs.Add((p1.Item1, p1.Item2, p2.Item1, p2.Item2));
            }
        }
        return pairs.ToArray();
    }

    // Set of 4 points representing a pair of points in a consistent order for comparison
    private class InvariantPointComparer : System.Collections.Generic.IEqualityComparer<(int, int, int, int, int, int, int, int)>
    {
        public bool Equals((int, int, int, int, int, int, int, int) x, (int, int, int, int, int, int, int, int) y)
        {
            var xPoints = new[] { (x.Item1, x.Item2), (x.Item3, x.Item4), (x.Item5, x.Item6), (x.Item7, x.Item8) };
            var yPoints = new[] { (y.Item1, y.Item2), (y.Item3, y.Item4), (y.Item5, y.Item6), (y.Item7, y.Item8) };
            System.Array.Sort(xPoints);
            System.Array.Sort(yPoints);
            for (int i = 0; i < 4; i++)
            {
                if (xPoints[i] != yPoints[i])
                    return false;
            }
            return true;
        }

        public int GetHashCode((int, int, int, int, int, int, int, int) obj)
        {
            var points = new[] { (obj.Item1, obj.Item2), (obj.Item3, obj.Item4), (obj.Item5, obj.Item6), (obj.Item7, obj.Item8) };
            System.Array.Sort(points);
            int hash = 17;
            foreach (var (r, c) in points)
            {
                hash = hash * 31 + r.GetHashCode();
                hash = hash * 31 + c.GetHashCode();
            }
            return hash;
        }
    }
}
