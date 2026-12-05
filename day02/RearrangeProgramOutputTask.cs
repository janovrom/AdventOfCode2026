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
        // Rearranging:
        // Always pick the furthest waypoint next
        // I.e. from R go to R, then to V etc
        // Also remember, that if R is not found anymore, skip it in next lookup
        // It is basically a select sort
        // But the furthest will always be cycles first,
        // i.e. all Rs has to be found first
        // This kind of leads to grouping same waypoints together and then ordering
        // by ranking which for this specific case is predefined

        string rearranged = new string(
            [.. Program.ToUpperInvariant()
                .GroupBy(c => c)
                .OrderBy(group => Rank(group.Key))
                .SelectMany(group => group)]);

        RearrangedProgram = rearranged;

        Log.LogMessage(MessageImportance.Normal, $"Rearranged Program (Output): {RearrangedProgram}");

        return true;
    }

    private static int Rank(char waypoint) => waypoint switch
    {
        'R' => 0,
        'V' => 1,
        'B' => 2,
        'G' => 3,
        'Y' => 4,
        'O' => 5,
        _ => throw new ArgumentException($"Invalid waypoint: {waypoint}")
    };

}
