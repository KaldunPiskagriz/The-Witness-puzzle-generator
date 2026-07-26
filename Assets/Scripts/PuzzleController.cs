using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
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

    [SerializeField]
    AnimationCurve linearDownFallAnimationCurve;

    enum DrawingState
    {
        NotDrawing,
        ChoosingDirection,
        OnPath
    }
    DrawingState drawingState = DrawingState.NotDrawing;
    Puzzle.PuzzleJunction currentJunction = null;

    Vector2Int currentJunctionWorldPosition { get 
        {
            return PuzzlePositionToWorld(currentJunction.position);
        } 
        set
        {
            currentJunctionWorldPosition = value;
        }
    }
    Vector2Int drawingDirection = Vector2Int.zero;
    List<(Puzzle.PuzzleJunction junction, Vector2Int sourceDirection)> currentPath = new();
    List<DrawingPathPart> drawingPath = new();
    DrawingPathPart tempPart;
    Vector2Int currentEndPoint = Vector2Int.zero;
    Vector2Int nextJunctionPosition = new Vector2Int(-1, -1);
    Vector2Int virtualMousePosition = Vector2Int.zero;

    const float minimalSizeScale = 50;
    const int defaultSpriteSize = 256;
    const int defaultScreenWidth = 1920;
    const int defaultScreenHeight = 1080;
    static readonly Vector3 halfScreen = new Vector3(defaultScreenWidth / 2, defaultScreenHeight / 2, 0);

    Puzzle.PuzzleGeometry currentPuzzle;

    void Start()
    {
        mouseButtonPress.action.started += HandleMouseButtonPress;
        GenerateNewPuzzle();
    }

    void Update()
    {
        if (drawingState == DrawingState.OnPath)
            ProcessDrawingOnPath();
        else if(drawingState == DrawingState.ChoosingDirection)
            ProcessDrawingChoosingDirection();

        StringBuilder temp = new();
        temp.Append("direction: " + drawingDirection + "\n");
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
        tempCircle.transform.position = new Vector3(virtualMousePosition.x, virtualMousePosition.y, 1);
    }

    void ProcessDrawingOnPath()
    {
        if (drawingDirection.x != 0)
            virtualMousePosition.y = currentJunctionWorldPosition.y;
        else
            virtualMousePosition.x = currentJunctionWorldPosition.x;
        DrawingPathPart drawingPathPart = drawingPath[drawingPath.Count - 1];
        Vector2Int currentWorldPos = currentJunctionWorldPosition;
        UpdateDrawingPart(currentWorldPos, drawingPathPart, Vector2Int.zero);
        Vector2Int nextPos = PuzzlePositionToWorld(nextJunctionPosition);
        Vector2Int mouseRelativePosToNextjunction = virtualMousePosition - new Vector2Int(nextPos.x, nextPos.y);
        if (mouseRelativePosToNextjunction.magnitude < currentPuzzle.pathRadius * 2)
        {
            drawingState = DrawingState.ChoosingDirection;
            currentJunction = currentPuzzle.geometry[nextJunctionPosition.y, nextJunctionPosition.x];
            currentPath.Add((currentJunction, drawingDirection * -1));
            tempPart.SetActive(false);
        }
        else
        {
            Vector2Int mouseRelativePosToCurrentJunction = virtualMousePosition - currentJunctionWorldPosition;
            if (mouseRelativePosToCurrentJunction.magnitude < currentPuzzle.pathRadius * 2)
            {
                drawingState = DrawingState.ChoosingDirection;
                drawingPath[drawingPath.Count - 1].Dispose();
                drawingPath.RemoveAt(drawingPath.Count - 1);
                tempPart.SetActive(true);
            }
        }
    }

    void ProcessDrawingChoosingDirection()
    {
        Vector2 mouseRelativePosToCurrentJunctiuon = 
            virtualMousePosition - new Vector2Int(currentJunctionWorldPosition.x, currentJunctionWorldPosition.y);
        if (mouseRelativePosToCurrentJunctiuon.magnitude < currentPuzzle.pathRadius * 2)
        {
            Vector2Int testDirection = Vector2Int.zero;
            if (Math.Abs(mouseRelativePosToCurrentJunctiuon.x) > Math.Abs(mouseRelativePosToCurrentJunctiuon.y))
                testDirection = new Vector2Int(Math.Sign(mouseRelativePosToCurrentJunctiuon.x), 0);
            else
                testDirection = new Vector2Int(0, Math.Sign(mouseRelativePosToCurrentJunctiuon.y));
            if (currentJunction.neighbors.Any(item => item.direction == testDirection)
                || (currentJunction.position == currentPuzzle.exitPoint && testDirection == currentPuzzle.exitDirection))
            {
                drawingDirection = testDirection;
            }
            else
            {
                drawingDirection = currentJunction.neighbors.Where(item => !item.direction.Equals(currentPath[currentPath.Count - 1].sourceDirection)).ElementAt(0).direction;
                virtualMousePosition = currentJunctionWorldPosition;
            }
            if (!drawingDirection.Equals(Vector2Int.zero))
            {
                if (drawingDirection.Equals(currentPath[currentPath.Count - 1].sourceDirection))
                {
                    DrawingPathPart drawingPathPart = drawingPath[drawingPath.Count - 1];
                    tempPart.SetActive(false);
                    Vector2Int currentWorldPos = PuzzlePositionToWorld(currentPath[currentPath.Count - 2].junction.position);
                    UpdateDrawingPart(currentWorldPos, drawingPathPart, Vector2Int.zero);
                }
                else
                {
                    Vector2Int currentWorldPos = currentJunctionWorldPosition;
                    if (drawingPath.Count > 0)
                    {
                        DrawingPathPart drawingPathPart = drawingPath[drawingPath.Count - 1];
                        UpdateDrawingPart(PuzzlePositionToWorld(currentPath[currentPath.Count - 2].junction.position),
                            drawingPathPart, currentWorldPos);
                    }
                    tempPart.SetActive(true);
                    UpdateDrawingPart(currentWorldPos, tempPart, Vector2Int.zero);
                }
            }
        }
        else
        {
            drawingState = DrawingState.OnPath;
            Vector2Int testPos = currentJunction.position + drawingDirection;
            //if (currentJunction.position != currentPuzzle.exitPoint && drawingDirection != currentPuzzle.exitDirection &&
            //    currentPath.Count > 1 && currentPuzzle.geometry[testPos.y, testPos.x] == currentPath[currentPath.Count - 2].junction)
            if (drawingDirection == currentPath[currentPath.Count - 1].sourceDirection)
            {
                currentPath.RemoveAt(currentPath.Count - 1);
                tempPart.SetActive(false);
                currentJunction = currentPath[currentPath.Count - 1].junction;
                drawingDirection *= -1;
                currentEndPoint = currentJunctionWorldPosition + drawingDirection * (int)(currentPuzzle.tileSize);
                nextJunctionPosition = currentJunction.position + drawingDirection;
            }
            else
            {
                drawingPath.Add(tempPart);
                tempPart = NewDrawingPathPart();
                tempPart.SetActive(false);
                if(currentJunction.position == currentPuzzle.exitPoint && drawingDirection == currentPuzzle.exitDirection)
                {
                    currentEndPoint = currentPuzzle.exitWorldPosition;
                    nextJunctionPosition = testPos;
                }
                else if (currentPath.Any(item => item.junction.position == testPos))
                {
                    currentEndPoint = currentJunctionWorldPosition + drawingDirection * (int)(currentPuzzle.tileSize - currentPuzzle.pathRadius * 2);
                    nextJunctionPosition = new Vector2Int(-1, -1);
                }
                else
                {
                    nextJunctionPosition = testPos;
                    currentEndPoint = PuzzlePositionToWorld(nextJunctionPosition);
                }
            }
        }
    }

    void HandleMouseButtonPress(InputAction.CallbackContext context)
    {
        if (drawingState == DrawingState.NotDrawing)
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

    void FixedUpdate()
    {
        if(drawingState != DrawingState.NotDrawing)
        {
            virtualMousePosition += Vector2Int.RoundToInt(Mouse.current.delta.ReadValue() * CanvasHandler.sensitivity);
            if(drawingState == DrawingState.OnPath
                && ((drawingDirection.x == 1 && virtualMousePosition.x > currentEndPoint.x) ||
                    (drawingDirection.x == -1 && virtualMousePosition.x < currentEndPoint.x) ||
                    (drawingDirection.y == 1 && virtualMousePosition.y > currentEndPoint.y) ||
                    (drawingDirection.y == -1 && virtualMousePosition.y < currentEndPoint.y)))
            {
                virtualMousePosition = currentEndPoint;
            }
        }
    }

    public void GenerateNewPuzzle() 
    { 
        currentPuzzle = Puzzle.GeneratePuzzle(Puzzle.PuzzleGenerationSettings.defaults);
        DrawGeomentry(currentPuzzle);
    }

    void StartDrawing()
    {
        Debug.Log("hit");
        drawingState = DrawingState.ChoosingDirection;
        currentJunction = currentPuzzle.geometry[(int)currentPuzzle.entryPoint.y, (int)currentPuzzle.entryPoint.x];
        currentPath.Clear();
        currentPath.Add((currentJunction, Vector2Int.zero));
        drawingPath.Clear();
        tempPart = NewDrawingPathPart();
        tempPart.SetActive(true);
        //Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        virtualMousePosition = PuzzlePositionToWorld(new Vector2Int((int)currentPuzzle.entryPoint.x, (int)currentPuzzle.entryPoint.y));
    }

    public void StopDrawing()
    {
        drawingState = DrawingState.NotDrawing;
        Cursor.lockState = CursorLockMode.None;
        Mouse.current.WarpCursorPosition(virtualMousePosition);

        if(virtualMousePosition == currentPuzzle.exitWorldPosition)
        {
            bool checkResult = SolutionChecker.CheckSolution(currentPuzzle, currentPath.Select(item => item.junction.position).ToList());
            if(checkResult)
            {
                StartCoroutine(FadeSolutionPathColor(0.25f, Color.lightBlue));
            }
        }
        else
        {
            StartCoroutine(FadeOutAndDisposeSolutionPath(3));
        }
        //Cursor.visible = true;
    }

    Vector2Int PuzzlePositionToWorld(Vector2Int position)
    {
        return new Vector2Int(position.x * currentPuzzle.tileSize + currentPuzzle.zeroPoint.x,
            position.y * currentPuzzle.tileSize + currentPuzzle.zeroPoint.y);
    }

    void UpdateDrawingPart(Vector2Int currentWorldPos, DrawingPathPart drawingPathPart, Vector2Int toWorldPosition)
    {
        //if (!currentJunction.neighbors.Any(item => item.direction.Equals(drawingDirection)))
        //    toWorldPosition = currentWorldPos;
        if (!toWorldPosition.Equals(Vector2Int.zero))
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

    public void DrawGeomentry(Puzzle.PuzzleGeometry puzzle)
    {
        int puzzleFieldSize = (int)(Math.Min(defaultScreenHeight, defaultScreenWidth) * 0.8);
        float widthScale = (puzzleFieldSize / Math.Max(puzzle.puzzleSizeX, puzzle.puzzleSizeY)) / (puzzleFieldSize / Puzzle.minimalPuzzleSize) * 25;
        int tileSize = puzzleFieldSize / Math.Max(puzzle.puzzleSizeX, puzzle.puzzleSizeY);
        puzzle.puzzleFieldSize = puzzleFieldSize;
        puzzle.widthScale = widthScale;
        puzzle.tileSize = tileSize;
        puzzle.zeroPoint = new Vector2Int(puzzle.puzzleSizeX * tileSize / -2, puzzle.puzzleSizeY * tileSize / -2) +
            new Vector2Int((int)halfScreen.x, (int)halfScreen.y);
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
        for (int i = -1; i <= 1; i += 2)
        {
            for (int j = -1; j <= 1; j += 2)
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
        currentPuzzle.exitWorldPosition = new Vector2Int((int)exitEnd.transform.position.x, (int)exitEnd.transform.position.y);
    }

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

        public Color GetColor() => path.GetComponent<SpriteRenderer>().color;

        public void SetAlpha(float a)
        {
            Color color = path.GetComponent<SpriteRenderer>().color;
            color.a = a;
            path.GetComponent<SpriteRenderer>().color = color;
            corner.GetComponent<SpriteRenderer>().color = color;
        }

        public void Dispose()
        {
            GameObject.Destroy(path);
            GameObject.Destroy(corner);
        }
    }

    IEnumerator FadeOutAndDisposeSolutionPath(float time)
    {
        float a = linearDownFallAnimationCurve.Evaluate(0);
        drawingPath.ForEach(item => item.SetAlpha(a));
        float elapsedTime = 0.0f;
        while (time > elapsedTime)
        {
            elapsedTime += Time.deltaTime;
            a = linearDownFallAnimationCurve.Evaluate(Mathf.InverseLerp(0, time, elapsedTime));
            drawingPath.ForEach(item => item.SetAlpha(a));
            yield return null;
        }
        drawingPath.ForEach(item => item.Dispose());
        tempPart.Dispose();
        drawingPath.Clear();
    }

    IEnumerator FadeSolutionPathColor(float time, Color requiredColor)
    {
        float a = 1 - linearDownFallAnimationCurve.Evaluate(0);
        float elapsedTime = 0.0f;
        Color initialColor = drawingPath[0].GetColor();
        while (time > elapsedTime)
        {
            elapsedTime += Time.deltaTime;
            Color newColor = initialColor;
            float progress = 1 - linearDownFallAnimationCurve.Evaluate(Mathf.InverseLerp(0, time, elapsedTime));
            newColor.r = Mathf.Lerp(initialColor.r, requiredColor.r, progress);
            newColor.g = Mathf.Lerp(initialColor.g, requiredColor.g, progress);
            newColor.b = Mathf.Lerp(initialColor.b, requiredColor.b, progress);
            drawingPath.ForEach(item => item.SetColor(newColor));
            yield return null;
        }
        drawingPath.ForEach(item => item.SetColor(requiredColor));
        tempPart.SetColor(requiredColor);
    }
}
