using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class SaveManager : MonoBehaviour
{
    public const int DefaultSlotCount = 3;

    private static SaveManager _instance;
    private static bool _applicationIsQuitting = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _instance = null;
        _applicationIsQuitting = false;
    }

    public static bool HasInstance => _instance != null;

    public static SaveManager Instance
    {
        get
        {
            if (_instance == null && !_applicationIsQuitting)
            {
                _instance = FindAnyObjectByType<SaveManager>(FindObjectsInactive.Include);
                if (_instance == null && Application.isPlaying)
                {
                    GameObject go = new GameObject("SaveManager");
                    _instance = go.AddComponent<SaveManager>();
                }
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("Slot Configuration")]
    [Tooltip("Total number of available save slots (indices 0 to SlotCount - 1).")]
    [Range(1, 10)]
    [SerializeField] private int _slotCount = DefaultSlotCount;

    [Tooltip("Filename prefix for JSON save files stored in Application.persistentDataPath.")]
    [SerializeField] private string _saveFilePrefix = "save_slot_";

    [Tooltip("Timestamp format recorded in slot metadata.")]
    [SerializeField] private string _timestampFormat = "yyyy-MM-dd HH:mm";

    [Header("Scene & Spawn Settings")]
    [Tooltip("Gameplay scene loaded when starting a New Game from an empty slot.")]
    [SerializeField] private string _newGameStartingScene = GameScenes.Home;

    [Tooltip("Name of the Main Menu scene where gameplay saving is disabled.")]
    [SerializeField] private string _mainMenuSceneName = GameScenes.MainMenu;

    [Tooltip("Vertical upward offset (in meters) added to saved Y coordinates on load so gravity settles the player cleanly onto the floor.")]
    [Min(0f)]
    [SerializeField] private float _spawnHeightOffset = 0.5f;

    [Header("Auto-Save Behavior")]
    [Tooltip("Creates the initial save file automatically once Day 1 starts in a New Game slot.")]
    [SerializeField] private bool _autoSaveOnNewGameStart = true;

    [Tooltip("Automatically saves the active slot when the current objective progresses or changes.")]
    [SerializeField] private bool _autoSaveOnObjectiveChange = true;

    [Tooltip("Automatically saves the active slot before returning to Main Menu and after entering a new gameplay scene.")]
    [SerializeField] private bool _autoSaveOnSceneTransitions = true;

    [Header("Runtime State (Read Only)")]
    [SerializeField] private int _activeSlotIndex = -1;
    [SerializeField] private bool _isLoadingSavedGame = false;

    private GameSaveData _pendingLoadData;
    private bool _pendingInitialNewGameSave = false;
    private Coroutine _deferredAutoSaveCoroutine;

    private readonly HashSet<string> _slotDiscoveredScenarioNodes = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> _slotDiscoveredScenarioEdges = new HashSet<string>(StringComparer.Ordinal);
    private int _slotCompletedPlaythroughs = 0;

    public IReadOnlyCollection<string> DiscoveredScenarioNodes => _slotDiscoveredScenarioNodes;
    public IReadOnlyCollection<string> DiscoveredScenarioEdges => _slotDiscoveredScenarioEdges;
    public int CompletedPlaythroughs => _slotCompletedPlaythroughs;

    public event Action<int> OnSlotSaved;

    public event Action<int> OnSlotDeleted;

    public event Action<int> OnGameLoaded;

    public int SlotCount => _slotCount;
    public int ActiveSlotIndex => _activeSlotIndex;
    public bool HasActiveSlot => IsValidSlotIndex(_activeSlotIndex);
    public bool IsLoadingSavedGame => _isLoadingSavedGame;
    public float SpawnHeightOffset => _spawnHeightOffset;

    private void Awake()
    {
        _applicationIsQuitting = false;

        if (_instance == null)
        {
            _instance = this;
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
            return;
        }
    }

    private void OnEnable()
    {
        if (_instance != null && _instance != this) return;

        SceneManager.sceneLoaded += OnSceneLoaded;

        if (ObjectivesManager.Instance != null)
        {
            ObjectivesManager.Instance.OnObjectiveUpdated -= HandleObjectiveUpdated;
            ObjectivesManager.Instance.OnObjectiveUpdated += HandleObjectiveUpdated;
        }
    }

    private void Start()
    {
        if (ObjectivesManager.Instance != null)
        {
            ObjectivesManager.Instance.OnObjectiveUpdated -= HandleObjectiveUpdated;
            ObjectivesManager.Instance.OnObjectiveUpdated += HandleObjectiveUpdated;
        }
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        var objectivesManager = FindAnyObjectByType<ObjectivesManager>(FindObjectsInactive.Include);
        if (objectivesManager != null)
        {
            objectivesManager.OnObjectiveUpdated -= HandleObjectiveUpdated;
        }
    }

    private void OnApplicationQuit()
    {
        _applicationIsQuitting = true;
    }

    public void DetachActiveSlotForDebugSession()
    {
        if (_deferredAutoSaveCoroutine != null)
        {
            StopCoroutine(_deferredAutoSaveCoroutine);
            _deferredAutoSaveCoroutine = null;
        }

        _activeSlotIndex = -1;
        _isLoadingSavedGame = false;
        _pendingLoadData = null;
        _pendingInitialNewGameSave = false;
        ClearSlotDiscoveryCache();
    }

    private void ClearSlotDiscoveryCache()
    {
        _slotDiscoveredScenarioNodes.Clear();
        _slotDiscoveredScenarioEdges.Clear();
        _slotCompletedPlaythroughs = 0;
    }

    public void RecordCurrentRunScenarioProgress(bool incrementCompletedPlaythrough = false)
    {
        ScenarioDataCollector.CollectCurrentRunKeys(out HashSet<string> runNodes, out HashSet<string> runEdges);
        _slotDiscoveredScenarioNodes.UnionWith(runNodes);
        _slotDiscoveredScenarioEdges.UnionWith(runEdges);

        if (incrementCompletedPlaythrough)
        {
            _slotCompletedPlaythroughs++;
        }
    }

    public void StartNewPlaythroughInCurrentSlot()
    {
        RecordCurrentRunScenarioProgress(incrementCompletedPlaythrough: true);

        if (_deferredAutoSaveCoroutine != null)
        {
            StopCoroutine(_deferredAutoSaveCoroutine);
            _deferredAutoSaveCoroutine = null;
        }

        string preservedPlayerName = PlayerNameService.GetActivePlayerName();
        int preservedSlotIndex = _activeSlotIndex;

        // Persist archived discovery history & completed playthrough count before resetting runtime managers.
        if (IsValidSlotIndex(preservedSlotIndex))
        {
            SaveGame(preservedSlotIndex);
        }

        Time.timeScale = 1f;
        _isLoadingSavedGame = false;
        _pendingLoadData = null;
        _pendingInitialNewGameSave = IsValidSlotIndex(preservedSlotIndex);
        _activeSlotIndex = preservedSlotIndex;

        ResetRuntimeGameplayManagers();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetPlayerName(PlayerNameService.SanitizeName(preservedPlayerName));
        }

        Debug.Log($"[SaveManager] Starting Playthrough #{_slotCompletedPlaythroughs + 1} (slot {preservedSlotIndex}, '{preservedPlayerName}') with {_slotDiscoveredScenarioNodes.Count} remembered scenario nodes.");
        PlayerSpawnManager.Instance?.QueueSpawn(PlayerSpawnManager.SpawnerWakingUp);
        SceneManager.LoadScene(_newGameStartingScene);
    }

    public void SaveGame(int slotIndex)
    {
        if (!IsValidSlotIndex(slotIndex))
        {
            Debug.LogError($"[SaveManager] Cannot save: invalid slot index {slotIndex}. Valid range is 0..{_slotCount - 1}.");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (!IsGameplayScene(activeScene.name))
        {
            Debug.LogWarning($"[SaveManager] Save skipped: current scene '{activeScene.name}' is not a gameplay scene.");
            return;
        }

        GameSaveData saveData = BuildCurrentGameSaveData(slotIndex, activeScene);

        try
        {
            string json = JsonUtility.ToJson(saveData, true);
#if UNITY_WEBGL && !UNITY_EDITOR
            string storageLocation = GetWebGLSaveKey(slotIndex);
            PlayerPrefs.SetString(storageLocation, json);
            PlayerPrefs.Save();
#else
            string storageLocation = GetSaveFilePath(slotIndex);
            string directory = Path.GetDirectoryName(storageLocation);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(storageLocation, json, Encoding.UTF8);
#endif

            _activeSlotIndex = slotIndex;
            Debug.Log($"[SaveManager] Saved slot {slotIndex} to '{storageLocation}' (Scene: {saveData.sceneName}, Objective: '{saveData.currentObjective}').");
            OnSlotSaved?.Invoke(slotIndex);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveManager] Failed to write save file for slot {slotIndex}: {ex.Message}");
        }
    }

    public void SaveCurrentSlot()
    {
        if (!HasActiveSlot)
        {
            Debug.LogWarning("[SaveManager] No active save slot is currently assigned.");
            return;
        }

        SaveGame(_activeSlotIndex);
    }

    public void LoadGame(int slotIndex)
    {
        if (!IsValidSlotIndex(slotIndex))
        {
            Debug.LogError($"[SaveManager] Cannot load: invalid slot index {slotIndex}. Valid range is 0..{_slotCount - 1}.");
            return;
        }

        GameSaveData saveData = ReadSaveFileFromDisk(slotIndex);
        if (saveData == null || !saveData.isOccupied)
        {
            Debug.LogWarning($"[SaveManager] Cannot load slot {slotIndex}: slot is empty or unreadable.");
            return;
        }

        if (_deferredAutoSaveCoroutine != null)
        {
            StopCoroutine(_deferredAutoSaveCoroutine);
            _deferredAutoSaveCoroutine = null;
        }

        Time.timeScale = 1f;
        _activeSlotIndex = slotIndex;
        _isLoadingSavedGame = true;
        _pendingInitialNewGameSave = false;
        _pendingLoadData = saveData;

        RestorePersistentManagersState(saveData);

        string targetScene = !string.IsNullOrWhiteSpace(saveData.sceneName)
            ? saveData.sceneName
            : _newGameStartingScene;

        Debug.Log($"[SaveManager] Loading slot {slotIndex} -> Scene '{targetScene}' at position {saveData.playerPosition.ToVector3()} (+{_spawnHeightOffset}m Y offset).");
        SceneManager.LoadScene(targetScene);
    }

    public void StartNewGame(int slotIndex)
    {
        StartNewGame(slotIndex, PlayerNameService.DefaultPlayerName);
    }

    public void StartNewGame(int slotIndex, string playerName)
    {
        if (!IsValidSlotIndex(slotIndex))
        {
            Debug.LogError($"[SaveManager] Cannot start new game: invalid slot index {slotIndex}.");
            return;
        }

        if (_deferredAutoSaveCoroutine != null)
        {
            StopCoroutine(_deferredAutoSaveCoroutine);
            _deferredAutoSaveCoroutine = null;
        }

        string resolvedPlayerName = PlayerNameService.SanitizeName(playerName);

        Time.timeScale = 1f;
        _activeSlotIndex = slotIndex;
        _isLoadingSavedGame = false;
        _pendingLoadData = null;
        _pendingInitialNewGameSave = _autoSaveOnNewGameStart;
        ClearSlotDiscoveryCache();

        ResetRuntimeGameplayManagers();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetPlayerName(resolvedPlayerName);
        }

        Debug.Log($"[SaveManager] Starting New Game in slot {slotIndex} as '{resolvedPlayerName}' -> Scene '{_newGameStartingScene}'.");
        PlayerSpawnManager.Instance?.QueueSpawn(PlayerSpawnManager.SpawnerWakingUp);
        SceneManager.LoadScene(_newGameStartingScene);
    }

    public void DeleteSave(int slotIndex)
    {
        if (!IsValidSlotIndex(slotIndex))
        {
            Debug.LogError($"[SaveManager] Cannot delete save: invalid slot index {slotIndex}.");
            return;
        }

        try
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string key = GetWebGLSaveKey(slotIndex);
            if (PlayerPrefs.HasKey(key))
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                Debug.Log($"[SaveManager] Deleted WebGL save for slot {slotIndex} ('{key}').");
            }
