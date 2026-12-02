using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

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
    private const string Day2HomeJamieThoughtFlag = "D2_HomeJamieThoughtShown";
    private const string Day2EmmaSophieThoughtFlag = "D2_EmmaSophieCommentThoughtShown";
    private const string Day3HomeNoahThoughtFlag = "D3_HomeNoahThoughtShown";
    private const string Day4MorningUnknownThoughtFlag = "D4_MorningUnknownThoughtShown";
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
    private Coroutine _day2HomeJamieCoroutine;
    private Coroutine _day2CommentThoughtCoroutine;
    private Coroutine _day3HomeNoahCoroutine;
    private Coroutine _day4MorningUnknownCoroutine;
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

        if (_day2HomeJamieCoroutine != null)
        {
            StopCoroutine(_day2HomeJamieCoroutine);
            _day2HomeJamieCoroutine = null;
        }

        if (_day2CommentThoughtCoroutine != null)
        {
            StopCoroutine(_day2CommentThoughtCoroutine);
            _day2CommentThoughtCoroutine = null;
        }

        if (_day3HomeNoahCoroutine != null)
        {
            StopCoroutine(_day3HomeNoahCoroutine);
            _day3HomeNoahCoroutine = null;
        }

        if (_day4MorningUnknownCoroutine != null)
        {
            StopCoroutine(_day4MorningUnknownCoroutine);
            _day4MorningUnknownCoroutine = null;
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
        Sub("D2_PostCommented", OnDay2PostCommented);
        Sub("Day1_ComebackHome", OnHomeReturnForDay);
        Sub("Start_Day4", OnStartDay4);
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
            if (!string.Equals(SceneManager.GetActiveScene().name, GameScenes.School, StringComparison.OrdinalIgnoreCase) ||
                (UIManager.Instance != null && UIManager.Instance.IsConnectInstalled))
            {
                _day1ConnectThoughtCoroutine = null;
                yield break;
            }

            yield return null;
        }

        if (!HasFlag(ConnectDownloadThoughtFlag) &&
            string.Equals(SceneManager.GetActiveScene().name, GameScenes.School, StringComparison.OrdinalIgnoreCase) &&
            (UIManager.Instance == null || !UIManager.Instance.IsConnectInstalled))
        {
            SetFlag(ConnectDownloadThoughtFlag, "Day 1 Connect download inner thought shown");
            DialogueManager.Instance?.ShowInnerMonologue(
                "Uhmmm... maybe I should try and download it.");
        }

        _day1ConnectThoughtCoroutine = null;
    }

    private void OnDay2PostCommented()
    {
        if (SaveManager.HasInstance && SaveManager.Instance.IsLoadingSavedGame)
        {
            return;
        }

        if (HasFlag(Day2EmmaSophieThoughtFlag) || HasFlag(ConnectAppManager.Day2CommentsViewedVar))
        {
            return;
        }

        if (_day2CommentThoughtCoroutine != null)
        {
            StopCoroutine(_day2CommentThoughtCoroutine);
        }

        _day2CommentThoughtCoroutine = StartCoroutine(ShowDay2CommentThoughtRoutine());
    }

    private IEnumerator ShowDay2CommentThoughtRoutine()
    {
        yield return new WaitForSecondsRealtime(0.35f);

        while (IsPhoneOverlayBusyForMonologue())
        {
            if (HasFlag(ConnectAppManager.Day2CommentsViewedVar) ||
                HasFlag(Day2EmmaSophieThoughtFlag) ||
                (MessagesManager.Instance != null && MessagesManager.Instance.IsDay2CommentsChoice5Pending))
            {
                _day2CommentThoughtCoroutine = null;
                yield break;
            }

            yield return null;
        }

        if (!HasFlag(Day2EmmaSophieThoughtFlag) &&
            !HasFlag(ConnectAppManager.Day2CommentsViewedVar) &&
            (MessagesManager.Instance == null || !MessagesManager.Instance.IsDay2CommentsChoice5Pending))
        {
            SetFlag(Day2EmmaSophieThoughtFlag, "Day 2 Emma and Sophie comment inner thought shown");
            DialogueManager.Instance?.ShowInnerMonologue(
                "No way... did Emma and Sophie just comment on my post?");
        }

        _day2CommentThoughtCoroutine = null;
    }

    private static bool IsPhoneOverlayBusyForMonologue()
    {
        if (TransitionManager.Instance != null && TransitionManager.Instance.IsTransitioning)
        {
            return true;
        }

        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
        {
            return true;
        }

        OptionsChanger optionsChanger = MessagesManager.Instance != null
            ? MessagesManager.Instance.GetOptionsChanger()
            : null;
        if (optionsChanger != null && optionsChanger.IsDecisionsPanelActive())
        {
            return true;
        }

        return false;
    }

    private void OnHomeReturnForDay()
    {
        if (SaveManager.HasInstance && SaveManager.Instance.IsLoadingSavedGame)
        {
            return;
        }

        int currentDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : 1;
        if (currentDay == 1 && !HasFlag(HomeArrivalThoughtFlag))
        {
            if (_day1ArrivalCoroutine != null)
            {
                StopCoroutine(_day1ArrivalCoroutine);
            }

            _day1ArrivalCoroutine = StartCoroutine(ShowHomeThoughtAfterNotificationRoutine(
                1,
                HomeArrivalThoughtFlag,
                "Day 1 home arrival thought shown",
                "Whoa, someone actually texted me... Maybe I should check it and reply to see what's up.",
                "Alex",
                () => _day1ArrivalCoroutine = null));
        }
        else if (currentDay == 2 && !HasFlag(Day2HomeJamieThoughtFlag))
        {
            if (_day2HomeJamieCoroutine != null)
            {
                StopCoroutine(_day2HomeJamieCoroutine);
            }

            _day2HomeJamieCoroutine = StartCoroutine(ShowHomeThoughtAfterNotificationRoutine(
                2,
                Day2HomeJamieThoughtFlag,
                "Day 2 home Jamie thought shown",
                "Oh, Jamie just texted me... I should check her message.",
                "Jamie",
                () => _day2HomeJamieCoroutine = null));
        }
        else if (currentDay == 3 && !HasFlag(Day3HomeNoahThoughtFlag))
        {
            if (_day3HomeNoahCoroutine != null)
            {
                StopCoroutine(_day3HomeNoahCoroutine);
            }

            _day3HomeNoahCoroutine = StartCoroutine(ShowHomeThoughtAfterNotificationRoutine(
                3,
                Day3HomeNoahThoughtFlag,
                "Day 3 home Noah thought shown",
                "Uhmmm... maybe I should try replying to Noah.",
                "Noah",
                () => _day3HomeNoahCoroutine = null));
        }
    }

    private void OnStartDay4()
    {
        if (SaveManager.HasInstance && SaveManager.Instance.IsLoadingSavedGame)
        {
            return;
        }

        int currentDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : 4;
        if (currentDay != 4 || HasFlag(Day4MorningUnknownThoughtFlag))
        {
            return;
        }

        if (_day4MorningUnknownCoroutine != null)
        {
            StopCoroutine(_day4MorningUnknownCoroutine);
        }

        _day4MorningUnknownCoroutine = StartCoroutine(ShowHomeThoughtAfterNotificationRoutine(
            4,
            Day4MorningUnknownThoughtFlag,
            "Day 4 morning Unknown thought shown",
            "Who could that be...?",
            "Unknown",
            () => _day4MorningUnknownCoroutine = null));
    }

    private IEnumerator ShowHomeThoughtAfterNotificationRoutine(
        int targetDay,
        string flagKey,
        string flagDescription,
        string thoughtText,
        string expectedUnreadContact,
        Action clearHandle)
    {
        float timeout = 12f;
        float elapsed = 0f;

        while (elapsed < timeout)
        {
            bool inHome = string.Equals(SceneManager.GetActiveScene().name, GameScenes.Home, StringComparison.OrdinalIgnoreCase);
            bool transitioning = TransitionManager.Instance != null && TransitionManager.Instance.IsTransitioning;
            if (inHome && !transitioning)
            {
                break;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        float appearWait = 0f;
        while (appearWait < 1.5f)
        {
            if (PhoneNotificationController.Instance != null &&
                PhoneNotificationController.Instance.IsActiveNotificationVisible)
            {
                break;
            }

            appearWait += Time.unscaledDeltaTime;
            yield return null;
        }

        // Wait just enough for the slide-in animation (0.45s) so the thought appears while the notification is visible,
        // without waiting 4+ seconds for the banner to disappear after the player has already opened the chat.
        yield return new WaitForSecondsRealtime(0.55f);

        if (!HasPendingUnreadMessageFrom(expectedUnreadContact))
        {
            clearHandle?.Invoke();
            yield break;
        }

        while (IsUiBusyForMonologue())
        {
            int activeDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : targetDay;
            if (!string.Equals(SceneManager.GetActiveScene().name, GameScenes.Home, StringComparison.OrdinalIgnoreCase) ||
                activeDay != targetDay ||
                !HasPendingUnreadMessageFrom(expectedUnreadContact))
            {
                clearHandle?.Invoke();
                yield break;
            }

            yield return null;
        }

        int finalDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : targetDay;
        if (!HasFlag(flagKey) &&
            !HasFlag(BedtimeThoughtFlagPrefix + targetDay) &&
            finalDay == targetDay &&
            HasPendingUnreadMessageFrom(expectedUnreadContact) &&
            string.Equals(SceneManager.GetActiveScene().name, GameScenes.Home, StringComparison.OrdinalIgnoreCase))
        {
            SetFlag(flagKey, flagDescription);
            DialogueManager.Instance?.ShowInnerMonologue(thoughtText);
        }

        clearHandle?.Invoke();
    }

    private static bool HasPendingUnreadMessageFrom(string contactName)
    {
        if (string.IsNullOrWhiteSpace(contactName) || MessagesManager.Instance == null)
        {
            return true;
        }

        Contact contact = MessagesManager.Instance.GetContactByName(contactName);
        return contact != null && contact.UnreadMessagesCount() > 0;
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
        yield return new WaitForSecondsRealtime(0.25f);

        while (IsUiBusyForMonologue())
        {
            if (!string.Equals(SceneManager.GetActiveScene().name, GameScenes.Home, StringComparison.OrdinalIgnoreCase))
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
            string.Equals(SceneManager.GetActiveScene().name, GameScenes.Home, StringComparison.OrdinalIgnoreCase))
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
            if (!string.Equals(SceneManager.GetActiveScene().name, GameScenes.Home, StringComparison.OrdinalIgnoreCase))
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

        if (string.Equals(SceneManager.GetActiveScene().name, GameScenes.Home, StringComparison.OrdinalIgnoreCase) &&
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
