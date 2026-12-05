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
        if (ContainerBarcode.Length > 2048)
        {
            Log.LogMessage(MessageImportance.Normal, "Container barcode is too long. Limiting pattern to 2048 characters.");
        }

        string displayBarcode = ContainerBarcode;
        if (ContainerBarcode.Length > 64)
        {
            displayBarcode = ContainerBarcode[..64];
        }
        
        Log.LogMessage(MessageImportance.Normal, $"Starting to decode barcode {displayBarcode}");

        Span<char> pattern = stackalloc char[Math.Min(2048, ContainerBarcode.Length)];
        for (int patternLength = 1; patternLength <= ContainerBarcode.Length; patternLength++)
        {
            Span<char> candidate = pattern[..patternLength];
            candidate.Fill('?');
            
            if (EvaluateBarcode(candidate, ContainerBarcode.AsSpan()))
            {
                TotalPatternLength = patternLength * BarcodeCount;

                Log.LogMessage(MessageImportance.Normal, $"Decoded pattern of length {patternLength} for barcode {displayBarcode}");

                return true;
            }
        }

        Log.LogError("Failed to decode the container barcode for " + displayBarcode);
        return false;
    }

    private static bool EvaluateBarcode(Span<char> pattern, ReadOnlySpan<char> barcode)
    {
        for (int i = 0; i < barcode.Length; i++)
        {
            char observed = barcode[i];
            if (observed == '?')
            {
                continue;
            }

            ref char expected = ref pattern[i % pattern.Length];
            if (expected == '?')
            {
                expected = observed;
            }
            else if (expected != observed)
            {
                return false;
            }
        }

        return true;
    }
}
