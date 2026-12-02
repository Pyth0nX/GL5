using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[Serializable]
public struct ReputationTierVisualPreset
{
    [Tooltip("Vignette intensity (0 = none, higher values darken screen edges).")]
    [Range(0f, 1f)]
    public float vignetteIntensity;

    [Tooltip("Vignette border smoothness (higher values produce a softer falloff).")]
    [Range(0.01f, 1f)]
    public float vignetteSmoothness;

    [Tooltip("Tint color applied to the vignette border.")]
    public Color vignetteColor;

    [Tooltip("Color saturation adjustment (-100 = grayscale, 0 = neutral, +100 = vivid).")]
    [Range(-100f, 100f)]
    public float saturation;

    [Tooltip("Color contrast adjustment (-100 = flat, 0 = neutral, +100 = high contrast).")]
    [Range(-100f, 100f)]
    public float contrast;

    public static ReputationTierVisualPreset CreateDefaultVeryLow()
    {
        return new ReputationTierVisualPreset
        {
            vignetteIntensity = 0.75f,
            vignetteSmoothness = 0.62f,
            vignetteColor = new Color(0.02f, 0.005f, 0.015f, 1f),
            saturation = -55f,
            contrast = 25f
        };
    }

    public static ReputationTierVisualPreset CreateDefaultLow()
    {
        return new ReputationTierVisualPreset
        {
            vignetteIntensity = 0.54f,
            vignetteSmoothness = 0.50f,
            vignetteColor = new Color(0.02f, 0.01f, 0.02f, 1f),
            saturation = -25f,
            contrast = 12f
        };
    }

    public static ReputationTierVisualPreset CreateDefaultNeutral()
    {
        return new ReputationTierVisualPreset
        {
            vignetteIntensity = 0.38f,
            vignetteSmoothness = 0.42f,
            vignetteColor = Color.black,
            saturation = 0f,
            contrast = 0f
        };
    }

    public static ReputationTierVisualPreset CreateDefaultHigh()
    {
        return new ReputationTierVisualPreset
        {
            vignetteIntensity = 0.12f,
            vignetteSmoothness = 0.30f,
            vignetteColor = Color.black,
            saturation = 10f,
            contrast = 4f
        };
    }

    public static ReputationTierVisualPreset CreateDefaultVeryHigh()
    {
        return new ReputationTierVisualPreset
        {
            vignetteIntensity = 0f,
            vignetteSmoothness = 0.25f,
            vignetteColor = Color.black,
            saturation = 20f,
            contrast = 8f
        };
    }

    public static ReputationTierVisualPreset Lerp(
        in ReputationTierVisualPreset from,
        in ReputationTierVisualPreset to,
        float t)
    {
        return new ReputationTierVisualPreset
        {
            vignetteIntensity = Mathf.Clamp01(Mathf.LerpUnclamped(from.vignetteIntensity, to.vignetteIntensity, t)),
            vignetteSmoothness = Mathf.Clamp(Mathf.LerpUnclamped(from.vignetteSmoothness, to.vignetteSmoothness, t), 0.01f, 1f),
            vignetteColor = Color.LerpUnclamped(from.vignetteColor, to.vignetteColor, t),
            saturation = Mathf.Clamp(Mathf.LerpUnclamped(from.saturation, to.saturation, t), -100f, 100f),
            contrast = Mathf.Clamp(Mathf.LerpUnclamped(from.contrast, to.contrast, t), -100f, 100f)
        };
    }

    public bool ApproximatelyEquals(in ReputationTierVisualPreset other)
    {
        const float epsilon = 0.0005f;
        return Mathf.Abs(vignetteIntensity - other.vignetteIntensity) <= epsilon &&
               Mathf.Abs(vignetteSmoothness - other.vignetteSmoothness) <= epsilon &&
               Mathf.Abs(saturation - other.saturation) <= epsilon &&
               Mathf.Abs(contrast - other.contrast) <= epsilon &&
               Mathf.Abs(vignetteColor.r - other.vignetteColor.r) <= epsilon &&
               Mathf.Abs(vignetteColor.g - other.vignetteColor.g) <= epsilon &&
               Mathf.Abs(vignetteColor.b - other.vignetteColor.b) <= epsilon &&
               Mathf.Abs(vignetteColor.a - other.vignetteColor.a) <= epsilon;
    }
}

