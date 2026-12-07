using Microsoft.Build.Framework;

namespace day07;

public sealed class GraphvizGraphTask : Microsoft.Build.Utilities.Task
{
    [Required]
    public string InputFile { get; set; } = string.Empty;

    [Required]
    public string OutputFile { get; set; } = string.Empty;

    public string Root { get; set; } = string.Empty;

    public bool IncludeDependents { get; set; }

    public override bool Execute()
    {
        if (!File.Exists(InputFile))
        {
            Log.LogError("Input file does not exist: {0}", InputFile);
            return false;
        }

        if (Path.GetFullPath(InputFile) == Path.GetFullPath(OutputFile))
        {
            Log.LogError("Input and output files must be different: {0}", InputFile);
            return false;
        }

        var lines = File.ReadAllLines(InputFile);
        var entries = new List<(int LineNumber, string Text, string Name, string[] Dependencies)>();
        var defined = new HashSet<string>(StringComparer.Ordinal);
        var referenced = new HashSet<string>(StringComparer.Ordinal);

        for (int index = 0; index < lines.Length; index++)
        {
            var line = lines[index].Trim();
            if (line.Length == 0)
                continue;

            ReduceTask.Instruction instruction;
            try
            {
                instruction = ReduceTask.ParseInstruction(line);
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
            {
                Log.LogError("{0}({1}): Invalid instruction '{2}': {3}", InputFile, index + 1, line, ex.Message);
                return false;
            }

            var name = ReduceTask.AsName(instruction);
            string[] dependencies = instruction switch
            {
                ReduceTask.Place => [],
                ReduceTask.Move move => [move.From],
                ReduceTask.InBetween between => [between.X, between.Y],
            };
            defined.Add(name);
            referenced.UnionWith(dependencies);
            entries.Add((index + 1, line, name, dependencies));
        }

        var visibleNames = new HashSet<string>(defined, StringComparer.Ordinal);
        visibleNames.UnionWith(referenced);
        var visibleEntries = entries;
        if (Root.Length > 0)
        {
            if (!visibleNames.Contains(Root))
            {
                Log.LogError("Graph root '{0}' was not found in {1}.", Root, InputFile);
                return false;
            }

            var definitions = entries.Select((entry, index) => (entry, index))
                .ToLookup(item => item.entry.Name, item => item.index, StringComparer.Ordinal);
            var dependents = entries.SelectMany((entry, index) =>
                    entry.Dependencies.Select(dependency => (dependency, index)))
                .ToLookup(item => item.dependency, item => item.index, StringComparer.Ordinal);
            var includedEntries = new HashSet<int>();
            visibleNames = new HashSet<string>(StringComparer.Ordinal) { Root };
            var pending = new Queue<string>();
            pending.Enqueue(Root);

            while (pending.TryDequeue(out var name))
            {
                var matchingEntries = IncludeDependents
                    ? definitions[name].Concat(dependents[name])
                    : definitions[name];
                foreach (var index in matchingEntries)
                {
                    if (!includedEntries.Add(index))
                        continue;

                    var entry = entries[index];
                    foreach (var relatedName in entry.Dependencies.Prepend(entry.Name))
                    {
                        if (visibleNames.Add(relatedName))
                            pending.Enqueue(relatedName);
                    }
                }
            }

            visibleEntries = entries.Where((_, index) => includedEntries.Contains(index)).ToList();
        }

        var label = Root.Length == 0
            ? "Day 07 reduced dependencies"
            : IncludeDependents ? $"{Root} connected relationships" : $"{Root} dependencies";
        var graph = new List<string>
        {
            "digraph dependencies {",
            $"  graph [rankdir=LR, label=\"{Escape(label)}: name -> instruction -> dependencies\", labelloc=t];",
            "  node [fontname=\"Helvetica\"];"
        };

        foreach (var name in visibleNames.Order(StringComparer.Ordinal))
        {
            var style = name == "X"
                ? ", style=filled, fillcolor=gold"
                : !defined.Contains(name) ? ", style=filled, fillcolor=lightsalmon" : "";
            graph.Add($"  \"name:{Escape(name)}\" [shape=ellipse, label=\"{Escape(name)}\"{style}];");
        }

        foreach (var entry in visibleEntries)
        {
            var rule = $"line:{entry.LineNumber}";
            graph.Add($"  \"{rule}\" [shape=box, label=\"{entry.LineNumber}: {Escape(entry.Text)}\"];");
            graph.Add($"  \"name:{Escape(entry.Name)}\" -> \"{rule}\";");
            foreach (var dependency in entry.Dependencies)
                graph.Add($"  \"{rule}\" -> \"name:{Escape(dependency)}\";");
        }

        graph.Add("}");
        File.WriteAllLines(OutputFile, graph);
        Log.LogMessage(MessageImportance.High, "Generated {0} from {1}", OutputFile, InputFile);
        return true;
    }

    private static string Escape(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal);
}
