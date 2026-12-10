using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day09;

public partial class EvaluatePcbTask : Microsoft.Build.Utilities.Task
{
    [Required]
    public string InputFile { get; set; } = string.Empty;

    public string OutputFile { get; set; } = string.Empty;

    public override bool Execute()
    {
        if (!File.Exists(InputFile))
        {
            Log.LogError($"Input file '{InputFile}' does not exist.");
            return false;
        }

        var pcb = EvaluatePcbTaskHelpers.ParseInput(InputFile);
        while (TryUpdatePcb(pcb));

        string evaluatedPcb = pcb.CreatePcbString();
        Log.LogMessage($"Evaluated PCB:\n{evaluatedPcb}");

        long totalPrintTime = pcb.EvaluatePcb();
        Log.LogMessage(MessageImportance.High, $"Total Print Time: {totalPrintTime}");

        if (!string.IsNullOrEmpty(OutputFile))
        {
            File.WriteAllText(OutputFile, evaluatedPcb);
        }

        return true;
    }

    public static bool TryUpdatePcb(PcbTrace[,] pcb)
    {
        // Each tile is either a obstruction or a trace
        // Traces connect exactly two directions
        // Evaluate all clear empty traces
        // Repeat until no more updates can be made
        // Return true if any updates were made, false otherwise

        bool updated = false;
        for (int y = 0; y < pcb.GetLength(0); y++)
        {
            for (int x = 0; x < pcb.GetLength(1); x++)
            {
                if (pcb[y, x] != PcbTrace.Empty)
                {
                    continue;
                }

                // Get the cross (up, down, left, right) around the current empty tile
                var up = y > 0 ? pcb[y - 1, x] : PcbTrace.Obstruction;
                var down = y < pcb.GetLength(0) - 1 ? pcb[y + 1, x] : PcbTrace.Obstruction;
                var left = x > 0 ? pcb[y, x - 1] : PcbTrace.Obstruction;
                var right = x < pcb.GetLength(1) - 1 ? pcb[y, x + 1] : PcbTrace.Obstruction;

                var connected = Connect(up, down, left, right);
                if (connected.HasValue)
                {
                    pcb[y, x] = connected.Value;
                    updated = true;
                }
            }
        }

        return updated;
    }

    private static PcbTrace? Connect(PcbTrace up, PcbTrace down, PcbTrace left, PcbTrace right)
    {
        // If we can place exactly one trace, return it
        // Otherwise, return null
        // Try place - vertical, horizontal, corners

        var candidates = new List<PcbTrace>();

        if (CanConnectTraces(PcbTrace.Vertical, up, down, left, right))
            candidates.Add(PcbTrace.Vertical);
        if (CanConnectTraces(PcbTrace.Horizontal, up, down, left, right))
            candidates.Add(PcbTrace.Horizontal);
        if (CanConnectTraces(PcbTrace.CornerRightDown, up, down, left, right))
            candidates.Add(PcbTrace.CornerRightDown);
        if (CanConnectTraces(PcbTrace.CornerLeftDown, up, down, left, right))
            candidates.Add(PcbTrace.CornerLeftDown);
        if (CanConnectTraces(PcbTrace.CornerLeftUp, up, down, left, right))
            candidates.Add(PcbTrace.CornerLeftUp);
        if (CanConnectTraces(PcbTrace.CornerRightUp, up, down, left, right))
            candidates.Add(PcbTrace.CornerRightUp);

        if (candidates.Count == 1)
            return candidates[0];

        if (candidates.Count > 1)
            return null;

        // if (candidates.Count == 0) we include wildcards as well
        candidates.Clear();
        if (CanConnect(PcbTrace.Vertical, up, down, left, right))
            candidates.Add(PcbTrace.Vertical);
        if (CanConnect(PcbTrace.Horizontal, up, down, left, right))
            candidates.Add(PcbTrace.Horizontal);
        if (CanConnect(PcbTrace.CornerRightDown, up, down, left, right))
            candidates.Add(PcbTrace.CornerRightDown);
        if (CanConnect(PcbTrace.CornerLeftDown, up, down, left, right))
            candidates.Add(PcbTrace.CornerLeftDown);
        if (CanConnect(PcbTrace.CornerLeftUp, up, down, left, right))
            candidates.Add(PcbTrace.CornerLeftUp);
        if (CanConnect(PcbTrace.CornerRightUp, up, down, left, right))
            candidates.Add(PcbTrace.CornerRightUp);

        return candidates.Count == 1 ? candidates[0] : null;

    }

    private static bool CanConnectTraces(PcbTrace trace, PcbTrace up, PcbTrace down, PcbTrace left, PcbTrace right)
    {
        // Return true if the trace can connect to its neighbors
        // But exactly connect
        if (trace.ConnectsDown() && !(down.ConnectsUp()))
            return false;
        if (trace.ConnectsUp() && !(up.ConnectsDown()))
            return false;
        if (trace.ConnectsLeft() && !(left.ConnectsRight()))
            return false;
        if (trace.ConnectsRight() && !(right.ConnectsLeft()))
            return false;

        return true;
    }

    // (Points down, points up, points right, points left)
    private static bool CanConnect(PcbTrace trace, PcbTrace up, PcbTrace down, PcbTrace left, PcbTrace right)
    {
        // Return true if a trace can connect to its neighbors or an empty space
        if (trace.ConnectsDown() && !(down.ConnectsUp() || down == PcbTrace.Empty))
            return false;
        if (trace.ConnectsUp() && !(up.ConnectsDown() || up == PcbTrace.Empty))
            return false;
        if (trace.ConnectsLeft() && !(left.ConnectsRight() || left == PcbTrace.Empty))
            return false;
        if (trace.ConnectsRight() && !(right.ConnectsLeft() || right == PcbTrace.Empty))
            return false;

        return true;
    }   
}
