using Microsoft.Build.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

#nullable enable

[MSBuildMultiThreadableTask]
public class CountFirstX : Microsoft.Build.Utilities.Task
{
    [Required] public ITaskItem[] Counts { get; set; } = [];
    
    public bool Descending { get; set; }
    
    public override bool Execute()
    {
        int mul = 1;

        var ordered = Descending
            ? Counts.OrderByDescending(x => int.Parse(x.GetMetadata("Count")))
            : Counts.OrderBy(x => int.Parse(x.GetMetadata("Count")));

        foreach (var item in ordered.Take(3))
        {
            mul *= int.Parse(item.ItemSpec);
        }
        
        this.Log.LogMessage(MessageImportance.High, "Result: {0}", mul);
        
        return true;
    }
}