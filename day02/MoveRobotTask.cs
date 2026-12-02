using System;
using System.Data;
using System.Globalization;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day02;

public class MoveRobotTask : Microsoft.Build.Utilities.Task
{

    [Required]
    public string Program { get; set; } = string.Empty;


    public override bool Execute()
    {
        int[,] distanceMatrix = Utils.CreateDistanceMatrix();
    
        int totalDistance = 0;
        int currentIndex = Utils.R; // Assuming the starting point is 'R'
        foreach (var wp in Program.ToUpperInvariant())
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
            totalDistance += Move(currentIndex, index, distanceMatrix);
            currentIndex = index;
        }

        Log.LogMessage(MessageImportance.High, $"Total Distance: {totalDistance}");

        return true;
    }

    private int Move(int from, int to, int[,] distanceMatrix)
    {
        return distanceMatrix[from, to];
    }
}
