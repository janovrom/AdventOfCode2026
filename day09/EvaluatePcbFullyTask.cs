using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day09;

public partial class EvaluatePcbFullyTask : Microsoft.Build.Utilities.Task
{
    [Required]
    public string InputFile { get; set; } = string.Empty;

    public string OutputFile { get; set; } = string.Empty;

    [Flags]
    private enum Connectivity : byte
    {
        None = 0,
        Left = 1,
        Right = 2,
        Up = 4,
        Down = 8,
    }

    public override bool Execute()
    {
        if (!File.Exists(InputFile))
        {
            Log.LogError($"Input file '{InputFile}' does not exist.");
            return false;
        }

        var pcb = EvaluatePcbTaskHelpers.ParseInput(InputFile);

        // We have partially evaluated pcb where we were able to fill in some of the traces
        while (EvaluatePcbTask.TryUpdatePcb(pcb));

        // Now we need single connected circuit
        // The remaining empty tiles are solved globally: every free tile is a vertex of a grid graph
        // and the traces must form a single Hamiltonian cycle that contains the placed traces.
        if (!SolveSingleLoop(pcb))
        {
            Log.LogError("No single-loop trace layout exists for this PCB.");
            return false;
        }

        if (!IsSingleLoop(pcb))
        {
            Log.LogError("Solver produced a layout that is not a single loop.");
            return false;
        }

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

    // Global search for a Hamiltonian cycle that contains the already placed traces.
    // Tiles are processed in row-major order and the search state is the "frontier":
    // plug[i] is the index of the frontier position at the other end of the open path
    // that crosses position i, or -1 if no path crosses it.
    // While processing tile (y, x): plug[x] is its left edge and plug[x + 1] its up edge;
    // afterwards plug[x] is its down edge and plug[x + 1] its right edge.
    // A path may only be closed into a loop by the very last free tile, which guarantees one loop.
    // The search is iterative (depth is the tile count) and memoizes frontier states that led nowhere.
    private static bool SolveSingleLoop(PcbTrace[,] pcb)
    {
        int h = pcb.GetLength(0);
        int w = pcb.GetLength(1);
        int n = h * w;

        int lastFree = -1;
        for (int i = 0; i < n; i++)
        {
            if (!pcb[i / w, i % w].IsObstruction())
                lastFree = i;
        }

        if (lastFree < 0)
            return true;

        var states = new short[n + 1][];
        for (int i = 0; i <= n; i++)
            states[i] = new short[w + 1];
        Array.Fill(states[0], (short)-1);

        var choice = new byte[n];
        var chosen = new PcbTrace[n];
        var failed = new HashSet<(ulong, ulong)>();

        int depth = 0;
        bool fresh = true;
        while (depth >= 0)
        {
            if (depth == n)
            {
                for (int i = 0; i < n; i++)
                {
                    if (pcb[i / w, i % w].IsEmpty())
                        pcb[i / w, i % w] = chosen[i];
                }
                return true;
            }

            if (fresh)
            {
                choice[depth] = 0;
                if (failed.Contains(StateKey(depth, states[depth])))
                {
                    depth--;
                    fresh = false;
                    continue;
                }
            }

            bool advanced = false;
            while (choice[depth] < 2)
            {
                if (TryApply(pcb, states, depth, choice[depth]++, lastFree, out chosen[depth]))
                {
                    advanced = true;
                    break;
                }
            }

            if (advanced)
            {
                depth++;
                fresh = true;
            }
            else
            {
                failed.Add(StateKey(depth, states[depth]));
                depth--;
                fresh = false;
            }
        }

        return false;
    }

    private static (ulong, ulong) StateKey(int depth, short[] plug)
    {
        ulong a = 14695981039346656037UL ^ (ulong)depth;
        ulong b = 0x9E3779B97F4A7C15UL + (ulong)depth;
        foreach (short p in plug)
        {
            a = (a ^ (ushort)p) * 1099511628211UL;
            b = (b + (ushort)p + 1) * 0xC2B2AE3D27D4EB4FUL;
            b ^= b >> 29;
        }
        return (a, b);
    }

    // Tries option 'option' for the tile at 'depth'. On success states[depth + 1] holds the next frontier.
    private static bool TryApply(PcbTrace[,] pcb, short[][] states, int depth, int option, int lastFree, out PcbTrace trace)
    {
        trace = PcbTrace.Obstruction;
        int h = pcb.GetLength(0);
        int w = pcb.GetLength(1);
        int y = depth / w;
        int x = depth % w;
        short[] p = states[depth];
        var tile = pcb[y, x];

        bool l = p[x] >= 0;
        bool u = p[x + 1] >= 0;
        bool r, d;

        if (tile.IsObstruction())
        {
            if (option > 0 || l || u)
                return false;
            r = d = false;
        }
        else if (tile.IsTrace())
        {
            if (option > 0 || tile.ConnectsLeft() != l || tile.ConnectsUp() != u)
                return false;
            r = tile.ConnectsRight();
            d = tile.ConnectsDown();
        }
        else if (l && u)
        {
            if (option > 0)
                return false;
            r = d = false;
        }
        else if (l || u)
        {
            // Continue the open path either to the right or down
            bool right = option == 0 ? l : u;
            r = right;
            d = !right;
        }
        else
        {
            if (option > 0)
                return false;
            r = d = true;
        }

        // Look ahead at the right and bottom neighbors that are already fixed
        if (r != WantsEdge(pcb, y, x + 1, h, w, left: true) && IsFixed(pcb, y, x + 1, h, w))
            return false;
        if (d != WantsEdge(pcb, y + 1, x, h, w, left: false) && IsFixed(pcb, y + 1, x, h, w))
            return false;

        short[] q = states[depth + 1];
        Array.Copy(p, q, p.Length);

        if (l && u)
        {
            int a = q[x];
            int b = q[x + 1];
            if (a == x + 1)
            {
                // Closing a loop is only valid as the final connection
                if (depth != lastFree || CountPlugs(q) != 2)
                    return false;
            }
            else
            {
                q[a] = (short)b;
                q[b] = (short)a;
            }
            q[x] = q[x + 1] = -1;
        }
        else if (l)
        {
            if (r)
            {
                int a = q[x];
                q[x + 1] = (short)a;
                q[a] = (short)(x + 1);
                q[x] = -1;
            }
        }
        else if (u)
        {
            if (d)
            {
                int a = q[x + 1];
                q[x] = (short)a;
                q[a] = (short)x;
                q[x + 1] = -1;
            }
        }
        else if (r && d)
        {
            q[x] = (short)(x + 1);
            q[x + 1] = (short)x;
        }

        if (x == w - 1)
        {
            // Move to the next row: the frontier shifts by one position
            for (int i = w; i >= 1; i--)
                q[i] = q[i - 1] < 0 ? (short)-1 : (short)(q[i - 1] + 1);
            q[0] = -1;
        }

        trace = ToTrace(l, u, r, d);
        return true;
    }

    private static int CountPlugs(short[] plug)
    {
        int count = 0;
        foreach (short p in plug)
        {
            if (p >= 0)
                count++;
        }
        return count;
    }

    // Out-of-bounds tiles count as obstructions
    private static bool IsFixed(PcbTrace[,] pcb, int y, int x, int h, int w)
        => y >= h || x >= w || !pcb[y, x].IsEmpty();

    private static bool WantsEdge(PcbTrace[,] pcb, int y, int x, int h, int w, bool left)
    {
        if (y >= h || x >= w)
            return false;

        var tile = pcb[y, x];
        return left ? tile.ConnectsLeft() : tile.ConnectsUp();
    }

    private static PcbTrace ToTrace(bool l, bool u, bool r, bool d)
    {
        if (u && d) return PcbTrace.Vertical;
        if (l && r) return PcbTrace.Horizontal;
        if (r && d) return PcbTrace.CornerRightDown;
        if (l && d) return PcbTrace.CornerLeftDown;
        if (l && u) return PcbTrace.CornerLeftUp;
        if (r && u) return PcbTrace.CornerRightUp;
        return PcbTrace.Obstruction;
    }

    // Every free tile is a trace, neighbors agree on shared edges and the traces form one cycle.
    private static bool IsSingleLoop(PcbTrace[,] pcb)
    {
        int h = pcb.GetLength(0);
        int w = pcb.GetLength(1);
        int free = 0;
        (int y, int x)? start = null;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                var t = pcb[y, x];
                if (t.IsObstruction())
                    continue;
                if (!t.IsTrace())
                    return false;

                free++;
                start ??= (y, x);

                if (t.ConnectsUp() != (y > 0 && pcb[y - 1, x].ConnectsDown())) return false;
                if (t.ConnectsDown() != (y < h - 1 && pcb[y + 1, x].ConnectsUp())) return false;
                if (t.ConnectsLeft() != (x > 0 && pcb[y, x - 1].ConnectsRight())) return false;
                if (t.ConnectsRight() != (x < w - 1 && pcb[y, x + 1].ConnectsLeft())) return false;
            }
        }

