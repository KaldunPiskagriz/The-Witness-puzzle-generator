using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

public class PuzzlleController : MonoBehaviour
{
    [SerializeField]
    GameObject puzzleGeometryHolder;
    [SerializeField]
    GameObject circlePrefab;
    [SerializeField]
    GameObject squarePrefab;

    bool isDrawing = false;
    Puzzle.PuzzleJunction currentJunction = null;
    int2 drawingDirection = int2.zero;

    Puzzle.PuzzleGeometry currentPuzzle;

    void Start()
    {
        Puzzle.SetPrefabs(puzzleGeometryHolder, circlePrefab, squarePrefab);
        GenerateNewPuzzle();
    }

    void Update()
    {
        if(Mouse.current.leftButton.isPressed && !isDrawing)
        {

        }
    }

    public void GenerateNewPuzzle() 
    { 
        currentPuzzle = Puzzle.GeneratePuzzle();
        Puzzle.DrawGeomentry(currentPuzzle);
    }

    void StartDrawing()
    {

    }

}
