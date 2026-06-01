using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NoteManager : MonoBehaviour
{
    public GameObject noteInputPanel;

    public TMP_InputField noteInputField;
    public TMP_InputField reminderInputField;
    public TMP_InputField dateInputField;
    public TMP_InputField timeInputField;
    public TMP_Dropdown priorityDropdown;

    public Button addNoteButton;
    public Button addVoiceNoteButton;
    public Button saveNoteButton;
    public Button toggleNotesButton;
    public Button clearAllButton;
    public Button cancelButton;

    public GameObject notePrefab;
    public Transform notesContainer;

    public NotificationManager notificationManager;

    private NoteCard noteBeingEdited;
    private bool notesVisible = true;
    private int voiceNoteCounter = 1;

    private List<NoteData> savedNotes = new List<NoteData>();

    void Start()
    {
        noteInputPanel.SetActive(false);

        addNoteButton.onClick.AddListener(OpenAddPanel);
        addVoiceNoteButton.onClick.AddListener(AddVoiceNote);
        saveNoteButton.onClick.AddListener(SaveNote);
        toggleNotesButton.onClick.AddListener(ToggleNotes);
        clearAllButton.onClick.AddListener(ClearAllNotes);
        cancelButton.onClick.AddListener(CancelNote);

        LoadNotes();
    }

    void OpenAddPanel()
    {
        noteBeingEdited = null;

        noteInputPanel.SetActive(true);
        noteInputField.text = "";
        reminderInputField.text = "";
        dateInputField.text = "";
        timeInputField.text = "";
        priorityDropdown.value = 0;
    }

    public void OpenEditPanel(NoteCard noteCard)
    {
        noteBeingEdited = noteCard;

        noteInputPanel.SetActive(true);
        noteInputField.text = noteCard.GetText();
        reminderInputField.text = noteCard.GetReminder();

        string[] reminderParts = noteCard.GetReminder().Split(' ');

        if (reminderParts.Length >= 2)
        {
            dateInputField.text = reminderParts[0];
            timeInputField.text = reminderParts[1];
        }
        else
        {
            dateInputField.text = "";
            timeInputField.text = "";
        }

        string priority = noteCard.GetPriority();
        priorityDropdown.value = priority == "High" ? 2 : priority == "Medium" ? 1 : 0;
    }

    void SaveNote()
    {
        string noteText = noteInputField.text;
        string dateText = dateInputField.text;
        string timeText = timeInputField.text;

        if (string.IsNullOrWhiteSpace(noteText))
            return;

        string priority = priorityDropdown.options[priorityDropdown.value].text;
        string reminder = "";

        if (!string.IsNullOrWhiteSpace(dateText) && !string.IsNullOrWhiteSpace(timeText))
        {
            reminder = dateText + " " + timeText;
        }

        if (noteBeingEdited != null)
        {
            noteBeingEdited.SetText(noteText);
            noteBeingEdited.SetPriority(priority);
            noteBeingEdited.SetReminder(reminder);
            noteBeingEdited.SetTimestamp("Edited: " + DateTime.Now.ToString("dd MMM yyyy, h:mm tt"));
            noteBeingEdited = null;
        }
        else
        {
            CreateNote(noteText, false, priority, reminder);
        }

        SaveAllNotes();

        ScheduleReminder(noteText, dateText, timeText);

        noteInputPanel.SetActive(false);
    }

    void ScheduleReminder(string noteText, string dateText, string timeText)
    {
        if (notificationManager == null)
        {
            Debug.Log("NotificationManager missing.");
            return;
        }

        if (string.IsNullOrWhiteSpace(dateText) || string.IsNullOrWhiteSpace(timeText))
        {
            Debug.Log("No reminder date/time entered.");
            return;
        }

        DateTime reminderDateTime;

        bool validDate = DateTime.TryParseExact(
            dateText + " " + timeText,
            "dd/MM/yyyy HH:mm",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out reminderDateTime
        );

        if (!validDate)
        {
            Debug.Log("Invalid date/time. Use DD/MM/YYYY and HH:MM.");
            return;
        }

        if (reminderDateTime <= DateTime.Now)
        {
            Debug.Log("Reminder time is in the past.");
            return;
        }

        int secondsFromNow = (int)(reminderDateTime - DateTime.Now).TotalSeconds;

        notificationManager.SendReminderNotification(
            "AR Task Reminder",
            noteText,
            secondsFromNow
        );

        Debug.Log("Reminder scheduled for: " + reminderDateTime);
    }

    void CreateNote(string text, bool isDone, string priority, string reminder, string voiceFileName = "", string timestamp = "")
    {
        GameObject newNote = Instantiate(notePrefab, notesContainer);

        NoteCard card = newNote.GetComponent<NoteCard>();
        card.SetManager(this);
        card.SetText(text);
        card.SetDone(isDone);
        card.SetPriority(priority);
        card.SetReminder(reminder);
        card.SetVoiceFileName(voiceFileName);

        if (string.IsNullOrEmpty(timestamp))
            timestamp = "Created: " + DateTime.Now.ToString("dd MMM yyyy, h:mm tt");

        card.SetTimestamp(timestamp);

        int noteCount = notesContainer.childCount - 1;

        int columns = 2;
        float xSpacing = 0.30f;
        float zSpacing = 0.20f;

        int row = noteCount / columns;
        int col = noteCount % columns;

        float xOffset = col * xSpacing;
        float zOffset = row * -zSpacing;

        newNote.transform.localPosition = new Vector3(xOffset, 0, zOffset);
        newNote.transform.localRotation = Quaternion.Euler(90, 0, 0);
        newNote.transform.localScale = new Vector3(0.001f, 0.001f, 0.001f);
    }

    public void SaveAllNotes()
    {
        savedNotes.Clear();

        foreach (Transform child in notesContainer)
        {
            NoteCard card = child.GetComponent<NoteCard>();

            if (card != null)
            {
                NoteData data = new NoteData();
                data.text = card.GetText();
                data.isDone = card.IsDone();
                data.priority = card.GetPriority();
                data.reminder = card.GetReminder();
                data.voiceFileName = card.GetVoiceFileName();
                data.timestamp = card.GetTimestamp();

                string[] reminderParts = card.GetReminder().Split(' ');
                if (reminderParts.Length >= 2)
                {
                    data.reminderDate = reminderParts[0];
                    data.reminderTime = reminderParts[1];
                }

                savedNotes.Add(data);
            }
        }

        string json = JsonUtility.ToJson(new NoteDataList(savedNotes));
        PlayerPrefs.SetString("SavedNotes", json);
        PlayerPrefs.Save();
    }

    void LoadNotes()
    {
        string json = PlayerPrefs.GetString("SavedNotes", "");

        if (string.IsNullOrEmpty(json))
            return;

        NoteDataList list = JsonUtility.FromJson<NoteDataList>(json);

        foreach (NoteData data in list.notes)
        {
            string reminder = data.reminder;

            if (string.IsNullOrWhiteSpace(reminder) &&
                !string.IsNullOrWhiteSpace(data.reminderDate) &&
                !string.IsNullOrWhiteSpace(data.reminderTime))
            {
                reminder = data.reminderDate + " " + data.reminderTime;
            }

            CreateNote(
                data.text,
                data.isDone,
                data.priority,
                reminder,
                data.voiceFileName,
                data.timestamp
            );
        }
    }

    void ToggleNotes()
    {
        notesVisible = !notesVisible;

        foreach (Transform child in notesContainer)
        {
            child.gameObject.SetActive(notesVisible);
        }

        TMP_Text buttonText = toggleNotesButton.GetComponentInChildren<TMP_Text>();
        buttonText.text = notesVisible ? "Hide" : "Show";
    }

    void ClearAllNotes()
    {
        foreach (Transform child in notesContainer)
        {
            Destroy(child.gameObject);
        }

        savedNotes.Clear();
        PlayerPrefs.DeleteKey("SavedNotes");
        PlayerPrefs.Save();
    }

    void AddVoiceNote()
    {
        string voiceTitle = "Voice Note " + voiceNoteCounter;

        CreateNote(
            voiceTitle,
            false,
            "Low",
            "",
            ""
        );

        voiceNoteCounter++;

        SaveAllNotes();
    }

    void CancelNote()
{
    noteInputPanel.SetActive(false);

    noteInputField.text = "";
    reminderInputField.text = "";
    dateInputField.text = "";
    timeInputField.text = "";
}
}

[System.Serializable]
public class NoteDataList
{
    public List<NoteData> notes;

    public NoteDataList(List<NoteData> notes)
    {
        this.notes = notes;
    }
}