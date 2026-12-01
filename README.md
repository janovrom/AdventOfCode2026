# Collection of solutions for Advent of Code 2026
This year, I found out that msbuild (and dotnet as proxy) can actually use Roslyn tasks as build steps, so lets see how far we can get with those.

## Day 01
The solution is clear. It's just counting and sorting. The problem was the msbuild. There is no IntelliSense, there is huge difference between .net11 for runtime and .netstandard APIs that the tasks use. 
