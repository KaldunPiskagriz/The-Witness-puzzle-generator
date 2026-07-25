using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

public class CanvasHandler : MonoBehaviour
{
    [SerializeField] GameObject PuzzleController;

    [SerializeField] GameObject SensSlider;
    [SerializeField] GameObject SensInputFuield;

    public static float sensitivity = 1;

    void Start()
    {
        SensInputFuield.GetComponent<TMP_InputField>().text = sensitivity.ToString();
    }

    void Update()
    {
        
    }

    public void GenerateButton() => PuzzleController.GetComponent<PuzzleController>().GenerateNewPuzzle();

    public void OnSensSliderValueChanged() 
    {
        sensitivity = SensSlider.GetComponent<UnityEngine.UI.Slider>().value;
        SensInputFuield.GetComponent<TMP_InputField>().text = sensitivity.ToString();
    }

    public void OnSensInputFieldValueChanged() 
    {
        float.TryParse(SensInputFuield.GetComponent<TMP_InputField>().text, out sensitivity);
        SensSlider.GetComponent<UnityEngine.UI.Slider>().value = sensitivity;
    } 
    
}
