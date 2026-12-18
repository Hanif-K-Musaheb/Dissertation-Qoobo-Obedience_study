using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
public class particpantIDSelector : MonoBehaviour
{
    public ObedienceStudyQuestionnaire questionnaire;
    public TextMeshProUGUI idText;
    public float clickCooldown = 0.5f;
    private float nextAllowedClickTime = 0f;
    private int participantNumber = 1;
    
    void Start() { UpdateID(); }
    public void IncreaseID() 
    {
        if (Time.time < nextAllowedClickTime) return;
        nextAllowedClickTime = Time.time + clickCooldown;

        participantNumber++; 
        UpdateID(); 
    }
    public void DecreaseID() 
    {
        if (Time.time < nextAllowedClickTime) return;
        nextAllowedClickTime = Time.time + clickCooldown;

        if (participantNumber > 1) 
        {
            participantNumber--;
            UpdateID();
        }
    }

    private void UpdateID()
    {
        questionnaire.participantID = "P" + participantNumber;
        if (idText != null) idText.text = questionnaire.participantID;
    }
}
