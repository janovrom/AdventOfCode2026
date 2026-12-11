using System;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Threading;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day10;

public class BroadcastFloodFillTask : Microsoft.Build.Utilities.Task, Microsoft.Build.Framework.ICancelableTask
{
    private static readonly (int, int)[] _Directions = [(0, 1), (1, 0), (0, -1), (-1, 0)];
    private readonly CancellationTokenSource _Cts = new();

    [Required]
    public string FilePath { get; set; } = string.Empty;

    public override bool Execute()
    {
        if (!File.Exists(FilePath))
        {
            Log.LogError($"File not found: {FilePath}");
            return false;
        }

        var mazes = LoadMazes(FilePath);
        long mul = 1;
        int mazeIndex = 0;
        foreach (var maze in mazes)
        {
            long start = Stopwatch.GetTimestamp();
            long distance = FloodFill(maze, mazeIndex);
            Log.LogMessage(MessageImportance.High,
                $"[Maze {mazeIndex}] {maze.Grid.GetLength(0)}x{maze.Grid.GetLength(1)}, {maze.Robots.Length} robots, total time: {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F1} ms");
            mul *= distance;
            mazeIndex++;
        }

        Log.LogMessage(MessageImportance.High, $"Product of all distances: {mul}");
        return true;
    }

    private long FloodFill(Maze maze, int mazeIndex)
    {
        long distanceFillStart = Stopwatch.GetTimestamp();
        // For all robots at the same time, we broadcast instructions
        // Flood fill for all robots but start from ends instead
        int index = 0;
        long totalDistance = 0;

        int[,] distances = new int[maze.Grid.GetLength(0), maze.Grid.GetLength(1)];
        for (int i = 0; i < distances.GetLength(0); i++)
            for (int j = 0; j < distances.GetLength(1); j++)
                distances[i, j] = -1; // Initialize distances to -1 (unvisited)


        // Foreach end, pass do another flood fill, but reverse the distances
        // Usually we start at 0 and end at shortest -> reverse to start at end instead
        // We use this for heuristic purposes to guide the BFS
        // Also go through all junctions -> that should devaluate taking junctions in wrong direction
        foreach (var robot in maze.Ends)
        {
            // Implement flood fill algorithm starting from robot position
            var queue = new Queue<(int, int)>();
            queue.Enqueue(robot);
            distances[robot.Item1, robot.Item2] = 0;

            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                int dist = distances[x, y];

                foreach (var (dx, dy) in _Directions)
                {
                    int nx = x + dx;
                    int ny = y + dy;
                    if (nx >= 0 && nx < maze.Grid.GetLength(0) && ny >= 0 && ny < maze.Grid.GetLength(1) &&
                        distances[nx, ny] == -1 && maze.Grid[nx, ny] != Cell.Wall)
                    {
                        distances[nx, ny] = dist + 1;
                        queue.Enqueue((nx, ny));
                    }
                }
            }

            index++;
        }

        Log.LogMessage(MessageImportance.High,
            $"[Maze {mazeIndex}] distance flood fill: {Stopwatch.GetElapsedTime(distanceFillStart).TotalMilliseconds:F1} ms");

        // We BFS
        // Rules
        // At least one robot has to move on the shortest path
        // Rank each possible move based on the distances from the ends

        // The positions of all robots are packed into a single ulong (see PackedMaze)
        // The number of instructions given so far is stored next to the key
        PackedMaze packed = PackedMaze.Create(maze, distances);
        ulong startKey = packed.StartKey;

        CancellationToken token = _Cts.Token;

        PriorityQueue<(ulong Key, int Moves), int> q = new();
        // If we were in state but with lower distance, we can skip it
        Dictionary<ulong, int> visited = new();
        q.Enqueue((startKey, 0), packed.LowerBound(startKey));

        Span<ulong> nextKeys = stackalloc ulong[_Directions.Length];

        long bestScore = long.MaxValue;

        // Search timing, accumulated in Stopwatch ticks per phase
        long searchStart = Stopwatch.GetTimestamp();
        long lastReport = searchStart;
        long dequeueTicks = 0, endCheckTicks = 0, movesTicks = 0, visitedTicks = 0, enqueueTicks = 0;
        long iterations = 0, generated = 0, skipped = 0, rejected = 0, enqueued = 0, maxQueue = 0;

