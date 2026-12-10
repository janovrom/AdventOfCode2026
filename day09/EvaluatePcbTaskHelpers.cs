using System.Text;
using static day09.EvaluatePcbTask;

namespace day09;

internal static class EvaluatePcbTaskHelpers
{

    public static string CreatePcbString(this PcbTrace[,] pcb)
    {
        StringBuilder sb = new();
        for (int y = 0; y < pcb.GetLength(0); y++)
        {
            for (int x = 0; x < pcb.GetLength(1); x++)
            {
                sb.AppendFormat("{0}", pcb[y, x].GetPcbTraceChar());
            }
            sb.AppendLine();
        }

        // Remove the trailing space at the end
        if (sb.Length > 0)
        {
            sb.Length -= Environment.NewLine.Length; // Remove the trailing newline
        }

        return sb.ToString();
    }

    public static bool ConnectsDown(this PcbTrace trace) => trace == PcbTrace.Vertical || trace == PcbTrace.CornerRightDown || trace == PcbTrace.CornerLeftDown;
    public static bool ConnectsUp(this PcbTrace trace) => trace == PcbTrace.Vertical || trace == PcbTrace.CornerRightUp || trace == PcbTrace.CornerLeftUp;
    public static bool ConnectsLeft(this PcbTrace trace) => trace == PcbTrace.Horizontal || trace == PcbTrace.CornerLeftDown || trace == PcbTrace.CornerLeftUp;
    public static bool ConnectsRight(this PcbTrace trace) => trace == PcbTrace.Horizontal || trace == PcbTrace.CornerRightDown || trace == PcbTrace.CornerRightUp;

    public static bool IsObstruction(this PcbTrace trace) => trace == PcbTrace.Obstruction;
    public static bool IsEmpty(this PcbTrace trace) => trace == PcbTrace.Empty;

    public static bool ConnectsTo(this PcbTrace trace, PcbTrace other)
    {
        if (trace.ConnectsDown() && other.ConnectsUp()) return true;
        if (trace.ConnectsUp() && other.ConnectsDown()) return true;
        if (trace.ConnectsLeft() && other.ConnectsRight()) return true;
        if (trace.ConnectsRight() && other.ConnectsLeft()) return true;
        return false;
    }

    public static long EvaluatePcb(this PcbTrace[,] pcb)
    {
        // For each trace on the PCB, calculate the total print time
        // Value is the total print time based on self and position factor
        // Position factor is based on the location of the trace on the PCB
        // 1 + (no of tiles to the top) + (no of tiles to the left * 1000)

        long totalPrintTime = 0;
        for (int y = 0; y < pcb.GetLength(0); y++)
        {
            for (int x = 0; x < pcb.GetLength(1); x++)
            {
                var trace = pcb[y, x];
                if (trace.IsTrace())
                {
                    long positionFactor = 1 + y + (x * 1000);
                    totalPrintTime += GetPrintTime(trace) * positionFactor;
                }
            }
        }

        return totalPrintTime;
    }

    public static long GetPrintTime(this PcbTrace trace)
    {
        return trace switch
        {
            PcbTrace.Vertical => 2,
            PcbTrace.Horizontal => 3,
            PcbTrace.CornerRightDown => 5,
            PcbTrace.CornerLeftDown => 7,
            PcbTrace.CornerLeftUp => 13,
            PcbTrace.CornerRightUp => 11,
            _ => 0
        };
    }

    public static char GetPcbTraceChar(this PcbTrace trace)
    {
        return trace switch
        {
            PcbTrace.Empty => '.',
            PcbTrace.Obstruction => '#',
            PcbTrace.Vertical => '|',
            PcbTrace.Horizontal => '-',
            PcbTrace.CornerRightDown => 'F',
            PcbTrace.CornerLeftDown => '7',
            PcbTrace.CornerLeftUp => 'J',
            PcbTrace.CornerRightUp => 'L',
            _ => '?'
        };
    }

    public static bool IsTrace(this PcbTrace trace)
    {
        return trace != PcbTrace.Empty && trace != PcbTrace.Obstruction;
    }

    public static PcbTrace[,] ParseInput(string filePath)
    {
        // # is an obstruction
        // . is an empty space
        // | is a vertical trace
        // - is a horizontal trace
        // F is a corner shape to the right and down
        // 7 is a corner shape to the left and down
        // J is a corner shape to the left and up
        // L is a corner shape to the right and up
        var lines = File.ReadAllLines(filePath);
        var height = lines.Length;
        var width = lines[0].Length;
        var pcb = new PcbTrace[height, width];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                pcb[y, x] = lines[y][x] switch
                {
                    '#' => PcbTrace.Obstruction,
                    '.' => PcbTrace.Empty,
                    '|' => PcbTrace.Vertical,
                    '-' => PcbTrace.Horizontal,
                    'F' => PcbTrace.CornerRightDown,
                    '7' => PcbTrace.CornerLeftDown,
                    'J' => PcbTrace.CornerLeftUp,
                    'L' => PcbTrace.CornerRightUp,
                    _ => throw new InvalidDataException($"Invalid character '{lines[y][x]}' in input file.")
                };
            }
        }
        return pcb;
    }
}