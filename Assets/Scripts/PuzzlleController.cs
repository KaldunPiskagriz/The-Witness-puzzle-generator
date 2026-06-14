using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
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

    [SerializeField]
    InputActionReference mouseButtonPress;

    [SerializeField]
    GameObject debugText;

    enum DrawingState
    {
        None,
        ChoosingDirection,
        OnPath
    }
    DrawingState drawingState = DrawingState.None;
    Puzzle.PuzzleJunction currentJunction = null;
    int2 currentJunctionWorldPosition { get 
        {
            return PuzzlePositionToWorld(currentPuzzle, currentJunction.position);
        } 
        set
        {
            currentJunctionWorldPosition = value;
        }
    }
    int2 drawingDirection = int2.zero;
    List<Puzzle.PuzzleJunction> currentPath = new();
    int2 currentEndPoint = int2.zero;
    int2 nextJunctionPosition = new int2(-1, -1);

    Puzzle.PuzzleGeometry currentPuzzle;

    void Start()
    {
        mouseButtonPress.action.started += HandleMouseButtonPress;
        Puzzle.SetPrefabs(puzzleGeometryHolder, circlePrefab, squarePrefab);
        GenerateNewPuzzle();
    }

    void Update()
    {
        if(drawingState == DrawingState.OnPath)
        {
            //if(!nextJunctionPosition.Equals(new int2(-1, -1)))
            //{
                Vector2 mousePosition = Mouse.current.position.ReadValue();
                int2 nextPos = PuzzlePositionToWorld(currentPuzzle, nextJunctionPosition);
                Vector2 mouseRelativePos = mousePosition - new Vector2(nextPos.x, nextPos.y);
                if (mouseRelativePos.magnitude < currentPuzzle.pathRadius * 2)
                {
                    drawingState = DrawingState.ChoosingDirection;
                    currentJunction = currentPuzzle.geometry[nextJunctionPosition.y, nextJunctionPosition.x];
                    currentPath.Add(currentJunction);
                }
                else
                {
                    nextPos = PuzzlePositionToWorld(currentPuzzle, currentJunction.position);
                    mouseRelativePos = mousePosition - new Vector2(nextPos.x, nextPos.y);
                    if (mouseRelativePos.magnitude < currentPuzzle.pathRadius * 2)
                    {
                        drawingState = DrawingState.ChoosingDirection;
                    }
                }
            //}
        }

        if(drawingState == DrawingState.ChoosingDirection)
        {
            Vector2 mousePosition = Mouse.current.position.ReadValue();
            Vector2 mouseRelativePos = mousePosition - new Vector2(currentJunctionWorldPosition.x, currentJunctionWorldPosition.y);
            if(mouseRelativePos.magnitude < currentPuzzle.pathRadius * 2)
            {
                int2 testDirection = int2.zero;
                if (Math.Abs(mouseRelativePos.x) > Math.Abs(mouseRelativePos.y))
                    testDirection = new int2(Math.Sign(mouseRelativePos.x), 0);
                else
                    testDirection = new int2(0, Math.Sign(mouseRelativePos.y));
                if(currentJunction.neighbors.Any(item => item.direction.Equals(testDirection)))
                {
                    drawingDirection = testDirection;
                }
            }
            else
            {
                drawingState = DrawingState.OnPath;
                int2 testPos = currentJunction.position + drawingDirection;
                if(currentPath.Count > 1 && currentPuzzle.geometry[testPos.y, testPos.x] == currentPath[currentPath.Count - 2])
                {
                    currentPath.RemoveAt(currentPath.Count - 1);
                    currentJunction = currentPath[currentPath.Count - 1];
                    drawingDirection *= -1;
                    currentEndPoint = currentJunctionWorldPosition + drawingDirection * (int)(currentPuzzle.tileSize - currentPuzzle.pathRadius * 2);
                    nextJunctionPosition = currentJunction.position + drawingDirection;
                }
                else
                {
                    if (currentPath.Contains(currentPuzzle.geometry[testPos.y, testPos.x]))
                    {
                        currentEndPoint = currentJunctionWorldPosition + drawingDirection * (int)(currentPuzzle.tileSize - currentPuzzle.pathRadius * 2);
                        nextJunctionPosition = new int2(-1, -1);
                    }
                    else
                    {
                        nextJunctionPosition = testPos;
                        currentEndPoint = PuzzlePositionToWorld(currentPuzzle, nextJunctionPosition);
                    }
                }
            }
        }
        StringBuilder temp = new();
        temp.Append("direction: " + drawingDirection +  "\n");
        temp.Append("current: " + (currentJunction == null ? "null" : currentJunction.position) + "\n");
        temp.Append("next: " + nextJunctionPosition + "\n");
        temp.Append("path: ");
        foreach (var item in currentPath)
        {
            temp.Append(item.position);
            temp.Append(' ');
        }
        debugText.GetComponent<TextMeshProUGUI>().text = temp.ToString();
    }

    public void HandleMouseButtonPress(InputAction.CallbackContext context)
    {
        if (drawingState == DrawingState.None)
        {
            Vector2 cursorPosition = Mouse.current.position.ReadValue();
            if (Vector2.Distance(cursorPosition,
                new Vector2(currentPuzzle.entryPointGO.transform.position.x,
                            currentPuzzle.entryPointGO.transform.position.y)) <= currentPuzzle.entryPointRadius)
                StartDrawing();
        }
    }

    public void GenerateNewPuzzle() 
    { 
        currentPuzzle = Puzzle.GeneratePuzzle();
        Puzzle.DrawGeomentry(currentPuzzle);
    }

    public void StartDrawing()
    {
        Debug.Log("hit");
        drawingState = DrawingState.ChoosingDirection;
        currentJunction = currentPuzzle.geometry[(int)currentPuzzle.entryPoint.y, (int)currentPuzzle.entryPoint.x];
        currentPath.Clear();
        currentPath.Add(currentJunction);
    }

    int2 PuzzlePositionToWorld(Puzzle.PuzzleGeometry puzzle, int2 position)
    {
        return new int2(position.x * currentPuzzle.tileSize + currentPuzzle.zeroPoint.x,
            position.y * currentPuzzle.tileSize + currentPuzzle.zeroPoint.y);
    }

}
