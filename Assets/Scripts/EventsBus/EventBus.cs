using UnityEngine;
using System;
using System.Collections.Generic;

public static class GameScenes
{
    public const string Home = "Home";
    public const string School = "School";
    public const string MainMenu = "MainMenu";
}

public static class GameEvents
{
    public const string NextDay = "NextDay";
    public const string PhoneClosed = "Phone_Closed";
    public const string ConversationStarted = "Conversation_Started";
    public const string ConversationEnded = "Conversation_Ended";
    public const string PauseMenuClosed = "PauseMenu_Closed";
    public const string OpenSettings = "OpenSettings";
    public const string CloseSettings = "CloseSettings";
    public const string ForceSetObjective = "ForceSetObjective";
    public const string ShowPhoneNotification = "ShowPhoneNotification";
    public const string D2PostCommentsViewed = "D2_PostCommentsViewed";
    public const string D1ProfileEnd = "D1_Profile_End";
    public const string SchoolClassFinished = "SchoolClassFinished";
    public const string SchoolEncounterComplete = "SchoolEncounterComplete";
    public const string ComebackHome = "Day1_ComebackHome";
    public const string GoToSchool = "Day1_GoToSchool";
    public const string D3LunchEnd = "D3_Lunch_End";
    public const string PlaySfx = "PlaySFX";
    public const string ChangeMusic = "ChangeMusic";
}

public class EventBus : MonoBehaviour
{
    public static EventBus Instance { get; private set; }

    private readonly Dictionary<string, Action> _events = new Dictionary<string, Action>();
    private readonly Dictionary<string, Delegate> _typedEvents = new Dictionary<string, Delegate>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void Subscribe(string eventName, Action listener)
    {
        if (string.IsNullOrEmpty(eventName) || listener == null) return;

        if (!_events.ContainsKey(eventName))
        {
            _events[eventName] = null;
        }
        _events[eventName] += listener;
    }

    public void Unsubscribe(string eventName, Action listener)
    {
        if (string.IsNullOrEmpty(eventName) || listener == null) return;

        if (_events.TryGetValue(eventName, out Action current))
        {
            current -= listener;
            if (current == null)
            {
                _events.Remove(eventName);
            }
            else
            {
                _events[eventName] = current;
            }
        }
    }

    public void Publish(string eventName)
    {
        if (string.IsNullOrEmpty(eventName)) return;

        if (_events.TryGetValue(eventName, out Action listeners))
        {
            listeners?.Invoke();
        }
    }

    public void Subscribe<T>(string eventName, Action<T> listener)
    {
        if (string.IsNullOrEmpty(eventName) || listener == null) return;

        if (!_typedEvents.ContainsKey(eventName)) _typedEvents[eventName] = null;
        _typedEvents[eventName] = (Action<T>)_typedEvents[eventName] + listener;
    }

    public void Unsubscribe<T>(string eventName, Action<T> listener)
    {
        if (string.IsNullOrEmpty(eventName) || listener == null) return;

        if (_typedEvents.TryGetValue(eventName, out Delegate del))
        {
            Action<T> updated = (Action<T>)del - listener;
            if (updated == null)
            {
                _typedEvents.Remove(eventName);
            }
            else
            {
                _typedEvents[eventName] = updated;
            }
        }
    }

    public void Publish<T>(string eventName, T payload)
    {
        if (string.IsNullOrEmpty(eventName)) return;

        if (_typedEvents.TryGetValue(eventName, out Delegate del))
        {
            (del as Action<T>)?.Invoke(payload);
        }
    }
}