[DisallowMultipleComponent]
public class ReputationPostProcessController : MonoBehaviour
{
    [Header("General Toggle")]
    [Tooltip("Master runtime toggle to enable or disable reputation visual feedback on the fly.")]
    [SerializeField] private bool _enableVisualFeedback = true;

    [Tooltip("Automatically enables post-processing rendering on the active Main Camera when visual feedback is active.")]
    [SerializeField] private bool _ensureCameraPostProcessing = true;

    [Header("Post-Processing Volume")]
    [Tooltip("Target URP Volume controlled by this module. Automatically resolved on this GameObject if left unassigned.")]
    [SerializeField] private Volume _postProcessVolume;

    [Header("Transition Settings")]
    [Tooltip("Duration in seconds to smoothly interpolate between reputation visual states.")]
    [SerializeField, Range(0.05f, 10f)] private float _transitionDuration = 1.25f;

    [Tooltip("Easing curve used during Lerp transitions between tier presets.")]
    [SerializeField] private AnimationCurve _transitionCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("Uses unscaled delta time so visual transitions remain smooth even when Time.timeScale is 0.")]
    [SerializeField] private bool _useUnscaledTime = true;

    [Header("Progressive Vignette (Continuous 0..100)")]
    [Tooltip("Continuously scales vignette intensity and smoothness from numeric reputation (visible at Neutral 50, stronger toward 0, cleared at >= 75%).")]
    [SerializeField] private bool _useProgressiveVignette = true;

    [Tooltip("Normalized reputation ratio (0..1) at or above which the vignette completely disappears (0.75 = 75 on a 0..100 scale).")]
    [SerializeField, Range(0.5f, 1f)] private float _vignetteClearNormalizedReputation = 0.75f;

    [Tooltip("Vignette intensity at minimum reputation (0).")]
    [SerializeField, Range(0f, 1f)] private float _vignetteIntensityAtZero = 0.75f;

    [Tooltip("Default vignette intensity at Neutral starting reputation (50), reflecting ongoing bullying stress.")]
    [SerializeField, Range(0f, 1f)] private float _vignetteIntensityAtNeutral = 0.38f;

    [Tooltip("Vignette smoothness at minimum reputation (0). Higher values extend dark edges further inward.")]
    [SerializeField, Range(0.01f, 1f)] private float _vignetteSmoothnessAtZero = 0.62f;

    [Tooltip("Vignette smoothness at Neutral starting reputation (50).")]
    [SerializeField, Range(0.01f, 1f)] private float _vignetteSmoothnessAtNeutral = 0.42f;

    [Tooltip("Vignette smoothness as the effect fades out toward the clear threshold.")]
    [SerializeField, Range(0.01f, 1f)] private float _vignetteSmoothnessAtClear = 0.25f;

    [Tooltip("Vignette border tint at minimum reputation (0).")]
    [SerializeField] private Color _vignetteDarkColor = new Color(0.02f, 0.005f, 0.015f, 1f);

    [Tooltip("Vignette border tint at Neutral starting reputation (50).")]
    [SerializeField] private Color _vignetteNeutralColor = Color.black;

    [Header("Tier Visual Presets (5 Levels)")]
    [Tooltip("Visual preset for VeryLow reputation (severe anxiety: strong vignette, heavy desaturation, stark contrast).")]
    [SerializeField] private ReputationTierVisualPreset _veryLowPreset = ReputationTierVisualPreset.CreateDefaultVeryLow();

    [Tooltip("Visual preset for Low reputation (mild anxiety: moderate vignette, desaturated, slightly elevated contrast).")]
    [SerializeField] private ReputationTierVisualPreset _lowPreset = ReputationTierVisualPreset.CreateDefaultLow();

    [Tooltip("Visual preset for Neutral reputation (balanced baseline aesthetic).")]
    [SerializeField] private ReputationTierVisualPreset _neutralPreset = ReputationTierVisualPreset.CreateDefaultNeutral();

    [Tooltip("Visual preset for High reputation (calm confidence: clean borders, gently warmer saturation).")]
    [SerializeField] private ReputationTierVisualPreset _highPreset = ReputationTierVisualPreset.CreateDefaultHigh();

    [Tooltip("Visual preset for VeryHigh reputation (strong security: clean borders, vibrant saturation and crisp contrast).")]
    [SerializeField] private ReputationTierVisualPreset _veryHighPreset = ReputationTierVisualPreset.CreateDefaultVeryHigh();

    [Header("Live Inspector Preview (Optional)")]
    [Tooltip("When enabled, overrides the ReputationManager tier to preview and balance the selected tier live in Play Mode.")]
    [SerializeField] private bool _usePreviewTier = false;

    [Tooltip("Target tier to preview when Use Preview Tier is active.")]
    [SerializeField] private ReputationTier _previewTier = ReputationTier.Neutral;

    [Tooltip("When enabled, overrides ReputationManager with Preview Reputation (0..100) to preview the continuous vignette curve live.")]
    [SerializeField] private bool _usePreviewReputation = false;

    [Tooltip("Target numeric reputation (0..100) when Use Preview Reputation is active.")]
    [SerializeField, Range(0, 100)] private int _previewReputation = 50;

    private ReputationManager _boundReputationManager;
    private VolumeProfile _runtimeProfile;
    private Vignette _vignette;
    private ColorAdjustments _colorAdjustments;

    private ReputationTier _trackedReputationTier = ReputationTier.Neutral;
    private ReputationTier _activeTargetTier = ReputationTier.Neutral;
    private int _trackedReputationValue = 50;
    private int _activeTargetReputationValue = 50;
    private ReputationTierVisualPreset _currentVisualState;
    private ReputationTierVisualPreset _transitionStartState;
    private ReputationTierVisualPreset _targetVisualState;

    private float _transitionElapsed = 0f;
    private bool _isTransitioning = false;
    private bool _isInitialized = false;
    private bool _loggedMissingVolumeWarning = false;

    public bool EnableVisualFeedback
    {
        get => _enableVisualFeedback;
        set => SetVisualFeedbackEnabled(value);
    }

    public ReputationTier ActiveTargetTier => _activeTargetTier;

    private void Awake()
    {
        InitializeVolumeComponents();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        TryBindToReputationManager();

        if (_isInitialized)
        {
            SyncTargetState(immediate: false);
        }
    }

    private void Start()
    {
        TryBindToReputationManager();
        EnsureActiveCameraPostProcessing();
        SyncTargetState(immediate: true);
        _isInitialized = true;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnbindFromReputationManager();
    }

    private void OnDestroy()
    {
        UnbindFromReputationManager();

        if (_runtimeProfile != null)
        {
            Destroy(_runtimeProfile);
            _runtimeProfile = null;
        }
    }

    private void OnValidate()
    {
        _transitionDuration = Mathf.Max(0.05f, _transitionDuration);
        _vignetteClearNormalizedReputation = Mathf.Clamp(_vignetteClearNormalizedReputation, 0.5f, 1f);
        _vignetteIntensityAtZero = Mathf.Clamp01(_vignetteIntensityAtZero);
        _vignetteIntensityAtNeutral = Mathf.Clamp01(_vignetteIntensityAtNeutral);
        _vignetteSmoothnessAtZero = Mathf.Clamp(_vignetteSmoothnessAtZero, 0.01f, 1f);
        _vignetteSmoothnessAtNeutral = Mathf.Clamp(_vignetteSmoothnessAtNeutral, 0.01f, 1f);
        _vignetteSmoothnessAtClear = Mathf.Clamp(_vignetteSmoothnessAtClear, 0.01f, 1f);

        if (_transitionCurve == null || _transitionCurve.length == 0)
        {
            _transitionCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        }

        if (!Application.isPlaying || !_isInitialized)
        {
            return;
        }

        if (IsVisualFeedbackActiveInCurrentScene())
        {
            EnsureActiveCameraPostProcessing();
        }

        int desiredReputation = GetDesiredReputationValue();
        ReputationTier desiredTier = GetDesiredTier();
        if (desiredReputation != _activeTargetReputationValue || desiredTier != _activeTargetTier)
        {
            StartTransitionToReputation(desiredReputation, desiredTier);
        }
        else
        {
            _targetVisualState = EvaluateVisualStateForReputation(desiredReputation, desiredTier);
            if (!_isTransitioning)
            {
                _currentVisualState = _targetVisualState;
                ApplyVisualStateToVolume(_currentVisualState);
            }
        }
    }

    private void Update()
    {
        if (_postProcessVolume == null || _vignette == null || _colorAdjustments == null)
        {
            return;
        }

        if (_boundReputationManager == null)
        {
            TryBindToReputationManager();
        }

        int desiredReputation = GetDesiredReputationValue();
        ReputationTier desiredTier = GetDesiredTier();
        if (desiredReputation != _activeTargetReputationValue || desiredTier != _activeTargetTier)
        {
            StartTransitionToReputation(desiredReputation, desiredTier);
        }

        float deltaTime = _useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        UpdateVolumeWeight(deltaTime);

        if (_isTransitioning)
        {
            AdvancePresetTransition(deltaTime);
        }
    }

    public void SetVisualFeedbackEnabled(bool isEnabled)
    {
        _enableVisualFeedback = isEnabled;
        if (IsVisualFeedbackActiveInCurrentScene())
        {
            EnsureActiveCameraPostProcessing();
        }
    }

    public void ToggleVisualFeedback()
    {
        SetVisualFeedbackEnabled(!_enableVisualFeedback);
    }

    public void OnReputationTierChanged(ReputationTier newTier)
    {
        HandleReputationTierChanged(newTier);
    }

    public ReputationTierVisualPreset GetPresetForTier(ReputationTier tier)
    {
        return tier switch
        {
            ReputationTier.VeryLow => _veryLowPreset,
            ReputationTier.Low => _lowPreset,
            ReputationTier.High => _highPreset,
            ReputationTier.VeryHigh => _veryHighPreset,
            _ => _neutralPreset
        };
    }

    private ReputationTier GetDesiredTier()
    {
        if (_usePreviewReputation)
        {
            return EvaluateTierForValue(_previewReputation);
        }

        return _usePreviewTier ? _previewTier : _trackedReputationTier;
    }

    private int GetDesiredReputationValue()
    {
        GetReputationBounds(out int minRep, out int maxRep, out int neutralRep, out int veryLowMax, out int lowMax, out int highMin, out _);

        if (_usePreviewReputation)
        {
            return Mathf.Clamp(_previewReputation, minRep, maxRep);
        }

        if (_usePreviewTier)
        {
            float clearRep = Mathf.Lerp(minRep, maxRep, Mathf.Clamp01(_vignetteClearNormalizedReputation));
            return _previewTier switch
            {
                ReputationTier.VeryLow => minRep,
                ReputationTier.Low => Mathf.RoundToInt(Mathf.Lerp(veryLowMax, lowMax, 0.5f)),
                ReputationTier.High => Mathf.RoundToInt(Mathf.Lerp(highMin, clearRep, 0.5f)),
                ReputationTier.VeryHigh => maxRep,
                _ => neutralRep
            };
        }

        return Mathf.Clamp(_trackedReputationValue, minRep, maxRep);
    }

    private bool IsVisualFeedbackActiveInCurrentScene()
    {
        if (!_enableVisualFeedback)
        {
            return false;
        }

        return !string.Equals(SceneManager.GetActiveScene().name, GameScenes.MainMenu, StringComparison.OrdinalIgnoreCase);
    }

    private void InitializeVolumeComponents()
    {
        if (_postProcessVolume == null)
        {
            TryGetComponent(out _postProcessVolume);
        }

        if (_postProcessVolume == null)
        {
            if (!_loggedMissingVolumeWarning)
            {
                Debug.LogWarning("[ReputationPostProcessController] No URP Volume component assigned or found on GameObject. Visual feedback remains inactive.");
                _loggedMissingVolumeWarning = true;
            }
            return;
        }

        // Clone the shared profile at runtime so asset files on disk are never dirtied during Play Mode
        if (_postProcessVolume.sharedProfile != null)
        {
            _runtimeProfile = Instantiate(_postProcessVolume.sharedProfile);
            _runtimeProfile.name = $"{_postProcessVolume.sharedProfile.name} (Runtime Clone)";
        }
        else
        {
            _runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            _runtimeProfile.name = "ReputationFeedbackProfile (Runtime Generated)";
        }

        _postProcessVolume.profile = _runtimeProfile;

        if (!_runtimeProfile.TryGet(out _vignette))
        {
            _vignette = _runtimeProfile.Add<Vignette>(overrides: true);
        }

        if (!_runtimeProfile.TryGet(out _colorAdjustments))
        {
            _colorAdjustments = _runtimeProfile.Add<ColorAdjustments>(overrides: true);
        }

        _vignette.active = true;
        _vignette.intensity.overrideState = true;
        _vignette.smoothness.overrideState = true;
        _vignette.color.overrideState = true;
        _vignette.rounded.overrideState = true;
        _vignette.rounded.value = false;

        _colorAdjustments.active = true;
        _colorAdjustments.saturation.overrideState = true;
        _colorAdjustments.contrast.overrideState = true;

        _postProcessVolume.weight = IsVisualFeedbackActiveInCurrentScene() ? 1f : 0f;
    }

    private void TryBindToReputationManager()
    {
        if (_boundReputationManager != null)
        {
            return;
        }

        ReputationManager foundManager = FindAnyObjectByType<ReputationManager>(FindObjectsInactive.Include);
        if (foundManager == null)
        {
            return;
        }

        _boundReputationManager = foundManager;
        _boundReputationManager.OnReputationTierChanged += HandleReputationTierChanged;
        _boundReputationManager.OnReputationChanged += HandleReputationValueChanged;

        _trackedReputationValue = _boundReputationManager.CurrentReputation;
        _trackedReputationTier = _boundReputationManager.CurrentTier;
    }

    private void UnbindFromReputationManager()
    {
        if (_boundReputationManager == null)
        {
            return;
        }

        _boundReputationManager.OnReputationTierChanged -= HandleReputationTierChanged;
        _boundReputationManager.OnReputationChanged -= HandleReputationValueChanged;
        _boundReputationManager = null;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryBindToReputationManager();
        EnsureActiveCameraPostProcessing();
        SyncTargetState(immediate: true);
    }

    private void HandleReputationValueChanged(int newValue)
    {
        _trackedReputationValue = newValue;
        _trackedReputationTier = _boundReputationManager != null
            ? _boundReputationManager.CurrentTier
            : EvaluateTierForValue(newValue);

        int desiredReputation = GetDesiredReputationValue();
        ReputationTier desiredTier = GetDesiredTier();
        if (desiredReputation != _activeTargetReputationValue || desiredTier != _activeTargetTier || !_isInitialized)
        {
            StartTransitionToReputation(desiredReputation, desiredTier);
        }
    }

    private void HandleReputationTierChanged(ReputationTier newTier)
    {
        _trackedReputationTier = newTier;
        if (_boundReputationManager != null)
        {
            _trackedReputationValue = _boundReputationManager.CurrentReputation;
        }

        int desiredReputation = GetDesiredReputationValue();
        ReputationTier desiredTier = GetDesiredTier();
        if (desiredReputation != _activeTargetReputationValue || desiredTier != _activeTargetTier || !_isInitialized)
        {
            StartTransitionToReputation(desiredReputation, desiredTier);
        }
    }

    private void SyncTargetState(bool immediate)
    {
        if (_boundReputationManager != null)
        {
            _trackedReputationValue = _boundReputationManager.CurrentReputation;
            _trackedReputationTier = _boundReputationManager.CurrentTier;
        }

        int desiredReputation = GetDesiredReputationValue();
        ReputationTier desiredTier = GetDesiredTier();
        if (immediate)
        {
            _activeTargetReputationValue = desiredReputation;
            _activeTargetTier = desiredTier;
            _targetVisualState = EvaluateVisualStateForReputation(desiredReputation, desiredTier);
            _currentVisualState = _targetVisualState;
            _transitionStartState = _currentVisualState;
            _isTransitioning = false;
            _transitionElapsed = 0f;

            if (_postProcessVolume != null)
            {
                _postProcessVolume.weight = IsVisualFeedbackActiveInCurrentScene() ? 1f : 0f;
            }

            ApplyVisualStateToVolume(_currentVisualState);
        }
        else if (desiredReputation != _activeTargetReputationValue || desiredTier != _activeTargetTier)
        {
            StartTransitionToReputation(desiredReputation, desiredTier);
        }
    }

    private void StartTransitionToReputation(int targetReputation, ReputationTier targetTier)
    {
        _activeTargetReputationValue = targetReputation;
        _activeTargetTier = targetTier;
        _transitionStartState = _currentVisualState;
        _targetVisualState = EvaluateVisualStateForReputation(targetReputation, targetTier);
        _transitionElapsed = 0f;

        if (_transitionDuration <= 0.0001f || _currentVisualState.ApproximatelyEquals(_targetVisualState))
        {
            _currentVisualState = _targetVisualState;
            _isTransitioning = false;
            ApplyVisualStateToVolume(_currentVisualState);
            return;
        }

        _isTransitioning = true;
    }

    private ReputationTierVisualPreset EvaluateVisualStateForReputation(int reputationValue, ReputationTier tier)
    {
        if (!_useProgressiveVignette)
        {
            return GetPresetForTier(tier);
        }

        GetReputationBounds(out int minRep, out int maxRep, out int neutralRep, out int veryLowMax, out int lowMax, out int highMin, out int veryHighMin);
        float clampedRep = Mathf.Clamp(reputationValue, minRep, maxRep);

        // Interpolate saturation & contrast smoothly across the 5 tier anchors.
        float lowAnchor = Mathf.Lerp(veryLowMax, lowMax, 0.5f);
        float highAnchor = Mathf.Lerp(highMin, veryHighMin, 0.5f);

        ReputationTierVisualPreset toneState;
        if (clampedRep <= minRep)
        {
            toneState = _veryLowPreset;
        }
        else if (clampedRep < lowAnchor)
        {
            toneState = ReputationTierVisualPreset.Lerp(_veryLowPreset, _lowPreset, Mathf.InverseLerp(minRep, lowAnchor, clampedRep));
        }
        else if (clampedRep < neutralRep)
        {
            toneState = ReputationTierVisualPreset.Lerp(_lowPreset, _neutralPreset, Mathf.InverseLerp(lowAnchor, neutralRep, clampedRep));
        }
        else if (clampedRep <= highAnchor)
        {
            toneState = ReputationTierVisualPreset.Lerp(_neutralPreset, _highPreset, Mathf.InverseLerp(neutralRep, highAnchor, clampedRep));
        }
        else
        {
            toneState = ReputationTierVisualPreset.Lerp(_highPreset, _veryHighPreset, Mathf.InverseLerp(highAnchor, maxRep, clampedRep));
        }

        // Compute continuous vignette: visible at Neutral (50), stronger toward 0, cleared at >= 75%.
        float clearRep = Mathf.Lerp(minRep, maxRep, Mathf.Clamp01(_vignetteClearNormalizedReputation));
        if (clampedRep >= clearRep)
        {
            toneState.vignetteIntensity = 0f;
            toneState.vignetteSmoothness = Mathf.Clamp(_vignetteSmoothnessAtClear, 0.01f, 1f);
            toneState.vignetteColor = _vignetteNeutralColor;
        }
        else if (clampedRep >= neutralRep)
        {
            float clearT = Mathf.InverseLerp(neutralRep, clearRep, clampedRep);
            toneState.vignetteIntensity = Mathf.Lerp(_vignetteIntensityAtNeutral, 0f, clearT);
            toneState.vignetteSmoothness = Mathf.Clamp(Mathf.Lerp(_vignetteSmoothnessAtNeutral, _vignetteSmoothnessAtClear, clearT), 0.01f, 1f);
            toneState.vignetteColor = _vignetteNeutralColor;
        }
        else
        {
            float darkT = Mathf.InverseLerp(neutralRep, minRep, clampedRep);
            toneState.vignetteIntensity = Mathf.Lerp(_vignetteIntensityAtNeutral, _vignetteIntensityAtZero, darkT);
            toneState.vignetteSmoothness = Mathf.Clamp(Mathf.Lerp(_vignetteSmoothnessAtNeutral, _vignetteSmoothnessAtZero, darkT), 0.01f, 1f);
            toneState.vignetteColor = Color.Lerp(_vignetteNeutralColor, _vignetteDarkColor, darkT);
        }

        return toneState;
    }

    private void GetReputationBounds(
        out int minRep,
        out int maxRep,
        out int neutralRep,
        out int veryLowMax,
        out int lowMax,
        out int highMin,
        out int veryHighMin)
    {
        if (_boundReputationManager != null)
        {
            minRep = _boundReputationManager.MinReputation;
            maxRep = _boundReputationManager.MaxReputation;
            neutralRep = _boundReputationManager.InitialReputation;
            veryLowMax = _boundReputationManager.VeryLowTierMaxThreshold;
            lowMax = _boundReputationManager.LowTierMaxThreshold;
            highMin = _boundReputationManager.HighTierMinThreshold;
            veryHighMin = _boundReputationManager.VeryHighTierMinThreshold;
        }
        else
        {
            minRep = 0;
            maxRep = 100;
            neutralRep = 50;
            veryLowMax = 20;
            lowMax = 40;
            highMin = 60;
            veryHighMin = 80;
        }
    }

    private ReputationTier EvaluateTierForValue(int value)
    {
        if (_boundReputationManager != null)
        {
            return _boundReputationManager.EvaluateTierForValue(value);
        }

        if (value <= 20) return ReputationTier.VeryLow;
        if (value <= 40) return ReputationTier.Low;
        if (value >= 80) return ReputationTier.VeryHigh;
        if (value >= 60) return ReputationTier.High;
        return ReputationTier.Neutral;
    }

    private void AdvancePresetTransition(float deltaTime)
    {
        float duration = Mathf.Max(0.05f, _transitionDuration);
        _transitionElapsed += Mathf.Max(0f, deltaTime);

        float normalizedTime = Mathf.Clamp01(_transitionElapsed / duration);
        float curvedFactor = _transitionCurve != null
            ? _transitionCurve.Evaluate(normalizedTime)
            : normalizedTime;

        _currentVisualState = ReputationTierVisualPreset.Lerp(_transitionStartState, _targetVisualState, curvedFactor);
        ApplyVisualStateToVolume(_currentVisualState);

        if (normalizedTime >= 1f)
        {
            _currentVisualState = _targetVisualState;
            _isTransitioning = false;
            ApplyVisualStateToVolume(_currentVisualState);
        }
    }

    private void UpdateVolumeWeight(float deltaTime)
    {
        float targetWeight = IsVisualFeedbackActiveInCurrentScene() ? 1f : 0f;
        if (Mathf.Approximately(_postProcessVolume.weight, targetWeight))
        {
            _postProcessVolume.weight = targetWeight;
            return;
        }

        float fadeSpeed = 1f / Mathf.Max(0.05f, _transitionDuration);
        _postProcessVolume.weight = Mathf.MoveTowards(_postProcessVolume.weight, targetWeight, fadeSpeed * Mathf.Max(0f, deltaTime));
    }

    private void ApplyVisualStateToVolume(in ReputationTierVisualPreset state)
    {
        if (_vignette == null || _colorAdjustments == null)
        {
            return;
        }

        float intensity = state.vignetteIntensity <= 0.0005f ? 0f : Mathf.Clamp01(state.vignetteIntensity);
        _vignette.intensity.value = intensity;
        _vignette.smoothness.value = Mathf.Clamp(state.vignetteSmoothness, 0.01f, 1f);
        _vignette.color.value = state.vignetteColor;

        _colorAdjustments.saturation.value = Mathf.Clamp(state.saturation, -100f, 100f);
        _colorAdjustments.contrast.value = Mathf.Clamp(state.contrast, -100f, 100f);
    }

    private void EnsureActiveCameraPostProcessing()
    {
        if (!IsVisualFeedbackActiveInCurrentScene() || !_ensureCameraPostProcessing)
        {
            return;
        }

        Camera activeCamera = Camera.main;
        if (activeCamera == null)
        {
            return;
        }

        if (activeCamera.TryGetComponent(out UniversalAdditionalCameraData cameraData) && !cameraData.renderPostProcessing)
        {
            cameraData.renderPostProcessing = true;
        }
    }

    [ContextMenu("Debug: Preview VeryLow")]
    private void DebugPreviewVeryLow()
    {
        _usePreviewReputation = false;
        _usePreviewTier = true;
        _previewTier = ReputationTier.VeryLow;
        if (Application.isPlaying) StartTransitionToReputation(GetDesiredReputationValue(), ReputationTier.VeryLow);
    }

    [ContextMenu("Debug: Preview Low")]
    private void DebugPreviewLow()
    {
        _usePreviewReputation = false;
        _usePreviewTier = true;
        _previewTier = ReputationTier.Low;
        if (Application.isPlaying) StartTransitionToReputation(GetDesiredReputationValue(), ReputationTier.Low);
    }

    [ContextMenu("Debug: Preview Neutral")]
    private void DebugPreviewNeutral()
    {
        _usePreviewReputation = false;
        _usePreviewTier = true;
        _previewTier = ReputationTier.Neutral;
        if (Application.isPlaying) StartTransitionToReputation(GetDesiredReputationValue(), ReputationTier.Neutral);
    }

    [ContextMenu("Debug: Preview High")]
    private void DebugPreviewHigh()
    {
        _usePreviewReputation = false;
        _usePreviewTier = true;
        _previewTier = ReputationTier.High;
        if (Application.isPlaying) StartTransitionToReputation(GetDesiredReputationValue(), ReputationTier.High);
    }

    [ContextMenu("Debug: Preview VeryHigh")]
    private void DebugPreviewVeryHigh()
    {
        _usePreviewReputation = false;
        _usePreviewTier = true;
        _previewTier = ReputationTier.VeryHigh;
        if (Application.isPlaying) StartTransitionToReputation(GetDesiredReputationValue(), ReputationTier.VeryHigh);
    }

    [ContextMenu("Debug: Disable Preview Override")]
    private void DebugDisablePreview()
    {
        _usePreviewTier = false;
        _usePreviewReputation = false;
        if (Application.isPlaying) SyncTargetState(immediate: false);
    }
}
