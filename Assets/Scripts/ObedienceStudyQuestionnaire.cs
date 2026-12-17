using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ObedienceStudyQuestionnaire : MonoBehaviour
{
    public enum ScaleType
    {
        GodspeedAnimacy,
        GodspeedLikeability,
        RawNasaTlx
    }

    [Serializable]
    public struct QuestionnaireItem
    {
        public string csvColumn;
        public ScaleType scaleType;
        public string sectionTitle;
        public string prompt;
        public string leftAnchor;
        public string rightAnchor;

        public QuestionnaireItem(
            string csvColumn,
            ScaleType scaleType,
            string sectionTitle,
            string prompt,
            string leftAnchor,
            string rightAnchor)
        {
            this.csvColumn = csvColumn;
            this.scaleType = scaleType;
            this.sectionTitle = sectionTitle;
            this.prompt = prompt;
            this.leftAnchor = leftAnchor;
            this.rightAnchor = rightAnchor;
        }
    }

    [Header("Study Setup")]
    public string participantID = "P1";
    public string currentObedienceLevel = 0.ToString();
    [SerializeField] private string csvFileName = "Qoobo_ObedienceStudy_Questionnaire.csv";

    [Header("Core UI References")]
    public GameObject questionnairePanel;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI questionText;
    public Button backButton;

    [Header("Godspeed 1-5 Scale UI (Left to Right: 1 to 5)")]
    public GameObject godspeedContainer;
    public Button[] scaleButtons = new Button[5];

    [Header("Raw NASA-TLX UI (0-100 in steps of 5)")]
    public GameObject nasaTlxContainer;
    public Slider nasaTlxSlider;
    public TextMeshProUGUI nasaTlxLeftLabel;
    public TextMeshProUGUI nasaTlxRightLabel;
    public TextMeshProUGUI nasaTlxValueText;
    public Button nasaTlxConfirmButton;

    [Header("Interaction Settings")]
    [SerializeField] private float clickCooldown = 0.75f;
    [SerializeField] private float thankYouDuration = 2.0f;
    [SerializeField] private bool hideOnStartIfNotRunning = true;

    private readonly List<QuestionnaireItem> items = new List<QuestionnaireItem>();
    private int[] answers;
    private int currentIndex = 0;
    private float nextAllowedClickTime = 0f;
    private bool isInitialized = false;
    private bool isRunning = false;
    private string csvFilePath;
    public obedienceStudyController obedienceStudyController;

    void Awake()
    {
        EnsureInitialized();
    }

    void Start()
    {
        EnsureInitialized();

        if (hideOnStartIfNotRunning && !isRunning && questionnairePanel != null)
        {
            questionnairePanel.SetActive(false);
        }
    }

    // builds the questionnaire items and initializes the answers array
    private void EnsureInitialized()
    {
        if (isInitialized) return;
        isInitialized = true;

        if (questionnairePanel == null)
        {
            questionnairePanel = gameObject;
        }

        BuildQuestionnaireItems();
        answers = new int[items.Count];

        csvFilePath = Path.Combine(Application.persistentDataPath, csvFileName);
        EnsureCsvHeader();
        SetupButtons();
        SetupSlider();
    }

    private void BuildQuestionnaireItems()
    {
        items.Clear();

        // 1. Godspeed Series -- Animacy, 6 items on a 1-5 scale
        const string animacyPrompt = "Please rate your impression of the robot on these scales:";
        items.Add(new QuestionnaireItem("Animacy_Dead_Alive", ScaleType.GodspeedAnimacy, "Godspeed: Animacy", animacyPrompt, "Dead", "Alive"));
        items.Add(new QuestionnaireItem("Animacy_Stagnant_Lively", ScaleType.GodspeedAnimacy, "Godspeed: Animacy", animacyPrompt, "Stagnant", "Lively"));
        items.Add(new QuestionnaireItem("Animacy_Mechanical_Organic", ScaleType.GodspeedAnimacy, "Godspeed: Animacy", animacyPrompt, "Mechanical", "Organic"));
        items.Add(new QuestionnaireItem("Animacy_Artificial_Lifelike", ScaleType.GodspeedAnimacy, "Godspeed: Animacy", animacyPrompt, "Artificial", "Lifelike"));
        items.Add(new QuestionnaireItem("Animacy_Inert_Interactive", ScaleType.GodspeedAnimacy, "Godspeed: Animacy", animacyPrompt, "Inert", "Interactive"));
        items.Add(new QuestionnaireItem("Animacy_Apathetic_Responsive", ScaleType.GodspeedAnimacy, "Godspeed: Animacy", animacyPrompt, "Apathetic", "Responsive"));

        // 2. Godspeed Series -- Likeability, 5 items on a 1-5 scale
        const string likeabilityPrompt = "Please rate your impression of the robot on these scales:";
        items.Add(new QuestionnaireItem("Likeability_Dislike_Like", ScaleType.GodspeedLikeability, "Godspeed: Likeability", likeabilityPrompt, "Dislike", "Like"));
        items.Add(new QuestionnaireItem("Likeability_Unfriendly_Friendly", ScaleType.GodspeedLikeability, "Godspeed: Likeability", likeabilityPrompt, "Unfriendly", "Friendly"));
        items.Add(new QuestionnaireItem("Likeability_Unkind_Kind", ScaleType.GodspeedLikeability, "Godspeed: Likeability", likeabilityPrompt, "Unkind", "Kind"));
        items.Add(new QuestionnaireItem("Likeability_Unpleasant_Pleasant", ScaleType.GodspeedLikeability, "Godspeed: Likeability", likeabilityPrompt, "Unpleasant", "Pleasant"));
        items.Add(new QuestionnaireItem("Likeability_Awful_Nice", ScaleType.GodspeedLikeability, "Godspeed: Likeability", likeabilityPrompt, "Awful", "Nice"));

        // 3. Raw NASA-TLX, 6 subscales on a 0-100 scale (21 gradations, step 5)
        items.Add(new QuestionnaireItem("TLX_Mental", ScaleType.RawNasaTlx, "NASA-TLX: Mental Demand", "How mentally demanding was the task?", "Very Low", "Very High"));
        items.Add(new QuestionnaireItem("TLX_Physical", ScaleType.RawNasaTlx, "NASA-TLX: Physical Demand", "How physically demanding was the task?", "Very Low", "Very High"));
        items.Add(new QuestionnaireItem("TLX_Temporal", ScaleType.RawNasaTlx, "NASA-TLX: Temporal Demand", "How hurried or rushed was the pace of the task?", "Very Low", "Very High"));
        items.Add(new QuestionnaireItem("TLX_Performance", ScaleType.RawNasaTlx, "NASA-TLX: Performance", "How successful were you in accomplishing what you were asked to do?", "Perfect", "Failure"));
        items.Add(new QuestionnaireItem("TLX_Effort", ScaleType.RawNasaTlx, "NASA-TLX: Effort", "How hard did you have to work to accomplish your level of performance?", "Very Low", "Very High"));
        items.Add(new QuestionnaireItem("TLX_Frustration", ScaleType.RawNasaTlx, "NASA-TLX: Frustration", "How insecure, discouraged, irritated, stressed, and annoyed were you?", "Very Low", "Very High"));
    }

    private void EnsureCsvHeader()
    {
        if (File.Exists(csvFilePath)) return;

        string header =
            "ParticipantID,Timestamp,ObedienceLevel," +
            "Animacy_Dead_Alive,Animacy_Stagnant_Lively,Animacy_Mechanical_Organic,Animacy_Artificial_Lifelike,Animacy_Inert_Interactive,Animacy_Apathetic_Responsive,Animacy_Mean," +
            "Likeability_Dislike_Like,Likeability_Unfriendly_Friendly,Likeability_Unkind_Kind,Likeability_Unpleasant_Pleasant,Likeability_Awful_Nice,Likeability_Mean," +
            "TLX_Mental,TLX_Physical,TLX_Temporal,TLX_Performance,TLX_Effort,TLX_Frustration,TLX_RawMean\n";

        File.WriteAllText(csvFilePath, header);
    }

    private void SetupButtons()
    {
        if (scaleButtons != null)
        {
            for (int i = 0; i < scaleButtons.Length; i++)
            {
                if (scaleButtons[i] == null) continue;
                int buttonIndex = i; // 0..4 => score 1..5
                scaleButtons[i].onClick.RemoveAllListeners();
                scaleButtons[i].onClick.AddListener(() => OnScaleButtonClicked(buttonIndex + 1));
            }
        }

        if (nasaTlxConfirmButton != null)
        {
            nasaTlxConfirmButton.onClick.RemoveAllListeners();
            nasaTlxConfirmButton.onClick.AddListener(OnNasaTlxConfirmed);
        }

        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(OnBackClicked);
        }
    }

    private void SetupSlider()
    {
        if (nasaTlxSlider == null) return;

        nasaTlxSlider.minValue = 0f;
        nasaTlxSlider.maxValue = 20f; // 21 steps: 0, 5, 10, ..., 100
        nasaTlxSlider.wholeNumbers = true;
        nasaTlxSlider.onValueChanged.RemoveAllListeners();
        nasaTlxSlider.onValueChanged.AddListener(OnNasaTlxSliderChanged);
    }

    public void StartQuestionnaire(string conditionName)
    {
        EnsureInitialized();
        CancelInvoke(nameof(HidePanel));

        currentObedienceLevel = string.IsNullOrEmpty(conditionName) ? "obedienceStudy" : conditionName;//change here
        currentIndex = 0;
        Array.Clear(answers, 0, answers.Length);
        nextAllowedClickTime = 0f;
        isRunning = true;

        if (questionnairePanel != null)
        {
            questionnairePanel.SetActive(true);
        }

        DisplayCurrentItem();
    }

    [ContextMenu("Test Start Questionnaire")]
    public void TestStartQuestionnaire()
    {
        StartQuestionnaire(currentObedienceLevel);
    }

    private void DisplayCurrentItem()
    {
        if (currentIndex >= items.Count)
        {
            FinishQuestionnaire();
            return;
        }

        QuestionnaireItem item = items[currentIndex];

        if (titleText != null)
        {
            titleText.text = $"Question {currentIndex + 1} of {items.Count}";
        }

        bool useSliderForTlx = item.scaleType == ScaleType.RawNasaTlx && nasaTlxSlider != null && nasaTlxContainer != null;

        if (questionText != null)
        {
            if (item.scaleType == ScaleType.RawNasaTlx)
            {
                questionText.text = item.prompt;
            }
            else
            {
                questionText.text = $"{item.prompt}\n<b>{item.leftAnchor}</b>   (1 - 5)   <b>{item.rightAnchor}</b>";
            }
        }

        if (godspeedContainer != null)
        {
            godspeedContainer.SetActive(!useSliderForTlx);
        }

        if (nasaTlxContainer != null)
        {
            nasaTlxContainer.SetActive(useSliderForTlx);
        }

        if (useSliderForTlx)
        {
            if (nasaTlxLeftLabel != null) nasaTlxLeftLabel.text = $"{item.leftAnchor}\n(0)";
            if (nasaTlxRightLabel != null) nasaTlxRightLabel.text = $"{item.rightAnchor}\n(100)";

            // Default to midpoint (50), or restore prior answer if user clicked Back
            int initialSteps = answers[currentIndex] > 0 ? Mathf.Clamp(answers[currentIndex] / 5, 0, 20) : 10;
            nasaTlxSlider.SetValueWithoutNotify(initialSteps);
            UpdateSliderValueText(initialSteps);
        }
        else
        {
            UpdateScaleButtonLabels(item);
        }

        if (backButton != null)
        {
            backButton.gameObject.SetActive(currentIndex > 0);
        }
    }

    private void UpdateScaleButtonLabels(QuestionnaireItem item)
    {
        if (scaleButtons == null) return;

        bool isTlxFallback = item.scaleType == ScaleType.RawNasaTlx;

        for (int i = 0; i < scaleButtons.Length; i++)
        {
            if (scaleButtons[i] == null) continue;
            TextMeshProUGUI label = scaleButtons[i].GetComponentInChildren<TextMeshProUGUI>();
            if (label == null) continue;

            int displayScore = isTlxFallback ? i * 25 : (i + 1);
            if (i == 0)
            {
                label.text = $"{displayScore}\n{item.leftAnchor}";
            }
            else if (i == scaleButtons.Length - 1)
            {
                label.text = $"{displayScore}\n{item.rightAnchor}";
            }
            else
            {
                label.text = displayScore.ToString();
            }
        }
    }

    private void OnScaleButtonClicked(int score1To5)
    {
        if (!isRunning || !CheckCooldown()) return;

        QuestionnaireItem item = items[currentIndex];
        int recordedScore = item.scaleType == ScaleType.RawNasaTlx
            ? (score1To5 - 1) * 25 // Fallback 0, 25, 50, 75, 100 if no slider assigned
            : score1To5;

        RecordAnswerAndAdvance(recordedScore);
    }

    private void OnNasaTlxSliderChanged(float sliderStep)
    {
        UpdateSliderValueText(Mathf.RoundToInt(sliderStep));
    }

    private void UpdateSliderValueText(int step0To20)
    {
        if (nasaTlxValueText != null)
        {
            nasaTlxValueText.text = $"{step0To20 * 5} / 100";
        }
    }

    private void OnNasaTlxConfirmed()
    {
        if (!isRunning || !CheckCooldown()) return;

        int score0To100 = nasaTlxSlider != null ? Mathf.RoundToInt(nasaTlxSlider.value) * 5 : 50;
        RecordAnswerAndAdvance(score0To100);
    }

    private void OnBackClicked()
    {
        if (!isRunning || currentIndex <= 0 || !CheckCooldown()) return;

        currentIndex--;
        DisplayCurrentItem();
    }

    private bool CheckCooldown()
    {
        if (Time.time < nextAllowedClickTime)
        {
            Debug.Log("ObedienceStudyQuestionnaire: Click ignored (cooldown active).");
            return false;
        }

        nextAllowedClickTime = Time.time + clickCooldown;
        return true;
    }

    private void RecordAnswerAndAdvance(int score)
    {
        answers[currentIndex] = score;
        currentIndex++;
        DisplayCurrentItem();
    }

    // Called when all questions have been answered. saves data and shows a thank-you message
    private void FinishQuestionnaire()
    {
        isRunning = false;

        if (titleText != null) titleText.text = "Questionnaire Complete";
        if (questionText != null) questionText.text = "Thank you! Saving your responses...";
        if (godspeedContainer != null) godspeedContainer.SetActive(false);
        if (nasaTlxContainer != null) nasaTlxContainer.SetActive(false);
        if (backButton != null) backButton.gameObject.SetActive(false);

        SaveDataToCSV();
        if (obedienceStudyController.GetCurrentSection() >= 4) // 4 is the 5th (final) round
        {
            titleText.text = "End of Questionnaire";
            questionText.text = "Remove the headset to continue.";
        }
        else
        {
            obedienceStudyController.NextObedienceSection();
            Invoke(nameof(HidePanel), thankYouDuration);
        }
    
        
    }

    private void HidePanel()
    {
        if (questionnairePanel != null)
        {
            questionnairePanel.SetActive(false);
        }
    }

    private void SaveDataToCSV()
    {
        string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        float animacyMean = ComputeScaleMean(ScaleType.GodspeedAnimacy);
        float likeabilityMean = ComputeScaleMean(ScaleType.GodspeedLikeability);
        float tlxRawMean = ComputeScaleMean(ScaleType.RawNasaTlx);

        // Build row matching header order:
        // ParticipantID, Timestamp, Condition, 6 Animacy + Mean, 5 Likeability + Mean, 6 TLX + Mean
        List<string> cols = new List<string>
        {
            EscapeCsv(participantID),
            timestamp,
            EscapeCsv(currentObedienceLevel)
        };

        AppendScaleValues(cols, ScaleType.GodspeedAnimacy, animacyMean);
        AppendScaleValues(cols, ScaleType.GodspeedLikeability, likeabilityMean);
        AppendScaleValues(cols, ScaleType.RawNasaTlx, tlxRawMean);

        string dataRow = string.Join(",", cols) + "\n";
        File.AppendAllText(csvFilePath, dataRow);

        Debug.Log($"ObedienceStudyQuestionnaire: Saved to {csvFilePath} | Animacy={animacyMean:F2}, Likeability={likeabilityMean:F2}, Raw NASA-TLX={tlxRawMean:F2}");
    }

    // Computes the mean score for a given scale type, returning 0 if no items of that scale were answered
    private float ComputeScaleMean(ScaleType scale)
    {
        int sum = 0;
        int count = 0;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].scaleType == scale)
            {
                sum += answers[i];
                count++;
            }
        }
        return count > 0 ? (float)sum / count : 0f;
    }
    // Appends the individual item scores for a given scale type, followed by the mean score, to the provided list of columns
    private void AppendScaleValues(List<string> cols, ScaleType scale, float mean)
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].scaleType == scale)
            {
                cols.Add(answers[i].ToString(CultureInfo.InvariantCulture));
            }
        }
        cols.Add(mean.ToString("F2", CultureInfo.InvariantCulture));
    }
    

    // prevents commas and quotes from breaking the CSV format
    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        return value;
    }
}
