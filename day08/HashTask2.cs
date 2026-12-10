using System;
using System.IO;
using System.Linq;
using System.Threading;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day08;

public class HashTask2 : Microsoft.Build.Utilities.Task, ICancelableTask
{
    private CancellationTokenSource _cancellation = new();

    [Required]
    public string FilePath { get; set; } = string.Empty;

    public long PasswordStartOffset { get; set; } = 100000000000000;

    public void Cancel()
    {
        _cancellation?.Cancel();
    }

    public override bool Execute()
    {
        CancellationToken token = _cancellation.Token;

        if (!Path.Exists(FilePath))
        {
            Log.LogError($"File '{FilePath}' does not exist.");
            return false;
        }

        // Input:
        // 1. Seed: string_value
        // 2. Password start: int
        // 3. Password length: int

        string[] lines = [.. File.ReadAllLines(FilePath)
            .Select(line => line.Split(':')[1].Trim())
        ];

        string seed = lines[0];
        long passwordStart = long.Parse(lines[1]) + PasswordStartOffset;
        long passwordLength = int.Parse(lines[2]);

        char GetPasswordCharAt(long index) => GetCharAt(index, seed, token);

        long[] passwordIndices = [.. Enumerable.Range(0, (int)passwordLength).Select(i => passwordStart + i)];
        string passwordSoFar = string.Empty;

        try
        {
            foreach (long i in passwordIndices)
            {
                char c = GetPasswordCharAt(i);
                Log.LogMessage(MessageImportance.High, $"Password char at index {i + 1}: {c}");
                passwordSoFar += c;
            }

            string password = passwordSoFar;

            Log.LogMessage(MessageImportance.High, $"Password: {password}");
        }
        catch (OperationCanceledException)
        {
            Log.LogWarning("Password generation was canceled.");
            return false;
        }

        return true;
    }

    private static char GetCharAt(long x, string seed, CancellationToken cancellationToken) // x is 1-based, up to 10^14+
    {
        long L0 = seed.Length; // 8
        while (x > L0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            long offset = x - L0 - 1;
            // Find step n such that n*(n-1)/2 <= offset < n*(n+1)/2
            long n = (long)((Math.Sqrt(8.0 * offset + 1.0) - 1.0) / 2.0) + 1;
            // Exact integer adjustment to avoid floating-point rounding near 10^14
            while (n * (n - 1) / 2 > offset) n--;
            while (n * (n + 1) / 2 <= offset) n++;

            long p = offset - n * (n - 1) / 2;   // index inside step n's block
            x = 2 * n - 1 - p;                   // 1-based source position
        }
        return seed[(int)(x - 1)];
    }
}
