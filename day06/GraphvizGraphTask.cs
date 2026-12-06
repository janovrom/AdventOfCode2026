using Microsoft.Build.Framework;

namespace day06;

public sealed class GraphvizGraphTask : Microsoft.Build.Utilities.Task
{
    [Required]
    public string InputFile { get; set; } = string.Empty;

    [Required]
    public string OutputFile { get; set; } = string.Empty;

    public bool AddPart2Styles { get; set; }

    public override bool Execute()
    {
        if (!File.Exists(InputFile))
        {
            Log.LogError("Input file does not exist: {0}", InputFile);
            return false;
        }

        var lines = File.ReadAllLines(InputFile);
        var graph = new List<string>(lines.Length * 2)
        {
            "graph G {"
        };

        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index].Trim();
            if (line.Length == 0)
            {
                continue;
            }

            var separatorIndex = line.IndexOf('-');
            if (separatorIndex <= 0 || separatorIndex == line.Length - 1)
            {
                Log.LogError(
                    "{0}({1}): Invalid graph entry '{2}'. Expected x-y,w,z.",
                    InputFile,
                    index + 1,
                    line);
                return false;
            }

            var source = line[..separatorIndex].Trim();
            var targets = line[(separatorIndex + 1)..]
                .Split(',', StringSplitOptions.TrimEntries);

            if (source.Length == 0 ||
                targets.Length == 0 ||
                targets.Any(string.IsNullOrEmpty))
            {
                Log.LogError(
                    "{0}({1}): Invalid graph entry '{2}'. Nodes cannot be empty.",
                    InputFile,
                    index + 1,
                    line);
                return false;
            }

            foreach (var target in targets)
            {
                graph.Add($"    \"{Escape(source)}\" -- \"{Escape(target)}\";");
            }
        }

        if (AddPart2Styles)
        {
            graph.Add("    \"1\" [style=filled, fillcolor=red];");
            graph.Add("    \"2\" [style=filled, fillcolor=gold];");
            graph.Add("    \"3\" [style=filled, fillcolor=deepskyblue];");
            graph.Add("    \"2026\" [style=filled, fillcolor=limegreen];");
        }

        graph.Add("}");

        var outputDirectory = Path.GetDirectoryName(OutputFile);
        if (!string.IsNullOrEmpty(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        File.WriteAllLines(OutputFile, graph);
        Log.LogMessage(
            MessageImportance.High,
            "Generated {0} from {1}",
            OutputFile,
            InputFile);
        return true;
    }

    private static string Escape(string node) =>
        node.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal);
}
