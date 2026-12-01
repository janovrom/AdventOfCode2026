var counts = File.ReadAllLines("test_input.txt")
    .GroupBy(x => x)
    .Select(group => group.Count())
    .ToArray();

Console.WriteLine($"{counts.Length} items");
