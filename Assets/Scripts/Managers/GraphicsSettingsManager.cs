using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GraphicsSettingsManager : MonoBehaviour
{
    public const string PrefKeyQualityLevel = "Setting_GraphicsQualityLevel";
    public const string EventQualityLevelChanged = "Settings_GraphicsQualityChanged";

    private const string DefaultQualityName = "Medium";

    public static GraphicsSettingsManager Instance { get; private set; }

    [Header("Optional: Direct Dropdown (if not using SettingsPanelUI)")]
    [SerializeField] private TMP_Dropdown _qualityDropdown;

    private CharacterPerformanceOptimizer _performanceOptimizer;

    public int CurrentQualityIndex { get; private set; }

    public string[] AvailableQualityNames => QualitySettings.names;

    public event Action<int> OnQualityLevelChanged;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }

            EnsurePerformanceOptimizer();
            LoadAndApplySavedQuality();
        }
        else if (Instance != this)
        {
            Destroy(this);
        }
    }

    private void Start()
    {
        if (_qualityDropdown != null)
        {
            BindDropdown(_qualityDropdown);
        }

        EnsurePerformanceOptimizer();
        _performanceOptimizer.RefreshAndApply(CurrentQualityIndex);
    }

    private void OnDestroy()
    {
        if (_qualityDropdown != null)
        {
            _qualityDropdown.onValueChanged.RemoveListener(SetQualityLevel);
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void LoadAndApplySavedQuality()
    {
        string[] names = QualitySettings.names;
        if (names == null || names.Length == 0)
        {
            CurrentQualityIndex = 0;
            return;
        }

        int defaultIndex = ResolveDefaultQualityIndex(names);
        int savedIndex = PlayerPrefs.GetInt(PrefKeyQualityLevel, defaultIndex);
        int clampedIndex = Mathf.Clamp(savedIndex, 0, names.Length - 1);

        ApplyQualityLevel(clampedIndex, savePreference: !PlayerPrefs.HasKey(PrefKeyQualityLevel));
    }

    public void SetQualityLevel(int index)
    {
        string[] names = QualitySettings.names;
        if (names == null || names.Length == 0)
        {
            return;
        }

        int clampedIndex = Mathf.Clamp(index, 0, names.Length - 1);
        ApplyQualityLevel(clampedIndex, savePreference: true);
    }

    public void PopulateDropdown(TMP_Dropdown dropdown)
    {
        if (dropdown == null)
        {
            return;
        }

        string[] names = QualitySettings.names;
        List<TMP_Dropdown.OptionData> options = new List<TMP_Dropdown.OptionData>(names.Length);
        for (int i = 0; i < names.Length; i++)
        {
            options.Add(new TMP_Dropdown.OptionData(names[i]));
        }

        dropdown.ClearOptions();
        dropdown.AddOptions(options);

        int activeIndex = Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, Mathf.Max(0, names.Length - 1));
        CurrentQualityIndex = activeIndex;
        dropdown.SetValueWithoutNotify(activeIndex);
        dropdown.RefreshShownValue();
    }

    public void BindDropdown(TMP_Dropdown dropdown)
    {
        if (dropdown == null)
        {
            return;
        }

        PopulateDropdown(dropdown);
        dropdown.onValueChanged.RemoveListener(SetQualityLevel);
        dropdown.onValueChanged.AddListener(SetQualityLevel);
    }

    private void ApplyQualityLevel(int index, bool savePreference)
    {
        // Pass true so URP asset settings, shadows, MSAA, and mipmaps rebuild immediately.
        QualitySettings.SetQualityLevel(index, true);
        QualitySettings.vSyncCount = 1;
        CurrentQualityIndex = index;

        if (savePreference)
        {
            PlayerPrefs.SetInt(PrefKeyQualityLevel, index);
            PlayerPrefs.Save();
        }

        if (_qualityDropdown != null)
        {
            _qualityDropdown.SetValueWithoutNotify(index);
            _qualityDropdown.RefreshShownValue();
        }

        EnsurePerformanceOptimizer();
        _performanceOptimizer.HandleQualityChanged(index);

        OnQualityLevelChanged?.Invoke(index);
        EventBus.Instance?.Publish(EventQualityLevelChanged, index);
    }

    private void EnsurePerformanceOptimizer()
    {
        if (_performanceOptimizer == null)
        {
            _performanceOptimizer = GetComponent<CharacterPerformanceOptimizer>();
            if (_performanceOptimizer == null)
            {
                _performanceOptimizer = gameObject.AddComponent<CharacterPerformanceOptimizer>();
            }
        }
    }

    private static int ResolveDefaultQualityIndex(string[] names)
    {
        for (int i = 0; i < names.Length; i++)
        {
            if (string.Equals(names[i], DefaultQualityName, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, names.Length - 1);
    }
}
