using UnityEngine;
using UnityEngine.UI;
using System.IO;
using System.Globalization;

public class GameManager : MonoBehaviour
{
    private GameObject targetButton;
    private int trialCounter = 1;
    private GameObject activeCanvas;
    public GameObject[] setCanvas;
    public string targetMessage;
    public enum GuidingAttribute
    {
        Color,
        Type,
        Quantity,
        None,
    }
    private int targetColorIndex;
    private int targetTypeIndex;
    private int targetQuantityIndex;
    
    public Color[] colors;
    public Sprite[] types;
    public Sprite[] quant;
    [System.Serializable]
    public class TrialData
    {
        public string participant;
        public int trialNumber;
        public GuidingAttribute attribute = GuidingAttribute.None;
        public int setSize;
        public float distractorSimilarity;
        public float responseTime;
        public bool correct;
    }
    private TrialData currentTrial;
    private float trialStartTime;

    public string participantID;

    private int distractorColorIndex;
    private int distractorTypeIndex;
    private int distractorQuantityIndex;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        InitializeTrial();
    }

    void InitializeTrial()
    {
        currentTrial = new TrialData
        {
            participant = participantID,
            trialNumber = trialCounter,
            attribute = (GuidingAttribute)Random.Range(0,3),
            setSize = Random.Range(0,3),
            distractorSimilarity = 0.0f,

            responseTime = 0.0f,
            correct = false,
        };
        GenerateSet(currentTrial);
        trialStartTime = Time.time;
    }
    void GenerateSet(TrialData data)
    {
        //Activate the right canvas for the trials set size
        if (activeCanvas != null)
        {
            activeCanvas.SetActive(false);
        }
        activeCanvas = setCanvas[data.setSize];
        activeCanvas.SetActive(true);

        //Deactivate all buttons for initialization
        var b = activeCanvas.GetComponent<CanvasManager>();
        foreach (Button button in b.buttons)
        {
            button.gameObject.SetActive(false);
        }
        targetButton = BuildTarget();
        GenerateTargetCharacteristics(data, targetButton);
        BuildDistractors(data, targetButton);


        data.distractorSimilarity = CalculateDistractorSimilarity();
    }
    GameObject BuildTarget()
    {
        Button[] bs = activeCanvas.GetComponent<CanvasManager>().buttons;
        GameObject b = null;
        if (bs != null && bs.Length > 0)
        {
            //Activate target button
            b = bs[Random.Range(0, bs.Length)].gameObject;
            b.SetActive(true);
        }
        return b;
    }
    void GenerateTargetCharacteristics(TrialData data, GameObject button)
    {
        var img = button.GetComponent<Image>();
        switch (data.attribute)
        {
            case GuidingAttribute.Color:
                targetTypeIndex = Random.Range(0,2);
                img.sprite = types[targetTypeIndex];

                targetColorIndex = Random.Range(0,6);
                img.color = colors[targetColorIndex];
                break;
            case GuidingAttribute.Type:
                targetColorIndex = Random.Range(0,6);
                img.color = colors[targetColorIndex];
                
                targetTypeIndex = Random.Range(0,2);
                img.sprite = types[targetTypeIndex];
                break;
            case GuidingAttribute.Quantity:
                targetColorIndex = Random.Range(0,6);
                img.color = colors[targetColorIndex];
                
                targetQuantityIndex = Random.Range(0,4);
                img.sprite = quant[targetQuantityIndex];
                break;
        }
    }
    void BuildDistractors(TrialData data, GameObject button)
    {
        Button[] bs = activeCanvas.GetComponent<CanvasManager>().buttons;
        switch (data.attribute)
        {
            case GuidingAttribute.Color:
                var distractorColor = targetColorIndex;
                while (distractorColor == targetColorIndex)
                {
                    distractorColor = Random.Range(0,6);
                }
                for (var i = 0; i < bs.Length; i++){
                    var image = bs[i].GetComponent<Image>();
                    if (bs[i].gameObject != targetButton){
                        image.color = colors[distractorColor];

                        image.sprite = types[targetTypeIndex];
                        bs[i].gameObject.SetActive(true);
                    }
                }
                break;
            case GuidingAttribute.Type:
                var distractorType = targetTypeIndex;
                while (distractorType == targetTypeIndex)
                {
                    distractorType = Random.Range(0,2);
                }
                for (var i = 0; i < bs.Length; i++){
                    var image = bs[i].GetComponent<Image>();
                    if (bs[i].gameObject != targetButton){
                        image.color = colors[targetColorIndex];

                        image.sprite = types[distractorType];
                        bs[i].gameObject.SetActive(true);
                    }
                }
                break;
            case GuidingAttribute.Quantity:
                var distractorQuant = targetQuantityIndex;
                while (distractorQuant == targetQuantityIndex)
                {
                    distractorQuant = Random.Range(0,3);
                }
                for (var i = 0; i < bs.Length; i++){
                    var image = bs[i].GetComponent<Image>();
                    if (bs[i].gameObject != targetButton){
                        image.color = colors[targetColorIndex];

                        image.sprite = quant[distractorQuant];
                        bs[i].gameObject.SetActive(true);
                    }
                }
                break;
        }
    }
    float CalculateDistractorSimilarity()
    {
        switch (currentTrial.attribute)
        {
            case GuidingAttribute.Color:
                Color.RGBToHSV(
                    colors[targetColorIndex],
                    out float targetH,
                    out float targetS,
                    out float targetV
                );

                Color.RGBToHSV(
                    colors[distractorColorIndex],
                    out float distractorH,
                    out float distractorS,
                    out float distractorV
                );

                // Calculate shortest distance around the hue wheel
                float hueDistance = Mathf.Abs(targetH - distractorH);
                hueDistance = Mathf.Min(hueDistance, 1f - hueDistance);

                // Normalize to a 0-1 similarity score
                return 1f - (hueDistance / 0.5f);

            case GuidingAttribute.Type:
                // Different shapes are currently treated as equally dissimilar
                return targetTypeIndex == distractorTypeIndex ? 1f : 0f;

            case GuidingAttribute.Quantity:
                float quantityDistance = Mathf.Abs(
                    targetQuantityIndex - distractorQuantityIndex
                );

                return 1f - (quantityDistance / 3f);
        }

        return 0f;
    }
    
    public void NextTrial()
    {
        GameObject selectedButton = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;

        currentTrial.responseTime = Time.time - trialStartTime;
        currentTrial.correct = (selectedButton == targetButton);

        SaveTrial(currentTrial);

        trialCounter++;
        InitializeTrial();
    }
    void SaveTrial(TrialData data)
    {
        string filePath = Path.Combine(
            Application.persistentDataPath,
            "experiment_data.csv"
        );

        if (!File.Exists(filePath))
        {
            File.WriteAllText(
                filePath,
                "Participant,Trial,Attribute,SetSize,DistractorSimilarity,ResponseTime,Correct\n"
            );
        }

        string line = string.Join(",",
            data.participant,
            data.trialNumber,
            data.attribute,
            data.setSize,
            data.distractorSimilarity.ToString(CultureInfo.InvariantCulture),
            data.responseTime.ToString(CultureInfo.InvariantCulture),
            data.correct
        );

        File.AppendAllText(filePath, line + "\n");

        Debug.Log("Trial saved to: " + filePath);
    }
}