        void Report(string label)
        {
            double Ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;
            Log.LogMessage(MessageImportance.High,
                $"[Maze {mazeIndex}] {label} elapsed={Stopwatch.GetElapsedTime(searchStart).TotalMilliseconds:F0} ms, " +
                $"iterations={iterations}, generated={generated}, enqueued={enqueued}, skipped(visited)={skipped}, rejected(bestScore)={rejected}, " +
                $"queue={q.Count}, maxQueue={maxQueue}, visited={visited.Count}, bestScore={(bestScore == long.MaxValue ? -1 : bestScore)} | " +
                $"dequeue={Ms(dequeueTicks):F0} ms, endCheck={Ms(endCheckTicks):F0} ms, possibleMoves={Ms(movesTicks):F0} ms, " +
                $"visitedLookup={Ms(visitedTicks):F0} ms, rank+enqueue={Ms(enqueueTicks):F0} ms");
        }

        try
        {
        while (q.Count > 0)
        {
            token.ThrowIfCancellationRequested();

            iterations++;
            long t0 = Stopwatch.GetTimestamp();
            if (q.Count > maxQueue)
                maxQueue = q.Count;
            if (t0 - lastReport >= Stopwatch.Frequency * 5)
            {
                lastReport = t0;
                Report("progress");
            }

            var (currentKey, currentMoves) = q.Dequeue();
            long t1 = Stopwatch.GetTimestamp();
            dequeueTicks += t1 - t0;

            // Stopping condition: best score is better than or equal to the current state's instructions
            if (bestScore <= currentMoves + packed.LowerBound(currentKey))
            {
                rejected++;
                continue;
            }

            // Stopping condition: if all robots are on the ends
            bool allOnEnds = packed.AllOnEnds(currentKey);

            long t2 = Stopwatch.GetTimestamp();
            endCheckTicks += t2 - t1;

            if (allOnEnds)
            {
                totalDistance = currentMoves;
                bestScore = Math.Min(bestScore, totalDistance);
                break;
            }

            // Generate new states for all directions, skipping moves where no robot moves
            int nextCount = 0;
            for (int d = 0; d < _Directions.Length; d++)
            {
                ulong moved = packed.Move(currentKey, d);
                if (moved != currentKey)
                    nextKeys[nextCount++] = moved;
            }

            long t3 = Stopwatch.GetTimestamp();
            movesTicks += t3 - t2;
            generated += nextCount;
            int nextMoves = currentMoves + 1;
            for (int n = 0; n < nextCount; n++)
            {
                ulong nextKey = nextKeys[n];
                int lowerBound = packed.LowerBound(nextKey);

                // Reject states that can't beat the best score even in the ideal case
                if (bestScore <= nextMoves + lowerBound)
                {
                    rejected++;
                    continue;
                }

                long v0 = Stopwatch.GetTimestamp();
                if (visited.TryGetValue(nextKey, out int prevDistance) && prevDistance <= nextMoves)
                {
                    skipped++;
                    visitedTicks += Stopwatch.GetTimestamp() - v0;
                    continue;
                }
                visited[nextKey] = nextMoves;
                long v1 = Stopwatch.GetTimestamp();
                visitedTicks += v1 - v0;
                q.Enqueue((nextKey, nextMoves), nextMoves + lowerBound);
                enqueued++;
                enqueueTicks += Stopwatch.GetTimestamp() - v1;
            }
        }
        }
        finally
        {
            Report(token.IsCancellationRequested ? "cancelled" : "search done");
        }

