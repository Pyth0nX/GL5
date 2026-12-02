using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionsChanger : MonoBehaviour
{
    private struct DisplayOptionEntry
    {
        public int realOptionIndex;
        public Option option;
        public bool isUnlocked;
    }

    private struct ButtonDefaultLayout
    {
        public Transform originalParent;
        public int originalSiblingIndex;
        public Vector2 sizeDelta;
        public bool hasLayoutElement;
        public float minWidth;
        public float minHeight;
        public float preferredWidth;
        public float preferredHeight;
        public bool hasText;
        public float fontSize;
        public bool enableAutoSizing;
        public float fontSizeMin;
        public float fontSizeMax;
        public TextWrappingModes wrappingMode;
        public TextOverflowModes overflowMode;
        public Vector2 textOffsetMin;
        public Vector2 textOffsetMax;
    }

    private const float PhoneCascadeMinGapFromPhone = 36f;
    private const float PhoneCascadeRightMargin = 32f;
    private const float PhoneCascadeMaxExtraLeftOffset = 44f;
    private const float PhoneCascadeMinButtonWidth = 260f;
    private const float PhoneCascadeMaxButtonWidth = 500f;
    private const float PhoneCascadeButtonHeight = 108f;
    private const float PhoneCascadeVerticalSpacing = 22f;
    private const float DecisionTextFontSizeMin = 22f;
    private const float DecisionTextFontSizeMax = 32f;

    [SerializeField]
    private GameObject _decisionsPanel;

    [SerializeField]
    private NarrativeNode _currentNode;

    [Header("Option Buttons (1 to 4)")]
    [SerializeField]
    private Button[] _optionButtons;

    [Header("Rows (Option B Layout)")]
    [SerializeField]
    private GameObject _row1;
    [SerializeField]
    private GameObject _row2;

    [SerializeField, HideInInspector]
    private Button _option1Button;
    [SerializeField, HideInInspector]
    private Button _option2Button;

    private string _decisionContactName;
    private RectTransform _buttonsContainer;
    private VerticalLayoutGroup _buttonsVerticalLayout;
    private ContentSizeFitter _buttonsContentSizeFitter;
    private bool _defaultLayoutCached;
    private bool _isPhoneCascadeApplied;
    private Vector2 _defaultButtonsAnchorMin;
    private Vector2 _defaultButtonsAnchorMax;
    private Vector2 _defaultButtonsPivot;
    private Vector2 _defaultButtonsAnchoredPos;
    private Vector2 _defaultButtonsSizeDelta;
    private float _defaultButtonsSpacing;
    private TextAnchor _defaultButtonsAlignment;
    private bool _defaultButtonsCtrlW;
    private bool _defaultButtonsCtrlH;
    private bool _defaultButtonsExpW;
    private bool _defaultButtonsExpH;
    private RectOffset _defaultButtonsPadding;
    private ContentSizeFitter.FitMode _defaultButtonsHFit;
    private ContentSizeFitter.FitMode _defaultButtonsVFit;
    private ButtonDefaultLayout[] _buttonDefaultLayouts;

    private void Awake()
    {
        InitializeButtons();
    }

    private GameObject FindChildRecursive(Transform parent, string name)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (child.name == name) return child.gameObject;
            var deeper = FindChildRecursive(child, name);
            if (deeper != null) return deeper;
        }
        return null;
    }

    private void InitializeButtons()
    {
        if (_decisionsPanel == null)
        {
            var found = GameObject.Find("DecissionsUI");
            if (found != null)
            {
                _decisionsPanel = found;
            }
        }

        if (_decisionsPanel != null)
        {
            if (_row1 == null)
            {
                _row1 = FindChildRecursive(_decisionsPanel.transform, "Row1");
            }
            if (_row2 == null)
            {
                _row2 = FindChildRecursive(_decisionsPanel.transform, "Row2");
            }
        }

        if (_optionButtons == null || _optionButtons.Length == 0)
        {
            List<Button> buttonsList = new List<Button>();

            if (_decisionsPanel != null)
            {
                var helpers = _decisionsPanel.GetComponentsInChildren<OptionButtonHelper>(true);
                if (helpers != null && helpers.Length > 0)
                {
                    System.Array.Sort(helpers, (a, b) => a.OptionIndex.CompareTo(b.OptionIndex));
                    foreach (var h in helpers)
                    {
                        var btn = h.GetComponent<Button>();
                        if (btn != null && !buttonsList.Contains(btn))
                        {
                            buttonsList.Add(btn);
                        }
                    }
                }
            }

            if (buttonsList.Count == 0)
            {
                if (_option1Button != null) buttonsList.Add(_option1Button);
                if (_option2Button != null) buttonsList.Add(_option2Button);
            }

            _optionButtons = buttonsList.ToArray();
        }

        if (_optionButtons != null && _optionButtons.Length > 0 && _option1Button == null)
            _option1Button = _optionButtons[0];
        if (_optionButtons != null && _optionButtons.Length > 1 && _option2Button == null)
            _option2Button = _optionButtons[1];
    }

    private const string DecisionOrderSeedVarName = "DecisionOrder_Seed";
    private const int CampaignChoiceScheduleLength = 12;

    // Canonical options are 0 = Safe, 1 = Neutral, 2 = Risky. Permuting only the UI slot
    // order removes button-position predictability while keeping saved indices intact.
    private static readonly int[][] ThreeOptionPermutations =
    {
        new[] { 0, 1, 2 },
        new[] { 0, 2, 1 },
        new[] { 1, 0, 2 },
        new[] { 1, 2, 0 },
        new[] { 2, 0, 1 },
        new[] { 2, 1, 0 }
    };

    private static int s_fallbackOrderSeed;
    private static int s_cachedScheduleSeed;
    private static int[] s_cachedCampaignSchedule;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetDecisionOrderingStatics()
    {
        s_fallbackOrderSeed = 0;
        s_cachedScheduleSeed = 0;
        s_cachedCampaignSchedule = null;
    }

    private static void ReorderDisplayOptions(NarrativeNode node, List<DisplayOptionEntry> displayOptions)
    {
        if (node == null || displayOptions == null || displayOptions.Count < 2)
        {
            return;
        }

        int orderSeed = GetOrCreateDecisionOrderSeed();
        int nodeId = node.ID();

        if (TryGetCampaignChoiceScheduleIndex(nodeId, out int scheduleIndex) &&
            AllRealIndicesWithinCount(displayOptions, 3))
        {
            int[] schedule = GetOrBuildCampaignSchedule(orderSeed);
            int[] permutation = ThreeOptionPermutations[schedule[scheduleIndex]];
            SortDisplayOptionsByPriority(displayOptions, permutation);
            return;
        }

        if (nodeId == 0 && AllRealIndicesWithinCount(displayOptions, 3))
        {
            int permIndex = 1 + (ComputePositiveMixedHash(orderSeed, nodeId) % (ThreeOptionPermutations.Length - 1));
            SortDisplayOptionsByPriority(displayOptions, ThreeOptionPermutations[permIndex]);
            return;
        }

        ShuffleDisplayOptionsDeterministically(displayOptions, orderSeed, nodeId);
    }

    private static int GetOrCreateDecisionOrderSeed()
    {
        if (DecisionDataManager.Instance != null)
        {
            if (DecisionDataManager.Instance.TryGetIntVariable(DecisionOrderSeedVarName, out int savedSeed) &&
                savedSeed != 0)
            {
                return savedSeed;
            }

            int newSeed = GenerateNonZeroSeed();
            DecisionDataManager.Instance.SetOrAddIntVariable(DecisionOrderSeedVarName, newSeed);
            return newSeed;
        }

        if (s_fallbackOrderSeed == 0)
        {
            s_fallbackOrderSeed = GenerateNonZeroSeed();
        }

        return s_fallbackOrderSeed;
    }

    private static int GenerateNonZeroSeed()
    {
        int seed = UnityEngine.Random.Range(1, int.MaxValue);
        return seed != 0 ? seed : 1;
    }

    private static bool TryGetCampaignChoiceScheduleIndex(int nodeId, out int scheduleIndex)
    {
        scheduleIndex = nodeId switch
        {
            4 => 0,
            9 => 0,
            16 => 1,
            20 => 2,
            24 => 3,
            32 => 4,
            36 => 5,
            40 => 6,
            48 => 7,
            52 => 8,
            59 => 9,
            63 => 10,
            67 => 11,
            _ => -1
        };
        return scheduleIndex >= 0;
    }

    private static int[] GetOrBuildCampaignSchedule(int orderSeed)
    {
        if (s_cachedCampaignSchedule != null && s_cachedScheduleSeed == orderSeed)
        {
            return s_cachedCampaignSchedule;
        }

        int[] schedule = new int[CampaignChoiceScheduleLength];
        System.Random firstRng = new System.Random(ComputePositiveMixedHash(orderSeed, 101));
        int[] firstBlock = BuildBalancedPermutationBlock(firstRng, previousPermIndex: -1, forbidIdentityFirst: true);

        System.Random secondRng = new System.Random(ComputePositiveMixedHash(orderSeed, 202));
        int[] secondBlock = BuildBalancedPermutationBlock(secondRng, previousPermIndex: firstBlock[5], forbidIdentityFirst: false);

        for (int i = 0; i < 6; i++)
        {
            schedule[i] = firstBlock[i];
            schedule[i + 6] = secondBlock[i];
        }

        s_cachedScheduleSeed = orderSeed;
        s_cachedCampaignSchedule = schedule;
        return schedule;
    }

    private static int[] BuildBalancedPermutationBlock(System.Random rng, int previousPermIndex, bool forbidIdentityFirst)
    {
        int permCount = ThreeOptionPermutations.Length;
        int[] sequence = new int[permCount];
        bool[] used = new bool[permCount];

        if (TryBuildPermutationBlockStep(rng, 0, previousPermIndex, forbidIdentityFirst, used, sequence))
        {
            return sequence;
        }

        for (int i = 0; i < permCount; i++)
        {
            sequence[i] = i;
        }
        return sequence;
    }

    private static bool TryBuildPermutationBlockStep(
        System.Random rng,
        int depth,
        int previousPermIndex,
        bool forbidIdentityFirst,
        bool[] used,
        int[] sequence)
    {
        int permCount = ThreeOptionPermutations.Length;
        if (depth >= permCount)
        {
            return true;
        }

        int[] candidates = { 0, 1, 2, 3, 4, 5 };
        for (int i = permCount - 1; i > 0; i--)
        {
            int swapIndex = rng.Next(i + 1);
            (candidates[i], candidates[swapIndex]) = (candidates[swapIndex], candidates[i]);
        }

        int prevPerm = depth == 0 ? previousPermIndex : sequence[depth - 1];
        for (int i = 0; i < permCount; i++)
        {
            int candidate = candidates[i];
            if (used[candidate]) continue;
            if (depth == 0 && forbidIdentityFirst && candidate == 0) continue;
            if (prevPerm >= 0 && SharesSafeOrRiskySlot(prevPerm, candidate)) continue;

            used[candidate] = true;
            sequence[depth] = candidate;
            if (TryBuildPermutationBlockStep(rng, depth + 1, previousPermIndex, forbidIdentityFirst, used, sequence))
            {
                return true;
            }
            used[candidate] = false;
        }

        return false;
    }

    private static bool SharesSafeOrRiskySlot(int permIndexA, int permIndexB)
    {
        int safeSlotA = FindCanonicalSlot(ThreeOptionPermutations[permIndexA], 0);
        int safeSlotB = FindCanonicalSlot(ThreeOptionPermutations[permIndexB], 0);
        if (safeSlotA == safeSlotB) return true;

        int riskySlotA = FindCanonicalSlot(ThreeOptionPermutations[permIndexA], 2);
        int riskySlotB = FindCanonicalSlot(ThreeOptionPermutations[permIndexB], 2);
        return riskySlotA == riskySlotB;
    }

    private static int FindCanonicalSlot(int[] permutation, int canonicalOptionIndex)
    {
        for (int slot = 0; slot < permutation.Length; slot++)
        {
            if (permutation[slot] == canonicalOptionIndex)
            {
                return slot;
            }
        }
        return -1;
    }

    private static bool AllRealIndicesWithinCount(List<DisplayOptionEntry> displayOptions, int maxCanonicalCount)
    {
        for (int i = 0; i < displayOptions.Count; i++)
        {
            int realIndex = displayOptions[i].realOptionIndex;
            if (realIndex < 0 || realIndex >= maxCanonicalCount)
            {
                return false;
            }
        }
        return true;
    }

    private static void SortDisplayOptionsByPriority(List<DisplayOptionEntry> displayOptions, int[] canonicalOrder)
    {
        displayOptions.Sort((left, right) =>
        {
            int leftSlot = FindCanonicalSlot(canonicalOrder, left.realOptionIndex);
            int rightSlot = FindCanonicalSlot(canonicalOrder, right.realOptionIndex);
            return leftSlot.CompareTo(rightSlot);
        });
    }

    private static void ShuffleDisplayOptionsDeterministically(
        List<DisplayOptionEntry> displayOptions,
        int orderSeed,
        int nodeId)
    {
        int count = displayOptions.Count;
        System.Random rng = new System.Random(ComputePositiveMixedHash(orderSeed, nodeId + 997));

        for (int i = count - 1; i > 0; i--)
        {
            int swapIndex = rng.Next(i + 1);
            (displayOptions[i], displayOptions[swapIndex]) = (displayOptions[swapIndex], displayOptions[i]);
        }

        bool isOriginalOrder = true;
        for (int i = 1; i < count; i++)
        {
            if (displayOptions[i].realOptionIndex < displayOptions[i - 1].realOptionIndex)
            {
                isOriginalOrder = false;
                break;
            }
        }

        if (isOriginalOrder && count >= 2)
        {
            int swapPartner = 1 + (ComputePositiveMixedHash(orderSeed, nodeId + 31) % (count - 1));
            (displayOptions[0], displayOptions[swapPartner]) = (displayOptions[swapPartner], displayOptions[0]);
        }
    }

    private static int ComputePositiveMixedHash(int seed, int salt)
    {
        unchecked
        {
            uint hash = (uint)seed ^ ((uint)salt * 0x9E3779B9u);
            hash ^= hash >> 16;
            hash *= 0x85EBCA6Bu;
            hash ^= hash >> 13;
            hash *= 0xC2B2AE35u;
            hash ^= hash >> 16;
            return (int)(hash & 0x7FFFFFFFu);
        }
    }

    private void UpdateButtonsTexts()
    {
        if (_currentNode == null || !_currentNode.HasOptions()) return;

        InitializeButtons();

        Option[] options = _currentNode.Options();
        List<DisplayOptionEntry> displayOptions = new List<DisplayOptionEntry>();

        if (options != null)
        {
            for (int i = 0; i < options.Length; i++)
            {
                Option opt = options[i];
                if (opt == null) continue;

                bool unlocked = opt.AreConditionsMet();
                if (!unlocked && opt.unavailableBehavior == UnavailableOptionBehavior.Hide)
                {
                    continue;
                }

                displayOptions.Add(new DisplayOptionEntry
                {
                    realOptionIndex = i,
                    option = opt,
                    isUnlocked = unlocked
                });
            }
        }

        ReorderDisplayOptions(_currentNode, displayOptions);
        int visibleCount = displayOptions.Count;

        if (_optionButtons != null)
        {
            for (int slot = 0; slot < _optionButtons.Length; slot++)
            {
                Button btn = _optionButtons[slot];
                if (btn == null) continue;

                if (slot < visibleCount)
                {
                    DisplayOptionEntry entry = displayOptions[slot];
                    btn.gameObject.SetActive(true);
                    btn.interactable = entry.isUnlocked;

                    OptionButtonHelper helper = btn.GetComponent<OptionButtonHelper>();
                    if (helper != null)
                    {
                        helper.SetOptionIndex(entry.realOptionIndex);
                    }

                    var textComponent = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (textComponent != null)
                    {
                        string displayText = (!entry.isUnlocked && !string.IsNullOrEmpty(entry.option.lockedText))
                            ? entry.option.lockedText
                            : entry.option.text;
                        textComponent.text = PlayerNameService.FormatText(displayText);
                    }
                }
                else
                {
                    btn.gameObject.SetActive(false);
                }
            }
        }

        ApplyDecisionLayout(visibleCount);

        // Force layout rebuild so LayoutGroups update immediately without a 1-frame visual delay
        if (_decisionsPanel != null && _decisionsPanel.activeInHierarchy)
        {
            Canvas.ForceUpdateCanvases();
            if (_buttonsContainer != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_buttonsContainer);
            }

            var rect = _decisionsPanel.GetComponent<RectTransform>();
            if (rect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            }
        }
    }

    private void CacheDefaultLayoutIfNeeded()
    {
        if (_defaultLayoutCached || _decisionsPanel == null)
        {
            return;
        }

        GameObject buttonsObj = FindChildRecursive(_decisionsPanel.transform, "Buttons");
        if (buttonsObj == null)
        {
            return;
        }

        _buttonsContainer = buttonsObj.GetComponent<RectTransform>();
        _buttonsVerticalLayout = buttonsObj.GetComponent<VerticalLayoutGroup>();
        _buttonsContentSizeFitter = buttonsObj.GetComponent<ContentSizeFitter>();

        if (_buttonsContainer != null)
        {
            _defaultButtonsAnchorMin = _buttonsContainer.anchorMin;
            _defaultButtonsAnchorMax = _buttonsContainer.anchorMax;
            _defaultButtonsPivot = _buttonsContainer.pivot;
            _defaultButtonsAnchoredPos = _buttonsContainer.anchoredPosition;
            _defaultButtonsSizeDelta = _buttonsContainer.sizeDelta;
        }

        if (_buttonsVerticalLayout != null)
        {
            _defaultButtonsSpacing = _buttonsVerticalLayout.spacing;
            _defaultButtonsAlignment = _buttonsVerticalLayout.childAlignment;
            _defaultButtonsCtrlW = _buttonsVerticalLayout.childControlWidth;
            _defaultButtonsCtrlH = _buttonsVerticalLayout.childControlHeight;
            _defaultButtonsExpW = _buttonsVerticalLayout.childForceExpandWidth;
            _defaultButtonsExpH = _buttonsVerticalLayout.childForceExpandHeight;
            RectOffset p = _buttonsVerticalLayout.padding;
            _defaultButtonsPadding = p != null ? new RectOffset(p.left, p.right, p.top, p.bottom) : new RectOffset();
        }

        if (_buttonsContentSizeFitter != null)
        {
            _defaultButtonsHFit = _buttonsContentSizeFitter.horizontalFit;
            _defaultButtonsVFit = _buttonsContentSizeFitter.verticalFit;
        }

        int btnCount = _optionButtons != null ? _optionButtons.Length : 0;
        _buttonDefaultLayouts = new ButtonDefaultLayout[btnCount];
        for (int i = 0; i < btnCount; i++)
        {
            Button btn = _optionButtons[i];
            if (btn == null) continue;

            RectTransform btnRect = btn.GetComponent<RectTransform>();
            LayoutElement le = btn.GetComponent<LayoutElement>();
            TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);

            ButtonDefaultLayout layout = new ButtonDefaultLayout
            {
                originalParent = btn.transform.parent,
                originalSiblingIndex = btn.transform.GetSiblingIndex(),
                sizeDelta = btnRect != null ? btnRect.sizeDelta : Vector2.zero,
                hasLayoutElement = le != null,
                minWidth = le != null ? le.minWidth : 0f,
                minHeight = le != null ? le.minHeight : 0f,
                preferredWidth = le != null ? le.preferredWidth : 0f,
                preferredHeight = le != null ? le.preferredHeight : 0f,
                hasText = tmp != null,
                fontSize = tmp != null ? tmp.fontSize : DecisionTextFontSizeMax,
                enableAutoSizing = tmp != null && tmp.enableAutoSizing,
                fontSizeMin = tmp != null ? tmp.fontSizeMin : DecisionTextFontSizeMin,
                fontSizeMax = tmp != null ? tmp.fontSizeMax : DecisionTextFontSizeMax,
                wrappingMode = tmp != null ? tmp.textWrappingMode : TextWrappingModes.Normal,
                overflowMode = tmp != null ? tmp.overflowMode : TextOverflowModes.Overflow,
                textOffsetMin = tmp != null ? tmp.rectTransform.offsetMin : Vector2.zero,
                textOffsetMax = tmp != null ? tmp.rectTransform.offsetMax : Vector2.zero
            };

            _buttonDefaultLayouts[i] = layout;
        }

        _defaultLayoutCached = true;
    }

    private static bool IsPhoneCascadeModeActive()
    {
        return UIManager.Instance != null && UIManager.Instance.IsPhoneOpen;
    }

    private void ApplyDecisionLayout(int visibleCount)
    {
        CacheDefaultLayoutIfNeeded();
        if (_decisionsPanel == null || _buttonsContainer == null)
        {
            return;
        }

        bool usePhoneCascade = IsPhoneCascadeModeActive();
        if (!usePhoneCascade)
        {
            RestoreDefaultLayout(visibleCount);
            return;
        }

        if (_row1 != null) _row1.SetActive(false);
        if (_row2 != null) _row2.SetActive(false);

        if (_optionButtons != null)
        {
            for (int slot = 0; slot < _optionButtons.Length; slot++)
            {
                Button btn = _optionButtons[slot];
                if (btn != null && btn.transform.parent != _buttonsContainer)
                {
                    btn.transform.SetParent(_buttonsContainer, false);
                }
            }

            for (int slot = 0; slot < _optionButtons.Length; slot++)
            {
                Button btn = _optionButtons[slot];
                if (btn != null)
                {
                    btn.transform.SetSiblingIndex(slot);
                }
            }
        }

        if (_decisionsPanel != null && _decisionsPanel.activeInHierarchy)
        {
            Canvas.ForceUpdateCanvases();
        }

        RectTransform panelRect = _decisionsPanel.GetComponent<RectTransform>();
        float phoneRightX = 252f;
        float visibleRightX = panelRect != null ? panelRect.rect.xMax : 960f;

        if (panelRect != null)
        {
            RectTransform phoneRect = UIManager.Instance != null ? UIManager.Instance.GetPhoneVisualRectTransform() : null;
            if (phoneRect != null && phoneRect.gameObject.activeInHierarchy)
            {
                Vector3[] phoneCorners = new Vector3[4];
                phoneRect.GetWorldCorners(phoneCorners);
                float maxX = float.MinValue;
                for (int i = 0; i < 4; i++)
                {
                    float localX = panelRect.InverseTransformPoint(phoneCorners[i]).x;
                    if (localX > maxX) maxX = localX;
                }

                phoneRightX = maxX <= 1f ? Mathf.Max(maxX, 252f) : maxX + 2f;
            }

            if (panelRect.parent is RectTransform parentRect)
            {
                Vector3[] parentCorners = new Vector3[4];
                parentRect.GetWorldCorners(parentCorners);
                float maxParentX = float.MinValue;
                for (int i = 0; i < 4; i++)
                {
                    float localX = panelRect.InverseTransformPoint(parentCorners[i]).x;
                    if (localX > maxParentX) maxParentX = localX;
                }

                if (maxParentX > phoneRightX)
                {
                    visibleRightX = maxParentX;
                }
            }
        }

        float leftBound = phoneRightX + PhoneCascadeMinGapFromPhone;
        float rightBound = visibleRightX - PhoneCascadeRightMargin;
        float availableWidth = Mathf.Max(PhoneCascadeMinButtonWidth, rightBound - leftBound);
        float buttonWidth = Mathf.Clamp(availableWidth, PhoneCascadeMinButtonWidth, PhoneCascadeMaxButtonWidth);
        float extraOffset = Mathf.Min(Mathf.Max(0f, (availableWidth - buttonWidth) * 0.5f), PhoneCascadeMaxExtraLeftOffset);
        float centerX = leftBound + extraOffset + buttonWidth * 0.5f;

        _buttonsContainer.anchorMin = new Vector2(0.5f, 0.5f);
        _buttonsContainer.anchorMax = new Vector2(0.5f, 0.5f);
        _buttonsContainer.pivot = new Vector2(0.5f, 0.5f);
        _buttonsContainer.anchoredPosition = new Vector2(centerX, 0f);

        if (_buttonsVerticalLayout != null)
        {
            _buttonsVerticalLayout.spacing = PhoneCascadeVerticalSpacing;
            _buttonsVerticalLayout.childAlignment = TextAnchor.MiddleCenter;
            _buttonsVerticalLayout.childControlWidth = false;
            _buttonsVerticalLayout.childControlHeight = false;
            _buttonsVerticalLayout.childForceExpandWidth = false;
            _buttonsVerticalLayout.childForceExpandHeight = false;
            _buttonsVerticalLayout.padding = new RectOffset(0, 0, 0, 0);
        }

        if (_buttonsContentSizeFitter != null)
        {
            _buttonsContentSizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            _buttonsContentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        if (_optionButtons != null)
        {
            for (int i = 0; i < _optionButtons.Length; i++)
            {
                Button btn = _optionButtons[i];
                if (btn == null) continue;

                RectTransform btnRect = btn.GetComponent<RectTransform>();
                if (btnRect != null)
                {
                    btnRect.sizeDelta = new Vector2(buttonWidth, PhoneCascadeButtonHeight);
                }

                LayoutElement le = btn.GetComponent<LayoutElement>();
                if (le != null)
                {
                    le.minWidth = buttonWidth;
                    le.preferredWidth = buttonWidth;
                    le.minHeight = PhoneCascadeButtonHeight;
                    le.preferredHeight = PhoneCascadeButtonHeight;
                }

                TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                if (tmp != null)
                {
                    tmp.textWrappingMode = TextWrappingModes.Normal;
                    tmp.overflowMode = TextOverflowModes.Overflow;
                    tmp.enableAutoSizing = true;
                    tmp.fontSizeMin = DecisionTextFontSizeMin;
                    tmp.fontSizeMax = DecisionTextFontSizeMax;
                    tmp.rectTransform.offsetMin = new Vector2(18f, 10f);
                    tmp.rectTransform.offsetMax = new Vector2(-18f, -10f);
                }
            }
        }

        _isPhoneCascadeApplied = true;
    }

    private void RestoreDefaultLayout(int visibleCount)
    {
        if (!_defaultLayoutCached)
        {
            if (_row1 != null) _row1.SetActive(visibleCount >= 1);
            if (_row2 != null) _row2.SetActive(visibleCount >= 3);
            return;
        }

        if (_optionButtons != null && _buttonDefaultLayouts != null)
        {
            int count = Mathf.Min(_optionButtons.Length, _buttonDefaultLayouts.Length);
            for (int i = 0; i < count; i++)
            {
                Button btn = _optionButtons[i];
                ButtonDefaultLayout layout = _buttonDefaultLayouts[i];
                if (btn == null) continue;

                if (layout.originalParent != null && btn.transform.parent != layout.originalParent)
                {
                    btn.transform.SetParent(layout.originalParent, false);
                }
            }

            for (int i = 0; i < count; i++)
            {
                Button btn = _optionButtons[i];
                ButtonDefaultLayout layout = _buttonDefaultLayouts[i];
                if (btn == null) continue;

                if (layout.originalParent != null)
                {
                    btn.transform.SetSiblingIndex(layout.originalSiblingIndex);
                }

                RectTransform btnRect = btn.GetComponent<RectTransform>();
                if (btnRect != null)
                {
                    btnRect.sizeDelta = layout.sizeDelta;
                }

                LayoutElement le = btn.GetComponent<LayoutElement>();
                if (le != null && layout.hasLayoutElement)
                {
                    le.minWidth = layout.minWidth;
                    le.minHeight = layout.minHeight;
                    le.preferredWidth = layout.preferredWidth;
                    le.preferredHeight = layout.preferredHeight;
                }

                TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                if (tmp != null && layout.hasText)
                {
                    tmp.textWrappingMode = TextWrappingModes.Normal;
                    tmp.overflowMode = TextOverflowModes.Overflow;
                    tmp.enableAutoSizing = true;
                    tmp.fontSizeMin = DecisionTextFontSizeMin;
                    tmp.fontSizeMax = DecisionTextFontSizeMax;
                    tmp.rectTransform.offsetMin = new Vector2(16f, 10f);
                    tmp.rectTransform.offsetMax = new Vector2(-16f, -10f);
                }
            }
        }

        if (_buttonsContainer != null)
        {
            _buttonsContainer.anchorMin = _defaultButtonsAnchorMin;
            _buttonsContainer.anchorMax = _defaultButtonsAnchorMax;
            _buttonsContainer.pivot = _defaultButtonsPivot;
            _buttonsContainer.anchoredPosition = _defaultButtonsAnchoredPos;
            _buttonsContainer.sizeDelta = _defaultButtonsSizeDelta;
        }

        if (_buttonsVerticalLayout != null)
        {
            _buttonsVerticalLayout.spacing = _defaultButtonsSpacing;
            _buttonsVerticalLayout.childAlignment = _defaultButtonsAlignment;
            _buttonsVerticalLayout.childControlWidth = _defaultButtonsCtrlW;
            _buttonsVerticalLayout.childControlHeight = _defaultButtonsCtrlH;
            _buttonsVerticalLayout.childForceExpandWidth = _defaultButtonsExpW;
            _buttonsVerticalLayout.childForceExpandHeight = _defaultButtonsExpH;
            if (_defaultButtonsPadding != null)
            {
                _buttonsVerticalLayout.padding = new RectOffset(
                    _defaultButtonsPadding.left,
                    _defaultButtonsPadding.right,
                    _defaultButtonsPadding.top,
                    _defaultButtonsPadding.bottom);
            }
        }

        if (_buttonsContentSizeFitter != null)
        {
            _buttonsContentSizeFitter.horizontalFit = _defaultButtonsHFit;
            _buttonsContentSizeFitter.verticalFit = _defaultButtonsVFit;
        }

        if (_row1 != null)
        {
            _row1.SetActive(visibleCount >= 1);
        }

        if (_row2 != null)
        {
            _row2.SetActive(visibleCount >= 3);
        }

        _isPhoneCascadeApplied = false;
    }

    public void ChangeOptions(int selectedOptionId)
    {
        Option[] options = _currentNode != null ? _currentNode.Options() : null;
        if (_currentNode == null || !_currentNode.HasOptions() || options == null ||
            selectedOptionId < 0 || selectedOptionId >= options.Length)
        {
            return;
        }

        Option selectedOption = options[selectedOptionId];
        if (selectedOption == null || !selectedOption.AreConditionsMet())
        {
            return;
        }

        Contact contact = null;
        if (MessagesManager.Instance != null)
        {
            if (!string.IsNullOrEmpty(_decisionContactName))
            {
                contact = MessagesManager.Instance.GetContactByName(_decisionContactName);
                if (contact != null && !string.Equals(MessagesManager.Instance.GetCurrentContactName(), contact.Name(), StringComparison.OrdinalIgnoreCase))
                {
                    MessagesManager.Instance.SetCurrentContact(contact.Name());
                }
            }
            if (contact == null)
            {
                contact = MessagesManager.Instance.GetCurrentContact();
            }
        }

        if (contact == null)
        {
            Debug.LogWarning("[OptionsChanger] No contact is selected.");
            return;
        }

        // Consume the click/key press so it cannot skip or advance the chosen branch's opening line
        if (InputManager.Instance != null)
        {
            InputManager.Instance.ConsumeDialogueAdvance(0.2f, 3);
        }

        ActiveDecisionsPanel(false);

        selectedOption.ApplyReputationImpact();

        PublishOptionEvent(selectedOption);

        DialogueType lastType = _currentNode.DialogueType();

        int decisionNodeId = _currentNode.ID();
        int targetNodeId = selectedOption.ResolveNextNode();
        if (DecisionDataManager.Instance != null)
        {
            DecisionDataManager.Instance.SetOrAddIntVariable($"Scenario_Node_{decisionNodeId}", selectedOptionId);
        }
        targetNodeId = MessagesManager.Instance.ResolveEntryRedirects(targetNodeId);
        if (DecisionDataManager.Instance != null)
        {
            DecisionDataManager.Instance.SetOrAddIntVariable($"Scenario_NodeNext_{decisionNodeId}", targetNodeId);
        }

        contact.SetNarrativeNode(targetNodeId);
        contact.SetCurrentMessageIndex(0);

        _currentNode = MessagesManager.Instance.GetCurrentContactNarrativeNode();

        if (lastType == DialogueType.PHONE)
        {
            if (selectedOption.messagesToSend != null)
            {
                foreach (var message in selectedOption.messagesToSend)
                {
                    MessagesManager.Instance.SendMessageToCurrentContact(message);
                }
            }

            if (_currentNode != null && _currentNode.DialogueType() == DialogueType.PHONE)
            {
                PhoneStateMachine phoneSm = MessagesManager.Instance.GetPhoneStateMachine();
                bool inMessagingView = phoneSm != null && phoneSm.GetCurrentState() == PhoneState.MESSAGING;

                if (!inMessagingView &&
                    _currentNode.GetActiveDialogues().Count > 0 &&
                    MessagesManager.AreAllDialoguesOverlayLines(_currentNode.GetActiveDialogues()))
                {
                    MessagesManager.Instance.PlayPhoneOutcomeOutsideChat(contact, _currentNode);
                }
                else if (_currentNode.GetActiveDialogues().Count > 0)
                {
                    contact.SetHasNewMessages(true);
                    phoneSm?.ShowDialogueTab();
                }
                else if (_currentNode.HasOptions())
                {
                    if (_currentNode.ResponseMode() == PhoneResponseMode.DecisionOverlay)
                    {
                        ActiveDecisionsPanel(true);
                        phoneSm?.ShowDecisionsTab();
                    }
                    else
                    {
                        contact.SetHasNewMessages(true);
                        phoneSm?.ShowDialogueTab();
                    }
                }
            }
        }
        else
        {
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue();
            }
        }
    }

    private static void PublishOptionEvent(Option option)
    {
        if (option == null || string.IsNullOrEmpty(option.eventToPublish) || EventBus.Instance == null)
            return;

        EventBus.Instance.Publish(option.eventToPublish);

        if (option.eventDataType != EventDataType.NONE && !string.IsNullOrEmpty(option.eventDataRawValue))
        {
            object val = option.EventDataValue();
            switch (option.eventDataType)
            {
                case EventDataType.INT:
                    EventBus.Instance.Publish<int>(option.eventToPublish, (int)val);
                    break;
                case EventDataType.FLOAT:
                    EventBus.Instance.Publish<float>(option.eventToPublish, (float)val);
                    break;
                case EventDataType.BOOL:
                    EventBus.Instance.Publish<bool>(option.eventToPublish, (bool)val);
                    break;
                case EventDataType.STRING:
                    EventBus.Instance.Publish<string>(option.eventToPublish, (string)val);
                    break;
            }
        }
    }

    private static bool UsesDecisionOverlay(NarrativeNode node)
    {
        if (node == null || !node.HasOptions())
        {
            return false;
        }

        return node.DialogueType() != DialogueType.PHONE ||
               node.ResponseMode() == PhoneResponseMode.DecisionOverlay;
    }

    public void SetCurrentNode(NarrativeNode node, string contactName = null)
    {
        _currentNode = node;
        if (node == null)
        {
            _decisionContactName = null;
        }
        else if (!string.IsNullOrEmpty(contactName))
        {
            _decisionContactName = contactName;
        }
        else if (MessagesManager.Instance != null)
        {
            _decisionContactName = MessagesManager.Instance.GetCurrentContactName();
        }

        if (UsesDecisionOverlay(_currentNode))
        {
            UpdateButtonsTexts();
        }
        else if (_isPhoneCascadeApplied && (_decisionsPanel == null || !_decisionsPanel.activeSelf))
        {
            RestoreDefaultLayout(0);
        }
    }

    public void ActiveDecisionsPanel(bool isActive)
    {
        if (_decisionsPanel != null)
        {
            _decisionsPanel.SetActive(isActive);
            if (isActive)
            {
                _decisionsPanel.transform.SetAsLastSibling();
            }
        }

        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.SetHasActiveDecision(isActive);
            DialogueManager.Instance.SetChoiceMode(isActive);
        }

        UIManager.Instance?.SetDecisionOverlayBlocking(isActive);

        if (isActive && _currentNode != null && _currentNode.HasOptions())
        {
            UpdateButtonsTexts();
        }
        else if (!isActive && _isPhoneCascadeApplied)
        {
            RestoreDefaultLayout(0);
        }
    }

    public bool IsDecisionsPanelActive()
    {
        return _decisionsPanel != null && _decisionsPanel.activeSelf;
    }
}
