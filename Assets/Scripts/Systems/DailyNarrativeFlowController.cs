using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Coordinates non-objective narrative beats cleanly across scenes without hardcoding them inside Objectives:
/// 1) Day 1 return home inner thought triggered right after the arrival notification.
/// 2) Varied daily bedtime inner thoughts (Days 1-4) replacing "Go to sleep." objectives.
/// 3) Mutually exclusive morning school departure prompts (either Maya message or inner thought) replacing "Go to school." objectives.
/// </summary>
public class DailyNarrativeFlowController : MonoBehaviour
{
    public enum MorningDepartureMode
    {
        InnerThought = 0,
        MayaMessage = 1
    }

    [Serializable]
    public struct DailyDeparturePromptConfig
    {
        public int day;
        public MorningDepartureMode mode;
        public int mayaNarrativeNodeId;
        public string innerThoughtText;
    }

    private const string HomeArrivalThoughtFlag = "D1_HomeArrivalThoughtShown";
    private const string ConnectDownloadThoughtFlag = "D1_ConnectDownloadThoughtShown";
    private const string BedtimeThoughtFlagPrefix = "BedtimeThoughtShown_Day";
    private const string MorningPromptFlagPrefix = "MorningDeparturePromptShown_Day";

    private static DailyNarrativeFlowController _instance;

    private static readonly DailyDeparturePromptConfig[] DefaultMorningConfigs =
    {
        new DailyDeparturePromptConfig
        {
            day = 1,
            mode = MorningDepartureMode.InnerThought,
            mayaNarrativeNodeId = 352,
            innerThoughtText = "Got my laptop. I should start heading to school before I'm late."
        },
        new DailyDeparturePromptConfig
        {
            day = 2,
            mode = MorningDepartureMode.MayaMessage,
            mayaNarrativeNodeId = 346,
            innerThoughtText = "I should grab my things and head to school."
        },
        new DailyDeparturePromptConfig
        {
            day = 3,
            mode = MorningDepartureMode.InnerThought,
            mayaNarrativeNodeId = 353,
            innerThoughtText = "Alright, time to grab my bag and head to school."
        },
        new DailyDeparturePromptConfig
        {
            day = 4,
            mode = MorningDepartureMode.MayaMessage,
            mayaNarrativeNodeId = 349,
            innerThoughtText = "I better start walking to school before the first bell."
        },
        new DailyDeparturePromptConfig
        {
            day = 5,
            mode = MorningDepartureMode.InnerThought,
            mayaNarrativeNodeId = 354,
            innerThoughtText = "Last day of the week... Better start heading to school."
        }
    };

    private static readonly string[] BedtimeThoughtVariants =
    {
        "Phew, I'm completely exhausted... I should really get to bed.",
        "What a draining day. I just need to crash and get some sleep.",
        "My eyes can barely stay open anymore... Time to go to sleep.",
        "Ugh, I'm wiped out. I should head to bed and try to rest."
    };

    private readonly Dictionary<string, Action> _subscriptions = new Dictionary<string, Action>(StringComparer.Ordinal);
    private Coroutine _day1ArrivalCoroutine;
    private Coroutine _day1ConnectThoughtCoroutine;
    private Coroutine _bedtimeCoroutine;
    private Coroutine _morningCoroutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    public static DailyNarrativeFlowController EnsureInstance()
    {
        if (_instance != null)
        {
            return _instance;
        }

        _instance = FindAnyObjectByType<DailyNarrativeFlowController>(FindObjectsInactive.Include);
        if (_instance != null)
        {
            DontDestroyOnLoad(_instance.gameObject);
            return _instance;
        }

        GameObject go = new GameObject("DailyNarrativeFlowController");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<DailyNarrativeFlowController>();
        return _instance;
    }

    public static void ResetRuntimeState()
    {
        if (_instance == null)
        {
            return;
        }

        _instance.StopPendingCoroutines();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        BindEventSubscriptions();
    }

