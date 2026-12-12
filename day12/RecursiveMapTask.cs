using System;
using System.IO;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day12;

public class RecursiveMapTask : Microsoft.Build.Utilities.Task
{
    // Entrances are the middle cells of the borders, always in this order
    private const int Left = 0;
    private const int Right = 1;
    private const int Top = 2;
    private const int Bottom = 3;
    private const int EntranceCount = 4;

    // The initial room layout plus 8 recursions of it - the recursive layout is applied 9 times, then mundane layouts
    private const int Expansions = 9;

    // Large enough to never be reached, small enough that adding two of them cannot overflow
    private const long Unreachable = long.MaxValue / 4;

    [Required]
    public string InputFile { get; set; } = string.Empty;

    public override bool Execute()
    {
        /*
        Each room has a recursive layout (letters = rooms) and a mundane layout (# wall, . free):

        92tt9       ##.##
        2929t       ##..#
        TTt2T       ..#..
        ttt29       #...#
        99t9t       ##.##

        We start in room T, replace every letter of its recursive layout with the room it names (recursively),
        and finally replace the leaves with the mundane layouts. We need the shortest path from the left to the
        right border. The resulting map is 5^10 cells wide, so it cannot be built.

        Every room has only 4 openings - the middle of each border. A room is therefore fully described by:
          - distances between its 4 entrances (some pairs may be unreachable)
          - distance from any free cell on its left border to each entrance
          - distance from each entrance to any free cell on its right border
          - distance from the left border to the right border
        The room at the next level is a 5x5 grid of rooms from the previous level. That is a graph of 100 entrances
        connected by the distances above and by single steps between neighbouring rooms. Solving it gives the same
        description for the bigger room, so the memory stays constant and we never build the full map.
        */
        if (!File.Exists(InputFile))
        {
            Log.LogError("Input file not found.");
            return false;
        }

        Room[] rooms;
        Dictionary<char, Summary> summaries;
        try
        {
            rooms = ParseRooms(File.ReadAllLines(InputFile));
            summaries = rooms.ToDictionary(r => r.Symbol, r => ComputeMundaneSummary(r.MundaneLayout));
            foreach (Room room in rooms)
            {
                foreach (char symbol in room.RecursiveLayout)
                {
                    if (!summaries.ContainsKey(symbol))
                    {
                        throw new InvalidDataException($"Room '{room.Symbol}' references unknown room '{symbol}'.");
                    }
                }
            }
        }
        catch (Exception ex) when (ex is InvalidDataException or IndexOutOfRangeException)
        {
            Log.LogError($"Invalid input: {ex.Message}");
            return false;
        }

        if (!summaries.ContainsKey('T'))
        {
            Log.LogError("Starting room 'T' not found.");
            return false;
        }

        for (int i = 0; i < Expansions; i++)
        {
            Dictionary<char, Summary> previous = summaries;
            summaries = rooms.ToDictionary(r => r.Symbol, r => ExpandSummary(r.RecursiveLayout, previous));
        }

        long distance = summaries['T'].LeftToRight;
        if (distance >= Unreachable)
        {
            Log.LogError("The right border is not reachable from the left border.");
            return false;
        }

        Log.LogMessage(MessageImportance.High, $"Shortest path from left to right: {distance}");
        return true;
    }

    private static Room[] ParseRooms(string[] lines)
    {
        List<Room> rooms = [];
        for (int i = 0; i < lines.Length; i++)
        {
            // Room "T":
            if (!lines[i].StartsWith("Room"))
            {
                continue;
            }

            string[] parts = lines[i].Split('"');
            if (parts.Length < 2 || parts[1].Length != 1)
            {
                throw new InvalidDataException($"Cannot read room name from '{lines[i]}'.");
            }

            i++;
            char[,] recursiveLayout = ParseLayout(lines, ref i);
            char[,] mundaneLayout = ParseLayout(lines, ref i);
            rooms.Add(new Room
            {
                Symbol = parts[1][0],
                RecursiveLayout = recursiveLayout,
                MundaneLayout = mundaneLayout
            });
        }

        return [.. rooms];
    }