        if (start is null)
            return true;

        // Walk the cycle from the start tile and count the tiles on it
        var (cy, cx) = start.Value;
        int fromDir = -1; // 0 up, 1 down, 2 left, 3 right: the side we came in from
        int visited = 0;
        do
        {
            visited++;
            var t = pcb[cy, cx];
            int next;
            if (t.ConnectsUp() && fromDir != 0) next = 0;
            else if (t.ConnectsDown() && fromDir != 1) next = 1;
            else if (t.ConnectsLeft() && fromDir != 2) next = 2;
            else next = 3;

            (cy, cx) = next switch
            {
                0 => (cy - 1, cx),
                1 => (cy + 1, cx),
                2 => (cy, cx - 1),
                _ => (cy, cx + 1),
            };
            fromDir = next switch { 0 => 1, 1 => 0, 2 => 3, _ => 2 };
        }
        while ((cy, cx) != start.Value && visited <= free);

        return visited == free;
    }

    private static Connectivity[,] CreateConnectivityMatrix(PcbTrace[,] pcb)
    {
        var connectivity = new Connectivity[pcb.GetLength(0), pcb.GetLength(1)];
        for (int y = 0; y < pcb.GetLength(0); y++)
        {
            for (int x = 0; x < pcb.GetLength(1); x++)
            {
                if (pcb[y, x].IsTrace())
                {
                    connectivity[y, x] = Connectivity.None;
                    continue;
                }

                var up = y > 0 ? pcb[y - 1, x] : PcbTrace.Obstruction;
                var down = y < pcb.GetLength(0) - 1 ? pcb[y + 1, x] : PcbTrace.Obstruction;
                var left = x > 0 ? pcb[y, x - 1] : PcbTrace.Obstruction;
                var right = x < pcb.GetLength(1) - 1 ? pcb[y, x + 1] : PcbTrace.Obstruction;

                Connectivity conn = Connectivity.None;
                if (up.ConnectsDown() || up.IsEmpty()) conn |= Connectivity.Up;
                if (down.ConnectsUp() || down.IsEmpty()) conn |= Connectivity.Down;
                if (left.ConnectsRight() || left.IsEmpty()) conn |= Connectivity.Left;
                if (right.ConnectsLeft() || right.IsEmpty()) conn |= Connectivity.Right;

                connectivity[y, x] = conn;
            }
        }
        return connectivity;
    }  
}
