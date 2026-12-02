namespace day02;

public static class Utils
{
    public const int R = 0;
    public const int O = 1;
    public const int Y = 2;
    public const int G = 3;
    public const int B = 4;
    public const int V = 5;

    public static int[,] CreateDistanceMatrix()
    {
        int[,] distanceMatrix = new int[6, 6];
        // initialize the matrix with appropriate distances
        // r, o, y, g, b, v
        distanceMatrix[0, 0] = 6; // r to r
        distanceMatrix[0, 1] = 1; // r to o
        distanceMatrix[0, 2] = 2; // r to y
        distanceMatrix[0, 3] = 3; // r to g
        distanceMatrix[0, 4] = 4; // r to b
        distanceMatrix[0, 5] = 5; // r to v

        distanceMatrix[1, 0] = 5; // o to r
        distanceMatrix[1, 1] = 6; // o to o
        distanceMatrix[1, 2] = 1; // o to y
        distanceMatrix[1, 3] = 2; // o to g
        distanceMatrix[1, 4] = 3; // o to b
        distanceMatrix[1, 5] = 4; // o to v

        distanceMatrix[2, 0] = 4; // y to r
        distanceMatrix[2, 1] = 5; // y to o
        distanceMatrix[2, 2] = 6; // y to y
        distanceMatrix[2, 3] = 1; // y to g
        distanceMatrix[2, 4] = 2; // y to b
        distanceMatrix[2, 5] = 3; // y to v

        distanceMatrix[3, 0] = 3; // g to r
        distanceMatrix[3, 1] = 4; // g to o
        distanceMatrix[3, 2] = 5; // g to y
        distanceMatrix[3, 3] = 6; // g to g
        distanceMatrix[3, 4] = 1; // g to b
        distanceMatrix[3, 5] = 2; // g to v

        distanceMatrix[4, 0] = 2; // b to r
        distanceMatrix[4, 1] = 3; // b to o
        distanceMatrix[4, 2] = 4; // b to y
        distanceMatrix[4, 3] = 5; // b to g
        distanceMatrix[4, 4] = 6; // b to b
        distanceMatrix[4, 5] = 1; // b to v

        distanceMatrix[5, 0] = 1; // v to r
        distanceMatrix[5, 1] = 2; // v to o
        distanceMatrix[5, 2] = 3; // v to y
        distanceMatrix[5, 3] = 4; // v to g
        distanceMatrix[5, 4] = 5; // v to b
        distanceMatrix[5, 5] = 6; // v to v

        return distanceMatrix;
    }
}
