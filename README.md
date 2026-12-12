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

## Day 04
I was very confused at first, thinking about how to make binary searches, but then instead of search I though of creating a pattern from wildcards that just have to match each part in the barcode. Few overwrite rules and indexing issues later, I got the full set of test input running.

But then came the dreaded input itself. It failed on two character one `gb`. Why? Indexing on pattern creation, I had less instead of less or equal. Haaa... Ok, but after that I had a number, but it was wrong answer. I added validation logic to check if the pattern truly matches and it did, yet the answer is wrong? Because msbuild (or my setup) reads all the input lines, puts it into property and msbuild will batch the items! And many of my inputs were repeated so I added `BarcodeCount="@(InputBarcodes->Count())"` and multiplied the pattern length by count.

Part 2 was just scary, because I was using stackalloc. So I disabled length checking and ran it praying. It worked.

EDIT: I run some simplification on the code. Still produces the same result; it was the original secondary check of correctness in `EvaluateBarcode` afterall. But the assignment was replaced with `ref` for direct change. Plus some display improvements.

## Day 05
Straightforward and easy. Just keep the seen values so you don't iterate too much. This was nice use-case for .net 11 union types.

The only issue was building this on Windows: the usual `-nodeReuse:false` didn't work and the msbuild was not able to overwrite the dll and failed. Flag `--disable-build-servers` worked here.

Ok, so the current structure didn't work for me. Having issues with build, having to restart and provide flags is wrong. I've restructured the projects to have one runner project, all solutions are retrospectively class libraries and do not run the targets after build.

## Day 06
Inspect your input and test input, realize, it's just a graphviz solution. Experiment with fdp, nop, circo, and arrive to neato to plot the image. Solution is then navigating in the image:
![day06-solution](./day06/graphviz.png)

## Day 07

I was happy when part 1 worked like charm. Then part 2 came and there is no solution for X. I've checked the input, but X can't be resolved. I was thinking maybe there is something that can be seen from the graph. Got AI to generate graphs and there you could see that you have wonderful tree for `shovel` but nothing for `x`. Only unresolvable leaves. I've implemented the reducing thinking maybe iteratively you could get it. But no, graph was simplified but still insane. 

![neato-graph-for-input](./day07/graphviz-input.png)

That got me thinking along the lines of ILP and matrices -> it's just set of equations for Gaussian. I am not implementing that (wouldn't even know how), so NumPy to the rescue with data transformation. I am just happy to figure out what is the solution.

## Day 08
I was prepared! Seeing the wording, I was sure I can handle the bytes coming in part 2, clean disk, using msbuild, ideal for putting stuff on disk. Then 1e14 arrived...

I was sure there must be some recursion with caching, or periodic repetition. I've focused on the periodicity. I've read about hashing, Knuth-Morris-Pratt, parity flipping and matching, factor complexity... nothing. Didn't felt like it matches this problem. I needed something that for position `x` tells you it came from `y`. And the answer was just the formula `n(n - 1) / 2`. That's the range you add at every iteration and we just need to walk backwards.

## Day 09
The first part was simple. Just properly follow the rules. Second part? I needed to search for what that problem is. One circuit? All visited exactly once? It looks like its Hamiltonian cycle. I let the AI make a solver for it instead of converting to different format and testing some tool online. Getting to understand what the problem is was enough for me.

## Day 10
That's going for broadcasting right? The first part is simple search so part 2 will be broadcasting to all robots at once, right?

It was and now I have been waiting for 20 minutes for the second maze in my input :D After several rounds of pruning (and reporting made, so that I can see what is taking up the space), I got nice results within seconds. First, I reused the solution from part 1 to get distances from flood fill, but from the end. That serves as one term for the heuristic in priority queue: prioritize smallest distance to the end plus shortest number of steps. Not sure if it's A*, but the rank heuristic ended the same.

## Day 11
Follow instructions and get the result. Part 1 was very straightforward. For part 2, I first tried brute-forcing some ranges to see how the output behaves. I found a range for 2026 but it was extremely big. All the other places were just linear. That got me thinking about ranges and one AoC task I've previously did - merging ranges and doing it in reverse. If we know the final number, we can just apply math, it's all just addition, so we just transform the value. In case of condition. We split the space into two - where evaluated and when skipped. That gives two values and the next split is done for all of them. And that's it, evaluate ranges, merge them (even the test input had some ranges like 421-424) so that we don't explode the space.

## Day 12
For this puzzle, the understanding was "easier" than the actual implementation. With the amounts right away for part 1 it was clear I can't just recursively solve this in memory. I've noticed that every maze in the input has 4 entrances/exits and not all have to be connected. That means it's possible to evaluate it one by one and collapse. More in the task itself, since I tend to write down a lot in the code before actually writing it.

I am attaching investigation into the input data. By all logic, just taking the 5x5 recursive layout and taking only the 4 middle entrances should not be enough. But based on the data, all the other are dead ends.