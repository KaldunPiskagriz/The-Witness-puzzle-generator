using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;

public static class Puzzle
{
    static GameObject puzzleGeometryHolder;
    static GameObject circlePrefab;
    static GameObject squarePrefab;

    const float minimalSizeScale = 50;
    const int minimalPuzzleSize = 3;
    const int defaultSpriteSize = 256;
    const int defaultScreenWidth = 1920;
    const int defaultScreenHeight = 1080;
    static readonly Vector3 halfScreen = new Vector3(defaultScreenWidth / 2, defaultScreenHeight / 2, 0);

    /// <summary>
    /// set of all 4 directions in (x, y) style. +y = up, +x = right, -y = down, -x = left 
    /// </summary>
    static public List<int2> DirectionsInt2 =
        new() {
            new int2(0, 1),
            new int2(1, 0),
            new int2(0, -1),
            new int2(-1, 0)};

    public static void SetPrefabs(GameObject puzzleGeometryHolder, GameObject circlePrefab, GameObject squarePrefab)
    {
        Puzzle.puzzleGeometryHolder = puzzleGeometryHolder;
        Puzzle.circlePrefab = circlePrefab;
        Puzzle.squarePrefab = squarePrefab;
    }

    public static void DrawGeomentry(PuzzleGeometry puzzle)
    {
        int puzzleFieldSize = (int)(Math.Min(defaultScreenHeight, defaultScreenWidth) * 0.8);
        float widthScale = (puzzleFieldSize / Math.Max(puzzle.puzzleSizeX, puzzle.puzzleSizeY)) / (puzzleFieldSize / minimalPuzzleSize) * 25;
        int tileSize = puzzleFieldSize / Math.Max(puzzle.puzzleSizeX, puzzle.puzzleSizeY);
        puzzle.puzzleFieldSize = puzzleFieldSize;
        puzzle.widthScale = widthScale;
        puzzle.tileSize = tileSize;
        puzzle.zeroPoint = new int2(puzzle.puzzleSizeX * tileSize / -2, puzzle.puzzleSizeY * tileSize / -2) + 
            new int2((int)halfScreen.x, (int)halfScreen.y);
        //clear previous puzzle
        for (int i = puzzleGeometryHolder.transform.childCount - 1; i >= 0; i--)
        {
            GameObject.Destroy(puzzleGeometryHolder.transform.GetChild(i).gameObject);
        }
        //draw grid
        for (int i = 0; i < puzzle.puzzleSizeX + 1; i++)
        {
            GameObject path = GameObject.Instantiate(squarePrefab, puzzleGeometryHolder.transform);
            path.transform.position = new Vector3(tileSize * i - puzzle.puzzleSizeX * tileSize / 2, 0, 0) + halfScreen;
            path.transform.localScale =
                new Vector3(widthScale, tileSize * puzzle.puzzleSizeY, 1);
        }
        for (int i = 0; i < puzzle.puzzleSizeY + 1; i++)
        {
            GameObject path = GameObject.Instantiate(squarePrefab, puzzleGeometryHolder.transform);
            path.transform.position = new Vector3(0, tileSize * i - puzzle.puzzleSizeY * tileSize / 2, 0) + halfScreen;
            path.transform.localScale =
                new Vector3(tileSize * puzzle.puzzleSizeX, widthScale, 1);
        }
        //draw corners
        GameObject corner;
        for(int i = -1; i <= 1; i+=2)
        {
            for(int j = -1; j <= 1; j+=2)
            {
                corner = GameObject.Instantiate(circlePrefab, puzzleGeometryHolder.transform);
                corner.transform.position = new Vector3(puzzle.puzzleSizeX * tileSize / 2 * i, puzzle.puzzleSizeY * tileSize / 2 * j, 0) + halfScreen;
                corner.transform.localScale = new Vector3(widthScale, widthScale, 1);
            }
        }
        puzzle.pathRadius = widthScale / 2;
        //draw entry point
        GameObject entryPoint = GameObject.Instantiate(circlePrefab, puzzleGeometryHolder.transform);
        entryPoint.transform.position = new Vector3(tileSize * puzzle.entryPoint.x - puzzle.puzzleSizeX * tileSize / 2, 
            tileSize * puzzle.entryPoint.y - puzzle.puzzleSizeY * tileSize / 2, 0) + halfScreen;
        entryPoint.transform.localScale = new Vector3(widthScale * 3f, widthScale * 3f, 1);
        puzzle.entryPointGO = entryPoint;
        puzzle.entryPointRadius = widthScale * 3f / 2f;
        //draw exit
        GameObject exitPath = GameObject.Instantiate(squarePrefab, puzzleGeometryHolder.transform);
        if (puzzle.exitDirection.y == 0)
            exitPath.transform.localScale = new Vector3(40, widthScale, 1);
        else
            exitPath.transform.localScale = new Vector3(widthScale, 40, 1);
        GameObject exitEnd = GameObject.Instantiate(circlePrefab, puzzleGeometryHolder.transform);
        exitEnd.transform.localScale = new Vector3(widthScale, widthScale, 1);
        exitPath.transform.position = new Vector3(
            puzzle.exitPoint.x * tileSize - puzzle.puzzleSizeX * tileSize / 2 + 20 * puzzle.exitDirection.x,
            puzzle.exitPoint.y * tileSize - puzzle.puzzleSizeY * tileSize / 2 + 20 * puzzle.exitDirection.y,
            0) + halfScreen;
        exitEnd.transform.position = new Vector3(
            puzzle.exitPoint.x * tileSize - puzzle.puzzleSizeX * tileSize / 2 + 40 * puzzle.exitDirection.x,
            puzzle.exitPoint.y * tileSize - puzzle.puzzleSizeY * tileSize / 2 + 40 * puzzle.exitDirection.y,
            0) + halfScreen;
    }

