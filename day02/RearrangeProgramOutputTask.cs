using System;
using System.Data;
using System.Globalization;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day02;

public class RearrangeProgramOutputTask : Microsoft.Build.Utilities.Task
{

    [Required]
    public string Program { get; set; } = string.Empty;

    [Output]
    public string RearrangedProgram { get; set; } = string.Empty;

    public override bool Execute()
    {
        int[,] distanceMatrix = Utils.CreateDistanceMatrix();
    
        int currentWaypoint = Utils.R; // Assuming the starting point is 'R'
        // Rearranging:
        // Always pick the furthest waypoint next
        // I.e. from R go to R, then to V etc
        // Also remember, that if R is not found anymore, skip it in next lookup
        // It is basically a select sort
        // But the furthest will always be cycles first,
        // i.e. all Rs has to be found first

        Memory<char> programMemory = Program.ToUpperInvariant().ToCharArray();
        for (int i = 0; i < programMemory.Length; i++)
        {
            int lessThanDistance = 7;
            
            IEnumerable<int> allWaypoints = Enumerable.Empty<int>();

            while (!allWaypoints.Any())
            {
                if (lessThanDistance <= 1)
                    break;

                int nextWaypoint = FindFurthestWaypoint(distanceMatrix, currentWaypoint, lessThanDistance);
                allWaypoints = GetAllWaypoints(programMemory, i, nextWaypoint);
                
                lessThanDistance--;
            }
            
            // Swap all waypoints found with the current index and move the index forward accordingly
            foreach (int waypointIndex in allWaypoints)
            {
                if (waypointIndex != i)
                {
                    char temp = programMemory.Span[i];
                    programMemory.Span[i] = programMemory.Span[waypointIndex];
                    programMemory.Span[waypointIndex] = temp;
                }
                
                i++;
            }

            // Decrement i to point to the last swapped index
            i--;
            
            currentWaypoint = programMemory.Span[i] switch
            {
                'R' => Utils.R,
                'O' => Utils.O,
                'Y' => Utils.Y,
                'G' => Utils.G,
                'B' => Utils.B,
                'V' => Utils.V,
                _ => throw new ArgumentException($"Invalid program character: {programMemory.Span[i]}")
            };
        }

        RearrangedProgram = new string(programMemory.Span);
        Log.LogMessage(MessageImportance.Normal, $"Rearranged Program: {RearrangedProgram}");

        return true;
    }

    private static IEnumerable<int> GetAllWaypoints(Memory<char> programSpan, int startIndex, int waypoint)
    {
        for (int i = startIndex; i < programSpan.Span.Length; i++)
        {
            int current = programSpan.Span[i] switch
            {
                'R' => Utils.R,
                'O' => Utils.O,
                'Y' => Utils.Y,
                'G' => Utils.G,
                'B' => Utils.B,
                'V' => Utils.V,
                _ => throw new ArgumentException($"Invalid program character: {programSpan.Span[i]}")
            };

            if (current == waypoint)
            {
                yield return i;
            }
        }
    }

    private static int FindFurthestWaypoint(int[,] distanceMatrix, int currentWaypoint, int lessThanDistance)
    {
        int furthestDistance = -1;
        int furthestIndex = -1;

        for (int i = 0; i < distanceMatrix.GetLength(1); i++)
        {
            int distance = distanceMatrix[currentWaypoint, i];
            if (distance > furthestDistance && distance < lessThanDistance)
            {
                furthestDistance = distance;
                furthestIndex = i;
            }
        }

        return furthestIndex;
    }
}
