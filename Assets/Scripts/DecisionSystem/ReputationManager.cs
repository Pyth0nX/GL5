using System;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public enum ReputationTier
{
    VeryLow = 0,
    Low = 1,
    Neutral = 2,
    High = 3,
    VeryHigh = 4
}

[Serializable]
public enum ReputationOperation
{
    None = 0,
    Add = 1,
    Subtract = 2,
    Set = 3
}

public class ReputationManager : MonoBehaviour
{
    public const string DefaultDecisionVariableName = "Reputation";

    public const string EventReputationChanged = "Reputation_Changed";
    public const string EventTierChanged = "Reputation_Tier_Changed";
    public const string EventTierVeryLow = "Reputation_Tier_VeryLow";
    public const string EventTierLow = "Reputation_Tier_Low";
    public const string EventTierNeutral = "Reputation_Tier_Neutral";
    public const string EventTierHigh = "Reputation_Tier_High";
    public const string EventTierVeryHigh = "Reputation_Tier_VeryHigh";

    private static ReputationManager _instance;
    private static bool _applicationIsQuitting = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _instance = null;
        _applicationIsQuitting = false;
    }

    public static ReputationManager Instance
    {
        get
        {
            if (_instance == null && !_applicationIsQuitting)
            {
                _instance = FindAnyObjectByType<ReputationManager>(FindObjectsInactive.Include);
                if (_instance == null && Application.isPlaying)
                {
                    GameObject go = new GameObject("ReputationManager");
                    _instance = go.AddComponent<ReputationManager>();
                }
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Reputation / Safety Bounds")]
    [Tooltip("Minimum allowed value for the Reputation / Safety metric.")]
    [SerializeField] private int _minReputation = 0;

    [Tooltip("Maximum allowed value for the Reputation / Safety metric.")]
    [SerializeField] private int _maxReputation = 100;

    [Tooltip("Initial value when starting a new game.")]
    [SerializeField] private int _initialReputation = 50;

    [Header("Categorical Thresholds (5 Tiers)")]
    [Tooltip("Values less than or equal to this threshold are classified as VeryLow.")]
    [SerializeField] private int _veryLowTierMaxThreshold = 20;

    [Tooltip("Values above VeryLow and less than or equal to this threshold are classified as Low.")]
    [SerializeField] private int _lowTierMaxThreshold = 40;

    [Tooltip("Values greater than or equal to this threshold (and below VeryHigh) are classified as High.")]
    [SerializeField] private int _highTierMinThreshold = 60;

    [Tooltip("Values greater than or equal to this threshold are classified as VeryHigh.")]
    [SerializeField] private int _veryHighTierMinThreshold = 80;

    [Header("Runtime State (Debug)")]
    [Tooltip("Current runtime value.")]
    [SerializeField] private int _currentReputation = 50;

    [Tooltip("Current category calculated based on configured thresholds.")]
    [SerializeField] private ReputationTier _currentTier = ReputationTier.Neutral;

    [Header("DecisionDataManager Integration")]
    [Tooltip("Name of the integer variable automatically synchronized in DecisionDataManager.")]
    [SerializeField] private string _decisionVariableName = DefaultDecisionVariableName;

    [Header("UnityEvents (UI & Inspector Listeners)")]
    [Tooltip("Fired when the numeric reputation value changes (sends the current value).")]
    [SerializeField] private UnityEvent<int> _onReputationChangedEvent = new UnityEvent<int>();

    [Tooltip("Fired when the reputation value changes (sends the normalized 0 to 1 value for UI bars).")]
    [SerializeField] private UnityEvent<float> _onReputationNormalizedChangedEvent = new UnityEvent<float>();

    [Tooltip("Fired only when the player crosses into a new tier (VeryLow, Low, Neutral, High, VeryHigh).")]
    [SerializeField] private UnityEvent<ReputationTier> _onReputationTierChangedEvent = new UnityEvent<ReputationTier>();

    public event Action<int> OnReputationChanged;

    public event Action<int, int> OnReputationUpdated;

    public event Action<ReputationTier> OnReputationTierChanged;

    public int CurrentReputation => _currentReputation;
    public int MinReputation => _minReputation;
    public int MaxReputation => _maxReputation;
    public int InitialReputation => _initialReputation;
    public int VeryLowTierMaxThreshold => _veryLowTierMaxThreshold;
    public int LowTierMaxThreshold => _lowTierMaxThreshold;
    public int HighTierMinThreshold => _highTierMinThreshold;
    public int VeryHighTierMinThreshold => _veryHighTierMinThreshold;
    public ReputationTier CurrentTier => _currentTier;

    public float NormalizedReputation
    {
        get
        {
            if (_maxReputation <= _minReputation) return 0f;
            return Mathf.InverseLerp(_minReputation, _maxReputation, _currentReputation);
        }
    }

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }

            ValidateConfiguration();
            _currentReputation = Mathf.Clamp(_initialReputation, _minReputation, _maxReputation);
            _currentTier = EvaluateTierForValue(_currentReputation);
            SyncDecisionVariable();
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        _onReputationChangedEvent?.Invoke(_currentReputation);
        _onReputationNormalizedChangedEvent?.Invoke(NormalizedReputation);
        _onReputationTierChangedEvent?.Invoke(_currentTier);
    }

    private void OnValidate()
    {
        ValidateConfiguration();
        _currentReputation = Mathf.Clamp(_currentReputation, _minReputation, _maxReputation);
        _currentTier = EvaluateTierForValue(_currentReputation);
    }

    private void OnApplicationQuit()
    {
        _applicationIsQuitting = true;
    }

    private void ValidateConfiguration()
    {
        if (_maxReputation < _minReputation)
        {
            _maxReputation = _minReputation;
        }

        _initialReputation = Mathf.Clamp(_initialReputation, _minReputation, _maxReputation);
        _veryLowTierMaxThreshold = Mathf.Clamp(_veryLowTierMaxThreshold, _minReputation, _maxReputation);
        _lowTierMaxThreshold = Mathf.Clamp(_lowTierMaxThreshold, _veryLowTierMaxThreshold, _maxReputation);
        _highTierMinThreshold = Mathf.Clamp(_highTierMinThreshold, _lowTierMaxThreshold, _maxReputation);
        _veryHighTierMinThreshold = Mathf.Clamp(_veryHighTierMinThreshold, _highTierMinThreshold, _maxReputation);

        if (string.IsNullOrWhiteSpace(_decisionVariableName))
        {
            _decisionVariableName = DefaultDecisionVariableName;
        }
    }

    public ReputationTier EvaluateTierForValue(int value)
    {
        if (value <= _veryLowTierMaxThreshold)
        {
            return ReputationTier.VeryLow;
        }
        if (value <= _lowTierMaxThreshold)
        {
            return ReputationTier.Low;
        }
        if (value >= _veryHighTierMinThreshold)
        {
            return ReputationTier.VeryHigh;
        }
        if (value >= _highTierMinThreshold)
        {
            return ReputationTier.High;
        }
        return ReputationTier.Neutral;
    }

    public void ApplyOperation(ReputationOperation operation, int amount)
    {
        switch (operation)
        {
            case ReputationOperation.None:
                break;
            case ReputationOperation.Add:
                AddReputation(amount);
                break;
            case ReputationOperation.Subtract:
                SubtractReputation(amount);
                break;
            case ReputationOperation.Set:
                SetReputation(amount);
                break;
        }
    }

    public void AddReputation(int delta)
    {
        SetReputation(_currentReputation + delta);
    }

    public void SubtractReputation(int amount)
    {
        SetReputation(_currentReputation - amount);
    }

    public void SetReputation(int newValue)
    {
        int clampedValue = Mathf.Clamp(newValue, _minReputation, _maxReputation);
        int previousValue = _currentReputation;
        ReputationTier previousTier = _currentTier;

        if (clampedValue == previousValue)
        {
            return;
        }

        _currentReputation = clampedValue;
        _currentTier = EvaluateTierForValue(_currentReputation);

        SyncDecisionVariable();

        Debug.Log($"[ReputationManager] Reputation/Safety updated: {previousValue} -> {_currentReputation} (Tier: {_currentTier})");

        OnReputationChanged?.Invoke(_currentReputation);
        OnReputationUpdated?.Invoke(previousValue, _currentReputation);

        _onReputationChangedEvent?.Invoke(_currentReputation);
        _onReputationNormalizedChangedEvent?.Invoke(NormalizedReputation);

        if (EventBus.Instance != null)
        {
            EventBus.Instance.Publish(EventReputationChanged);
            EventBus.Instance.Publish<int>(EventReputationChanged, _currentReputation);
        }

        if (_currentTier != previousTier)
        {
            Debug.Log($"[ReputationManager] Safety tier changed: {previousTier} -> {_currentTier}");
            OnReputationTierChanged?.Invoke(_currentTier);
            _onReputationTierChangedEvent?.Invoke(_currentTier);
            PublishTierEventsToEventBus(_currentTier);
        }
    }

    public void ResetReputation()
    {
        SetReputation(_initialReputation);
        SyncDecisionVariable();
    }

    public void RestoreReputation(int savedValue)
    {
        int clampedValue = Mathf.Clamp(savedValue, _minReputation, _maxReputation);
        int previousValue = _currentReputation;
        ReputationTier previousTier = _currentTier;

        _currentReputation = clampedValue;
        _currentTier = EvaluateTierForValue(_currentReputation);
        SyncDecisionVariable();

        OnReputationChanged?.Invoke(_currentReputation);
        if (previousValue != _currentReputation)
        {
            OnReputationUpdated?.Invoke(previousValue, _currentReputation);
        }

        _onReputationChangedEvent?.Invoke(_currentReputation);
        _onReputationNormalizedChangedEvent?.Invoke(NormalizedReputation);

        if (_currentTier != previousTier)
        {
            OnReputationTierChanged?.Invoke(_currentTier);
            _onReputationTierChangedEvent?.Invoke(_currentTier);
            PublishTierEventsToEventBus(_currentTier);
        }

        if (EventBus.Instance != null)
        {
            EventBus.Instance.Publish(EventReputationChanged);
            EventBus.Instance.Publish<int>(EventReputationChanged, _currentReputation);
        }
    }

    private void PublishTierEventsToEventBus(ReputationTier tier)
    {
        if (EventBus.Instance == null)
        {
            return;
        }

        EventBus.Instance.Publish(EventTierChanged);
        EventBus.Instance.Publish<ReputationTier>(EventTierChanged, tier);

        string tierEvent = tier switch
        {
            ReputationTier.VeryLow => EventTierVeryLow,
            ReputationTier.Low => EventTierLow,
            ReputationTier.High => EventTierHigh,
            ReputationTier.VeryHigh => EventTierVeryHigh,
            _ => EventTierNeutral
        };
        EventBus.Instance.Publish(tierEvent);
    }

    private void SyncDecisionVariable()
    {
        if (DecisionDataManager.Instance != null)
        {
            DecisionDataManager.Instance.SetOrAddIntVariable(
                _decisionVariableName,
                _currentReputation,
                "Global protagonist Reputation / Safety metric");
        }
    }

    [ContextMenu("Debug: +10 Reputation")]
    private void DebugAddTen() => AddReputation(10);

    [ContextMenu("Debug: -10 Reputation")]
    private void DebugSubtractTen() => SubtractReputation(10);

    [ContextMenu("Debug: Set Tier VeryLow")]
    private void DebugSetVeryLow() => SetReputation(_minReputation);

    [ContextMenu("Debug: Set Tier Low")]
    private void DebugSetLow() => SetReputation((_veryLowTierMaxThreshold + _lowTierMaxThreshold + 1) / 2);

    [ContextMenu("Debug: Set Tier Neutral")]
    private void DebugSetNeutral() => SetReputation((_lowTierMaxThreshold + _highTierMinThreshold) / 2);

    [ContextMenu("Debug: Set Tier High")]
    private void DebugSetHigh() => SetReputation((_highTierMinThreshold + _veryHighTierMinThreshold) / 2);

    [ContextMenu("Debug: Set Tier VeryHigh")]
    private void DebugSetVeryHigh() => SetReputation(_maxReputation);

    [ContextMenu("Debug: Reset Reputation")]
    private void DebugReset() => ResetReputation();
}
