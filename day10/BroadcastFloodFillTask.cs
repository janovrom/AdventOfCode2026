using System;
using System.Diagnostics;
using System.IO;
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

        // State array for BFS
        // Positions of all robots in a flat array (x, y for each robot)
        // Instructions provided to robots
        State state = new State(maze.Robots.Length);
        for (int i = 0; i < maze.Robots.Length; i++)
        {
            state.Positions[i * 2] = maze.Robots[i].Item1;
            state.Positions[i * 2 + 1] = maze.Robots[i].Item2;
        }

        CancellationToken token = _Cts.Token;

        state.Instructions = 0; // Initialize instructions to 0

        PriorityQueue<State, int> q = new PriorityQueue<State, int>();
        // If we were in state but with lower distance, we can skip it
        Dictionary<State, int> visited = new(new DictionarStateComparer());
        q.Enqueue(state, RankState(state, distances));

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

            var currentState = q.Dequeue();
            long t1 = Stopwatch.GetTimestamp();
            dequeueTicks += t1 - t0;

            // Stopping condition: best score is better than or equal to the current state's instructions
            if (bestScore <= currentState.Instructions + LowerBound(currentState, distances))
            {
                rejected++;
                continue;
            }

            // Stopping condition: if all robots are on the ends
            bool allOnEnds = true;
            for (int i = 0; i < currentState.Positions.Length / 2; i++)
            {
                int x = currentState.Positions[i * 2];
                int y = currentState.Positions[i * 2 + 1];
                if (distances[x, y] != 0)
                {
                    allOnEnds = false;
                    break;
                }
            }

            long t2 = Stopwatch.GetTimestamp();
            endCheckTicks += t2 - t1;

            if (allOnEnds)
            {
                totalDistance = (long)currentState.Instructions;
                bestScore = Math.Min(bestScore, totalDistance);
                continue;
            }

            // Process the current state and generate new states based on possible moves
            var nextStates = PossibleMoves(currentState, maze);
            long t3 = Stopwatch.GetTimestamp();
            movesTicks += t3 - t2;
            generated += nextStates.Count;
            // Rank the next states based on the distances from the ends
            nextStates.Sort((a, b) => RankState(a, distances).CompareTo(RankState(b, distances)));
            foreach (var nextState in nextStates)
            {
                // Reject states that can't beat the best score even in the ideal case
                if (bestScore <= nextState.Instructions + LowerBound(nextState, distances))
                {
                    rejected++;
                    continue;
                }

                long v0 = Stopwatch.GetTimestamp();
                if (visited.TryGetValue(nextState, out int prevDistance) && prevDistance <= nextState.Instructions)
                {
                    skipped++;
                    visitedTicks += Stopwatch.GetTimestamp() - v0;
                    continue;
                }
                visited[nextState] = nextState.Instructions;
                long v1 = Stopwatch.GetTimestamp();
                visitedTicks += v1 - v0;
                q.Enqueue(nextState, RankState(nextState, distances));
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

    // Admissible bound: every move shifts a robot by at most one cell,
    // so at least as many moves are needed as the farthest robot's distance to an end
    private static int LowerBound(State state, int[,] distances)
    {
        int max = 0;
        for (int i = 0; i < state.Positions.Length / 2; i++)
        {
            int d = distances[state.Positions[i * 2], state.Positions[i * 2 + 1]];
            if (d > max)
                max = d;
        }
        return max;
    }

    private static int RankState(State state, int[,] distances)
    {
        // Better ranking: sum of distances for all robots to the nearest end
        int totalDistance = 1;
        for (int i = 0; i < state.Positions.Length / 2; i++)
        {
            int x = state.Positions[i * 2];
            int y = state.Positions[i * 2 + 1];
            if (x >= 0 && x < distances.GetLength(0) && y >= 0 && y < distances.GetLength(1))
                totalDistance += distances[x, y];
        }
        return totalDistance * state.Instructions + LowerBound(state, distances);
    }

    private static List<State> PossibleMoves(State state, Maze maze)
    {
        // Foreach robot find all possible moves (up, down, left, right)
        // They move at the same time in the given direction
        var moves = new List<State>();
        foreach (var direction in _Directions)
        {
            var newState = state.Clone();
            newState.Move(direction.Item1, direction.Item2);
            moves.Add(newState);
        }

        // If robots hits a wall, it's just not moving. Reset their position to the original state.
        moves.ForEach(move =>
        {
            for (int i = 0; i < move.Positions.Length / 2; i++)
            {
                int x = move.Positions[i * 2];
                int y = move.Positions[i * 2 + 1];
                if (maze.Grid[x, y] == Cell.Wall)
                {
                    move.Positions[i * 2] = state.Positions[i * 2];
                    move.Positions[i * 2 + 1] = state.Positions[i * 2 + 1];
                }
            }
        });

        // Check if move is valid
        // inside bounds 
        // at least one robot not hitting walls
        // at least one robot moved
        moves.RemoveAll(move =>
        {
            bool valid = false;
            for (int i = 0; i < move.Positions.Length / 2; i++)
            {
                int x = move.Positions[i * 2];
                int y = move.Positions[i * 2 + 1];
                
                if (x < 0 || x >= maze.Grid.GetLength(0) || y < 0 || y >= maze.Grid.GetLength(1) || maze.Grid[x, y] == Cell.Wall)
                    continue;

                valid = true;
            }
            return !valid;
        });

        moves.RemoveAll(move =>
        {
            bool moved = false;
            for (int i = 0; i < move.Positions.Length / 2; i++)
            {
                if (move.Positions[i * 2] != state.Positions[i * 2] || move.Positions[i * 2 + 1] != state.Positions[i * 2 + 1])
                {
                    moved = true;
                    break;
                }
            }
            return !moved;
        });

        return moves;
    }

    // Compare only positions, ignore instructions
    private class DictionarStateComparer : IEqualityComparer<State>
    {
        public bool Equals(State? x, State? y)
        {
            if (x == null || y == null)
                return false;
            if (x.Positions.Length != y.Positions.Length)
                return false;
            for (int i = 0; i < x.Positions.Length; i++)
            {
                if (x.Positions[i] != y.Positions[i])
                    return false;
            }
            return true;
        }

        public int GetHashCode(State obj)
        {
            int hash = 17;
            foreach (var pos in obj.Positions)
            {
                hash = (hash * 31) + pos;
            }
            return hash;
        }
    }

    private class State
    {
        public int[] Positions { get; set; }
        public int Instructions { get; set; }

        public State(int robotCount)
        {
            Positions = new int[robotCount * 2];
            Instructions = 0;
        }

        public void Move(int dx, int dy)
        {
            for (int i = 0; i < Positions.Length / 2; i++)
            {
                Positions[i * 2] += dx;
                Positions[i * 2 + 1] += dy;
            }

            Instructions++;
        }

        public State Clone()
        {
            var clone = new State(Positions.Length / 2);
            Array.Copy(Positions, clone.Positions, Positions.Length);
            clone.Instructions = Instructions;
            return clone;
        }

        public override bool Equals(object? obj)
        {
            if (obj is State other)
            {
                if (Instructions != other.Instructions)
                    return false;
                if (Positions.Length != other.Positions.Length)
                    return false;
                for (int i = 0; i < Positions.Length; i++)
                {
                    if (Positions[i] != other.Positions[i])
                        return false;
                }
                return true;
            }
            return false;
        }

        public override int GetHashCode()
        {
            int hash = Instructions;
            foreach (var pos in Positions)
            {
                hash = (hash * 31) + pos;
            }
            return hash;
        }
    }

    private static string PathForRobot(int[,] distances, int x, int y)
    {
        var path = new List<char>();
        GetPath(distances, x, y, path);
        path.Reverse();
        path = path.Select(c => c switch
        {
            'R' => 'L',
            'L' => 'R',
            'U' => 'D',
            'D' => 'U',
            _ => c
        }).ToList();
        return new string(path.ToArray());
    }

    private static void GetPath(int[,] distances, int x, int y, List<char> path)
    {
        // Backpropagate from the end to the start to find the path
        // By following the smallest value from current cell to 0
        int currentDistance = distances[x, y];

        if (currentDistance == 0)
            return;

        for (int i = 0; i < _Directions.Length; i++)
        {
            // There is only one value that leads to the previous cell in the path
            // It has value one less than the current cell's distance
            var (dx, dy) = _Directions[i];
            int nx = x + dx;
            int ny = y + dy;
            if (nx >= 0 && nx < distances.GetLength(0) && ny >= 0 && ny < distances.GetLength(1) &&
                distances[nx, ny] == currentDistance - 1)
            {
                path.Add(i switch
                {
                    0 => 'R',
                    1 => 'D',
                    2 => 'L',
                    3 => 'U',
                    _ => throw new ArgumentException($"Invalid direction index: {i}")
                });
                GetPath(distances, nx, ny, path);
                return;
            }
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
