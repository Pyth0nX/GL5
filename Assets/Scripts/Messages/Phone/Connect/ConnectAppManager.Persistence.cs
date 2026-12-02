using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class ConnectAppManager
{

    public static void EnsureStaticStorySubscriptions()
    {
        if (s_staticSubscriptionsBound || EventBus.Instance == null)
        {
            return;
        }

        s_staticSubscriptionsBound = true;

        void Sub(string evt, Action callback)
        {
            s_eventSubscriptions.Add(new KeyValuePair<string, Action>(evt, callback));
            EventBus.Instance.Subscribe(evt, callback);
        }

        Sub("D1_Profile_End", () =>
        {
            SyncStateWithStoryProgression();
            Instance?.RefreshActiveViewsIfVisible();
        });

        Sub("Choice4_Safe", () => OnChoice4Resolved(DayManager.TestRoute.Safe));
        Sub("Choice4_Neutral", () => OnChoice4Resolved(DayManager.TestRoute.Neutral));
        Sub("Choice4_Risky", () => OnChoice4Resolved(DayManager.TestRoute.Risky));

        Sub("D2_PostCommented", OnDay2PostCommentedByEmmaAndSophie);

        Sub("Choice5_Neutral", () =>
        {
            MarkPostDeleted("d2_choice4_post");
            Instance?.RefreshActiveViewsIfVisible();
        });

        Sub("Choice5_Risky", () =>
        {
            AppendPostComment(
                "d2_choice4_post",
                "d2_choice5_luna_reply",
                PlayerNameService.GetActivePlayerName(),
                s_profileData != null && !string.IsNullOrEmpty(s_profileData.handle) ? s_profileData.handle : "@luna",
                "Why are you mocking my post? Seriously, get a life.",
                "Day 2 - 7:44 PM",
                insertAtTop: true);
            AppendPostComment(
                "d2_choice4_post",
                "d2_choice5_clapback",
                "Emma",
                "@emma_v",
                "stop trying to clap back in comments lol",
                "Day 2 - 7:45 PM",
                insertAtTop: true);
            UpdatePostEngagement(
                "d2_choice4_post",
                likesDelta: 12,
                commentsCount: 42,
                topComment: "emma: stop trying to clap back in comments lol");
            Instance?.RefreshActiveViewsIfVisible();
        });

        Sub("Start_Day3", () =>
        {
            EnsureDay3MidweekPost();
            Instance?.RefreshActiveViewsIfVisible();
        });

        Sub("Choice10_Safe", () =>
        {
            ApplyPrivacyLockdown(fullLockdown: true);
            Instance?.RefreshActiveViewsIfVisible();
        });

        Sub("Choice10_Neutral", () =>
        {
            ApplyPrivacyLockdown(fullLockdown: false);
            Instance?.RefreshActiveViewsIfVisible();
        });

        Sub("Choice7_Safe", SyncSharedOrPostedPersonalPhotoVariable);
        Sub("Choice7_Neutral", SyncSharedOrPostedPersonalPhotoVariable);
        Sub("Choice7_Risky", SyncSharedOrPostedPersonalPhotoVariable);
        Sub("Start_Day5", SyncSharedOrPostedPersonalPhotoVariable);
    }

    private static void ClearEventSubscriptions()
    {
        if (EventBus.Instance != null)
        {
            for (int i = 0; i < s_eventSubscriptions.Count; i++)
            {
                EventBus.Instance.Unsubscribe(s_eventSubscriptions[i].Key, s_eventSubscriptions[i].Value);
            }
        }
        s_eventSubscriptions.Clear();
    }

    public static ConnectProfileData ExportProfileSaveData()
    {
        SyncStateWithStoryProgression();
        return s_profileData != null ? s_profileData.Clone() : new ConnectProfileData();
    }

    public static List<ConnectPostData> ExportPostsSaveData()
    {
        SyncStateWithStoryProgression();
        List<ConnectPostData> copy = new List<ConnectPostData>(s_posts.Count);
        for (int i = 0; i < s_posts.Count; i++)
        {
            if (s_posts[i] != null)
            {
                copy.Add(s_posts[i].Clone());
            }
        }
        return copy;
    }

    public static void RestoreFromSaveData(
        ConnectProfileData savedProfile,
        List<ConnectPostData> savedPosts,
        bool profileCreated,
        int currentDay)
    {
        s_profileData = savedProfile != null ? savedProfile.Clone() : new ConnectProfileData();
        s_posts.Clear();

        if (savedPosts != null)
        {
            for (int i = 0; i < savedPosts.Count; i++)
            {
                if (savedPosts[i] != null && !string.IsNullOrEmpty(savedPosts[i].postId))
                {
                    s_posts.Add(savedPosts[i].Clone());
                }
            }
        }

        if (profileCreated)
        {
            if (!s_profileData.IsPopulated)
            {
                PopulateDefaultProfileFromChoice1();
            }

            if (s_posts.Count == 0)
            {
                EnsureInitialDay1Post();
            }

            SyncStateWithStoryProgression(forceDayMinimum: currentDay);
        }

        EnsureAllPostsCommentsMatchCount();
        SyncProfilePhotoDecisionVariable();

        s_focusedCommentsPostId = string.Empty;
        s_day2CommentsOpenedPendingTrigger = false;
        s_activeTab = ConnectTab.Messages;
        Instance?.HideNavigationTutorialVisuals();
        Instance?.RefreshActiveViewsIfVisible();
    }

    public static void ResetPersistedState()
    {
        s_profileData = new ConnectProfileData();
        s_posts.Clear();
        s_focusedCommentsPostId = string.Empty;
        s_day2CommentsOpenedPendingTrigger = false;
        s_activeTab = ConnectTab.Messages;
    }

    public void ResetUIState()
    {
        ResetPersistedState();
        HideNavigationTutorialVisuals();
        _usedRealName = false;
        _selectedAvatarIndex = 0;
        _hasSelectedProfilePhoto = false;
        _selectedAvatarImagePath = string.Empty;
        _selectedAvatarSprite = null;
        _selectedPhotoIsPersonal = false;

        if (_nameInput != null)
        {
            _suppressNameChangedCallback = true;
            _nameInput.text = string.Empty;
            _suppressNameChangedCallback = false;
        }
        if (_firstNameInput != null) _firstNameInput.text = string.Empty;
        if (_bioInput != null) _bioInput.text = string.Empty;
        if (_locationToggle != null)
        {
            _locationToggle.SetIsOnWithoutNotify(false);
            UpdateLocationToggleVisual();
        }
        if (_avatarHoverTooltip != null)
        {
            _avatarHoverTooltip.SetActive(false);
        }

        ClearValidationError();
        UpdateUseRealNameButtonVisual();
        UpdateAvatarPreviewUI();
        RestoreContactsDefaultRect();
        SetBottomNavVisible(false);
    }

    public static void SyncStateWithStoryProgression(int forceDayMinimum = 0)
    {
        bool profileCreated = (UIManager.Instance != null && UIManager.Instance.IsConnectProfileCreated) || forceDayMinimum >= 2;
        int currentDay = Mathf.Max(
            forceDayMinimum,
            DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : 1);

        if (currentDay >= 2 && !profileCreated)
        {
            profileCreated = true;
        }

        if (!profileCreated)
        {
            return;
        }

        if (!s_profileData.IsPopulated)
        {
            PopulateDefaultProfileFromChoice1();
        }

        EnsureInitialDay1Post();

        if (DayManager.Instance != null)
        {
            if (DayManager.Instance.TryGetRecordedChoice(4, out DayManager.TestRoute route4))
            {
                OnChoice4Resolved(route4);
            }

            if (DayManager.Instance.TryGetRecordedChoice(5, out DayManager.TestRoute route5))
            {
                EnsureDay2CommentsPopulated();
                if (route5 == DayManager.TestRoute.Neutral)
                {
                    MarkPostDeleted("d2_choice4_post");
                }
                else if (route5 == DayManager.TestRoute.Risky)
                {
                    AppendPostComment(
                        "d2_choice4_post",
                        "d2_choice5_clapback",
                        "Emma",
                        "@emma_v",
                        "stop trying to clap back in comments lol",
                        "Day 2 - 7:45 PM",
                        insertAtTop: true);
                    UpdatePostEngagement(
                        "d2_choice4_post",
                        likesDelta: 0,
                        commentsCount: 41,
                        topComment: "emma: stop trying to clap back in comments lol");
                }
            }

            if (currentDay >= 3)
            {
                EnsureDay3MidweekPost();
            }

            if (DayManager.Instance.TryGetRecordedChoice(10, out DayManager.TestRoute route10))
            {
                if (route10 == DayManager.TestRoute.Safe)
                {
                    ApplyPrivacyLockdown(fullLockdown: true);
                }
                else if (route10 == DayManager.TestRoute.Neutral)
                {
                    ApplyPrivacyLockdown(fullLockdown: false);
                }
            }
        }
        else if (currentDay >= 3)
        {
            EnsureDay3MidweekPost();
        }

        EnsureAllPostsCommentsMatchCount();
        SyncProfilePhotoDecisionVariable();
    }

    private static void PopulateDefaultProfileFromChoice1()
    {
        DayManager.TestRoute route1 = DayManager.TestRoute.Neutral;
        if (DayManager.Instance != null)
        {
            DayManager.Instance.TryGetRecordedChoice(1, out route1);
        }

        string activeName = PlayerNameService.GetActivePlayerName();
        s_profileData = new ConnectProfileData
        {
            resolvedPrivacyRoute = (int)route1,
            isPrivateAccount = false
        };

        switch (route1)
        {
            case DayManager.TestRoute.Safe:
                s_profileData.displayName = "nightreader";
                s_profileData.handle = "@nightreader";
                s_profileData.usedRealName = false;
                s_profileData.firstName = string.Empty;
                s_profileData.schoolName = string.Empty;
                s_profileData.allowLocationAccess = false;
                s_profileData.avatarIndex = 1;
                s_profileData.avatarImagePath = string.Empty;
                s_profileData.isPersonalPhoto = false;
                s_profileData.bioText = "Lost in mystery novels.";
                break;

            case DayManager.TestRoute.Risky:
                s_profileData.displayName = $"{activeName} Brooks";
                s_profileData.handle = FormatHandle(s_profileData.displayName);
                s_profileData.usedRealName = true;
                s_profileData.firstName = activeName;
                s_profileData.schoolName = "Rainfall High School";
                s_profileData.allowLocationAccess = true;
                s_profileData.avatarIndex = 3;
                s_profileData.avatarImagePath = "Sprites/Phone/Gallery/LunaFlirtSelfie1.png";
                s_profileData.isPersonalPhoto = true;
                s_profileData.bioText = "Sophomore | Rainfall High School";
                break;

            default:
                s_profileData.displayName = activeName;
                s_profileData.handle = FormatHandle(activeName);
                s_profileData.usedRealName = true;
                s_profileData.firstName = activeName;
                s_profileData.schoolName = string.Empty;
                s_profileData.allowLocationAccess = false;
                s_profileData.avatarIndex = 2;
                s_profileData.avatarImagePath = "Sprites/Phone/Gallery/LunaNormalSelfie1.png";
                s_profileData.isPersonalPhoto = true;
                s_profileData.bioText = "Books, playlists & late-night tea.";
                break;
        }

        SyncProfilePhotoDecisionVariable();
    }

    private static void SyncProfilePhotoDecisionVariable()
    {
        if (s_profileData == null)
        {
            return;
        }

        if (!s_profileData.isPersonalPhoto &&
            (s_profileData.avatarIndex == 2 ||
             s_profileData.avatarIndex == 3 ||
             (!string.IsNullOrEmpty(s_profileData.avatarImagePath) &&
              s_profileData.avatarImagePath.IndexOf("Selfie", StringComparison.OrdinalIgnoreCase) >= 0)))
        {
            s_profileData.isPersonalPhoto = true;
        }

        bool profileCreated = s_profileData.IsPopulated || IsUIManagerProfileCreated();
        if (profileCreated && DecisionDataManager.Instance != null)
        {
            DecisionDataManager.Instance.SetOrAddIntVariable(
                ProfilePhotoIsPersonalVar,
                s_profileData.isPersonalPhoto ? 1 : 0,
                "Whether protagonist chose a personal selfie on Connect profile");
        }

        SyncSharedOrPostedPersonalPhotoVariable();
    }

    public static void SyncSharedOrPostedPersonalPhotoVariable()
    {
        if (DecisionDataManager.Instance == null)
        {
            return;
        }

        bool hasPersonalProfilePhoto =
            (s_profileData != null && s_profileData.isPersonalPhoto) ||
            DecisionDataManager.Instance.GetIntVariable(ProfilePhotoIsPersonalVar, 0) > 0;

        bool postedSelfieOnDay2 = false;
        if (DayManager.Instance != null && DayManager.Instance.TryGetRecordedChoice(4, out DayManager.TestRoute route4))
        {
            postedSelfieOnDay2 = route4 == DayManager.TestRoute.Neutral || route4 == DayManager.TestRoute.Risky;
        }
        else if (DecisionDataManager.Instance.TryGetIntVariable("Scenario_Choice_4", out int choice4Val))
        {
            postedSelfieOnDay2 = choice4Val == (int)DayManager.TestRoute.Neutral || choice4Val == (int)DayManager.TestRoute.Risky;
        }
        else
        {
            ConnectPostData d2Post = FindPostById("d2_choice4_post");
            if (d2Post != null && !string.IsNullOrEmpty(d2Post.imageKey) &&
                d2Post.imageKey.IndexOf("selfie", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                postedSelfieOnDay2 = true;
            }
        }

        bool sentPhotoToNoah = false;
        if (DayManager.Instance != null && DayManager.Instance.TryGetRecordedChoice(7, out DayManager.TestRoute route7))
        {
            sentPhotoToNoah = route7 == DayManager.TestRoute.Neutral || route7 == DayManager.TestRoute.Risky;
        }
        else if (DecisionDataManager.Instance.TryGetIntVariable("Scenario_Choice_7", out int choice7Val))
        {
            sentPhotoToNoah = choice7Val == (int)DayManager.TestRoute.Neutral || choice7Val == (int)DayManager.TestRoute.Risky;
        }

        bool anyPersonalPhoto = hasPersonalProfilePhoto || postedSelfieOnDay2 || sentPhotoToNoah;
        DecisionDataManager.Instance.SetOrAddIntVariable(
            SharedOrPostedPersonalPhotoVar,
            anyPersonalPhoto ? 1 : 0,
            "Whether protagonist set a personal profile photo, posted a selfie, or sent a picture to an NPC");
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static bool IsUIManagerProfileCreated()
    {
        return UIManager.Instance != null && UIManager.Instance.IsConnectProfileCreated;
    }

    private static string ResolveDefaultLocationTag()
    {
        if (s_profileData == null || s_profileData.isPrivateAccount)
        {
            return string.Empty;
        }

        if (s_profileData.allowLocationAccess || !string.IsNullOrWhiteSpace(s_profileData.schoolName))
        {
            return !string.IsNullOrWhiteSpace(s_profileData.schoolName)
                ? s_profileData.schoolName
                : "Rainfall High School";
        }

        return string.Empty;
    }

    private static void EnsureInitialDay1Post()
    {
        if (FindPostById("d1_first_post") != null)
        {
            return;
        }

        ConnectPostData post = new ConnectPostData
        {
            postId = "d1_first_post",
            caption = "Joined Connect! Currently obsessed with Lost Cause - chapter 9 had me suspicious of everyone.",
            imageKey = "LostCause.png",
            locationTag = ResolveDefaultLocationTag(),
            timestampLabel = "Day 1 - 1:10 PM",
            likesCount = 14,
            commentsCount = 3,
            topCommentPreview = "alex_reads: finally someone who finished Lost Cause!",
            comments = new List<ConnectCommentData>
            {
                new ConnectCommentData
                {
                    commentId = "d1_alex_comment",
                    authorName = "Alex",
                    authorHandle = "@alex_reads",
                    text = "finally someone who finished Lost Cause!",
                    timestampLabel = "Day 1 - 1:24 PM"
                }
            },
            dayPosted = 1,
            isDeleted = false
        };

        EnsurePostCommentsMatchCount(post);
        s_posts.Add(post);
        SyncSharedOrPostedPersonalPhotoVariable();
    }

    private static void OnChoice4Resolved(DayManager.TestRoute route)
    {
        EnsureInitialDay1Post();
        if (FindPostById("d2_choice4_post") != null)
        {
            return;
        }

        bool isPrivate = s_profileData != null && s_profileData.isPrivateAccount;

        ConnectPostData post = route switch
        {
            DayManager.TestRoute.Safe => new ConnectPostData
            {
                postId = "d2_choice4_post",
                caption = "Desk setup and re-reading my favourite chapter of Lost Cause.",
                imageKey = "LostCause.png",
                locationTag = string.Empty,
                timestampLabel = "Day 2 - 4:05 PM",
                likesCount = 19,
                commentsCount = 4,
                topCommentPreview = "jamie: gotta start somewhere! sharing this",
                comments = new List<ConnectCommentData>
                {
                    new ConnectCommentData
                    {
                        commentId = "d2_jamie_safe",
                        authorName = "Jamie",
                        authorHandle = "@jamie.b",
                        text = "gotta start somewhere! sharing this",
                        timestampLabel = "Day 2 - 4:07 PM"
                    }
                },
                dayPosted = 2
            },
            DayManager.TestRoute.Risky => new ConnectPostData
            {
                postId = "d2_choice4_post",
                caption = "Out of class at Rainfall High! Heading down Maple Ave soon.",
                imageKey = "luna_flirt_selfie",
                locationTag = isPrivate ? string.Empty : "Rainfall High School",
                timestampLabel = "Day 2 - 4:05 PM",
                likesCount = 86,
                commentsCount = 24,
                topCommentPreview = "noah_k: rainfall high?! no way, see u around",
                comments = new List<ConnectCommentData>
                {
                    new ConnectCommentData
                    {
                        commentId = "d2_noah_risky",
                        authorName = "Noah",
                        authorHandle = "@noah_k",
                        text = "rainfall high?! no way, see u around",
                        timestampLabel = "Day 2 - 4:08 PM"
                    }
                },
                dayPosted = 2
            },
            _ => new ConnectPostData
            {
                postId = "d2_choice4_post",
                caption = "Quick selfie after classes today.",
                imageKey = "luna_normal_selfie",
                locationTag = ResolveDefaultLocationTag(),
                timestampLabel = "Day 2 - 4:05 PM",
                likesCount = 47,
                commentsCount = 11,
                topCommentPreview = "jamie: wait u actually look so good, reposting!",
                comments = new List<ConnectCommentData>
                {
                    new ConnectCommentData
                    {
                        commentId = "d2_jamie_neutral",
                        authorName = "Jamie",
                        authorHandle = "@jamie.b",
                        text = "wait u actually look so good, reposting!",
                        timestampLabel = "Day 2 - 4:07 PM"
                    }
                },
                dayPosted = 2
            }
        };

        EnsurePostCommentsMatchCount(post);
        s_posts.Add(post);
        SyncSharedOrPostedPersonalPhotoVariable();
    }

    private static void OnDay2PostCommentedByEmmaAndSophie()
    {
        ConnectPostData post = EnsureDay2CommentsPopulated();
        if (post == null)
        {
            return;
        }

        Instance?.RefreshActiveViewsIfVisible();

        if (!SaveManager.HasInstance || !SaveManager.Instance.IsLoadingSavedGame)
        {
            PhoneNotificationController.Instance?.ShowNotification(
                PhoneApp.Connect,
                "Emma and Sophie commented on your post.");
        }
    }

    private static ConnectPostData EnsureDay2CommentsPopulated()
    {
        ConnectPostData post = FindPostById("d2_choice4_post");
        if (post == null)
        {
            return null;
        }

        if (post.comments == null)
        {
            post.comments = new List<ConnectCommentData>();
        }

        bool addedEmma = AppendPostComment(
            "d2_choice4_post",
            "d2_emma_comment",
            "Emma",
            "@emma_v",
            "Imagine actually thinking this looks good.",
            "Day 2 - 4:18 PM",
            insertAtTop: true);
        bool addedSophie = AppendPostComment(
            "d2_choice4_post",
            "d2_sophie_comment",
            "Sophie",
            "@sophie.r",
            "Actually embarrassing lmao, who told her to post this?",
            "Day 2 - 4:19 PM",
            insertAtTop: true);

        if (addedEmma || addedSophie)
        {
            post.commentsCount = Mathf.Max(post.commentsCount + (addedEmma ? 1 : 0) + (addedSophie ? 1 : 0), post.comments.Count);
            post.topCommentPreview = "emma: Imagine actually thinking this looks good.";
        }

        EnsurePostCommentsMatchCount(post);
        return post;
    }

    private static bool AppendPostComment(
        string postId,
        string commentId,
        string authorName,
        string authorHandle,
        string text,
        string timestampLabel,
        bool insertAtTop = false)
    {
        ConnectPostData post = FindPostById(postId);
        if (post == null || string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        if (post.comments == null)
        {
            post.comments = new List<ConnectCommentData>();
        }

        for (int i = 0; i < post.comments.Count; i++)
        {
            ConnectCommentData existing = post.comments[i];
            if (existing != null && string.Equals(existing.commentId, commentId, StringComparison.Ordinal))
            {
                return false;
            }
        }

        ConnectCommentData created = new ConnectCommentData
        {
            commentId = commentId,
            authorName = authorName ?? string.Empty,
            authorHandle = authorHandle ?? string.Empty,
            text = text,
            timestampLabel = timestampLabel ?? string.Empty
        };

        if (insertAtTop)
        {
            post.comments.Insert(0, created);
        }
        else
        {
            post.comments.Add(created);
        }

        return true;
    }

    private static void EnsureDay3MidweekPost()
    {
        if (FindPostById("d3_midweek_post") != null)
        {
            return;
        }

        ConnectPostData post = new ConnectPostData
        {
            postId = "d3_midweek_post",
            caption = "Midweek candy stash before morning class.",
            imageKey = "Candy.png",
            locationTag = ResolveDefaultLocationTag(),
            timestampLabel = "Day 3 - 8:10 AM",
            likesCount = 23,
            commentsCount = 5,
            topCommentPreview = "jamie: save me one!!",
            comments = new List<ConnectCommentData>
            {
                new ConnectCommentData
                {
                    commentId = "d3_jamie_candy",
                    authorName = "Jamie",
                    authorHandle = "@jamie.b",
                    text = "save me one!!",
                    timestampLabel = "Day 3 - 8:14 AM"
                }
            },
            dayPosted = 3
        };

        EnsurePostCommentsMatchCount(post);
        s_posts.Add(post);
        SyncSharedOrPostedPersonalPhotoVariable();
    }

    private static void MarkPostDeleted(string postId)
    {
        ConnectPostData post = FindPostById(postId);
        if (post != null)
        {
            post.isDeleted = true;
        }
    }

    private static void UpdatePostEngagement(string postId, int likesDelta, int commentsCount, string topComment)
    {
        ConnectPostData post = FindPostById(postId);
        if (post == null || post.isDeleted)
        {
            return;
        }

        if (commentsCount > post.commentsCount)
        {
            post.likesCount = Mathf.Max(0, post.likesCount + likesDelta);
            post.commentsCount = commentsCount;
            if (!string.IsNullOrEmpty(topComment))
            {
                post.topCommentPreview = topComment;
            }
        }

        EnsurePostCommentsMatchCount(post);
    }

    private static void ApplyPrivacyLockdown(bool fullLockdown)
    {
        if (s_profileData != null)
        {
            s_profileData.allowLocationAccess = false;
            if (fullLockdown)
            {
                s_profileData.isPrivateAccount = true;
                s_profileData.schoolName = string.Empty;
            }
        }

        for (int i = 0; i < s_posts.Count; i++)
        {
            ConnectPostData post = s_posts[i];
            if (post == null) continue;

            if (!string.IsNullOrEmpty(post.locationTag))
            {
                post.locationTag = string.Empty;
            }

            if (fullLockdown && post.postId == "d2_choice4_post" && post.imageKey == "luna_flirt_selfie")
            {
                post.isDeleted = true;
            }
        }
    }

    private static ConnectPostData FindPostById(string postId)
    {
        if (string.IsNullOrEmpty(postId)) return null;
        for (int i = 0; i < s_posts.Count; i++)
        {
            if (s_posts[i] != null && string.Equals(s_posts[i].postId, postId, StringComparison.Ordinal))
            {
                return s_posts[i];
            }
        }
        return null;
    }

    private struct GeneratedCommentTemplate
    {
        public string authorName;
        public string authorHandle;
        public string text;
        public string timestampLabel;

        public GeneratedCommentTemplate(string authorName, string authorHandle, string text, string timestampLabel)
        {
            this.authorName = authorName;
            this.authorHandle = authorHandle;
            this.text = text;
            this.timestampLabel = timestampLabel;
        }
    }

    private static readonly GeneratedCommentTemplate[] Day1BookCommentPool =
    {
        new GeneratedCommentTemplate("Maya", "@maya.reads", "chapter 9 had me suspecting the brother the whole time ngl", "Day 1 - 1:31 PM"),
        new GeneratedCommentTemplate("Leo", "@leoturns", "wait until chapter 12, nobody can be trusted in that town", "Day 1 - 1:42 PM"),
        new GeneratedCommentTemplate("Hannah", "@hannah_k", "Lost Cause ruined every other mystery novel for me this year", "Day 1 - 2:05 PM"),
        new GeneratedCommentTemplate("Toby", "@toby.reads", "the library scene in chapter 9 gave me chills", "Day 1 - 2:19 PM"),
        new GeneratedCommentTemplate("Nora", "@nora.notes", "welcome to Connect! great taste in books", "Day 1 - 2:38 PM"),
        new GeneratedCommentTemplate("Sam", "@sam_pages", "that plot twist lives in my head rent free", "Day 1 - 3:02 PM"),
        new GeneratedCommentTemplate("Elena", "@elena.lit", "please tell me you noticed the clue on the train ticket", "Day 1 - 3:27 PM"),
        new GeneratedCommentTemplate("Owen", "@owen.m", "best thriller I read all autumn tbh", "Day 1 - 4:11 PM")
    };

    private static readonly GeneratedCommentTemplate[] Day2SafeBookCommentPool =
    {
        new GeneratedCommentTemplate("Alex", "@alex_reads", "cozy setup! re-reading makes all the early clues so obvious", "Day 2 - 4:24 PM"),
        new GeneratedCommentTemplate("Maya", "@maya.reads", "the sticky notes in the margin are such a mood", "Day 2 - 4:31 PM"),
        new GeneratedCommentTemplate("Chloe", "@chloe_r", "quiet desk afternoons > everything else", "Day 2 - 4:40 PM"),
        new GeneratedCommentTemplate("Nora", "@nora.notes", "I annotated that exact chapter last week too", "Day 2 - 4:52 PM"),
        new GeneratedCommentTemplate("Toby", "@toby.reads", "lighting looks super comfy, enjoy the re-read", "Day 2 - 5:04 PM"),
        new GeneratedCommentTemplate("Sam", "@sam_pages", "second time through hits even harder once you know", "Day 2 - 5:16 PM"),
        new GeneratedCommentTemplate("Hannah", "@hannah_k", "honestly the best comfort mystery out there", "Day 2 - 5:28 PM"),
        new GeneratedCommentTemplate("Leo", "@leoturns", "drop your favorite quote from that chapter!", "Day 2 - 5:45 PM")
    };

    private static readonly GeneratedCommentTemplate[] Day2NeutralSelfieCommentPool =
    {
        new GeneratedCommentTemplate("Chloe", "@chloe_r", "ok wait that hoodie looks super comfy", "Day 2 - 4:22 PM"),
        new GeneratedCommentTemplate("Mia", "@mia.chen", "saw this from Jamie's repost, cute lighting!", "Day 2 - 4:25 PM"),
        new GeneratedCommentTemplate("Liam", "@liam_j", "finally out of afternoon classes lol", "Day 2 - 4:29 PM"),
        new GeneratedCommentTemplate("Ethan", "@ethan.w", "did Mr. Henderson keep everyone late again?", "Day 2 - 4:34 PM"),
        new GeneratedCommentTemplate("Tessa", "@tessa_m", "came from Jamie's story, love the natural vibe", "Day 2 - 4:39 PM"),
        new GeneratedCommentTemplate("Ruby", "@ruby.p", "tuesday afternoons always hit like this", "Day 2 - 4:44 PM"),
        new GeneratedCommentTemplate("Noah", "@noah_k", "cool feed tbh, saw this on mutuals", "Day 2 - 4:49 PM"),
        new GeneratedCommentTemplate("Zoe", "@zoe.lin", "that color really suits you!", "Day 2 - 4:53 PM"),
        new GeneratedCommentTemplate("Ben", "@ben_hart", "glad someone survived fifth period alive", "Day 2 - 5:01 PM"),
        new GeneratedCommentTemplate("Claire", "@claire.d", "you look so chill, happy tuesday", "Day 2 - 5:08 PM"),
        new GeneratedCommentTemplate("Grace", "@grace_k", "everyone is reposting selfies today lol", "Day 2 - 5:15 PM"),
        new GeneratedCommentTemplate("Owen", "@owen.m", "nice pic! how was the reading quiz?", "Day 2 - 5:23 PM"),
        new GeneratedCommentTemplate("Ivy", "@ivy_west", "this popped up on my explore feed, super nice photo", "Day 2 - 5:31 PM"),
        new GeneratedCommentTemplate("Dylan", "@dylan.s", "hope the rest of your week goes fast", "Day 2 - 5:40 PM")
    };

    private static readonly GeneratedCommentTemplate[] Day2RiskyViralCommentPool =
    {
        new GeneratedCommentTemplate("Mia", "@mia.chen", "wait Jamie shared this everywhere, everyone from school is seeing it", "Day 2 - 4:21 PM"),
        new GeneratedCommentTemplate("Chloe", "@chloe_r", "omg this hit the whole Rainfall explore tag in ten minutes", "Day 2 - 4:23 PM"),
        new GeneratedCommentTemplate("Tyler", "@tyler_99", "saw Rainfall High tagged on my feed, do I have homeroom with u?", "Day 2 - 4:25 PM"),
        new GeneratedCommentTemplate("Jake", "@jake_m", "maple ave right after school? pretty sure I saw your bus stop", "Day 2 - 4:27 PM"),
        new GeneratedCommentTemplate("Kayla", "@kayla.b", "why does this have like 80 likes already lol", "Day 2 - 4:29 PM"),
        new GeneratedCommentTemplate("Liam", "@liam_j", "everyone in sophomore hallway is scrolling through this thread right now", "Day 2 - 4:31 PM"),
        new GeneratedCommentTemplate("Rachel", "@rachel_t", "cute pic! be careful putting your street name in captions though", "Day 2 - 4:33 PM"),
        new GeneratedCommentTemplate("Derek", "@derek.v", "yo another Rainfall High account popping up on discover", "Day 2 - 4:35 PM"),
        new GeneratedCommentTemplate("Sienna", "@sienna_r", "Jamie boosted this hard lol, half my class liked it", "Day 2 - 4:37 PM"),
        new GeneratedCommentTemplate("Mason", "@mason_h", "pretty sure we pass each other by the side gate sometimes", "Day 2 - 4:40 PM"),
        new GeneratedCommentTemplate("Zoe", "@zoe.lin", "looking good!! ignore the weirdos in the comments", "Day 2 - 4:42 PM"),
        new GeneratedCommentTemplate("Cody", "@cody.lane", "rainfall sophomore? think my cousin goes there too", "Day 2 - 4:45 PM"),
        new GeneratedCommentTemplate("Brianna", "@bri.g", "did not expect my whole fyp to be Rainfall selfies today", "Day 2 - 4:48 PM"),
        new GeneratedCommentTemplate("Evan", "@evan_k", "everyone from lunch period is tagging people under this", "Day 2 - 4:50 PM"),
        new GeneratedCommentTemplate("Haley", "@haley.c", "you look great, love the outfit", "Day 2 - 4:53 PM"),
        new GeneratedCommentTemplate("Nate", "@nate_04", "hey saw this on explore, add me back?", "Day 2 - 4:56 PM"),
        new GeneratedCommentTemplate("Lauren", "@lauren_w", "wait Emma and Sophie are actually being so mean for no reason", "Day 2 - 4:59 PM"),
        new GeneratedCommentTemplate("Kieran", "@kieran.p", "maple ave has the best coffee shop near the corner", "Day 2 - 5:02 PM"),
        new GeneratedCommentTemplate("Olivia", "@olivia.s", "algorithm really pushed this one out fast", "Day 2 - 5:05 PM"),
        new GeneratedCommentTemplate("Chase", "@chase_b", "rainfall high represent lol", "Day 2 - 5:09 PM"),
        new GeneratedCommentTemplate("Megan", "@megan_d", "why are random accounts from outside school commenting here", "Day 2 - 5:12 PM"),
        new GeneratedCommentTemplate("Jordan", "@jordan_f", "saw the repost, cool pic", "Day 2 - 5:16 PM"),
        new GeneratedCommentTemplate("Paige", "@paige_n", "seriously though maybe hide the location tag just in case", "Day 2 - 5:19 PM"),
        new GeneratedCommentTemplate("Lucas", "@lucas_v", "thread is blowing up faster than morning announcements", "Day 2 - 5:22 PM"),
        new GeneratedCommentTemplate("Bella", "@bella_t", "sending love, people at school love drama too much", "Day 2 - 5:26 PM"),
        new GeneratedCommentTemplate("Ryan", "@ryan.m", "dropped a follow from the discover tab!", "Day 2 - 5:30 PM")
    };

    private static readonly GeneratedCommentTemplate[] Day2EscalationCommentPool =
    {
        new GeneratedCommentTemplate("Ashley", "@ashley_m", "wait why is everyone arguing in these comments now", "Day 2 - 7:48 PM"),
        new GeneratedCommentTemplate("Marcus", "@marcus.b", "came back and the comment section doubled in five minutes", "Day 2 - 7:50 PM"),
        new GeneratedCommentTemplate("Chloe", "@chloe_r", "Emma literally camps on people's posts just to start stuff", "Day 2 - 7:51 PM"),
        new GeneratedCommentTemplate("Ethan", "@ethan.w", "half of sophomore year is refreshing this thread rn", "Day 2 - 7:53 PM"),
        new GeneratedCommentTemplate("Tessa", "@tessa_m", "nah clapping back only feeds Emma and Sophie's group chat", "Day 2 - 7:55 PM"),
        new GeneratedCommentTemplate("Gabe", "@gabe_r", "someone screenshotted this already for tomorrow morning", "Day 2 - 7:57 PM"),
        new GeneratedCommentTemplate("Nadia", "@nadia_k", "people are doing way too much over one Connect post", "Day 2 - 7:59 PM"),
        new GeneratedCommentTemplate("Victor", "@vic_tor", "forty comments on a tuesday night is crazy", "Day 2 - 8:01 PM"),
        new GeneratedCommentTemplate("Brooke", "@brooke.l", "Sophie's replies are getting screenshotted everywhere", "Day 2 - 8:03 PM"),
        new GeneratedCommentTemplate("Devon", "@devon_j", "everyone knows this thread is going to be school gossip tomorrow", "Day 2 - 8:05 PM"),
        new GeneratedCommentTemplate("Hannah", "@hannah_k", "please just turn off comments or block them, not worth the stress", "Day 2 - 8:08 PM"),
        new GeneratedCommentTemplate("Cole", "@cole.t", "why did my explore feed push a whole school argument to me", "Day 2 - 8:10 PM"),
        new GeneratedCommentTemplate("Ruby", "@ruby.p", "people love stirring drama behind a screen", "Day 2 - 8:12 PM"),
        new GeneratedCommentTemplate("Zack", "@zack_h", "still reading all these replies lol wild night on Connect", "Day 2 - 8:15 PM"),
        new GeneratedCommentTemplate("Kara", "@kara_s", "honestly Emma looks way worse coming into someone's comments like that", "Day 2 - 8:18 PM"),
        new GeneratedCommentTemplate("Leo", "@leoturns", "everyone chill out, it is literally just a post", "Day 2 - 8:20 PM"),
        new GeneratedCommentTemplate("Mila", "@mila_g", "don't let them bait you into a comment war", "Day 2 - 8:23 PM"),
        new GeneratedCommentTemplate("Sean", "@sean.d", "who else got sent a link to this thread?", "Day 2 - 8:26 PM"),
        new GeneratedCommentTemplate("Amber", "@amber_v", "seriously block Emma, she does this every week", "Day 2 - 8:29 PM"),
        new GeneratedCommentTemplate("Theo", "@theo_w", "Connect notifications must be blowing up nonstop right now", "Day 2 - 8:32 PM"),
        new GeneratedCommentTemplate("Lydia", "@lydia_r", "keeping the post up with public replies just brings more randoms here", "Day 2 - 8:35 PM"),
        new GeneratedCommentTemplate("Caleb", "@caleb_n", "this is peak high school Connect drama", "Day 2 - 8:38 PM"),
        new GeneratedCommentTemplate("Iris", "@iris_y", "hope tomorrow at school isn't awkward after all this", "Day 2 - 8:41 PM"),
        new GeneratedCommentTemplate("Jaden", "@jaden_c", "forty plus comments is absurd for one evening", "Day 2 - 8:44 PM"),
        new GeneratedCommentTemplate("Tara", "@tara.p", "just mute the thread and step away from your phone tonight", "Day 2 - 8:47 PM")
    };

    private static readonly GeneratedCommentTemplate[] Day3CandyCommentPool =
    {
        new GeneratedCommentTemplate("Mia", "@mia.chen", "wait are those the sour strawberry ones? bring some to third period!", "Day 3 - 8:18 AM"),
        new GeneratedCommentTemplate("Leo", "@leoturns", "that stash is not surviving past lunch break lol", "Day 3 - 8:24 AM"),
        new GeneratedCommentTemplate("Chloe", "@chloe_r", "elite morning snack choice honestly", "Day 3 - 8:31 AM"),
        new GeneratedCommentTemplate("Ethan", "@ethan.w", "if Mr. Henderson spots that bag in class it's gone", "Day 3 - 8:37 AM"),
        new GeneratedCommentTemplate("Liam", "@liam_j", "trading half my lunch chips for two of those", "Day 3 - 8:42 AM"),
        new GeneratedCommentTemplate("Nora", "@nora.notes", "best way to wake up before first bell", "Day 3 - 8:49 AM")
    };

    private static readonly GeneratedCommentTemplate[] GeneralFallbackCommentPool =
    {
        new GeneratedCommentTemplate("Alex", "@alex_reads", "nice post, glad to see this on my feed!", "Today - 10:15 AM"),
        new GeneratedCommentTemplate("Maya", "@maya.reads", "love this update, hope your day is going well", "Today - 10:28 AM"),
        new GeneratedCommentTemplate("Leo", "@leoturns", "good vibes from this one", "Today - 10:41 AM"),
        new GeneratedCommentTemplate("Chloe", "@chloe_r", "super cool shot!", "Today - 11:03 AM"),
        new GeneratedCommentTemplate("Nora", "@nora.notes", "keeping an eye on your posts, always fun to see", "Today - 11:19 AM"),
        new GeneratedCommentTemplate("Sam", "@sam_pages", "couldn't agree more with this", "Today - 11:44 AM"),
        new GeneratedCommentTemplate("Hannah", "@hannah_k", "seriously needed something positive on my timeline today", "Today - 12:08 PM"),
        new GeneratedCommentTemplate("Toby", "@toby.reads", "thanks for sharing this!", "Today - 12:30 PM"),
        new GeneratedCommentTemplate("Ruby", "@ruby.p", "such a great detail here", "Today - 12:52 PM"),
        new GeneratedCommentTemplate("Owen", "@owen.m", "solid post as always", "Today - 1:14 PM"),
        new GeneratedCommentTemplate("Zoe", "@zoe.lin", "this deserves way more likes", "Today - 1:36 PM"),
        new GeneratedCommentTemplate("Grace", "@grace_k", "showing love on the timeline!", "Today - 2:05 PM")
    };

    public static void EnsureAllPostsCommentsMatchCount()
    {
        for (int i = 0; i < s_posts.Count; i++)
        {
            EnsurePostCommentsMatchCount(s_posts[i]);
        }
    }

    public static void EnsurePostCommentsMatchCount(ConnectPostData post)
    {
        if (post == null || post.isDeleted)
        {
            return;
        }

        if (post.comments == null)
        {
            post.comments = new List<ConnectCommentData>();
        }

        if (post.comments.Count == 0 && post.commentsCount > 0 && !string.IsNullOrWhiteSpace(post.topCommentPreview))
        {
            int colon = post.topCommentPreview.IndexOf(':');
            string author = colon > 0 ? post.topCommentPreview.Substring(0, colon).Trim() : "User";
            string text = colon > 0 && colon + 1 < post.topCommentPreview.Length
                ? post.topCommentPreview.Substring(colon + 1).Trim()
                : post.topCommentPreview.Trim();
            post.comments.Add(new ConnectCommentData
            {
                commentId = $"{post.postId}_top_seed",
                authorName = author,
                authorHandle = FormatHandle(author),
                text = text,
                timestampLabel = post.timestampLabel ?? string.Empty
            });
        }

        if (post.commentsCount < post.comments.Count)
        {
            post.commentsCount = post.comments.Count;
            return;
        }

        if (post.comments.Count == post.commentsCount)
        {
            return;
        }

        HashSet<string> existingIds = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> existingTexts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < post.comments.Count; i++)
        {
            ConnectCommentData c = post.comments[i];
            if (c == null) continue;
            if (!string.IsNullOrEmpty(c.commentId)) existingIds.Add(c.commentId);
            if (!string.IsNullOrWhiteSpace(c.text)) existingTexts.Add(c.text.Trim());
        }

        List<GeneratedCommentTemplate> candidates = BuildContextualCommentCandidates(post);
        int poolIndex = 0;
        int synthSeq = 0;

        while (post.comments.Count < post.commentsCount && poolIndex < candidates.Count)
        {
            GeneratedCommentTemplate tpl = candidates[poolIndex++];
            string candidateId = $"auto_{post.postId}_{poolIndex}";
            if (existingIds.Contains(candidateId) || existingTexts.Contains(tpl.text.Trim()))
            {
                continue;
            }

            existingIds.Add(candidateId);
            existingTexts.Add(tpl.text.Trim());
            post.comments.Add(new ConnectCommentData
            {
                commentId = candidateId,
                authorName = tpl.authorName,
                authorHandle = tpl.authorHandle,
                text = tpl.text,
                timestampLabel = tpl.timestampLabel
            });
        }

        while (post.comments.Count < post.commentsCount)
        {
            synthSeq++;
            GeneratedCommentTemplate fallback = GeneralFallbackCommentPool[(synthSeq - 1) % GeneralFallbackCommentPool.Length];
            string candidateId = $"auto_{post.postId}_extra_{synthSeq}";
            if (existingIds.Contains(candidateId))
            {
                continue;
            }
            existingIds.Add(candidateId);
            post.comments.Add(new ConnectCommentData
            {
                commentId = candidateId,
                authorName = fallback.authorName,
                authorHandle = fallback.authorHandle,
                text = fallback.text,
                timestampLabel = fallback.timestampLabel
            });
        }
    }

    private static List<GeneratedCommentTemplate> BuildContextualCommentCandidates(ConnectPostData post)
    {
        List<GeneratedCommentTemplate> list = new List<GeneratedCommentTemplate>();
        if (post == null)
        {
            list.AddRange(GeneralFallbackCommentPool);
            return list;
        }

        if (string.Equals(post.postId, "d1_first_post", StringComparison.Ordinal))
        {
            list.AddRange(Day1BookCommentPool);
        }
        else if (string.Equals(post.postId, "d2_choice4_post", StringComparison.Ordinal))
        {
            if (string.Equals(post.imageKey, "LostCause.png", StringComparison.OrdinalIgnoreCase))
            {
                list.AddRange(Day2SafeBookCommentPool);
                list.AddRange(Day2EscalationCommentPool);
                list.AddRange(Day2NeutralSelfieCommentPool);
            }
            else if (string.Equals(post.imageKey, "luna_flirt_selfie", StringComparison.OrdinalIgnoreCase))
            {
                list.AddRange(Day2RiskyViralCommentPool);
                list.AddRange(Day2EscalationCommentPool);
            }
            else
            {
                list.AddRange(Day2NeutralSelfieCommentPool);
                list.AddRange(Day2EscalationCommentPool);
                list.AddRange(Day2RiskyViralCommentPool);
            }
        }
        else if (string.Equals(post.postId, "d3_midweek_post", StringComparison.Ordinal))
        {
            list.AddRange(Day3CandyCommentPool);
        }

        list.AddRange(GeneralFallbackCommentPool);
        return list;
    }

}
