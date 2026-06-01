using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NoteCard : MonoBehaviour
{
    public TMP_Text noteText;
    public TMP_Text reminderText;

    public TMP_Text timestampText;

    public Button deleteButton;
    public Button editButton;
    public Button recordButton;
    public Button playButton;

    public Toggle doneToggle;
    public Image notePanelImage;

    private NoteManager noteManager;
    private string priority = "Low";
    private string reminder = "";
    private string voiceFileName = "";
    private string timestamp = "";

    private AudioClip recordedClip;
    private AudioSource audioSource;
    private bool isRecording = false;

    void Start()
    {
        audioSource = gameObject.AddComponent<AudioSource>();

        if (deleteButton != null) deleteButton.onClick.AddListener(DeleteNote);
        if (editButton != null) editButton.onClick.AddListener(EditNote);
        if (doneToggle != null) doneToggle.onValueChanged.AddListener(OnToggleChanged);
        if (recordButton != null) recordButton.onClick.AddListener(ToggleRecording);
        if (playButton != null) playButton.onClick.AddListener(PlayRecording);
    }

    public void SetManager(NoteManager manager)
    {
        noteManager = manager;
    }

    public void SetText(string text)
    {
        noteText.text = text;
    }

    public string GetText()
    {
        return noteText.text;
    }

    public void SetReminder(string reminderValue)
    {
        reminder = reminderValue;
        reminderText.text = string.IsNullOrWhiteSpace(reminder) ? "" : "Reminder: " + reminder;
    }

    public string GetReminder()
    {
        return reminder;
    }

    public void SetDone(bool done)
    {
        doneToggle.isOn = done;
    }

    public bool IsDone()
    {
        return doneToggle.isOn;
    }

    public void SetPriority(string newPriority)
    {
        priority = newPriority;

        if (doneToggle != null && doneToggle.isOn)
        {
            notePanelImage.color = Color.gray;
            return;
        }

        if (priority == "High")
            notePanelImage.color = Color.red;
        else if (priority == "Medium")
            notePanelImage.color = Color.yellow;
        else
            notePanelImage.color = Color.green;
    }

    public string GetPriority()
    {
        return priority;
    }

    public void SetVoiceFileName(string fileName)
    {
        voiceFileName = fileName;

        if (!string.IsNullOrEmpty(voiceFileName))
        {
            string path = Path.Combine(Application.persistentDataPath, voiceFileName);

            if (File.Exists(path))
            {
                recordedClip = WavUtility.Load(path);
            }
        }
    }

    public string GetVoiceFileName()
    {
        return voiceFileName;
    }

    void ToggleRecording()
    {
        if (!isRecording)
        {
            if (Microphone.devices.Length == 0)
            {
                Debug.Log("No microphone found.");
                return;
            }

            recordedClip = Microphone.Start(null, false, 10, 44100);
            isRecording = true;

            recordButton.GetComponentInChildren<TMP_Text>().text = "Stop";
        }
        else
        {
            Microphone.End(null);
            isRecording = false;

            recordButton.GetComponentInChildren<TMP_Text>().text = "Rec";

            voiceFileName = "voice_" + System.Guid.NewGuid().ToString() + ".wav";
            string path = Path.Combine(Application.persistentDataPath, voiceFileName);

            WavUtility.Save(path, recordedClip);

            if (noteManager != null)
                noteManager.SaveAllNotes();

            Debug.Log("Voice saved: " + path);
        }
    }

    void PlayRecording()
    {
        if (recordedClip == null)
        {
            Debug.Log("No voice note found.");
            return;
        }

        audioSource.clip = recordedClip;
        audioSource.Play();
    }

    void OnToggleChanged(bool value)
    {
        if (value)
            notePanelImage.color = Color.gray;
        else
            SetPriority(priority);

        if (noteManager != null)
            noteManager.SaveAllNotes();
    }

    void DeleteNote()
    {
        if (!string.IsNullOrEmpty(voiceFileName))
        {
            string path = Path.Combine(Application.persistentDataPath, voiceFileName);
            if (File.Exists(path)) File.Delete(path);
        }

        Destroy(gameObject);

        if (noteManager != null)
            noteManager.SaveAllNotes();
    }

    void EditNote()
    {
        if (noteManager != null)
            noteManager.OpenEditPanel(this);
    }

    public void SetTimestamp(string timestampValue)
{
    timestamp = timestampValue;

    if (timestampText != null)
        timestampText.text = timestamp;
}

public string GetTimestamp()
{
    return timestamp;
}
}