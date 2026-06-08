using UnityEngine;

public class CanvasHandler : MonoBehaviour
{
    [SerializeField]
    GameObject PuzzleController;

    void Start()
    {
        
    }

    void Update()
    {
        
    }

    public void GenerateButton()
    {
        PuzzleController.GetComponent<PuzzlleController>().GenerateNewPuzzle();
    }
}
