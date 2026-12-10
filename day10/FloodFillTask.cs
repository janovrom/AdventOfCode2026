using System;
using System.IO;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day10;

public class FloodFillTask : Microsoft.Build.Utilities.Task
{
    private static readonly (int, int)[] _Directions = [(0, 1), (1, 0), (0, -1), (-1, 0)];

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
        foreach (var maze in mazes)
        {
            long distance = FloodFill(maze);
            mul *= distance;
        }

        Log.LogMessage(MessageImportance.High, $"Product of all distances: {mul}");
        return true;
    }

    private long FloodFill(Maze maze)
    {
        // For each robot, perform flood fill to find the End cell
        int index = 0;
        long totalDistance = 0;

        foreach (var robot in maze.Robots)
        {
            // Implement flood fill algorithm starting from robot position
            int[,] distances = new int[maze.Grid.GetLength(0), maze.Grid.GetLength(1)];
            for (int i = 0; i < distances.GetLength(0); i++)
                for (int j = 0; j < distances.GetLength(1); j++)
                    distances[i, j] = -1; // Initialize distances to -1 (unvisited)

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

            // We flood filled the maze from the robot's position
            // We can now get the shortest distance
            // We can now get the directions

            var end = maze.Ends[index];
            int distanceToEnd = distances[end.Item1, end.Item2];
            if (distanceToEnd != -1)
                totalDistance += distanceToEnd;
            
            string pathToEnd = PathForRobot(distances, end.Item1, end.Item2);
            Log.LogMessage($"Robot can reach the end ({end.Item1}, {end.Item2}) in {distanceToEnd} steps: {pathToEnd}");

            index++;
        }

        Log.LogMessage($"Total distance for all ends: {totalDistance}");
        return totalDistance;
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

    private record class Maze(Cell[,] Grid, (int, int)[] Robots, (int, int)[] Ends);

    private enum Cell
    {
        Empty = 0,
        Wall = 1,
        End = 2
    }
}
