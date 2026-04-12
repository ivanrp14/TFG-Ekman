using System;
using TfgVrEkman.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class RegisterPanelUI : MonoBehaviour
{
    [SerializeField] private RegisterPanel registerPanel;
    [Header("TMP Inputs")]
    [SerializeField] private TMP_InputField participantCodeInput;
    [SerializeField] private TMP_InputField ageInput;
    [SerializeField] private TMP_InputField originInput;
    [SerializeField] private TMP_InputField vrHoursInput;

    [SerializeField] private UnityEvent onSubmit;
    [SerializeField] private UnityEvent onCancel;

    private void Awake()
    {
        if (registerPanel == null)
        {
            registerPanel = GetComponent<RegisterPanel>();
        }

        BindInputEvents();
        PushCurrentInputValues();
    }

    private void OnDestroy()
    {
        UnbindInputEvents();
    }

    public void PrepareSuggestedCode(int suggestedSequence)
    {
        var suggestedCode = "P" + suggestedSequence.ToString("000");

        if (participantCodeInput != null)
        {
            participantCodeInput.SetTextWithoutNotify(suggestedCode);
        }

        registerPanel?.SetParticipantCode(suggestedCode);
    }

    public void SetParticipantCode(string value)
    {
        registerPanel?.SetParticipantCode(Normalize(value));
    }

    public void SetAge(string value)
    {
        registerPanel?.SetAge(Normalize(value));
    }

    public void SetOrigin(string value)
    {
        registerPanel?.SetOrigin(Normalize(value));
    }

    public void SetVrExperience(string value)
    {
        registerPanel?.SetVrExperience(Normalize(value));
    }

    public void SetVrExperienceByIndex(int index)
    {
        registerPanel?.SetVrExperience(index.ToString());
    }

    public void SetGender(string value)
    {
        registerPanel?.SetGender(Normalize(value));
    }

    public void SetGenderByIndex(int index)
    {
        registerPanel?.SetGender(index.ToString());
    }

    public void SetVrHours(string value)
    {
        registerPanel?.SetVrHours(Normalize(value));
    }

    public void Submit()
    {
        PushCurrentInputValues();
        registerPanel?.Submit();
        onSubmit?.Invoke();
    }

    public void Cancel()
    {
        onCancel?.Invoke();
    }

    private static string Normalize(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }

    private void BindInputEvents()
    {
        if (participantCodeInput != null)
        {
            participantCodeInput.onValueChanged.AddListener(SetParticipantCode);
        }

        if (ageInput != null)
        {
            ageInput.onValueChanged.AddListener(SetAge);
        }

        if (originInput != null)
        {
            originInput.onValueChanged.AddListener(SetOrigin);
        }

        if (vrHoursInput != null)
        {
            vrHoursInput.onValueChanged.AddListener(SetVrHours);
        }
    }

    private void UnbindInputEvents()
    {
        if (participantCodeInput != null)
        {
            participantCodeInput.onValueChanged.RemoveListener(SetParticipantCode);
        }

        if (ageInput != null)
        {
            ageInput.onValueChanged.RemoveListener(SetAge);
        }

        if (originInput != null)
        {
            originInput.onValueChanged.RemoveListener(SetOrigin);
        }

        if (vrHoursInput != null)
        {
            vrHoursInput.onValueChanged.RemoveListener(SetVrHours);
        }
    }

    private void PushCurrentInputValues()
    {
        if (participantCodeInput != null)
        {
            SetParticipantCode(participantCodeInput.text);
        }

        if (ageInput != null)
        {
            SetAge(ageInput.text);
        }

        if (originInput != null)
        {
            SetOrigin(originInput.text);
        }

        if (vrHoursInput != null)
        {
            SetVrHours(vrHoursInput.text);
        }
    }
}
