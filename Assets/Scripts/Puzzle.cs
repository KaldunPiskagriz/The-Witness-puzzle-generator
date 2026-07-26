using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

public static class Puzzle
{
    public const int minimalPuzzleSize = 3;
    /// <summary>
    /// set of all 4 directions in (x, y) style. +y = up, +x = right, -y = down, -x = left 
    /// </summary>
    static public List<Vector2Int> DirectionsVector2Int =
        new() {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0)};

    public static PuzzleGeometry GeneratePuzzle(PuzzleGenerationSettings settings)
    {
        //set puzzle size
        PuzzleGeometry puzzle = new();
        puzzle.puzzleSizeX = settings.sizeX;
        puzzle.puzzleSizeY = settings.sizeY;
        System.Random rand = new System.Random();
        //generate entry point position
        Vector2Int entryPointSide = DirectionsVector2Int[rand.Next(0, DirectionsVector2Int.Count)];
        if (entryPointSide.x == 0)
            puzzle.entryPoint.x = rand.Next(0, settings.sizeX + 1);
        else if (entryPointSide.x == -1)
            puzzle.entryPoint.x = 0;
        else if (entryPointSide.x == 1)
            puzzle.entryPoint.x = settings.sizeX;
        if (entryPointSide.y == 0)
            puzzle.entryPoint.y = rand.Next(0, settings.sizeY + 1);
        else if (entryPointSide.y == -1)
            puzzle.entryPoint.y = 0;
        else if (entryPointSide.y == 1)
            puzzle.entryPoint.y = settings.sizeY;
        //generate exit position
        List<Vector2Int> possibleExitDirections = new();
        Vector2Int exitPointSide = entryPointSide * -1;
        if (exitPointSide.x == 0)
            puzzle.exitPoint.x = rand.Next(0, settings.sizeX + 1);
        else if (exitPointSide.x == -1)
        {
            puzzle.exitPoint.x = 0;
            possibleExitDirections.Add(new Vector2Int(-1, 0));
        }
        else if (exitPointSide.x == 1)
        {
            puzzle.exitPoint.x = settings.sizeX;
            possibleExitDirections.Add(new Vector2Int(1, 0));
        }
        if (exitPointSide.y == 0)
            puzzle.exitPoint.y = rand.Next(0, settings.sizeY + 1);
        else if (exitPointSide.y == -1)
        {
            puzzle.exitPoint.y = 0;
            possibleExitDirections.Add(new Vector2Int(0, -1));
        }
        else if (exitPointSide.y == 1)
        {
            puzzle.exitPoint.y = settings.sizeY;
            possibleExitDirections.Add(new Vector2Int(0, 1));
        }
        puzzle.exitDirection = possibleExitDirections[rand.Next(possibleExitDirections.Count)];
        //generate puzzle geometry
        puzzle.geometry = new PuzzleJunction[settings.sizeY + 1, settings.sizeX + 1]; //(y, x); (0, 0) is left down corner; +x = →; +y = ↑; 
        for(int i = 0; i <= settings.sizeY; i++)
        {
            for(int j = 0; j <= settings.sizeX; j++)
            {
                puzzle.geometry[i, j] = new PuzzleJunction();
            }
        }
        for (int i = 0; i <= settings.sizeY; i++)
        {
            for (int j = 0; j <= settings.sizeX; j++)
            {
                puzzle.geometry[i, j].position = new Vector2Int(j, i);
                foreach(var dir in DirectionsVector2Int)
                {
                    Vector2Int testPos = puzzle.geometry[i, j].position + dir;
                    if (testPos.x < 0 || testPos.x >= settings.sizeX + 1 || testPos.y < 0 || testPos.y >= settings.sizeY + 1) continue;
                    puzzle.geometry[i, j].neighbors.Add(new PuzzleNeighbour(dir, puzzle.geometry[testPos.y, testPos.x]));
                }
            }
        }
        //generate figures
        puzzle.figures = new List<PuzzleFigure>();
        //end
        return puzzle;
    }

    public class PuzzleGeometry
    {
        public int puzzleSizeX; //size in tiles, size in lines = sizeX + 1
        public int puzzleSizeY;
        public Vector2 entryPoint;
        public Vector2Int exitPoint;
        public Vector2Int exitDirection;
        public Vector2Int exitWorldPosition;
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
        public Vector2Int zeroPoint;

        public List<PuzzleFigure> figures;
    }

    public class PuzzleJunction
    {
        /// <summary>
        /// position in puzzle in (x, y) style
        /// </summary>
        public Vector2Int position;
        public List<PuzzleNeighbour> neighbors;

        public PuzzleJunction() : this(Vector2Int.zero) { }

        public PuzzleJunction(Vector2Int position)
        {
            this.position = position;
            neighbors = new();
        }
    }

    public class PuzzleNeighbour
    {
        public Vector2Int direction;
        public PuzzleJunction neighbour;

        public PuzzleNeighbour() : this(Vector2Int.zero, null) { }

        public PuzzleNeighbour(Vector2Int direction, PuzzleJunction neighbour)
        {
            this.direction = direction;
            this.neighbour = neighbour;
        }
    }

    public class PuzzleFigure
    {
        /// <summary>
        /// position in puzzle squares between junctions in (x, y) style, (0, 0) is left down corner; +x = →; +y = ↑; 
        /// </summary>
        public Vector2Int position;
    }

    public struct PuzzleGenerationSettings
    {
        public int sizeX;
        public int sizeY;

        public static PuzzleGenerationSettings defaults {
            get {
                PuzzleGenerationSettings defaults = new PuzzleGenerationSettings();
                defaults.sizeX = minimalPuzzleSize;
                defaults.sizeY = minimalPuzzleSize;
                return defaults;
            }
        }

        public PuzzleGenerationSettings(int sizeX, int sizeY)
        {
            this.sizeX = sizeX;
            this.sizeY = sizeY;
        }
    }
}