    private void Start()
    {
        BindEventSubscriptions();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnbindEventSubscriptions();
        StopPendingCoroutines();
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void StopPendingCoroutines()
    {
        if (_day1ArrivalCoroutine != null)
        {
            StopCoroutine(_day1ArrivalCoroutine);
            _day1ArrivalCoroutine = null;
        }

        if (_day1ConnectThoughtCoroutine != null)
        {
            StopCoroutine(_day1ConnectThoughtCoroutine);
            _day1ConnectThoughtCoroutine = null;
        }

        if (_bedtimeCoroutine != null)
        {
            StopCoroutine(_bedtimeCoroutine);
            _bedtimeCoroutine = null;
        }

        if (_morningCoroutine != null)
        {
            StopCoroutine(_morningCoroutine);
            _morningCoroutine = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BindEventSubscriptions();
    }

    private void BindEventSubscriptions()
    {
        if (EventBus.Instance == null || _subscriptions.Count > 0)
        {
            return;
        }

        Sub("D1_StudentConnectConversationComplete", OnDay1StudentConnectConversationComplete);
        Sub("Day1_ComebackHome", OnDay1ComebackHome);
        Sub("D1_Evening_End", () => QueueBedtimeThought(1));
        Sub("D2_NoahTeaser_End", () => QueueBedtimeThought(2));
        Sub("D3_Noah_End", () => QueueBedtimeThought(3));
        Sub("D4_RileyIntro_End", () => QueueBedtimeThought(4));

        Sub("D1_TutorialItemsPicked", () => TriggerMorningDepartureForDay(1));
        Sub("D2_Morning_End", () => TriggerMorningDepartureForDay(2));
        Sub("D3_Morning_End", () => TriggerMorningDepartureForDay(3));
        Sub("D4_Morning_End", () => TriggerMorningDepartureForDay(4));
        Sub("D5_Morning_End", () => TriggerMorningDepartureForDay(5));
    }

    private void Sub(string eventName, Action handler)
    {
        if (string.IsNullOrEmpty(eventName) || handler == null || EventBus.Instance == null)
        {
            return;
        }

        _subscriptions[eventName] = handler;
        EventBus.Instance.Subscribe(eventName, handler);
    }

    private void UnbindEventSubscriptions()
    {
        if (EventBus.Instance == null)
        {
            _subscriptions.Clear();
            return;
        }

        foreach (KeyValuePair<string, Action> kvp in _subscriptions)
        {
            EventBus.Instance.Unsubscribe(kvp.Key, kvp.Value);
        }

        _subscriptions.Clear();
    }

    private void OnDay1StudentConnectConversationComplete()
    {
        if (SaveManager.HasInstance && SaveManager.Instance.IsLoadingSavedGame)
        {
            return;
        }

        int currentDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : 1;
        if (currentDay != 1 || HasFlag(ConnectDownloadThoughtFlag))
        {
            return;
        }

        if (UIManager.Instance != null && UIManager.Instance.IsConnectInstalled)
        {
            return;
        }

        if (_day1ConnectThoughtCoroutine != null)
        {
            StopCoroutine(_day1ConnectThoughtCoroutine);
        }

        _day1ConnectThoughtCoroutine = StartCoroutine(ShowDay1ConnectDownloadThoughtRoutine());
    }

    private IEnumerator ShowDay1ConnectDownloadThoughtRoutine()
    {
        yield return new WaitForSecondsRealtime(0.25f);

        while (IsUiBusyForMonologue())
        {
            if (!string.Equals(SceneManager.GetActiveScene().name, "School", StringComparison.OrdinalIgnoreCase) ||
                (UIManager.Instance != null && UIManager.Instance.IsConnectInstalled))
            {
                _day1ConnectThoughtCoroutine = null;
                yield break;
            }

            yield return null;
        }

        if (!HasFlag(ConnectDownloadThoughtFlag) &&
            string.Equals(SceneManager.GetActiveScene().name, "School", StringComparison.OrdinalIgnoreCase) &&
            (UIManager.Instance == null || !UIManager.Instance.IsConnectInstalled))
        {
            SetFlag(ConnectDownloadThoughtFlag, "Day 1 Connect download inner thought shown");
            DialogueManager.Instance?.ShowInnerMonologue(
                "Uhmmm... maybe I should try and download it.");
        }

        _day1ConnectThoughtCoroutine = null;
    }

    private void OnDay1ComebackHome()
    {
        if (SaveManager.HasInstance && SaveManager.Instance.IsLoadingSavedGame)
        {
            return;
        }

        int currentDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : 1;
        if (currentDay != 1 || HasFlag(HomeArrivalThoughtFlag))
        {
            return;
        }

        if (_day1ArrivalCoroutine != null)
        {
            StopCoroutine(_day1ArrivalCoroutine);
        }

        _day1ArrivalCoroutine = StartCoroutine(ShowDay1ArrivalThoughtAfterNotificationRoutine());
    }

    private IEnumerator ShowDay1ArrivalThoughtAfterNotificationRoutine()
    {
        float timeout = 12f;
        float elapsed = 0f;

        // Wait until Home scene has finished loading and any scene/screen transition completes.
        while (elapsed < timeout)
        {
            bool inHome = string.Equals(SceneManager.GetActiveScene().name, "Home", StringComparison.OrdinalIgnoreCase);
            bool transitioning = TransitionManager.Instance != null && TransitionManager.Instance.IsTransitioning;
            if (inHome && !transitioning)
            {
                break;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        // Wait briefly for the Alex notification triggered by Day1_ComebackHome to slide in, then let it finish.
        float appearWait = 0f;
        while (appearWait < 1.25f)
        {
            if (PhoneNotificationController.Instance != null &&
                PhoneNotificationController.Instance.HasActiveOrQueuedNotifications)
            {
                break;
            }

            appearWait += Time.unscaledDeltaTime;
            yield return null;
        }

        float notifTimeout = 6f;
        float notifElapsed = 0f;
        while (notifElapsed < notifTimeout &&
               PhoneNotificationController.Instance != null &&
               PhoneNotificationController.Instance.HasActiveOrQueuedNotifications)
        {
            notifElapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return new WaitForSecondsRealtime(0.35f);

        while (IsUiBusyForMonologue())
        {
            if (!string.Equals(SceneManager.GetActiveScene().name, "Home", StringComparison.OrdinalIgnoreCase))
            {
                _day1ArrivalCoroutine = null;
                yield break;
            }

            yield return null;
        }

        if (!HasFlag(HomeArrivalThoughtFlag) &&
            !HasFlag(BedtimeThoughtFlagPrefix + 1) &&
            string.Equals(SceneManager.GetActiveScene().name, "Home", StringComparison.OrdinalIgnoreCase))
        {
            SetFlag(HomeArrivalThoughtFlag, "Day 1 home arrival thought shown");
            DialogueManager.Instance?.ShowInnerMonologue(
                "Whoa, someone actually texted me... Maybe I should check it and reply to see what's up.");
        }

        _day1ArrivalCoroutine = null;
    }

    private void QueueBedtimeThought(int expectedDay)
    {
        if (SaveManager.HasInstance && SaveManager.Instance.IsLoadingSavedGame)
        {
            return;
        }

        int currentDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : expectedDay;
        if (currentDay != expectedDay)
        {
            return;
        }

        string flagKey = BedtimeThoughtFlagPrefix + expectedDay;
        if (HasFlag(flagKey))
        {
            return;
        }

        if (_bedtimeCoroutine != null)
        {
            StopCoroutine(_bedtimeCoroutine);
        }

        _bedtimeCoroutine = StartCoroutine(ShowBedtimeThoughtRoutine(expectedDay, flagKey));
    }

    private IEnumerator ShowBedtimeThoughtRoutine(int day, string flagKey)
    {
        // Wait until any open phone/dialogue closes cleanly so the bedtime thought is never swallowed.
        yield return new WaitForSecondsRealtime(0.25f);

        while (IsUiBusyForMonologue())
        {
            if (!string.Equals(SceneManager.GetActiveScene().name, "Home", StringComparison.OrdinalIgnoreCase))
            {
                _bedtimeCoroutine = null;
                yield break;
            }

            int activeDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : day;
            if (activeDay != day)
            {
                _bedtimeCoroutine = null;
                yield break;
            }

            yield return null;
        }

        if (!HasFlag(flagKey) &&
            string.Equals(SceneManager.GetActiveScene().name, "Home", StringComparison.OrdinalIgnoreCase))
        {
            SetFlag(flagKey, $"Day {day} bedtime exhaustion thought shown");
            string thought = BedtimeThoughtVariants[Mathf.Clamp(day - 1, 0, BedtimeThoughtVariants.Length - 1)];
            DialogueManager.Instance?.ShowInnerMonologue(thought);
        }

        _bedtimeCoroutine = null;
    }

    private void TriggerMorningDepartureForDay(int day)
    {
        if (SaveManager.HasInstance && SaveManager.Instance.IsLoadingSavedGame)
        {
            return;
        }

        int currentDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : day;
        if (currentDay != day)
        {
            return;
        }

        string flagKey = MorningPromptFlagPrefix + day;
        if (HasFlag(flagKey))
        {
            return;
        }

        DailyDeparturePromptConfig config = GetMorningConfigForDay(day);
        SetFlag(flagKey, $"Day {day} morning departure prompt triggered ({config.mode})");

        if (config.mode == MorningDepartureMode.MayaMessage)
        {
            // Strict mutual exclusion: MayaMessage days never trigger an InnerThought.
            if (MessagesManager.Instance != null && config.mayaNarrativeNodeId >= 0)
            {
                MessagesManager.Instance.AdvanceContactNarrativeNodeByEvent("Maya", config.mayaNarrativeNodeId);
            }
            return;
        }

        // Strict mutual exclusion: InnerThought days never send a Maya departure message.
        if (_morningCoroutine != null)
        {
            StopCoroutine(_morningCoroutine);
        }

        _morningCoroutine = StartCoroutine(ShowMorningThoughtRoutine(day, config.innerThoughtText));
    }

    private IEnumerator ShowMorningThoughtRoutine(int day, string thoughtText)
    {
        yield return new WaitForSecondsRealtime(0.25f);

        while (IsUiBusyForMonologue())
        {
            if (!string.Equals(SceneManager.GetActiveScene().name, "Home", StringComparison.OrdinalIgnoreCase))
            {
                _morningCoroutine = null;
                yield break;
            }

            int activeDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : day;
            if (activeDay != day)
            {
                _morningCoroutine = null;
                yield break;
            }

            yield return null;
        }

        if (string.Equals(SceneManager.GetActiveScene().name, "Home", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(thoughtText))
        {
            DialogueManager.Instance?.ShowInnerMonologue(thoughtText);
        }

        _morningCoroutine = null;
    }

    public static DailyDeparturePromptConfig GetMorningConfigForDay(int day)
    {
        for (int i = 0; i < DefaultMorningConfigs.Length; i++)
        {
            if (DefaultMorningConfigs[i].day == day)
            {
                return DefaultMorningConfigs[i];
            }
        }

        return DefaultMorningConfigs[0];
    }

    private static bool IsUiBusyForMonologue()
    {
        if (TransitionManager.Instance != null && TransitionManager.Instance.IsTransitioning)
        {
            return true;
        }

        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
        {
            return true;
        }

        if (UIManager.Instance != null && UIManager.Instance.GetCurrentState() != UIState.DEFAULT)
        {
            return true;
        }

        return false;
    }

    private static bool HasFlag(string key)
    {
        return DecisionDataManager.Instance != null && DecisionDataManager.Instance.GetIntVariable(key, 0) > 0;
    }

    private static void SetFlag(string key, string description)
    {
        DecisionDataManager.Instance?.SetOrAddIntVariable(key, 1, description);
    }
}
