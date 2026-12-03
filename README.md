# Collection of solutions for Advent of Code 2026
This year, I found out that msbuild (and dotnet as proxy) can actually use Roslyn tasks as build steps, so lets see how far we can get with those.

## Day 01
The solution is clear. It's just counting and sorting. The problem was the msbuild. There is no IntelliSense, there is huge difference between .net11 for runtime and .netstandard APIs that the tasks use. 

## Day 02
That's a selection sort on top of the program, that's it. he biggest caveat here was that my `dotnet build` command had to be run with `dotnet build -nodeReuse:false` as it didn't unload old dll. 

Also I can get free performance evaluation using `dotnet build --tl:off -clp:PerformanceSummary`! `tl` for actually getting the input that get swallowed by my terminal.

I've included more "optimized" version that first processes the data and then uses existing task for moving robot. The optimization is knowing that if we are in a state, the best option is to get all states (loops are the most expensive) and sweep them all at once. If there is no loop, just find second furthest waypoint from the distance matrix (and repeat if it is not found). Which sounds like LINQ and groups, doesn't it?

The input for these was also separated to its own task so that it's not included during operations like clean and can be used as arguments for other tasks.


## Day 03
This one was fun. Especially since we got a lot of example inputs upon which we can write tests: That means more msbuild tasks!

For the first part, my thinking was along these lines... Ok, it's a grid, it's a square. That's a diagonal from each point. Very simple solution. Except... it didn't work, yet I was sure the math is correct. Well, I copied the input twice into my input file.

For part two, it was a bit harder. How can you rotate diagonal? Diagonal is never clearly rotated in 2D grid (that's why we get so many algorithms for drawing lines). Then I was thinking, ok we could draw a circle around it, but then how do you walk the circle and check? But you can circumscribe a circle around a square and all points then must lie on the circle. How to get the second point? In 2D it's just direction with one sign flipped. 