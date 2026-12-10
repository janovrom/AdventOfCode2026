using System;
using System.IO;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day09;

public class ValidatePcbTask : Microsoft.Build.Utilities.Task
{
    [Required]
    public string InputFile { get; set; } = string.Empty;


    public override bool Execute()
    {
        if (!File.Exists(InputFile))
        {
            Log.LogError($"Input file not found: {InputFile}");
            return false;
        }

        PcbTrace[,] pcb = EvaluatePcbTaskHelpers.ParseInput(InputFile);
        if (!IsValidPcb(pcb))
        {
            Log.LogError($"Invalid PCB layout in file: {InputFile}");
            return false;
        }
        return true;
    }

    public static bool IsValidPcb(PcbTrace[,] pcb)
    {
        // PCB is valid if no trace points to a trace that does not connect back
        for (int y = 0; y < pcb.GetLength(0); y++)
        {
            for (int x = 0; x < pcb.GetLength(1); x++)
            {
                if (pcb[y, x].IsTrace())
                {
                    // Get the cross neighbors of this trace
                    PcbTrace top = y > 0 ? pcb[y - 1, x] : PcbTrace.Obstruction;
                    PcbTrace bottom = y < pcb.GetLength(0) - 1 ? pcb[y + 1, x] : PcbTrace.Obstruction;
                    PcbTrace left = x > 0 ? pcb[y, x - 1] : PcbTrace.Obstruction;
                    PcbTrace right = x < pcb.GetLength(1) - 1 ? pcb[y, x + 1] : PcbTrace.Obstruction;

                    if (top.IsTrace() && !top.ConnectsTo(pcb[y, x]))
                        return false;
                    if (bottom.IsTrace() && !bottom.ConnectsTo(pcb[y, x]))
                        return false;
                    if (left.IsTrace() && !left.ConnectsTo(pcb[y, x]))
                        return false;
                    if (right.IsTrace() && !right.ConnectsTo(pcb[y, x]))
                        return false;
                }
            }
        }
        return true;
    }
}