        Log.LogMessage(MessageImportance.High, $"Total distance for all ends: {totalDistance}");
        return totalDistance;
    }

    // Positions of all robots packed into one ulong. Each robot only ever visits the cells it can reach,
    // so its position is stored as an index into that set, using just enough bits for it.
    private sealed class PackedMaze
    {
        private int[] _Shifts = [];
        private ulong[] _Masks = [];
        // Per robot: distance to the nearest end for each local cell
        private int[][] _Distances = [];
        // Per robot and direction: local cell after moving (stays in place when hitting a wall)
        private int[][][] _Next = [];

        // Every robot starts at its local cell 0
        public ulong StartKey => 0;

        public static PackedMaze Create(Maze maze, int[,] distances)
        {
            int rows = maze.Grid.GetLength(0);
            int cols = maze.Grid.GetLength(1);
            int robotCount = maze.Robots.Length;
            var packed = new PackedMaze
            {
                _Shifts = new int[robotCount],
                _Masks = new ulong[robotCount],
                _Distances = new int[robotCount][],
                _Next = new int[robotCount][][]
            };

            int totalBits = 0;
            for (int r = 0; r < robotCount; r++)
            {
                // BFS over the cells reachable by the robot; the visiting order gives the local indices
                var (sx, sy) = maze.Robots[r];
                var local = new int[rows, cols];
                for (int i = 0; i < rows; i++)
                    for (int j = 0; j < cols; j++)
                        local[i, j] = -1;

                var cells = new List<(int X, int Y)> { (sx, sy) };
                local[sx, sy] = 0;
                for (int c = 0; c < cells.Count; c++)
                {
                    var (x, y) = cells[c];
                    foreach (var (dx, dy) in _Directions)
                    {
                        int nx = x + dx;
                        int ny = y + dy;
                        if (nx >= 0 && nx < rows && ny >= 0 && ny < cols &&
                            maze.Grid[nx, ny] != Cell.Wall && local[nx, ny] == -1)
                        {
                            local[nx, ny] = cells.Count;
                            cells.Add((nx, ny));
                        }
                    }
                }

                packed._Distances[r] = new int[cells.Count];
                packed._Next[r] = new int[_Directions.Length][];
                for (int d = 0; d < _Directions.Length; d++)
                {
                    packed._Next[r][d] = new int[cells.Count];
                }

                for (int c = 0; c < cells.Count; c++)
                {
                    var (x, y) = cells[c];
                    packed._Distances[r][c] = distances[x, y];
                    for (int d = 0; d < _Directions.Length; d++)
                    {
                        int nx = x + _Directions[d].Item1;
                        int ny = y + _Directions[d].Item2;
                        bool open = nx >= 0 && nx < rows && ny >= 0 && ny < cols && local[nx, ny] != -1;
                        packed._Next[r][d][c] = open ? local[nx, ny] : c;
                    }
                }

                int bits = BitOperations.Log2((uint)Math.Max(cells.Count - 1, 1)) + 1;
                packed._Shifts[r] = totalBits;
                packed._Masks[r] = (1UL << bits) - 1;
                totalBits += bits;
            }

            if (totalBits > 64)
                throw new NotSupportedException($"Robot positions need {totalBits} bits, which doesn't fit into 64 bits.");

            return packed;
        }

        private int LocalCell(ulong key, int robot) => (int)((key >> _Shifts[robot]) & _Masks[robot]);

        // Admissible bound: every move shifts a robot by at most one cell,
        // so at least as many moves are needed as the farthest robot's distance to an end
        public int LowerBound(ulong key)
        {
            int max = 0;
            for (int r = 0; r < _Shifts.Length; r++)
            {
                int d = _Distances[r][LocalCell(key, r)];
                if (d > max)
                    max = d;
            }
            return max;
        }

        public bool AllOnEnds(ulong key)
        {
            for (int r = 0; r < _Shifts.Length; r++)
            {
                if (_Distances[r][LocalCell(key, r)] != 0)
                    return false;
            }
            return true;
        }

        // All robots move at the same time in the given direction
        public ulong Move(ulong key, int direction)
        {
            ulong result = 0;
            for (int r = 0; r < _Shifts.Length; r++)
            {
                result |= (ulong)_Next[r][direction][LocalCell(key, r)] << _Shifts[r];
            }
            return result;
        }
    }

    private static List<Maze> LoadMazes(string filePath)
    {

        var mazes = new List<Maze>();
        
        // It's lines for mazes separated by empty lines
        var lines = File.ReadAllLines(filePath);
        int startLine = 0;
        for (int i = 0; i <= lines.Length; i++)
        {
            if (i == lines.Length || string.IsNullOrWhiteSpace(lines[i]))
            {
                if (i > startLine)
                {
                    mazes.Add(ParseMaze(lines, startLine, i - 1));
                }
                startLine = i + 1;
            }
        }

        return mazes;
    }

    private static Maze ParseMaze(string[] lines, int startLine, int endLine)
    {
        int rows = endLine - startLine + 1;
        int cols = lines[startLine].Length;
        Cell[,] grid = new Cell[rows, cols];

        List<(int, int)> robots = [];
        List<(int, int)> ends = [];
        for (int i = 0; i < rows; i++)
        {
            for (int j = 0; j < cols; j++)
            {
                char c = lines[startLine + i][j];
                if (c == '@')
                {
                    robots.Add((i, j));
                }

                if (c == 'S')
                {
                    ends.Add((i, j));
                }

                grid[i, j] = CharToCell(c);
            }
        }

        return new Maze(grid, [.. robots], [.. ends]);
    }

    private static Cell CharToCell(char c)
    {
        return c switch
        {
            '.' => Cell.Empty,
            '#' => Cell.Wall,
            'S' => Cell.End,
            '@' => Cell.Empty, // That's robot, but we treat it as empty for the grid
            _ => throw new ArgumentException($"Invalid cell character: {c}")
        };
    }

    public void Cancel()
    {
        _Cts.Cancel();
    }

    private record class Maze(Cell[,] Grid, (int, int)[] Robots, (int, int)[] Ends);

    private enum Cell
    {
        Empty = 0,
        Wall = 1,
        End = 2
    }
}