    private static char[,] ParseLayout(string[] lines, ref int i)
    {
        while (i < lines.Length && string.IsNullOrWhiteSpace(lines[i]))
        {
            i++;
        }

        List<string> layout = [];
        while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]))
        {
            layout.Add(lines[i].TrimEnd());
            i++;
        }

        if (layout.Count == 0 || layout.Any(l => l.Length != layout[0].Length))
        {
            throw new InvalidDataException("Layout is missing or not rectangular.");
        }

        char[,] result = new char[layout.Count, layout[0].Length];
        for (int r = 0; r < layout.Count; r++)
        {
            for (int c = 0; c < layout[0].Length; c++)
            {
                result[r, c] = layout[r][c];
            }
        }

        return result;
    }

    private static (int Row, int Col)[] GetEntrances(int rows, int cols)
    {
        return [(rows / 2, 0), (rows / 2, cols - 1), (0, cols / 2), (rows - 1, cols / 2)];
    }

    private static long Add(long a, long b)
    {
        return a >= Unreachable || b >= Unreachable ? Unreachable : Math.Min(a + b, Unreachable);
    }

    private static Summary ComputeMundaneSummary(char[,] layout)
    {
        int rows = layout.GetLength(0);
        int cols = layout.GetLength(1);
        (int Row, int Col)[] entrances = GetEntrances(rows, cols);

        List<(int, int)> leftCells = [];
        List<(int, int)> rightCells = [];
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                bool onBorder = r == 0 || c == 0 || r == rows - 1 || c == cols - 1;
                if (layout[r, c] == '.' && onBorder && !entrances.Contains((r, c)))
                {
                    throw new InvalidDataException("Only the middle of a border may be open.");
                }
            }
        }

        for (int r = 0; r < rows; r++)
        {
            if (layout[r, 0] == '.')
            {
                leftCells.Add((r, 0));
            }

            if (layout[r, cols - 1] == '.')
            {
                rightCells.Add((r, cols - 1));
            }
        }

        long[,] between = new long[EntranceCount, EntranceCount];
        for (int i = 0; i < EntranceCount; i++)
        {
            long[,] distances = FloodFill(layout, layout[entrances[i].Row, entrances[i].Col] == '.' ? [entrances[i]] : []);
            for (int j = 0; j < EntranceCount; j++)
            {
                between[i, j] = distances[entrances[j].Row, entrances[j].Col];
            }
        }

        long[,] fromLeft = FloodFill(layout, leftCells);
        long[,] toRight = FloodFill(layout, rightCells);
        long leftToRight = Unreachable;
        foreach ((int r, int c) in rightCells)
        {
            leftToRight = Math.Min(leftToRight, fromLeft[r, c]);
        }

        return new Summary(
            between,
            [.. entrances.Select(e => fromLeft[e.Row, e.Col])],
            [.. entrances.Select(e => toRight[e.Row, e.Col])],
            leftToRight);
    }

    private static long[,] FloodFill(char[,] layout, IEnumerable<(int Row, int Col)> sources)
    {
        int rows = layout.GetLength(0);
        int cols = layout.GetLength(1);
        long[,] distances = new long[rows, cols];
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                distances[r, c] = Unreachable;
            }
        }

        Queue<(int, int)> queue = new();
        foreach ((int r, int c) in sources)
        {
            distances[r, c] = 0;
            queue.Enqueue((r, c));
        }

        (int, int)[] directions = [(0, 1), (1, 0), (0, -1), (-1, 0)];
        while (queue.Count > 0)
        {
            (int cr, int cc) = queue.Dequeue();
            foreach ((int dr, int dc) in directions)
            {
                int nr = cr + dr;
                int nc = cc + dc;
                if (nr >= 0 && nr < rows && nc >= 0 && nc < cols && layout[nr, nc] == '.' && distances[nr, nc] == Unreachable)
                {
                    distances[nr, nc] = distances[cr, cc] + 1;
                    queue.Enqueue((nr, nc));
                }
            }
        }

        return distances;
    }

    private static Summary ExpandSummary(char[,] layout, Dictionary<char, Summary> summaries)
    {
        int rows = layout.GetLength(0);
        int cols = layout.GetLength(1);
        Summary[,] grid = new Summary[rows, cols];
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                grid[r, c] = summaries[layout[r, c]];
            }
        }

        // Node = entrance of a room in the grid
        int NodeId(int r, int c, int entrance) => (r * cols + c) * EntranceCount + entrance;

        long[] Dijkstra(IEnumerable<(int Node, long Distance)> sources)
        {
            long[] distances = new long[rows * cols * EntranceCount];
            Array.Fill(distances, Unreachable);
            PriorityQueue<int, long> queue = new();

            void Relax(int node, long distance)
            {
                if (distance < distances[node])
                {
                    distances[node] = distance;
                    queue.Enqueue(node, distance);
                }
            }

            foreach ((int node, long distance) in sources)
            {
                Relax(node, distance);
            }

            while (queue.TryDequeue(out int current, out long dist))
            {
                if (dist > distances[current])
                {
                    continue;
                }

                int entrance = current % EntranceCount;
                int room = current / EntranceCount;
                int r = room / cols;
                int c = room % cols;

                // Walk through the room to another entrance
                for (int target = 0; target < EntranceCount; target++)
                {
                    Relax(NodeId(r, c, target), Add(dist, grid[r, c].Between[entrance, target]));
                }

                // Step into the neighbouring room, if its opposite entrance is open
                (int dr, int dc, int opposite) = entrance switch
                {
                    Left => (0, -1, Right),
                    Right => (0, 1, Left),
                    Top => (-1, 0, Bottom),
                    _ => (1, 0, Top)
                };
                int nr = r + dr;
                int nc = c + dc;
                if (nr >= 0 && nr < rows && nc >= 0 && nc < cols && grid[nr, nc].Between[opposite, opposite] == 0)
                {
                    Relax(NodeId(nr, nc, opposite), dist + 1);
                }
            }

            return distances;
        }

        (int Row, int Col)[] entrances = GetEntrances(rows, cols);
        int[] entranceNodes = [.. entrances.Select((e, i) => NodeId(e.Row, e.Col, i))];

        long[,] between = new long[EntranceCount, EntranceCount];
        for (int i = 0; i < EntranceCount; i++)
        {
            long[] distances = grid[entrances[i].Row, entrances[i].Col].Between[i, i] == 0
                ? Dijkstra([(entranceNodes[i], 0)])
                : Dijkstra([]);
            for (int j = 0; j < EntranceCount; j++)
            {
                between[i, j] = distances[entranceNodes[j]];
            }
        }

        List<(int, long)> leftSources = [];
        List<(int, long)> rightSources = [];
        for (int r = 0; r < rows; r++)
        {
            for (int e = 0; e < EntranceCount; e++)
            {
                leftSources.Add((NodeId(r, 0, e), grid[r, 0].FromLeft[e]));
                rightSources.Add((NodeId(r, cols - 1, e), grid[r, cols - 1].ToRight[e]));
            }
        }

        long[] fromLeft = Dijkstra(leftSources.Where(s => s.Item2 < Unreachable));
        long[] toRight = Dijkstra(rightSources.Where(s => s.Item2 < Unreachable));

        long leftToRight = Unreachable;
        for (int r = 0; r < rows; r++)
        {
            for (int e = 0; e < EntranceCount; e++)
            {
                leftToRight = Math.Min(leftToRight, Add(fromLeft[NodeId(r, cols - 1, e)], grid[r, cols - 1].ToRight[e]));
            }
        }

        return new Summary(
            between,
            [.. entranceNodes.Select(n => fromLeft[n])],
            [.. entranceNodes.Select(n => toRight[n])],
            leftToRight);
    }

    // Distances are limited to the room, Between[i, i] is 0 only if the entrance i is open
    private sealed record Summary(long[,] Between, long[] FromLeft, long[] ToRight, long LeftToRight);

    private class Room
    {
        public required char Symbol { get; set; }

        public required char[,] RecursiveLayout { get; set; }

        public required char[,] MundaneLayout { get; set; }
    }
}
