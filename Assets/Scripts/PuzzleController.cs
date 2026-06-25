using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

public class PuzzleController : MonoBehaviour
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
    List<(Puzzle.PuzzleJunction junction, int2 sourceDirection)> currentPath = new();
    List<DrawingPathPart> drawingPath = new();
    DrawingPathPart tempPart;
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
            Vector2 mousePosition = Mouse.current.position.ReadValue();
            DrawingPathPart drawingPathPart = drawingPath[drawingPath.Count - 1];
            int2 currentWorldPos = currentJunctionWorldPosition;
            UpdateLastDrawingPart(currentWorldPos, drawingPathPart);
            int2 nextPos = PuzzlePositionToWorld(currentPuzzle, nextJunctionPosition);
            Vector2 mouseRelativePos = mousePosition - new Vector2(nextPos.x, nextPos.y);
            if (mouseRelativePos.magnitude < currentPuzzle.pathRadius * 2)
            {
                drawingState = DrawingState.ChoosingDirection;
                currentJunction = currentPuzzle.geometry[nextJunctionPosition.y, nextJunctionPosition.x];
                currentPath.Add((currentJunction, drawingDirection * -1));
                drawingPath.Add(tempPart);
                tempPart = NewDrawingPathPart();
                tempPart.SetActive(false);
            }
            else
            {
                nextPos = new int2(currentJunctionWorldPosition.x, currentJunctionWorldPosition.y);
                mouseRelativePos = mousePosition - new Vector2(nextPos.x, nextPos.y);
                if (mouseRelativePos.magnitude < currentPuzzle.pathRadius * 2)
                {
                    drawingState = DrawingState.ChoosingDirection;
                    drawingPath[drawingPath.Count - 1].Dispose();
                    drawingPath.RemoveAt(drawingPath.Count - 1);
                    tempPart.SetActive(true);
                }
            }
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
                if (!drawingDirection.Equals(int2.zero))
                {
                    if (drawingDirection.Equals(currentPath[currentPath.Count - 1].sourceDirection))
                    {
                        DrawingPathPart drawingPathPartN = drawingPath[drawingPath.Count - 1];
                        tempPart.SetActive(false);
                        int2 currentWorldPos = currentJunctionWorldPosition;
                        UpdateLastDrawingPart(currentWorldPos, drawingPathPartN);
                    }
                    else
                    {
                        DrawingPathPart drawingPathPartM = drawingPath[drawingPath.Count - 1];
                        int2 currentWorldPos = currentJunctionWorldPosition;
                        UpdateLastDrawingPart(currentWorldPos, drawingPathPartM);
                        tempPart.SetActive(true);
                        UpdateLastDrawingPart(currentWorldPos, tempPart);
                    }
                }
            }
            else
            {
                drawingState = DrawingState.OnPath;
                int2 testPos = currentJunction.position + drawingDirection;
                if(currentPath.Count > 1 && currentPuzzle.geometry[testPos.y, testPos.x] == currentPath[currentPath.Count - 2].junction)
                {
                    currentPath.RemoveAt(currentPath.Count - 1);
                    drawingPath[drawingPath.Count - 1].Dispose();
                    drawingPath.RemoveAt(drawingPath.Count - 1);
                    tempPart.SetActive(false);
                    currentJunction = currentPath[currentPath.Count - 1].junction;
                    drawingDirection *= -1;
                    currentEndPoint = currentJunctionWorldPosition + drawingDirection * (int)(currentPuzzle.tileSize - currentPuzzle.pathRadius * 2);
                    nextJunctionPosition = currentJunction.position + drawingDirection;
                }
                else
                {
                    drawingPath.Add(tempPart);
                    tempPart = NewDrawingPathPart();
                    tempPart.SetActive(false);
                    if (currentPath.Any(item => item.junction == currentPuzzle.geometry[testPos.y, testPos.x]))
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
            temp.Append(item.junction.position);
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
        currentPath.Add((currentJunction, int2.zero));
        drawingPath.Clear();
        drawingPath.Add(NewDrawingPathPart());
        drawingPath[0].SetActive(true);
        tempPart = NewDrawingPathPart();
        tempPart.SetActive(false);
    }

    int2 PuzzlePositionToWorld(Puzzle.PuzzleGeometry puzzle, int2 position)
    {
        return new int2(position.x * currentPuzzle.tileSize + currentPuzzle.zeroPoint.x,
            position.y * currentPuzzle.tileSize + currentPuzzle.zeroPoint.y);
    }

    void UpdateLastDrawingPart(int2 currentWorldPos, DrawingPathPart drawingPathPart)
    {
        Vector2 mousePosition = Mouse.current.position.ReadValue();
        //int2 currentWorldPos = currentJunctionWorldPosition;
        if (drawingDirection.x != 0)
        {
            drawingPathPart.corner.transform.position = new Vector3(mousePosition.x, currentWorldPos.y, -1);
            drawingPathPart.path.transform.position = new Vector3(
                (int)((drawingPathPart.corner.transform.position.x + currentWorldPos.x) / 2),
                (int)((drawingPathPart.corner.transform.position.y + currentWorldPos.y) / 2), -1);
            drawingPathPart.path.transform.localScale = new Vector3(
                Math.Abs(drawingPathPart.corner.transform.position.x - currentWorldPos.x), currentPuzzle.widthScale, 1);
        }
        else
        {
            drawingPathPart.corner.transform.position = new Vector3(currentWorldPos.x, mousePosition.y, -1);
            drawingPathPart.path.transform.position = new Vector3(
                (int)((drawingPathPart.corner.transform.position.x + currentWorldPos.x) / 2),
                (int)((drawingPathPart.corner.transform.position.y + currentWorldPos.y) / 2), -1);
            drawingPathPart.path.transform.localScale = new Vector3(
                currentPuzzle.widthScale, Math.Abs(drawingPathPart.corner.transform.position.y - currentWorldPos.y), 1);
        }
    }

    DrawingPathPart NewDrawingPathPart()
    {
        DrawingPathPart toReturn = new DrawingPathPart();
        toReturn.path = GameObject.Instantiate(squarePrefab);
        toReturn.path.GetComponent<SpriteRenderer>().color = Color.yellow;
        toReturn.corner = GameObject.Instantiate(circlePrefab);
        toReturn.corner.transform.localScale = new Vector3(currentPuzzle.widthScale, currentPuzzle.widthScale, 1);
        toReturn.corner.GetComponent<SpriteRenderer>().color = Color.yellow;
        toReturn.SetActive(false);
        return toReturn;
    }

    class DrawingPathPart : IDisposable
    {
        public GameObject path;
        public GameObject corner;

        public void SetActive(bool state)
        {
            path.SetActive(state);
            corner.SetActive(state);
        }

        public bool GetActive() => path.activeSelf;

        public void Dispose()
        {
            GameObject.Destroy(path);
            GameObject.Destroy(corner);
        }
    }
}
