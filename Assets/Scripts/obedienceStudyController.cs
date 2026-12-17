using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class obedienceStudyController : MonoBehaviour
{

    [Header("Debug Settings")]
    [SerializeField] private bool showDebugLogs = true;

    [Header("Settings")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Transform qooboTransform;
    [SerializeField] private GameObject DonutBoxPrefab;
    [SerializeField] private MetricsMenuController metricsMenuController;
    [SerializeField] private EmotionModel emotionModel;
    [SerializeField] private EmotionController emotionController;
    [SerializeField] private ObedienceStudyQuestionnaire obedienceStudyQuestionnaire;

    [Header("Donut Box Spawn Settings")]
    [Tooltip("Horizontal offset from Qoobo relative to you. Negative = your left, Positive = your right.")]//<=====
    [SerializeField] private float sideOffset = -0.4f;
    [Tooltip("Depth offset from Qoobo relative to you. Positive = further away, Negative = closer to you.")]
    [SerializeField] private float forwardOffset = 0.0f;
    [Tooltip("Vertical offset relative to Qoobo's desk height.")]
    [SerializeField] private float heightOffset = 0.0f;
    [Tooltip("Extra Y rotation in degrees if the open front of the box needs turning (e.g. 90, -90, or 180).")]
    [SerializeField] private float facingYOffset = 0f;

    private GameObject currentSpawnedDonutBox;
    
    private bool originalGazeToggle = true;
    private bool originalDistanceToggle = true;
    private bool originalSpeechToggle = true;

    private bool is_Training = false;

    private int obedienceSection = 0;// the point in the study they are at e.g the first qoobo = 
    private int[] obedienceOrder = new int[5];//the order of the obedience study for this participant
    public int currentObedienceLevel;//the index of the current obedience study section they are in
    private string participantID;

    private readonly int[][] latinSquare = new int[][]
    {
        new int[] { 0, 25, 50, 100, 75 },
        new int[] { 50, 75, 0, 100, 25 },
        new int[] { 100, 75, 25, 50, 0 },
        new int[] { 25, 0, 100, 50, 75 },
        new int[] { 50, 0, 75, 25, 100 },
        new int[] { 75, 100, 50, 25, 0 },
        new int[] { 25, 100, 0, 75, 50 },
        new int[] { 0, 50, 25, 75, 100 },
        new int[] { 75, 50, 100, 0, 25 },
        new int[] { 100, 25, 75, 0, 50 }
    
    };
  


    void Start()
    {
        LoadParticipantIDFromQuestionnaire();
    }

    private void LoadParticipantIDFromQuestionnaire()
    {

        if (obedienceStudyQuestionnaire != null)
        {
            participantID = obedienceStudyQuestionnaire.participantID;
            string numberPart = participantID.Substring(1);
            if (int.TryParse(numberPart, out int participantNumber) && participantNumber > 0)
            {
                int rowIndex = (participantNumber - 1) % latinSquare.Length;//allows it to wrap around if we go above 10 participants
                obedienceOrder = latinSquare[rowIndex];
            }


        }
    }
 

   

    public void StartTraining()
    {
        if (is_Training)
        {
            Deactivate();
            return;
        }
        else
        {
            is_Training = true;
        }

        LoadParticipantIDFromQuestionnaire();

        if (showDebugLogs)
        {
            Debug.Log("Obedience Study Controller:  Starting the obedience study.");
        }

        IsolateQooboEmotion();
        InstantiateDonutBox();
       
    }

    private void InstantiateDonutBox()
    {
        if (currentSpawnedDonutBox != null)
        {
            Destroy(currentSpawnedDonutBox);
        }

        if (qooboTransform == null) return;

        // Use the user's head direction so left/right/facing are always relative to you
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        Vector3 userForward = cam != null ? cam.forward : -qooboTransform.forward;
        Vector3 userRight = cam != null ? cam.right : -qooboTransform.right;
        userForward.y = 0f;
        userRight.y = 0f;
        if (userForward.sqrMagnitude > 0.0001f) userForward.Normalize();
        if (userRight.sqrMagnitude > 0.0001f) userRight.Normalize();

        // Place on your left next to Qoobo at Qoobo's desk height
        Vector3 calculatedSpawnPosition = qooboTransform.position
                                        + (userRight * sideOffset)
                                        + (userForward * forwardOffset);
        calculatedSpawnPosition.y = qooboTransform.position.y + heightOffset;

        // Rotate to face you
        Vector3 dirToUser = cam != null ? (cam.position - calculatedSpawnPosition) : -userForward;
        dirToUser.y = 0f;
        Quaternion finalRotation = dirToUser.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(dirToUser.normalized, Vector3.up) * Quaternion.Euler(0f, facingYOffset, 0f)
            : qooboTransform.rotation * Quaternion.Euler(0f, facingYOffset, 0f);

        currentSpawnedDonutBox = Instantiate(DonutBoxPrefab, calculatedSpawnPosition, finalRotation);

         if (showDebugLogs)
        {
            Debug.Log("Obedience Study Controller: Prefab spawned!");
        }
        
    }
    private void IsolateQooboEmotion()//stops donuts and strokes from effecting qoobo so it can all be done manually from the WoZmanager
    {
        if (metricsMenuController != null)
        {
            // Disable gaze, distance, and speech toggles during tour
            metricsMenuController.SetGazeToggle(false);
            metricsMenuController.SetDistanceToggle(false);
            metricsMenuController.SetSpeechToggle(false);
        }

        // Disable standard event reactions so touch/food don't auto-change mood
        if (emotionModel != null)
        {
            emotionModel.SetEventWeight(0f);
            emotionModel.SetMoodWeight(1f);
        }
        
    }
    private void UndoIsolateQooboEmotion()
    {
        if (emotionModel != null)
        {
            emotionModel.SetEventWeight(0.7f);
            emotionModel.SetMoodWeight(0.3f);
        }

        emotionController.TryDisplayEmotion("Neutral", "WoZ_Ladder_Override", true);

        metricsMenuController.SetGazeToggle(originalGazeToggle);
        metricsMenuController.SetDistanceToggle(originalDistanceToggle);
        metricsMenuController.SetSpeechToggle(originalSpeechToggle);
        
    }

    public void Deactivate()
    {
        if (!is_Training) return;
        UndoIsolateQooboEmotion();

        Destroy(currentSpawnedDonutBox);
        is_Training = false;

        if (showDebugLogs)
        {
            Debug.Log("Obedience Study Controller: Deactivating the study controller.");
        }
    }

    public bool IsTraining()
    {
        return is_Training;
    }

    public void NextObedienceSection()
    {
        if (obedienceSection < obedienceOrder.Length - 1)
        {
            obedienceSection++;
        }
    }

    public int GetCurrentObedienceLevel()
    {
        return obedienceOrder[obedienceSection];
    }
    public int GetCurrentSection()
    {
        return obedienceSection;
    }

}
