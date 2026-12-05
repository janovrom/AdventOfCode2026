using System;
using System.Data;
using System.Globalization;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day02;

public class RearrangeProgramTask : Microsoft.Build.Utilities.Task
{

    [Required]
    public string Program { get; set; } = string.Empty;


    public override bool Execute()
    {
        int[,] distanceMatrix = Utils.CreateDistanceMatrix();
    
        int totalDistance = 0;
        int currentWaypoint = Utils.R; // Assuming the starting point is 'R'
        int currentIndex = 0;
        // Rearranging:
        // Always pick the furthest waypoint next
        // I.e. from R go to R, then to V etc
        // Also remember, that if R is not found anymore, skip it in next lookup
        // It is basically a select sort
        // But the furthest will always be cycles first,
        // i.e. all Rs has to be found first

        Span<char> programSpan = Program.ToUpperInvariant().ToCharArray();
        for (int i = 0; i < programSpan.Length; i++)
        {
            int nextWaypoint = FindFurthestWaypoint(ref programSpan, i, distanceMatrix, currentWaypoint);
            // Swap the current index with the furthest index found
            if (nextWaypoint != i)
            {
                char temp = programSpan[i];
                programSpan[i] = programSpan[nextWaypoint];
                programSpan[nextWaypoint] = temp;
            }

            currentWaypoint = programSpan[i] switch
            {
                'R' => Utils.R,
                'O' => Utils.O,
                'Y' => Utils.Y,
                'G' => Utils.G,
                'B' => Utils.B,
                'V' => Utils.V,
                _ => throw new ArgumentException($"Invalid program character: {programSpan[i]}")
            };
            currentIndex += 1;
        }

        Log.LogMessage(MessageImportance.Normal, $"Rearranged Program: {new string(programSpan)}");
        
        currentWaypoint = Utils.R; // Reset current waypoint before calculating total distance
        foreach (var wp in programSpan)
        {
            // Convert the character to its corresponding index
            int index = wp switch
            {
                'R' => Utils.R,
                'O' => Utils.O,
                'Y' => Utils.Y,
                'G' => Utils.G,
                'B' => Utils.B,
                'V' => Utils.V,
                _ => throw new ArgumentException($"Invalid program character: {wp}")
            };


            // Move to the next waypoint and calculate the distance
            totalDistance += Move(currentWaypoint, index, distanceMatrix);
            currentWaypoint = index;
        }

        Log.LogMessage(MessageImportance.High, $"Total Distance: {totalDistance}");

        return true;
    }

    private int Move(int from, int to, int[,] distanceMatrix)
    {
        return distanceMatrix[from, to];
    }

    private int FindFurthestWaypoint(ref Span<char> programSpan, int startIndex, int[,] distanceMatrix, int currentWaypoint)
    {
        int furthestDistance = -1;
        int furthestIndex = startIndex;

        for (int i = startIndex; i < programSpan.Length; i++)
        {
            int waypoint = programSpan[i] switch
            {
                'R' => Utils.R,
                'O' => Utils.O,
                'Y' => Utils.Y,
                'G' => Utils.G,
                'B' => Utils.B,
                'V' => Utils.V,
                _ => throw new ArgumentException($"Invalid program character: {programSpan[i]}")
            };

            int distance = distanceMatrix[currentWaypoint, waypoint];
            if (distance > furthestDistance)
            {
                furthestDistance = distance;
                furthestIndex = i;
            }
        }

        return furthestIndex;
    }
}
