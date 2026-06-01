using UnityEngine;
using UnityEngine.UI;
using Unity.Notifications.Android;

public class NotificationManager : MonoBehaviour
{
    public Button testNotificationButton;

    void Start()
    {
        var channel = new AndroidNotificationChannel()
        {
            Id = "task_reminder_channel",
            Name = "Task Reminders",
            Importance = Importance.High,
            Description = "AR Task Reminder Notifications"
        };

        AndroidNotificationCenter.RegisterNotificationChannel(channel);

        if (testNotificationButton != null)
        {
            testNotificationButton.onClick.AddListener(TestNotification);
        }
    }

    public void TestNotification()
    {
        SendReminderNotification("Test Reminder", "Notification test works", 10);
    }

    public void SendReminderNotification(string title, string message, int secondsFromNow)
    {
        AndroidNotification notification = new AndroidNotification();
        notification.Title = title;
        notification.Text = message;
        notification.FireTime = System.DateTime.Now.AddSeconds(secondsFromNow);

        AndroidNotificationCenter.SendNotification(notification, "task_reminder_channel");

        Debug.Log("Notification scheduled in " + secondsFromNow + " seconds");
    }
}