    public static PuzzleGeometry GeneratePuzzle(int sizeX = minimalPuzzleSize, int sizeY = minimalPuzzleSize)
    {
        //set puzzle size
        PuzzleGeometry puzzle = new();
        puzzle.puzzleSizeX = sizeX;
        puzzle.puzzleSizeY = sizeY;
        System.Random rand = new System.Random();
        //generate entry point position
        int2 entryPointSide = DirectionsInt2[rand.Next(0, DirectionsInt2.Count)];
        if (entryPointSide.x == 0)
            puzzle.entryPoint.x = rand.Next(0, sizeX + 1);
        else if (entryPointSide.x == -1)
            puzzle.entryPoint.x = 0;
        else if (entryPointSide.x == 1)
            puzzle.entryPoint.x = sizeX;
        if (entryPointSide.y == 0)
            puzzle.entryPoint.y = rand.Next(0, sizeY + 1);
        else if (entryPointSide.y == -1)
            puzzle.entryPoint.y = 0;
        else if (entryPointSide.y == 1)
            puzzle.entryPoint.y = sizeY;
        //generate exit position
        List<int2> possibleExitDirections = new();
        int2 exitPointSide = entryPointSide * -1;
        if (exitPointSide.x == 0)
            puzzle.exitPoint.x = rand.Next(0, sizeX + 1);
        else if (exitPointSide.x == -1)
        {
            puzzle.exitPoint.x = 0;
            possibleExitDirections.Add(new int2(-1, 0));
        }
        else if (exitPointSide.x == 1)
        {
            puzzle.exitPoint.x = sizeX;
            possibleExitDirections.Add(new int2(1, 0));
        }
        if (exitPointSide.y == 0)
            puzzle.exitPoint.y = rand.Next(0, sizeY + 1);
        else if (exitPointSide.y == -1)
        {
            puzzle.exitPoint.y = 0;
            possibleExitDirections.Add(new int2(0, -1));
        }
        else if (exitPointSide.y == 1)
        {
            puzzle.exitPoint.y = sizeY;
            possibleExitDirections.Add(new int2(0, 1));
        }
        puzzle.exitDirection = possibleExitDirections[rand.Next(possibleExitDirections.Count)];
        //generate puzzle geometry
        puzzle.geometry = new PuzzleJunction[sizeY + 1, sizeX + 1]; //(y, x); (0, 0) is left down corner; +x = →; +y = ↑; 
        for(int i = 0; i <= sizeY; i++)
        {
            for(int j = 0; j <= sizeX; j++)
            {
                puzzle.geometry[i, j] = new PuzzleJunction();
            }
        }
        for (int i = 0; i <= sizeY; i++)
        {
            for (int j = 0; j <= sizeX; j++)
            {
                puzzle.geometry[i, j].position = new int2(j, i);
                foreach(var dir in DirectionsInt2)
                {
                    int2 testPos = puzzle.geometry[i, j].position + dir;
                    if (testPos.x < 0 || testPos.x >= sizeX + 1 || testPos.y < 0 || testPos.y >= sizeY + 1) continue;
                    puzzle.geometry[i, j].neighbors.Add(new PuzzleNeighbour(dir, puzzle.geometry[testPos.y, testPos.x]));
                }
            }
        }
        return puzzle;
    }

    public class PuzzleGeometry
    {
        public int puzzleSizeX; //size in tiles, size in lines = sizeX + 1
        public int puzzleSizeY;
        public float2 entryPoint;
        public int2 exitPoint;
        public int2 exitDirection;
        /// <summary>
        /// 2-dimensional array of PuzzleJunctions in (y, x) style; (0, 0) is left down corner; +x = →; +y = ↑; 
        /// </summary>
        public PuzzleJunction[,] geometry;
        public float entryPointRadius;
        public float pathRadius;

        public GameObject entryPointGO;

        public int puzzleFieldSize;
        public float widthScale;
        public int tileSize;
        public int2 zeroPoint;
    }

    public class PuzzleJunction
    {
        /// <summary>
        /// position in puzzle in (x, y) style
        /// </summary>
        public int2 position;
        public List<PuzzleNeighbour> neighbors;

        public PuzzleJunction() : this(int2.zero) { }

        public PuzzleJunction(int2 position)
        {
            this.position = position;
            neighbors = new();
        }
    }

    public class PuzzleNeighbour
    {
        public int2 direction;
        public PuzzleJunction neighbour;

        public PuzzleNeighbour() : this(int2.zero, null) { }

        public PuzzleNeighbour(int2 direction, PuzzleJunction neighbour)
        {
            this.direction = direction;
            this.neighbour = neighbour;
        }
    }
}