using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class SaveManager
{

    private GameSaveData BuildCurrentGameSaveData(int slotIndex, Scene activeScene)
    {
        PlayerController player = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
        Vector3 playerPos = player != null ? player.transform.position : Vector3.zero;
        float playerRotY = player != null ? player.transform.eulerAngles.y : 0f;

        string objectiveText = string.Empty;
        int objectiveId = -1;
        int objectiveProgress = 0;
        bool isObjectiveActive = true;

        string activePlayerName = PlayerNameService.GetActivePlayerName();

        if (ObjectivesManager.Instance != null)
        {
            objectiveText = PlayerNameService.FormatText(ObjectivesManager.Instance.GetCurrentObjectiveDisplayText(), activePlayerName);
            objectiveId = ObjectivesManager.Instance.GetCurrentObjectiveId();
            objectiveProgress = ObjectivesManager.Instance.GetCurrentProgress();
            isObjectiveActive = ObjectivesManager.Instance.IsCurrentObjectiveActive();
        }

        int currentRep = ReputationManager.Instance != null
            ? ReputationManager.Instance.CurrentReputation
            : 50;

        int currentDay = DayManager.Instance != null
            ? Mathf.Max(1, DayManager.Instance.GetCurrentDay())
            : 1;

        int narrativeRisk = DayManager.Instance != null
            ? DayManager.Instance.NarrativeRiskScore
            : 0;

        bool connectDownload = UIManager.Instance != null && UIManager.Instance.IsConnectDownloadAvailable;
        bool connectInstalled = UIManager.Instance != null && UIManager.Instance.IsConnectInstalled;
        bool connectProfile = UIManager.Instance != null && UIManager.Instance.IsConnectProfileCreated;

        ConnectProfileData connectProfileSnapshot = ConnectAppManager.ExportProfileSaveData();
        List<ConnectPostData> connectPostsSnapshot = ConnectAppManager.ExportPostsSaveData();

        AppStoreManager appStoreManager = AppStoreManager.Instance != null
            ? AppStoreManager.Instance
            : FindAnyObjectByType<AppStoreManager>(FindObjectsInactive.Include);
        List<string> installedApps = appStoreManager != null
            ? appStoreManager.GetInstalledAppIds()
            : AppStoreManager.GetPersistedInstalledAppIds();
        if (connectInstalled && !installedApps.Exists(id => string.Equals(id, "connect", StringComparison.OrdinalIgnoreCase)))
        {
            installedApps.Add("connect");
        }

        List<ContactNarrativeSaveData> contactsProgress = MessagesManager.Instance != null
            ? MessagesManager.Instance.ExportContactsSaveData()
            : new List<ContactNarrativeSaveData>();

        List<DecisionVariableSaveData> decisionVars = DecisionDataManager.Instance != null
            ? DecisionDataManager.Instance.ExportVariables()
            : new List<DecisionVariableSaveData>();

        GalleryManager galleryManager = GalleryManager.Instance != null
            ? GalleryManager.Instance
            : FindAnyObjectByType<GalleryManager>(FindObjectsInactive.Include);

        List<string> unlockedPhotos = galleryManager != null
            ? galleryManager.ExportUnlockedPhotoPaths()
            : new List<string>();

        List<SceneInteractableSaveData> interactableStates = CaptureSceneInteractables(activeScene);

        ScenarioDataCollector.CollectCurrentRunKeys(out HashSet<string> currentRunNodes, out HashSet<string> currentRunEdges);
        HashSet<string> mergedNodes = new HashSet<string>(_slotDiscoveredScenarioNodes, StringComparer.Ordinal);
        mergedNodes.UnionWith(currentRunNodes);

        HashSet<string> mergedEdges = new HashSet<string>(_slotDiscoveredScenarioEdges, StringComparer.Ordinal);
        mergedEdges.UnionWith(currentRunEdges);

        float discoveryPercent = ScenarioDataCollector.ComputeDiscoveryPercentage(mergedNodes);

        return new GameSaveData
        {
            slotIndex = slotIndex,
            saveTimestamp = DateTime.Now.ToString(_timestampFormat),
            isOccupied = true,
            playerName = activePlayerName,
            currentObjective = objectiveText,
            sceneName = activeScene.name,
            sceneBuildIndex = activeScene.buildIndex,
            playerPosition = new SerializableVector3(playerPos),
            playerRotationY = playerRotY,
            reputationValue = currentRep,
            narrativeRiskScore = narrativeRisk,
            currentDay = currentDay,
            currentObjectiveId = objectiveId,
            currentObjectiveProgress = objectiveProgress,
            isCurrentObjectiveActive = isObjectiveActive,
            connectDownloadAvailable = connectDownload,
            connectInstalled = connectInstalled,
            connectProfileCreated = connectProfile,
            connectProfileData = connectProfileSnapshot,
            connectPosts = connectPostsSnapshot,
            installedAppIds = installedApps,
            contactNarrativeProgress = contactsProgress,
            decisionVariables = decisionVars,
            unlockedGalleryPhotos = unlockedPhotos,
            sceneInteractables = interactableStates,
            completedPlaythroughs = _slotCompletedPlaythroughs,
            scenarioDiscoveryPercent = discoveryPercent,
            discoveredScenarioNodes = new List<string>(mergedNodes),
            discoveredScenarioEdges = new List<string>(mergedEdges)
        };
    }

    private void RestorePersistentManagersState(GameSaveData saveData)
    {
        DayManager.ClearQueuedTestStart();

        ClearSlotDiscoveryCache();
        _slotCompletedPlaythroughs = saveData.completedPlaythroughs;
        if (saveData.discoveredScenarioNodes != null && saveData.discoveredScenarioNodes.Count > 0)
        {
            for (int i = 0; i < saveData.discoveredScenarioNodes.Count; i++)
            {
                if (!string.IsNullOrEmpty(saveData.discoveredScenarioNodes[i]))
                {
                    _slotDiscoveredScenarioNodes.Add(saveData.discoveredScenarioNodes[i]);
                }
            }
        }
        else if (saveData.decisionVariables != null && saveData.decisionVariables.Count > 0)
        {
            ScenarioDataCollector.ExtractKeysFromDecisionVariables(saveData.decisionVariables, _slotDiscoveredScenarioNodes);
        }

        if (saveData.discoveredScenarioEdges != null)
        {
            for (int i = 0; i < saveData.discoveredScenarioEdges.Count; i++)
            {
                if (!string.IsNullOrEmpty(saveData.discoveredScenarioEdges[i]))
                {
                    _slotDiscoveredScenarioEdges.Add(saveData.discoveredScenarioEdges[i]);
                }
            }
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetHasEnteredHomeFirstTime(true);
            GameManager.Instance.SetPlayerName(PlayerNameService.SanitizeName(saveData.playerName));
        }

        if (DayManager.Instance != null)
        {
            DayManager.Instance.SetCurrentDay(Mathf.Max(1, saveData.currentDay));
            DayManager.Instance.SetNarrativeRiskScore(saveData.narrativeRiskScore);
        }

        if (DecisionDataManager.Instance != null)
        {
            DecisionDataManager.Instance.RestoreVariables(saveData.decisionVariables);
        }

        var reputationManager = FindAnyObjectByType<ReputationManager>(FindObjectsInactive.Include);
        if (reputationManager != null)
        {
            reputationManager.RestoreReputation(saveData.reputationValue);
        }

        ApplySavedConnectState(saveData);
        ApplySavedAppStoreState(saveData);

        if (MessagesManager.Instance != null)
        {
            MessagesManager.Instance.RestoreContactsSaveData(saveData.contactNarrativeProgress);
        }

        GalleryManager galleryManager = GalleryManager.Instance != null
            ? GalleryManager.Instance
            : FindAnyObjectByType<GalleryManager>(FindObjectsInactive.Include);
        if (galleryManager != null)
        {
            galleryManager.RestoreUnlockedPhotos(saveData.unlockedGalleryPhotos);
        }

        if (ObjectivesManager.Instance != null)
        {
            ResolveRestoredObjectiveForSave(
                saveData,
                out int resolvedObjId,
                out int resolvedProgress,
                out bool resolvedActive);
            ObjectivesManager.Instance.RestoreObjectiveState(
                resolvedObjId,
                resolvedProgress,
                resolvedActive,
                Mathf.Max(1, saveData.currentDay));
        }
    }

    private static void ApplySavedConnectState(GameSaveData saveData)
    {
        if (saveData == null) return;

        bool effectiveProfileCreated = saveData.connectProfileCreated || saveData.currentDay >= 2;
        if (UIManager.Instance != null)
        {
            if (saveData.currentDay >= 2 && !saveData.connectInstalled)
            {
                UIManager.Instance.RestoreConnectState(true, true, true);
            }
            else
            {
                UIManager.Instance.RestoreConnectState(
                    saveData.connectDownloadAvailable,
                    saveData.connectInstalled,
                    saveData.connectProfileCreated);
            }
        }

        ConnectAppManager.RestoreFromSaveData(
            saveData.connectProfileData,
            saveData.connectPosts,
            effectiveProfileCreated,
            Mathf.Max(1, saveData.currentDay));
    }

    private static void ApplySavedAppStoreState(GameSaveData saveData)
    {
        if (saveData == null) return;

        List<string> effectiveIds = saveData.installedAppIds != null
            ? new List<string>(saveData.installedAppIds)
            : new List<string>();

        if ((saveData.connectInstalled || saveData.currentDay >= 2) &&
            !effectiveIds.Exists(id => string.Equals(id, "connect", StringComparison.OrdinalIgnoreCase)))
        {
            effectiveIds.Add("connect");
        }

        AppStoreManager.SetPersistedInstalledApps(effectiveIds);
        AppStoreManager appStore = AppStoreManager.Instance != null
            ? AppStoreManager.Instance
            : FindAnyObjectByType<AppStoreManager>(FindObjectsInactive.Include);
        appStore?.RestoreInstalledApps(effectiveIds);
    }

    public static void ResetRuntimeGameplayManagers()
    {
        DayManager.ClearQueuedTestStart();
        DailyNarrativeFlowController.ResetRuntimeState();
        TransitionManager.Instance?.ResetCutsceneState();
        PhoneNotificationController.Instance?.ClearAllNotifications();
        AppStoreManager.ClearPersistedInstalledApps();
        (AppStoreManager.Instance ?? FindAnyObjectByType<AppStoreManager>(FindObjectsInactive.Include))?.ResetStoreState();
        ConnectAppManager.ResetPersistedState();
        (ConnectAppManager.Instance ?? FindAnyObjectByType<ConnectAppManager>(FindObjectsInactive.Include))?.ResetUIState();

        DialogueManager dialogueManager = FindAnyObjectByType<DialogueManager>(FindObjectsInactive.Include);
        dialogueManager?.ResetDialogueState();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetHasEnteredHomeFirstTime(false);
        }

        if (DayManager.Instance != null)
        {
            DayManager.Instance.ResetDay();
        }

        if (DecisionDataManager.Instance != null)
        {
            DecisionDataManager.Instance.ResetVariables();
        }

        ReputationManager reputationManager = FindAnyObjectByType<ReputationManager>(FindObjectsInactive.Include);
        if (reputationManager != null)
        {
            reputationManager.ResetReputation();
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.HideScenarioSystem();
            UIManager.Instance.ResetConnectState();
        }

        if (MessagesManager.Instance != null)
        {
            MessagesManager.Instance.ResetToInitialState();
        }

        PhoneStateMachine phoneState = MessagesManager.Instance != null
            ? MessagesManager.Instance.GetPhoneStateMachine()
            : FindAnyObjectByType<PhoneStateMachine>(FindObjectsInactive.Include);
        phoneState?.ChangeState((int)PhoneState.IDLE);

        if (ObjectivesManager.Instance != null)
        {
            ObjectivesManager.Instance.ResetObjectives();
        }

        GalleryManager galleryManager = GalleryManager.Instance != null
            ? GalleryManager.Instance
            : FindAnyObjectByType<GalleryManager>(FindObjectsInactive.Include);
        if (galleryManager != null)
        {
            galleryManager.RestoreUnlockedPhotos(new List<string>());
        }
    }

    private IEnumerator FinalizeLoadedSceneNextFrame(GameSaveData saveData, bool playerAlreadyPositioned)
    {
        // Wait one frame so all scene MonoBehaviours finish Awake() and Start()
        yield return null;

        if (!playerAlreadyPositioned)
        {
            ApplyPlayerSpawnTransform(saveData);
        }

        ApplySavedConnectState(saveData);
        ApplySavedAppStoreState(saveData);
        RestoreSceneInteractables(SceneManager.GetActiveScene(), saveData.sceneInteractables);

        if (ObjectivesManager.Instance != null)
        {
            ResolveRestoredObjectiveForSave(
                saveData,
                out int resolvedObjId,
                out int resolvedProgress,
                out bool resolvedActive);
            ObjectivesManager.Instance.RestoreObjectiveState(
                resolvedObjId,
                resolvedProgress,
                resolvedActive,
                Mathf.Max(1, saveData.currentDay));
        }

        EnsureInteractablesForMigratedSave(SceneManager.GetActiveScene(), saveData);

        var reputationManager = FindAnyObjectByType<ReputationManager>(FindObjectsInactive.Include);
        if (reputationManager != null)
        {
            reputationManager.RestoreReputation(saveData.reputationValue);
        }

        int loadedSlot = _activeSlotIndex;
        _isLoadingSavedGame = false;
        _pendingLoadData = null;

        OnGameLoaded?.Invoke(loadedSlot);
    }

    private bool ApplyPlayerSpawnTransform(GameSaveData saveData)
    {
        if (saveData == null) return false;

        PlayerController player = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
        if (player == null)
        {
            Debug.LogWarning("[SaveManager] PlayerController not found in loaded scene; could not apply saved position.");
            return false;
        }

        Vector3 spawnPosition = saveData.playerPosition.ToVector3() + (Vector3.up * _spawnHeightOffset);
        Quaternion spawnRotation = Quaternion.Euler(0f, saveData.playerRotationY, 0f);

        CharacterController characterController = player.GetComponent<CharacterController>();
        if (characterController != null)
        {
            bool wasEnabled = characterController.enabled;
            characterController.enabled = false;
            player.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            characterController.enabled = wasEnabled;
        }
        else
        {
            player.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        }

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.position = spawnPosition;
            rb.rotation = spawnRotation;
        }

        PlayerStateMachine stateMachine = player.GetComponent<PlayerStateMachine>();
        if (stateMachine != null)
        {
            stateMachine.SetPhoneOpen(false);
            stateMachine.ChangeState(PlayerState.Idle);
        }

        Physics.SyncTransforms();
        return true;
    }

    private static List<SceneInteractableSaveData> CaptureSceneInteractables(Scene scene)
    {
        List<SceneInteractableSaveData> list = new List<SceneInteractableSaveData>();
        if (!scene.IsValid() || !scene.isLoaded) return list;

        IInteractable[] interactables = FindObjectsByType<IInteractable>(FindObjectsInactive.Include);
        for (int i = 0; i < interactables.Length; i++)
        {
            IInteractable item = interactables[i];
            if (item == null || item.gameObject.scene != scene) continue;

            list.Add(new SceneInteractableSaveData
            {
                sceneName = scene.name,
                hierarchyPath = GetHierarchyPath(item.transform),
                canInteract = item.CanInteract()
            });
        }

        return list;
    }

    private static void RestoreSceneInteractables(Scene scene, List<SceneInteractableSaveData> savedInteractables)
    {
        if (!scene.IsValid() || !scene.isLoaded || savedInteractables == null || savedInteractables.Count == 0)
        {
            return;
        }

        Dictionary<string, bool> lookup = new Dictionary<string, bool>(StringComparer.Ordinal);
        for (int i = 0; i < savedInteractables.Count; i++)
        {
            SceneInteractableSaveData entry = savedInteractables[i];
            if (string.Equals(entry.sceneName, scene.name, StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrEmpty(entry.hierarchyPath))
            {
                lookup[entry.hierarchyPath] = entry.canInteract;
            }
        }

        if (lookup.Count == 0) return;

        IInteractable[] interactables = FindObjectsByType<IInteractable>(FindObjectsInactive.Include);
        for (int i = 0; i < interactables.Length; i++)
        {
            IInteractable item = interactables[i];
            if (item == null || item.gameObject.scene != scene) continue;

            string path = GetHierarchyPath(item.transform);
            if (lookup.TryGetValue(path, out bool canInteract))
            {
                item.SetCanInteract(canInteract);
            }
        }
    }

    public static void ResolveRestoredObjectiveForSave(
        GameSaveData saveData,
        out int resolvedId,
        out int resolvedProgress,
        out bool resolvedActive)
    {
        if (saveData == null)
        {
            resolvedId = ObjectivesManager.ClearObjectiveSentinel;
            resolvedProgress = 0;
            resolvedActive = false;
            return;
        }

        int savedDay = Mathf.Max(1, saveData.currentDay);
        int savedId = saveData.currentObjectiveId;

        if (!saveData.isCurrentObjectiveActive || savedId < 0)
        {
            resolvedId = ObjectivesManager.ClearObjectiveSentinel;
            resolvedProgress = 0;
            resolvedActive = false;
            return;
        }

        if (ObjectivesManager.IsRemovedObsoleteObjectiveId(savedId))
        {
            resolvedId = ObjectivesManager.ClearObjectiveSentinel;
            resolvedProgress = 0;
            resolvedActive = false;
            return;
        }

        if (savedId == 43)
        {
            resolvedId = 10;
            resolvedProgress = 0;
            resolvedActive = true;
            return;
        }

        if (savedDay <= 1)
        {
            resolvedId = savedId;
            resolvedProgress = saveData.currentObjectiveProgress;
            resolvedActive = saveData.isCurrentObjectiveActive;
            return;
        }

        if (savedId >= 2 &&
            (ObjectivesManager.Instance == null || ObjectivesManager.Instance.GetObjectiveById(savedId) != null))
        {
            resolvedId = savedId;
            resolvedProgress = saveData.currentObjectiveProgress;
            resolvedActive = true;
            return;
        }

        if (ObjectivesManager.Instance != null)
        {
            int byTextId = ObjectivesManager.Instance.FindNonTutorialObjectiveIdByDisplayText(saveData.currentObjective);
            if (byTextId >= 2)
            {
                resolvedId = byTextId;
                resolvedProgress = saveData.currentObjectiveProgress;
                resolvedActive = true;
                return;
            }
        }

        int inferredId = InferNonTutorialObjectiveForLaterDay(saveData, savedDay);
        if (inferredId >= 2)
        {
            resolvedId = inferredId;
            resolvedProgress = 0;
            resolvedActive = true;
        }
        else
        {
            resolvedId = ObjectivesManager.ClearObjectiveSentinel;
            resolvedProgress = 0;
            resolvedActive = false;
        }
    }

    private static int InferNonTutorialObjectiveForLaterDay(GameSaveData saveData, int day)
    {
        bool inSchool = string.Equals(saveData.sceneName, GameScenes.School, StringComparison.OrdinalIgnoreCase);
        if (inSchool)
        {
            bool classFinished = NPCData.IsSchoolClassFinished() ||
                                 HasSavedInteractableEnabled(saveData, "SchoolDoor");
            if (classFinished)
            {
                return day switch
                {
                    2 => 12,
                    3 => HasPendingContactNode(saveData, "Noah", 31) ? ObjectivesManager.ClearObjectiveSentinel : 20,
                    4 => 27,
                    5 => 35,
                    _ => 5
                };
            }

            return day switch
            {
                2 => 10,
                3 => 18,
                4 => 25,
                5 => 33,
                _ => 3
            };
        }

        switch (day)
        {
            case 2:
                return ObjectivesManager.ClearObjectiveSentinel;

            case 3:
                if (HasPendingContactNode(saveData, "Noah", 29, 356))
                {
                    return 16;
                }
                return ObjectivesManager.ClearObjectiveSentinel;

            case 4:
                if (HasPendingContactNode(saveData, "Riley", 56, 360))
                {
                    return 29;
                }
                return ObjectivesManager.ClearObjectiveSentinel;

            case 5:
                return ObjectivesManager.ClearObjectiveSentinel;

            default:
                return ObjectivesManager.ClearObjectiveSentinel;
        }
    }

    private static bool HasPendingContactNode(GameSaveData saveData, string contactName, params int[] nodeIds)
    {
        if (saveData?.contactNarrativeProgress == null || nodeIds == null || nodeIds.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < saveData.contactNarrativeProgress.Count; i++)
        {
            ContactNarrativeSaveData entry = saveData.contactNarrativeProgress[i];
            if (entry == null || !string.Equals(entry.contactName, contactName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!entry.hasNewMessages)
            {
                return false;
            }

            for (int j = 0; j < nodeIds.Length; j++)
            {
                if (entry.currentNarrativeNodeId == nodeIds[j])
                {
                    return true;
                }
            }

            return false;
        }

        return false;
    }

    private static bool HasSavedInteractableEnabled(GameSaveData saveData, string objectNameContains)
    {
        if (saveData?.sceneInteractables == null || string.IsNullOrEmpty(objectNameContains))
        {
            return false;
        }

        for (int i = 0; i < saveData.sceneInteractables.Count; i++)
        {
            SceneInteractableSaveData entry = saveData.sceneInteractables[i];
            if (!string.IsNullOrEmpty(entry.hierarchyPath) &&
                entry.hierarchyPath.IndexOf(objectNameContains, StringComparison.OrdinalIgnoreCase) >= 0 &&
                entry.canInteract)
            {
                return true;
            }
        }

        return false;
    }

    private static void EnsureInteractablesForMigratedSave(Scene scene, GameSaveData saveData)
    {
        if (!scene.IsValid() || !scene.isLoaded || saveData == null)
        {
            return;
        }

        if (!string.Equals(scene.name, GameScenes.Home, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        int savedDay = Mathf.Max(1, saveData.currentDay);
        bool needDoor = ObjectivesManager.IsRemovedGoToSchoolObjectiveId(saveData.currentObjectiveId);
        bool lockMorningDoorForMessages =
            (savedDay == 2 && HasPendingContactNode(saveData, "Alex", 15, 108, 109)) ||
            (savedDay == 4 && (HasPendingContactNode(saveData, "Unknown", 45, 355, 175, 176, 177) ||
                               HasPendingContactNode(saveData, "Unknown Number", 45, 355, 175, 176, 177))) ||
            (savedDay == 5 && HasPendingContactNode(saveData, "Riley", 57, 361, 186, 187, 188));
        bool needBed = ObjectivesManager.IsRemovedGoToSleepObjectiveId(saveData.currentObjectiveId);
        bool lockDay2BedForMessages =
            savedDay == 2 &&
            (HasPendingContactNode(saveData, "Jamie", 20, 21, 22, 23, 24, 116, 117, 118, 119, 126, 127, 128, 129, 136, 137, 138, 139) ||
             HasPendingContactNode(saveData, "Noah", 28));
        if (!needDoor && !needBed && !lockMorningDoorForMessages && !lockDay2BedForMessages)
        {
            return;
        }

        EventInteractable[] interactables = FindObjectsByType<EventInteractable>(FindObjectsInactive.Include);
        for (int i = 0; i < interactables.Length; i++)
        {
            EventInteractable item = interactables[i];
            if (item == null || item.gameObject.scene != scene) continue;

            if (item.PublishesEvent("OpenMap"))
            {
                if (lockMorningDoorForMessages)
                {
                    item.DisableInteraction();
                }
                else if (needDoor)
                {
                    item.EnableInteraction();
                }
            }

            if (item.PublishesEvent("SleepTransition"))
            {
                if (lockDay2BedForMessages)
                {
                    item.DisableInteraction();
                }
                else if (needBed)
                {
                    item.EnableInteraction();
                }
            }
        }
    }

    private static string GetHierarchyPath(Transform target)
    {
        if (target == null) return string.Empty;

        StringBuilder sb = new StringBuilder(target.name);
        Transform current = target.parent;
        while (current != null)
        {
            sb.Insert(0, current.name + "/");
            current = current.parent;
        }
        return sb.ToString();
    }

    private GameSaveData ReadSaveFileFromDisk(int slotIndex)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        string key = GetWebGLSaveKey(slotIndex);
        if (!PlayerPrefs.HasKey(key))
        {
            return null;
        }

        try
        {
            string json = PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            return JsonUtility.FromJson<GameSaveData>(json);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveManager] Failed to parse WebGL save '{key}': {ex.Message}");
            return null;
        }
#else
        string filePath = GetSaveFilePath(slotIndex);
        if (!File.Exists(filePath))
        {
            return null;
        }

        try
        {
            string json = File.ReadAllText(filePath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            return JsonUtility.FromJson<GameSaveData>(json);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveManager] Failed to parse save file '{filePath}': {ex.Message}");
            return null;
        }
#endif
    }

    private bool IsGameplayScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName)) return false;
        return !string.Equals(sceneName, _mainMenuSceneName, StringComparison.OrdinalIgnoreCase);
    }

    [ContextMenu("Debug: Save To Slot 0")]
    private void DebugSaveSlot0() => SaveGame(0);

    [ContextMenu("Debug: Load From Slot 0")]
    private void DebugLoadSlot0() => LoadGame(0);

    [ContextMenu("Debug: Delete Slot 0")]
    private void DebugDeleteSlot0() => DeleteSave(0);

    [ContextMenu("Debug: Log Persistent Data Path")]
    private void DebugLogSaveFolder() => Debug.Log($"[SaveManager] Save folder: {Application.persistentDataPath}");

}
