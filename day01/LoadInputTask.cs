using Microsoft.Build.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

#nullable enable

[MSBuildMultiThreadableTask]
public class LoadInputTask : Microsoft.Build.Utilities.Task
{
    [Required]
    public string? Path { get; set; }

    [Output]
    public ITaskItem[] CountItems { get; set; } = [];
    
    public override bool Execute()
    {
        if (!File.Exists(Path))
        {
            this.Log.LogMessage("File not found: {0}", Path);
            return false;
        }

        string[] lines = File.ReadAllLines(Path);
        var counts = lines
            .GroupBy(x => x)
            .Select(g =>
            {
                var item = new Microsoft.Build.Utilities.TaskItem(g.Key);
                item.SetMetadata("Count", g.Count().ToString());
                return (ITaskItem)item;
            })
            .ToArray();

        CountItems = counts;
        
        // int mul = 1;
        // foreach (var pair in counts.OrderByDescending(p => p.Value).Take(3))
        // {
        //     mul *= int.Parse(pair.Key);
        // }
        //
        // this.Log.LogMessage(MessageImportance.High, "Result: {0}", mul);
        
        return true;
    }
}