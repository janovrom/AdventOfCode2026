using System;
using System.IO;
using System.Linq;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day08;

public class HashTask : Microsoft.Build.Utilities.Task
{
    [Required]
    public string FilePath { get; set; } = string.Empty;

    public bool OutputStepsLog { get; set; } = false;

    public override bool Execute()
    {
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
        int passwordStart = int.Parse(lines[1]);
        int passwordLength = int.Parse(lines[2]);

        AppendStepLog($"Seed: {seed}");
        AppendStepLog($"Password start: {passwordStart}");
        AppendStepLog($"Password length: {passwordLength}");

        string password = Hash(seed.ToList(), passwordStart, passwordLength);

        Log.LogMessage(MessageImportance.High, $"Password: {password}");

        return true;
    }

    private string Hash(List<char> hash, int start, int length)
    {
        // Evaluate
        // 1. Start from the n
        // 2. Take n characters from start
        // 3. Append them in reverse order

        int n = 1;
        while (hash.Count < start + length)
        {
            AppendStepLog($"Step {n}:");
            AppendHashLog(hash);
            AppendStepLogUnderline(start: n - 1, length: n);

            // Append the next n characters in reverse order
            var nextChars = hash.Skip(n - 1).Take(n).Reverse();
            hash.AddRange(nextChars);
            AppendStepLogOverline(hash, start: hash.Count - n, length: n);
            AppendHashLog(hash);
            
            n++;
        }

        AppendStepLog($"Final hash and password segment:");
        AppendHashLog(hash);
        AppendStepLogUnderline(start: start - 1, length: length);

        return new string([.. hash.Skip(start - 1).Take(length)]);
    }

    private void AppendStepLog(string message)
    {
        if (OutputStepsLog)
        {
            Log.LogMessage(MessageImportance.Normal, message);
        }
    }

    private void AppendHashLog(List<char> message)
    {
        if (OutputStepsLog)
        {
            Log.LogMessage(MessageImportance.Normal, new string([.. message]));
        }
    }

    private void AppendStepLogUnderline(int start, int length)
    {
        if (OutputStepsLog)
        {
            Log.LogMessage(MessageImportance.Normal, new string(' ', start) + new string('^', length));
        }
    }

    private void AppendStepLogOverline(List<char> hash, int start, int length)
    {
        if (OutputStepsLog)
        {
            Log.LogMessage(MessageImportance.Normal, new string(' ', start) + new string('V', length));
        }
    }
}
