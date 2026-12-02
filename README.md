# Collection of solutions for Advent of Code 2026
This year, I found out that msbuild (and dotnet as proxy) can actually use Roslyn tasks as build steps, so lets see how far we can get with those.

## Day 01
The solution is clear. It's just counting and sorting. The problem was the msbuild. There is no IntelliSense, there is huge difference between .net11 for runtime and .netstandard APIs that the tasks use. 

## Day 02
That's a selection sort on top of the program, that's it. he biggest caveat here was that my `dotnet build` command had to be run with `dotnet build -nodeReuse:false` as it didn't unload old dll. 

Also I can get free performance evaluation using `dotnet build --tl:off -clp:PerformanceSummary`! `tl` for actually getting the input that get swallowed by my terminal.

I've included more "optimized" version that first processes the data and then uses existing task for moving robot. The optimization is knowing that if we are in a state, the best option is to get all states (loops are the most expensive) and sweep them all at once. If there is no loop, just find second furthest waypoint from the distance matrix (and repeat if it is not found). Which sounds like LINQ and groups, doesn't it?

The input for these was also separated to its own task so that it's not included during operations like clean and can be used as arguments for other tasks.
