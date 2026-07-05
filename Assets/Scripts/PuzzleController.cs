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
    GameObject tempCircle;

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
    Vector2 virtualMousePosition = Vector2.zero;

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
            if (drawingDirection.x != 0)
                virtualMousePosition.y = currentJunctionWorldPosition.y;
            else
                virtualMousePosition.x = currentJunctionWorldPosition.x;
            DrawingPathPart drawingPathPart = drawingPath[drawingPath.Count - 1];
            int2 currentWorldPos = currentJunctionWorldPosition;
            UpdateLastDrawingPart(currentWorldPos, drawingPathPart, int2.zero);
            int2 nextPos = PuzzlePositionToWorld(currentPuzzle, nextJunctionPosition);
            Vector2 mouseRelativePos = virtualMousePosition - new Vector2(nextPos.x, nextPos.y);
            if (mouseRelativePos.magnitude < currentPuzzle.pathRadius * 2)
            {
                drawingState = DrawingState.ChoosingDirection;
                currentJunction = currentPuzzle.geometry[nextJunctionPosition.y, nextJunctionPosition.x];
                currentPath.Add((currentJunction, drawingDirection * -1));
                tempPart.SetActive(false);
            }
            else
            {
                nextPos = new int2(currentJunctionWorldPosition.x, currentJunctionWorldPosition.y);
                mouseRelativePos = virtualMousePosition - new Vector2(nextPos.x, nextPos.y);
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
            Vector2 mouseRelativePos = virtualMousePosition - new Vector2(currentJunctionWorldPosition.x, currentJunctionWorldPosition.y);
            if (mouseRelativePos.magnitude < currentPuzzle.pathRadius * 2)
            {
                int2 testDirection = int2.zero;
                if (Math.Abs(mouseRelativePos.x) > Math.Abs(mouseRelativePos.y))
                    testDirection = new int2(Math.Sign(mouseRelativePos.x), 0);
                else
                    testDirection = new int2(0, Math.Sign(mouseRelativePos.y));
                if (currentJunction.neighbors.Any(item => item.direction.Equals(testDirection)))
                {
                    drawingDirection = testDirection;
                }
                else
                {
                    drawingDirection = currentJunction.neighbors.Where(item => !item.direction.Equals(currentPath[currentPath.Count - 1].sourceDirection)).ElementAt(0).direction;
                    virtualMousePosition = Int2ToVector2(currentJunctionWorldPosition);
                }
                if (!drawingDirection.Equals(int2.zero))
                {
                    if (drawingDirection.Equals(currentPath[currentPath.Count - 1].sourceDirection))
                    {
                        DrawingPathPart drawingPathPartN = drawingPath[drawingPath.Count - 1];
                        tempPart.SetActive(false);
                        int2 currentWorldPos = PuzzlePositionToWorld(currentPuzzle, currentPath[currentPath.Count - 2].junction.position);
                        UpdateLastDrawingPart(currentWorldPos, drawingPathPartN, int2.zero);
                    }
                    else
                    {
                        int2 currentWorldPos = currentJunctionWorldPosition;
                        if (drawingPath.Count > 0)
                        {
                            DrawingPathPart drawingPathPartM = drawingPath[drawingPath.Count - 1];
                            UpdateLastDrawingPart(PuzzlePositionToWorld(currentPuzzle, currentPath[currentPath.Count - 2].junction.position), 
                                drawingPathPartM, currentWorldPos);
                        }
                        tempPart.SetActive(true);
                        UpdateLastDrawingPart(currentWorldPos, tempPart, int2.zero);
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
                    //drawingPath[drawingPath.Count - 1].Dispose();
                    //drawingPath.RemoveAt(drawingPath.Count - 1);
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
        temp.Append($"\n{Mouse.current.delta.ReadValue()}");
        debugText.GetComponent<TextMeshProUGUI>().text = temp.ToString();
        tempCircle.transform.position = virtualMousePosition;
        //if(drawingState == DrawingState.OnPath)
        //{
        //    if(drawingDirection.x != 0)
        //        Mouse.current.WarpCursorPosition(new Vector2(Mouse.current.position.ReadValue().x, currentJunctionWorldPosition.y));
        //    else
        //        Mouse.current.WarpCursorPosition(new Vector2(currentJunctionWorldPosition.x, Mouse.current.position.ReadValue().y));
        //}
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
        else
        {
            StopDrawing();
        }
    }

    private void FixedUpdate()
    {
        if(drawingState != DrawingState.None)
        {
            virtualMousePosition += Mouse.current.delta.ReadValue();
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
        tempPart = NewDrawingPathPart();
        tempPart.SetActive(true);
        //Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        virtualMousePosition = Int2ToVector2(PuzzlePositionToWorld(currentPuzzle, new int2((int)currentPuzzle.entryPoint.x, (int)currentPuzzle.entryPoint.y)));
    }

    public void StopDrawing()
    {
        drawingState = DrawingState.None;
        Cursor.lockState = CursorLockMode.None;
        //Cursor.visible = true;
    }

    int2 PuzzlePositionToWorld(Puzzle.PuzzleGeometry puzzle, int2 position)
    {
        return new int2(position.x * currentPuzzle.tileSize + currentPuzzle.zeroPoint.x,
            position.y * currentPuzzle.tileSize + currentPuzzle.zeroPoint.y);
    }

    void UpdateLastDrawingPart(int2 currentWorldPos, DrawingPathPart drawingPathPart, int2 toWorldPosition)
    {
        if (!currentJunction.neighbors.Any(item => item.direction.Equals(drawingDirection)))
            toWorldPosition = currentWorldPos;
        if (!toWorldPosition.Equals(int2.zero))
        {
            drawingPathPart.corner.transform.position = new Vector3(toWorldPosition.x, toWorldPosition.y, -1);
            drawingPathPart.path.transform.position = new Vector3(
                (int)((drawingPathPart.corner.transform.position.x + currentWorldPos.x) / 2),
                (int)((drawingPathPart.corner.transform.position.y + currentWorldPos.y) / 2), -1);
            if(currentWorldPos.x != toWorldPosition.x)
            {
                drawingPathPart.path.transform.localScale = new Vector3(
                    Math.Abs(drawingPathPart.corner.transform.position.x - currentWorldPos.x), currentPuzzle.widthScale, 1);
            }
            else
            {
                drawingPathPart.path.transform.localScale = new Vector3(
                    currentPuzzle.widthScale, Math.Abs(drawingPathPart.corner.transform.position.y - currentWorldPos.y), 1);
            }
            return;
        }
        
        if (drawingDirection.x != 0)
        {
            drawingPathPart.corner.transform.position = new Vector3(virtualMousePosition.x, currentWorldPos.y, -1);
            drawingPathPart.path.transform.position = new Vector3(
                (int)((drawingPathPart.corner.transform.position.x + currentWorldPos.x) / 2),
                (int)((drawingPathPart.corner.transform.position.y + currentWorldPos.y) / 2), -1);
            drawingPathPart.path.transform.localScale = new Vector3(
                Math.Abs(drawingPathPart.corner.transform.position.x - currentWorldPos.x), currentPuzzle.widthScale, 1);
        }
        else
        {
            drawingPathPart.corner.transform.position = new Vector3(currentWorldPos.x, virtualMousePosition.y, -1);
            drawingPathPart.path.transform.position = new Vector3(
                (int)((drawingPathPart.corner.transform.position.x + currentWorldPos.x) / 2),
                (int)((drawingPathPart.corner.transform.position.y + currentWorldPos.y) / 2), -1);
            drawingPathPart.path.transform.localScale = new Vector3(
                currentPuzzle.widthScale, Math.Abs(drawingPathPart.corner.transform.position.y - currentWorldPos.y), 1);
        }
    }

    Vector2 Int2ToVector2(int2 n) => new Vector2(n.x, n.y);
    int2 Vector2ToInt2(Vector2 n) => new int2((int)n.x, (int)n.y);

    DrawingPathPart NewDrawingPathPart()
    {
        DrawingPathPart toReturn = new DrawingPathPart();
        toReturn.path = GameObject.Instantiate(squarePrefab);
        toReturn.corner = GameObject.Instantiate(circlePrefab);
        toReturn.corner.transform.localScale = new Vector3(currentPuzzle.widthScale, currentPuzzle.widthScale, 1);
        toReturn.SetActive(false);
        toReturn.SetColor(Color.yellow);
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

        public void SetColor(Color color)
        {
            path.GetComponent<SpriteRenderer>().color = color;
            corner.GetComponent<SpriteRenderer>().color = color;
        }

        public void Dispose()
        {
            GameObject.Destroy(path);
            GameObject.Destroy(corner);
        }
    }
}