#else
            string filePath = GetSaveFilePath(slotIndex);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                Debug.Log($"[SaveManager] Deleted save file for slot {slotIndex} ('{filePath}').");
            }
#endif
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveManager] Error deleting save file for slot {slotIndex}: {ex.Message}");
        }

        if (_activeSlotIndex == slotIndex && !IsGameplayScene(SceneManager.GetActiveScene().name))
        {
            _activeSlotIndex = -1;
            ClearSlotDiscoveryCache();
        }
        else if (_activeSlotIndex == slotIndex)
        {
            ClearSlotDiscoveryCache();
        }

        OnSlotDeleted?.Invoke(slotIndex);
    }

    public bool IsSlotOccupied(int slotIndex)
    {
        if (!IsValidSlotIndex(slotIndex))
        {
            return false;
        }

        GameSaveData data = ReadSaveFileFromDisk(slotIndex);
        return data != null && data.isOccupied;
    }

    public SaveSlotMetadata GetSlotMetadata(int slotIndex)
    {
        GameSaveData data = IsValidSlotIndex(slotIndex) ? ReadSaveFileFromDisk(slotIndex) : null;
        if (data != null && data.isOccupied)
        {
            return data.ToMetadata();
        }

        return new SaveSlotMetadata
        {
            slotIndex = slotIndex,
            isOccupied = false,
            saveTimestamp = string.Empty,
            currentObjective = string.Empty,
            sceneName = string.Empty,
            currentDay = 0,
            reputationValue = 0
        };
    }

    public string GetSaveFilePath(int slotIndex)
    {
        return Path.Combine(Application.persistentDataPath, $"{_saveFilePrefix}{slotIndex}.json");
    }

    private string GetWebGLSaveKey(int slotIndex)
    {
        return $"BeforeYouSend_{_saveFilePrefix}{slotIndex}";
    }

    public bool IsValidSlotIndex(int slotIndex)
    {
        return slotIndex >= 0 && slotIndex < _slotCount;
    }

    public void NotifyBeforeSceneTransition(string currentSceneName, string targetSceneName)
    {
        if (_isLoadingSavedGame || !HasActiveSlot || !_autoSaveOnSceneTransitions)
        {
            return;
        }

        if (IsGameplayScene(currentSceneName) && !IsGameplayScene(targetSceneName))
        {
            SaveGame(_activeSlotIndex);
        }
    }

    public void TryAutoSaveBeforeQuit()
    {
        if (_isLoadingSavedGame || !HasActiveSlot || !_autoSaveOnSceneTransitions)
        {
            return;
        }

        if (IsGameplayScene(SceneManager.GetActiveScene().name))
        {
            SaveGame(_activeSlotIndex);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Subscribe now if ObjectivesManager spawned with this scene.
        if (ObjectivesManager.Instance != null)
        {
            ObjectivesManager.Instance.OnObjectiveUpdated -= HandleObjectiveUpdated;
            ObjectivesManager.Instance.OnObjectiveUpdated += HandleObjectiveUpdated;
        }

        if (!IsGameplayScene(scene.name))
        {
            _isLoadingSavedGame = false;
            _pendingLoadData = null;
            _pendingInitialNewGameSave = false;
            _activeSlotIndex = -1;
            return;
        }

        if (_isLoadingSavedGame && _pendingLoadData != null)
        {
            bool playerAlreadyPositioned = ApplyPlayerSpawnTransform(_pendingLoadData);
            StartCoroutine(FinalizeLoadedSceneNextFrame(_pendingLoadData, playerAlreadyPositioned));
            return;
        }

        if (_pendingInitialNewGameSave && HasActiveSlot)
        {
            _pendingInitialNewGameSave = false;
            StartCoroutine(DelayedAutoSaveFrames(2));
            return;
        }

        if (_autoSaveOnSceneTransitions && HasActiveSlot && !_isLoadingSavedGame)
        {
            StartCoroutine(DelayedAutoSaveFrames(2));
        }
    }

    private void HandleObjectiveUpdated(Objective updatedObjective, int progress)
    {
        if (!_autoSaveOnObjectiveChange || _isLoadingSavedGame || _pendingInitialNewGameSave || !HasActiveSlot)
        {
            return;
        }

        if (!IsGameplayScene(SceneManager.GetActiveScene().name))
        {
            return;
        }

        if (_deferredAutoSaveCoroutine != null)
        {
            StopCoroutine(_deferredAutoSaveCoroutine);
        }
        _deferredAutoSaveCoroutine = StartCoroutine(AutoSaveAtEndOfFrame());
    }

    public void RequestDeferredAutoSave()
    {
        if (_isLoadingSavedGame || _pendingInitialNewGameSave || !HasActiveSlot)
        {
            return;
        }

        if (!IsGameplayScene(SceneManager.GetActiveScene().name))
        {
            return;
        }

        if (_deferredAutoSaveCoroutine != null)
        {
            StopCoroutine(_deferredAutoSaveCoroutine);
        }
        _deferredAutoSaveCoroutine = StartCoroutine(AutoSaveAtEndOfFrame());
    }

    private IEnumerator AutoSaveAtEndOfFrame()
    {
        yield return new WaitForEndOfFrame();
        _deferredAutoSaveCoroutine = null;

        if (!_isLoadingSavedGame && HasActiveSlot && IsGameplayScene(SceneManager.GetActiveScene().name))
        {
            SaveGame(_activeSlotIndex);
        }
    }

    private IEnumerator DelayedAutoSaveFrames(int frameCount)
    {
        for (int i = 0; i < frameCount; i++)
        {
            yield return null;
        }

        if (!_isLoadingSavedGame && HasActiveSlot && IsGameplayScene(SceneManager.GetActiveScene().name))
        {
            SaveGame(_activeSlotIndex);
        }
    }

}
