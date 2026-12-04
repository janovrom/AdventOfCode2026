using System;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day04;

public class BarcodeReaderTask : Microsoft.Build.Utilities.Task
{
    [Required]
    public string ContainerBarcode { get; set; } = string.Empty;

    public int BarcodeCount { get; set; } = 1;

    [Output]
    public int TotalPatternLength { get; set; } = 0;

    public override bool Execute()
    {
        // How to find the shortest pattern in the barcode
        // 1. treat ? as a wildcard that can match any character
        // 2. Start with pattern of length 1
        // 3. Go by the length of the pattern until the entire barcode is covered
        // 4. When just slice of the pattern remains (i.e. less than the current pattern length), handle it appropriately
        //      match only the remaining characters
        // 5. Update pattern wildcards with real characters.
        // 6. If there is for example rr and we should match bb, fail
        // 7. If there is ?b and we need to match ab, replace ? with a.
        // 8. Increment the pattern length and repeat until the entire barcode is decoded.

        if (ContainerBarcode.Length > 2048)
        {
            Log.LogWarning("Container barcode is too long. Limiting pattern to 2048 characters.");
        }

        if (ContainerBarcode.Length > 64)
        {
            Log.LogMessage(MessageImportance.High, $"Starting to decode barcode {ContainerBarcode[..64]}");
        }
        else
        {
            Log.LogMessage(MessageImportance.High, $"Starting to decode barcode {ContainerBarcode}");
        }

        Span<char> pattern = stackalloc char[Math.Min(2048, ContainerBarcode.Length)];
        for (int i = 1; i <= ContainerBarcode.Length; i++)
        {
            // Get a slice of the barcode of length i
            // Fill with wildcards
            Span<char> slice = pattern[..i];
            slice.Fill('?');
            
            if (EvaluateBarcode(slice, ContainerBarcode.AsSpan()))
            {
                TotalPatternLength = i * BarcodeCount;

                Log.LogMessage(MessageImportance.High, $"Decoded pattern of length {i} for barcode {ContainerBarcode}");

                return true;
            }
        }

        Log.LogError("Failed to decode the container barcode for " + ContainerBarcode);
        return false;
    }

    private static bool EvaluateBarcode(Span<char> pattern, ReadOnlySpan<char> barcode)
    {
        int j = 0;
        for (; j < barcode.Length - pattern.Length + 1; j+=pattern.Length)
        {
            ReadOnlySpan<char> barcodeSlice = barcode.Slice(j, pattern.Length);
            if (!TryMatchPattern(pattern, barcodeSlice))
            {
                return false;
            }
        }

        // Check if there is a remaining slice at the end of the barcode
        int remaining = barcode.Length % pattern.Length;
        if (remaining > 0)
        {
            j = barcode.Length / pattern.Length * pattern.Length;
            // Slice the remaining part of the barcode
            // Slice the pattern to match the remaining length
            if (!TryMatchPattern(pattern[..remaining], barcode.Slice(j, remaining)))
            {
                return false;
            }
        }

        // Take the pattern as repeated slices and match against the barcode
        for (int i = 0; i < barcode.Length; i++)
        {
            int idx = i % pattern.Length;
            if (pattern[idx] != '?' && pattern[idx] != barcode[i])
            {
                if (barcode[i] == '?')
                    continue;

                return false;
            }

            if (pattern[idx] == '?')
            {
                pattern[idx] = barcode[i];
            }
        }

        return true;
    }

    private static bool TryMatchPattern(Span<char> pattern, ReadOnlySpan<char> barcodeSlice)
    {
        for (int i = 0; i < pattern.Length; i++)
        {
            if (pattern[i] != '?' && pattern[i] != barcodeSlice[i])
            {
                if (barcodeSlice[i] == '?')
                    continue;

                return false;
            }

            if (pattern[i] == '?')
            {
                pattern[i] = barcodeSlice[i];
            }
        }

        return true;
    }
}
