using System;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace day05;

public class ReadInputTask : Microsoft.Build.Utilities.Task
{
    [Required]
    public string OperationString { get; set; } = string.Empty;

    [Output]
    public ITaskItem[] Operations { get; set; } = [];

    public override bool Execute()
    {
        string[] operations = OperationString.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        Operations = new TaskItem[operations.Length];
        for (int i = 0; i < operations.Length; i++)
        {
            Operations[i] = new TaskItem(operations[i]);
        }

        Log.LogMessage(MessageImportance.Normal, $"Read {operations.Length} operations from input.");

        return true;
    }
}
