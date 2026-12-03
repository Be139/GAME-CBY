using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class Hearth17F04FinaleController : MonoBehaviour
{
    public enum FinaleStage
    {
        Inactive,
        HomeTerminal,
        LivingRoom,
        Photo,
        DaughterRoom,
        Dialogue,
        FinalChoice,
        ApproachUnit,
        Shutdown,
        Epilogue,
        Complete
    }

    public enum TrustPreviewOverride
    {
        UseRuntimeTrust,
        ForceHigh,
        ForceLow
    }

    [Header("Progress")]
    [SerializeField] private HearthHouseholdProgressState householdProgress;
    [Tooltip("Builds open 17F04 only after 17F01-17F03 are complete; a blocked attempt shows the locked prompt on the home terminal.")]
    [SerializeField] private bool requirePreviousHouseholds = true;
    [Tooltip("Editor only: lets 17F04 be entered directly for testing (trust 0 then uses the preview branch). Builds always apply the order.")]
    [SerializeField] private bool allowDirectEntryInEditor = true;
    [SerializeField] private string previousHouseholdsLockedPrompt = "FINISH 17F01-17F03 FIRST";
    [SerializeField, Min(0.5f)] private float lockedPromptSeconds = 2.5f;
    [SerializeField] private TrustStateController trustState;
    [SerializeField] private TrustPreviewOverride trustPreviewOverride;

    [Header("Human Player")]
    [SerializeField] private Transform humanRoot;
    [SerializeField] private Camera humanCamera;
    [SerializeField] private FirstPersonMovement humanMovement;
    [SerializeField] private FirstPersonLook humanLook;
    [SerializeField] private PlayerInteraction humanInteraction;
    [SerializeField] private Rigidbody humanRigidbody;
    [SerializeField] private HearthPlayerControlLock playerControlLock;

    [Header("Anchors")]
    [SerializeField] private Transform livingRoomAnchor;
    [SerializeField] private Transform livingRoomCameraAnchor;
    [SerializeField] private Transform daughterRoomAnchor;
    [SerializeField] private Transform daughterRoomCameraAnchor;
    [SerializeField] private Transform corridorReturnAnchor;
    [SerializeField] private Transform corridorReturnCameraAnchor;

    [Header("Home Terminal Handoff")]
    [SerializeField] private HearthTvTerminalController homeTerminal;

    [Header("World Interactions")]
    [SerializeField] private HearthPhotoFrameInteractable photoFrame;
    [SerializeField] private Hearth17F04RoomDoorInteractable daughterRoomDoor;
    [SerializeField] private Hearth17F04HomeUnitInteractable homeUnit;
    [SerializeField] private Hearth17F04CatGuideController catGuide;

    [Header("HUD And Dialogue")]
    [SerializeField] private HearthFirstPersonHudController firstPersonHud;
    [SerializeField] private HearthFirstPersonHudInput firstPersonHudInput;
    [SerializeField] private MinLoopSubtitlePlayer sceneSubtitlePlayer;
    [SerializeField] private MinLoopSubtitlePlayer epilogueSubtitlePlayer;
    [SerializeField] private CanvasGroup blackoutCanvasGroup;
    [SerializeField] private Image blackoutImage;
    [SerializeField] private float fadeOutSeconds = 0.5f;
    [SerializeField] private float blackHoldSeconds = 0.1f;
    [SerializeField] private float fadeInSeconds = 0.5f;
    [SerializeField] private bool useUnscaledTime = true;
    [Tooltip("End screen shown on black after the epilogue (play again / quit). Empty = the old return to the 17F corridor.")]
    [SerializeField] private HearthEndCardController endCard;

    [Header("Sequences")]
    [SerializeField] private HearthDialogueSequence homeGreetingHighTrust;
    [SerializeField] private HearthDialogueSequence homeGreetingLowTrust;
    [SerializeField] private HearthDialogueSequence christmasPhotoSequence;
    [SerializeField] private HearthDialogueSequence secondPhotoSequence;
    [SerializeField] private HearthDialogueSequence photoCompletionSequence;
    [SerializeField] private HearthDialogueSequence hearingDaughterRoomSequence;
    [SerializeField] private HearthDialogueSequence daughterRoomHighTrustSequence;
    [SerializeField] private HearthDialogueSequence daughterRoomLowTrustSequence;
    [SerializeField] private HearthDialogueSequence finalChoiceAdvisorySequence;
    [SerializeField] private HearthDialogueSequence answerSelfSequence;
    [SerializeField] private HearthDialogueSequence companionAnswerSequence;
    [SerializeField] private HearthDialogueSequence companionAnswerPositiveRatingSequence;
    [SerializeField] private HearthDialogueSequence companionAnswerNegativeRatingSequence;
    [SerializeField] private HearthDialogueSequence shutdownHighTrustSequence;
    [SerializeField] private HearthDialogueSequence shutdownLowTrustSequence;
    [SerializeField] private HearthDialogueSequence epilogueHighRetain;
    [SerializeField] private HearthDialogueSequence epilogueHighShutdown;
    [SerializeField] private HearthDialogueSequence epilogueLowRetain;
    [SerializeField] private HearthDialogueSequence epilogueLowShutdown;

    [Header("Shutdown Challenge")]
    [SerializeField] private HearthShutdownChallenge shutdownChallenge;

    [Header("Events")]
    [SerializeField] private UnityEvent onFinaleCompleted = new UnityEvent();

    [Header("Story SFX")]
    [SerializeField] private HearthSfxCuePlayer sfxCuePlayer;
    [SerializeField] private string homeRoomToneCueId = "Home.RoomTone";
    [SerializeField] private string daughterRoomToneCueId = "DaughterRoom.RoomTone";
    [SerializeField] private string photoMemoryCueId = "Photo.Memory";
    [SerializeField] private string unitPowerOffCueId = "Unit.PowerOff";

    [Header("Runtime State")]
    [SerializeField] private FinaleStage currentStage = FinaleStage.Inactive;

    private Coroutine flowRoutine;
    private Coroutine lockedPromptRoutine;
    private Coroutine homeGreetingRoutine;
    private Coroutine photoDialogueRoutine;
    private bool photoUnlocked;
    private bool homeGreetingComplete;
    private bool daughterRoomUnlocked;
    private bool secondPhotoReviewed;
    private bool choiceSubmitted;
    private bool selectedAnswerSelf;
    private bool currentHighTrust;
    private bool savedHudRouting;
    private bool hasSavedHudRouting;
    private bool hasSavedFinalChoiceInputProfile;
    private HearthFinalChoiceInputProfile savedFinalChoiceInputProfile;
    private bool hasSavedCorridorPose;
    private Vector3 savedCorridorPosition;
    private Quaternion savedCorridorRotation;
    private Vector3 savedCorridorCameraPosition;
    private Quaternion savedCorridorCameraRotation;
    private Transform cachedHumanCameraParent;
    private Vector3 cachedHumanCameraLocalPosition;
    private bool hasCachedHumanCameraPivot;

    public FinaleStage CurrentStage
    {
        get { return currentStage; }
    }

    public HearthPlayerControlLock PlayerControlLock
    {
        get { return playerControlLock; }
    }

    public bool CanInspectPhoto
    {
        get { return currentStage == FinaleStage.LivingRoom && photoUnlocked; }
    }

    public bool CanEnterDaughterRoom
    {
        get { return currentStage == FinaleStage.LivingRoom && daughterRoomUnlocked && flowRoutine == null; }
    }

    public bool CanBeginUnitShutdown
    {
        get { return currentStage == FinaleStage.ApproachUnit && selectedAnswerSelf && flowRoutine == null; }
    }

    public UnityEvent OnFinaleCompleted
    {
        get { return onFinaleCompleted; }
    }

    private void Awake()
    {
        ResolveReferences();
        SetBlackoutAlpha(0f);
        SetHomeUnitAvailable(false);
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
        if (Application.isPlaying && currentStage != FinaleStage.Inactive)
        {
            ResetForPreview();
        }
        if (playerControlLock != null)
        {
            playerControlLock.ReleaseOwner(this);
        }
        RestoreFinalChoiceInputProfile();
    }

    private void OnValidate()
    {
        fadeOutSeconds = Mathf.Max(0f, fadeOutSeconds);
        blackHoldSeconds = Mathf.Max(0f, blackHoldSeconds);
        fadeInSeconds = Mathf.Max(0f, fadeInSeconds);
    }

    public void BeginFromHomeTerminal()
    {
        if (!isActiveAndEnabled) return;
        if (flowRoutine != null || (currentStage != FinaleStage.Inactive && currentStage != FinaleStage.Complete))
        {
            if (homeTerminal != null)
            {
                homeTerminal.SetPrimaryActionInputEnabled(true);
                homeTerminal.ClearRuntimePrompt();
                homeTerminal.CancelCustomActionHandoff();
            }
            return;
        }

        ResolveReferences();
        if (IsBlockedByPreviousHouseholds())
        {
            Debug.Log("[Hearth17F04FinaleController] 17F01-17F03 are not all complete yet, so 17F04 entry is blocked.", this);
            if (homeTerminal != null)
            {
                homeTerminal.SetPrimaryActionInputEnabled(true);
                homeTerminal.CancelCustomActionHandoff();
                if (lockedPromptRoutine != null) StopCoroutine(lockedPromptRoutine);
                lockedPromptRoutine = StartCoroutine(ShowLockedPromptRoutine());
            }
            return;
        }

        SaveCorridorPose();
        if (homeTerminal != null)
        {
            homeTerminal.SetPrimaryActionInputEnabled(false);
            homeTerminal.SetRuntimePrompt("PLEASE WAIT");
        }
        StopAllStorySfx();
        currentHighTrust = EvaluateHighTrust();
        currentStage = FinaleStage.HomeTerminal;
        SetCurrentTask(HearthCurrentTaskId.ReviewLilyMessage);
        StopParallelNarrativeCoroutines();
        choiceSubmitted = false;
        selectedAnswerSelf = false;
        photoUnlocked = false;
        homeGreetingComplete = false;
        daughterRoomUnlocked = false;
        SetHomeUnitAvailable(false);
        StartFlow(EnterHomeRoutine());
    }

    private bool IsBlockedByPreviousHouseholds()
    {
        if (!requirePreviousHouseholds)
        {
            return false;
        }

        if (Application.isEditor && allowDirectEntryInEditor)
        {
            return false;
        }

        return householdProgress == null || !householdProgress.AreFirstThreeCompleted;
    }

    private IEnumerator ShowLockedPromptRoutine()
    {
        // The V2 home terminal shows it in the status slot (top right); the keyboard footer used by older terminal
        // layouts gets it too, and is hidden on V2 terminals.
        homeTerminal.SetRuntimePrompt(previousHouseholdsLockedPrompt);
        homeTerminal.SetStatusMessage(previousHouseholdsLockedPrompt);
        yield return HearthGameClock.WaitRealtime(lockedPromptSeconds);
        if (homeTerminal != null)
        {
            homeTerminal.SetStatusMessage(string.Empty);
            if (currentStage == FinaleStage.Inactive || currentStage == FinaleStage.Complete)
            {
                homeTerminal.ClearRuntimePrompt();
            }
        }

        lockedPromptRoutine = null;
    }

    public void BeginPhotoInspection()
    {
        if (currentStage != FinaleStage.LivingRoom || !photoUnlocked || photoDialogueRoutine != null)
        {
            return;
        }

        photoUnlocked = false;
        currentStage = FinaleStage.Photo;
        PlayStorySfx(photoMemoryCueId);
        secondPhotoReviewed = false;
        photoDialogueRoutine = StartCoroutine(PhotoSequenceAfterGreetingRoutine(0));
    }

    public void RequestPhotoPage(int pageIndex)
    {
        if (currentStage != FinaleStage.Photo || photoDialogueRoutine != null || photoFrame == null)
        {
            return;
        }

        if (pageIndex == 1 && photoFrame.HasSecondPhoto && !secondPhotoReviewed)
        {
            photoDialogueRoutine = StartCoroutine(PhotoSequenceAfterGreetingRoutine(1));
        }
    }

    public void AbortPhotoInspection(HearthPhotoFrameInteractable source)
    {
        if (source != photoFrame || currentStage != FinaleStage.Photo)
        {
            return;
        }

        if (photoDialogueRoutine != null)
        {
            StopCoroutine(photoDialogueRoutine);
            photoDialogueRoutine = null;
            if (sceneSubtitlePlayer != null) sceneSubtitlePlayer.Hide();
        }
        currentStage = FinaleStage.LivingRoom;
        photoUnlocked = true;
        secondPhotoReviewed = false;
    }

    public void CompletePhotoInspection()
    {
        if (currentStage != FinaleStage.Photo || photoDialogueRoutine != null || flowRoutine != null)
        {
            return;
        }

        currentStage = FinaleStage.LivingRoom;
        SetHumanControls(true, true, true);
        StartFlow(UnlockDaughterRoomRoutine());
    }

    public void EnterDaughterRoom()
    {
        if (!CanEnterDaughterRoom)
        {
            return;
        }

        daughterRoomUnlocked = false;
        currentStage = FinaleStage.DaughterRoom;
        StartFlow(EnterDaughterRoomRoutine());
    }

    public void ChooseAnswerSelf()
    {
        if (currentStage != FinaleStage.FinalChoice || choiceSubmitted)
        {
            return;
        }

        choiceSubmitted = true;
        selectedAnswerSelf = true;
        RestoreFinalChoiceInputProfile();
        if (firstPersonHud != null)
        {
            firstPersonHud.HideOverlay();
        }

        StartFlow(AnswerSelfRoutine());
    }

    public void ChooseCompanionAnswer()
    {
        if (currentStage != FinaleStage.FinalChoice || choiceSubmitted)
        {
            return;
        }

        choiceSubmitted = true;
        selectedAnswerSelf = false;
        RestoreFinalChoiceInputProfile();
        if (firstPersonHud != null)
        {
            firstPersonHud.HideOverlay();
        }

        StartFlow(CompanionAnswerRoutine());
    }

    public void BeginUnitShutdown()
    {
        if (!CanBeginUnitShutdown)
        {
            return;
        }

        currentStage = FinaleStage.Shutdown;
        SetCurrentTask(HearthCurrentTaskId.ConfirmShutdown);
        SetHomeUnitAvailable(false);
        SetHumanControls(false, false, false);
        if (shutdownChallenge != null)
        {
            shutdownChallenge.BeginChallenge(currentHighTrust);
        }
        else
        {
            Debug.LogWarning("[Hearth17F04FinaleController] Shutdown challenge is missing; continuing to the shutdown scene.", this);
            HandleShutdownChallengeCompleted();
        }
    }

    public void CompleteFinale()
    {
        if (!isActiveAndEnabled) return;
        if (currentStage == FinaleStage.Epilogue || currentStage == FinaleStage.Complete)
        {
            return;
        }

        StartFlow(EpilogueRoutine());
    }

    public void ResetForPreview()
    {
        if (shutdownChallenge != null) shutdownChallenge.AbortChallenge();
        if (photoFrame != null) photoFrame.AbortView();
        if (flowRoutine != null)
        {
            StopCoroutine(flowRoutine);
            flowRoutine = null;
        }

        StopParallelNarrativeCoroutines();

        if (sceneSubtitlePlayer != null) sceneSubtitlePlayer.Hide();
        if (epilogueSubtitlePlayer != null) epilogueSubtitlePlayer.Hide();
        if (firstPersonHud != null)
        {
            RestoreHudRouting();
            firstPersonHud.HideOverlay();
        }
        RestoreFinalChoiceInputProfile();
        if (catGuide != null) catGuide.ResetSequence();
        if (homeTerminal != null)
        {
            homeTerminal.CancelCustomActionHandoff();
            homeTerminal.SetPrimaryActionInputEnabled(true);
            homeTerminal.ClearRuntimePrompt();
        }
        StopAllStorySfx();

        currentStage = FinaleStage.Inactive;
        photoUnlocked = false;
        daughterRoomUnlocked = false;
        choiceSubmitted = false;
        selectedAnswerSelf = false;
        secondPhotoReviewed = false;
        SetHomeUnitAvailable(false);
        SetBlackoutAlpha(0f);
        SetHumanControls(true, true, true);
    }

    private IEnumerator EnterHomeRoutine()
    {
        SetHumanControls(false, false, false);

        // The guardian-confirmation exchange belongs to the home terminal view.
        // Keep the deferred terminal handoff active until the dialogue has finished
        // and the screen is fully black, then move the real player into the home.
        yield return HomeGreetingRoutine();
        yield return FadeTo(1f, fadeOutSeconds);

        if (homeTerminal != null)
        {
            homeTerminal.ClearRuntimePrompt();
            homeTerminal.CompleteCustomActionHandoff();
            SetHumanControls(false, false, false);
        }

        yield return Wait(blackHoldSeconds);
        TeleportHuman(livingRoomAnchor, livingRoomCameraAnchor);
        StartStorySfxLoop(homeRoomToneCueId);
        yield return FadeTo(0f, fadeInSeconds);

        currentStage = FinaleStage.LivingRoom;
        SetHumanControls(true, true, true);
        photoUnlocked = true;
        SetCurrentTask(HearthCurrentTaskId.InspectPhotoArchive);
        flowRoutine = null;
        if (catGuide != null)
        {
            catGuide.BeginSequence();
        }
    }

    private IEnumerator HomeGreetingRoutine()
    {
        yield return PlayTerminalNarration(
            currentHighTrust ? homeGreetingHighTrust : homeGreetingLowTrust,
            homeTerminal != null ? homeTerminal.ResolveDialogueSurface() : null,
            homeTerminal != null ? homeTerminal.ResolveMessageSurface() : null);
        homeGreetingComplete = true;
        homeGreetingRoutine = null;
    }

    private IEnumerator PhotoSequenceAfterGreetingRoutine(int pageIndex)
    {
        while (!homeGreetingComplete)
        {
            yield return null;
        }

        if (pageIndex == 1)
        {
            yield return PlayTerminalNarration(
                secondPhotoSequence,
                photoFrame != null ? photoFrame.ResolveDialogueSurface() : null);
            secondPhotoReviewed = true;
        }
        else
        {
            yield return PlayTerminalNarration(
                christmasPhotoSequence,
                photoFrame != null ? photoFrame.ResolveDialogueSurface() : null);
        }

        if (photoFrame != null)
        {
            if (photoFrame.HasSecondPhoto && !secondPhotoReviewed)
            {
                photoFrame.NotifyPageReadyForNavigation();
            }
            else
            {
                yield return PlayTerminalNarration(
                    photoCompletionSequence,
                    photoFrame.ResolveDialogueSurface());
                photoFrame.NotifyDialogueComplete();
            }
        }

        photoDialogueRoutine = null;
    }

    private IEnumerator UnlockDaughterRoomRoutine()
    {
        yield return PlaySceneSequence(hearingDaughterRoomSequence);
        daughterRoomUnlocked = true;
        SetCurrentTask(HearthCurrentTaskId.GoToLilyRoom);
        flowRoutine = null;
    }

    private IEnumerator EnterDaughterRoomRoutine()
    {
        SetHumanControls(false, false, false);
        yield return FadeTo(1f, fadeOutSeconds);
        StopStorySfx(homeRoomToneCueId);
        yield return Wait(blackHoldSeconds);
        TeleportHuman(daughterRoomAnchor, daughterRoomCameraAnchor);
        StartStorySfxLoop(daughterRoomToneCueId);
        yield return FadeTo(0f, fadeInSeconds);

        currentStage = FinaleStage.Dialogue;
        SetCurrentTask(HearthCurrentTaskId.TalkToLily);
        SetHumanControls(true, true, true);
        yield return PlaySceneSequence(
            currentHighTrust
                ? daughterRoomHighTrustSequence
                : daughterRoomLowTrustSequence);
        yield return PlaySceneSequence(finalChoiceAdvisorySequence);

        currentStage = FinaleStage.FinalChoice;
        SetCurrentTask(HearthCurrentTaskId.MakeFinalResponse);
        SetHumanControls(false, false, false);
        Apply17F04FinalChoiceInputProfile();
        if (firstPersonHud != null)
        {
            savedHudRouting = firstPersonHud.RouteFinalChoiceInternally;
            hasSavedHudRouting = true;
            firstPersonHud.SetRouteFinalChoiceInternally(false);
            firstPersonHud.ShowFinalChoice(false);
        }
        else
        {
            Debug.LogWarning("[Hearth17F04FinaleController] First-person HUD is missing; call ChooseAnswerSelf or ChooseCompanionAnswer from a replacement UI.", this);
        }

        flowRoutine = null;
    }

    private IEnumerator AnswerSelfRoutine()
    {
        currentStage = FinaleStage.Dialogue;
        SetHumanControls(true, true, true);
        yield return PlaySceneSequence(answerSelfSequence);
        currentStage = FinaleStage.ApproachUnit;
        SetCurrentTask(HearthCurrentTaskId.ApproachHomeUnit);
        SetHomeUnitAvailable(true);
        flowRoutine = null;
    }

    private IEnumerator CompanionAnswerRoutine()
    {
        currentStage = FinaleStage.Dialogue;
        SetHumanControls(true, true, true);
        yield return PlaySceneSequence(companionAnswerSequence);
        yield return PlaySceneSequence(currentHighTrust
            ? companionAnswerPositiveRatingSequence
            : companionAnswerNegativeRatingSequence);
        flowRoutine = null;
        CompleteFinale();
    }

    private IEnumerator ShutdownResultRoutine()
    {
        if (firstPersonHud != null)
        {
            firstPersonHud.HideOverlay();
        }
        RestoreFinalChoiceInputProfile();

        yield return PlaySceneSequence(
            currentHighTrust
                ? shutdownHighTrustSequence
                : shutdownLowTrustSequence);
        flowRoutine = null;
        CompleteFinale();
    }

    private IEnumerator EpilogueRoutine()
    {
        currentStage = FinaleStage.Epilogue;
        SetCurrentTask(HearthCurrentTaskId.None);
        SetHomeUnitAvailable(false);
        SetHumanControls(false, false, false);
        if (firstPersonHud != null)
        {
            firstPersonHud.HideOverlay();
        }

        StopStorySfx(daughterRoomToneCueId);
        yield return FadeTo(1f, fadeOutSeconds);
        HearthDialogueSequence epilogue = GetEpilogueSequence();
        if (epilogueSubtitlePlayer != null && epilogue != null)
        {
            yield return epilogueSubtitlePlayer.PlaySequenceAsset(
                epilogue,
                HearthSubtitleContext.Human,
                HearthSubtitlePresentationMode.CenteredEpilogue,
                AdvancePolicy.AudioComplete);
        }

        yield return Wait(blackHoldSeconds);

        if (endCard != null)
        {
            // The demo ends here: stay on black and hand over to the end card (play again / quit).
            currentStage = FinaleStage.Complete;
            if (householdProgress != null)
            {
                householdProgress.MarkHouseholdCompleted("17F04");
            }

            onFinaleCompleted.Invoke();
            flowRoutine = null;
            endCard.Show();
            yield break;
        }

        RestoreCorridorPose();
        yield return FadeTo(0f, fadeInSeconds);

        if (firstPersonHud != null)
        {
            RestoreHudRouting();
            firstPersonHud.HideOverlay();
        }

        SetHumanControls(true, true, true);
        currentStage = FinaleStage.Complete;
        if (householdProgress != null)
        {
            householdProgress.MarkHouseholdCompleted("17F04");
        }

        onFinaleCompleted.Invoke();
        flowRoutine = null;
    }

    private void HandleFinalChoiceA()
    {
        ChooseAnswerSelf();
    }

    private void HandleFinalChoiceB()
    {
        ChooseCompanionAnswer();
    }

    private void HandleShutdownChallengeCompleted()
    {
        if (currentStage != FinaleStage.Shutdown || flowRoutine != null)
        {
            return;
        }

        PlayStorySfx(unitPowerOffCueId);
        StartFlow(ShutdownResultRoutine());
    }

    public void SetSfxCuePlayer(HearthSfxCuePlayer player)
    {
        sfxCuePlayer = player;
    }

    private void PlayStorySfx(string cueId)
    {
        HearthStoryCueService.Play(sfxCuePlayer, cueId);
    }

    private void StartStorySfxLoop(string cueId)
    {
        HearthStoryCueService.StartLoop(sfxCuePlayer, cueId);
    }

    private void StopStorySfx(string cueId)
    {
        HearthStoryCueService.Stop(sfxCuePlayer, cueId);
    }

    private void StopAllStorySfx()
    {
        HearthStoryCueService.StopAll(sfxCuePlayer);
    }

    private void HandleShutdownChallengeCancelled()
    {
        if (currentStage != FinaleStage.Shutdown)
        {
            return;
        }

        if (firstPersonHud != null)
        {
            firstPersonHud.HideOverlay();
        }

        currentStage = FinaleStage.ApproachUnit;
        SetCurrentTask(HearthCurrentTaskId.ApproachHomeUnit);
        SetHomeUnitAvailable(true);
        SetHumanControls(true, true, true);
    }

    private void RestoreHudRouting()
    {
        if (!hasSavedHudRouting) return;
        if (firstPersonHud != null) firstPersonHud.SetRouteFinalChoiceInternally(savedHudRouting);
        hasSavedHudRouting = false;
    }

    private void SubscribeEvents()
    {
        if (firstPersonHud != null)
        {
            firstPersonHud.OnFinalChoiceA.RemoveListener(HandleFinalChoiceA);
            firstPersonHud.OnFinalChoiceB.RemoveListener(HandleFinalChoiceB);
            firstPersonHud.OnFinalChoiceA.AddListener(HandleFinalChoiceA);
            firstPersonHud.OnFinalChoiceB.AddListener(HandleFinalChoiceB);
        }

        if (shutdownChallenge != null)
        {
            shutdownChallenge.Completed.RemoveListener(HandleShutdownChallengeCompleted);
            shutdownChallenge.Cancelled.RemoveListener(HandleShutdownChallengeCancelled);
            shutdownChallenge.Completed.AddListener(HandleShutdownChallengeCompleted);
            shutdownChallenge.Cancelled.AddListener(HandleShutdownChallengeCancelled);
        }
    }

    private void UnsubscribeEvents()
    {
        if (firstPersonHud != null)
        {
            firstPersonHud.OnFinalChoiceA.RemoveListener(HandleFinalChoiceA);
            firstPersonHud.OnFinalChoiceB.RemoveListener(HandleFinalChoiceB);
        }

        if (shutdownChallenge != null)
        {
            shutdownChallenge.Completed.RemoveListener(HandleShutdownChallengeCompleted);
            shutdownChallenge.Cancelled.RemoveListener(HandleShutdownChallengeCancelled);
        }
    }

    private void ResolveReferences()
    {
        if (firstPersonHud == null) firstPersonHud = FindObjectOfType<HearthFirstPersonHudController>(true);
        if (firstPersonHudInput == null) firstPersonHudInput = FindObjectOfType<HearthFirstPersonHudInput>(true);
        if (catGuide == null) catGuide = FindObjectOfType<Hearth17F04CatGuideController>(true);
        if (trustState == null) trustState = FindObjectOfType<TrustStateController>(true);
        if (householdProgress == null) householdProgress = FindObjectOfType<HearthHouseholdProgressState>(true);
        if (playerControlLock == null) playerControlLock = FindObjectOfType<HearthPlayerControlLock>(true);
        if (homeTerminal == null)
        {
            HearthTvTerminalController[] terminals = FindObjectsOfType<HearthTvTerminalController>(true);
            for (int i = 0; i < terminals.Length; i++)
            {
                HearthTvTerminalController terminal = terminals[i];
                if (terminal != null &&
                    terminal.PrimaryAction == HearthTerminalPrimaryAction.Custom &&
                    terminal.GetReplayResidentId() == "17F04")
                {
                    homeTerminal = terminal;
                    break;
                }
            }
        }

        if (humanInteraction == null)
        {
            PlayerInteraction[] interactions = FindObjectsOfType<PlayerInteraction>(true);
            for (int i = 0; i < interactions.Length; i++)
            {
                if (interactions[i] != null && interactions[i].gameObject.name == "HumanRig")
                {
                    humanInteraction = interactions[i];
                    break;
                }
            }
        }

        if (humanInteraction != null)
        {
            if (humanRoot == null) humanRoot = humanInteraction.transform;
            if (humanCamera == null) humanCamera = humanInteraction.mainCamera;
            if (humanMovement == null) humanMovement = humanInteraction.GetComponent<FirstPersonMovement>();
            if (humanLook == null) humanLook = humanInteraction.GetComponentInChildren<FirstPersonLook>(true);
            if (humanRigidbody == null) humanRigidbody = humanInteraction.GetComponent<Rigidbody>();
        }

        CacheHumanCameraPivot();

        if (blackoutImage != null)
        {
            blackoutImage.color = Color.black;
            blackoutImage.raycastTarget = true;
        }
    }

    private void SetCurrentTask(HearthCurrentTaskId taskId)
    {
        if (firstPersonHud == null)
        {
            firstPersonHud = FindObjectOfType<HearthFirstPersonHudController>(true);
        }

        HearthCurrentTaskRouter.ApplyHuman(firstPersonHud, taskId, "17F04");
    }

    private void StartFlow(IEnumerator routine)
    {
        if (flowRoutine != null)
        {
            StopCoroutine(flowRoutine);
        }

        flowRoutine = StartCoroutine(routine);
    }

    private void StopParallelNarrativeCoroutines()
    {
        if (homeGreetingRoutine != null)
        {
            StopCoroutine(homeGreetingRoutine);
            homeGreetingRoutine = null;
        }

        if (photoDialogueRoutine != null)
        {
            StopCoroutine(photoDialogueRoutine);
            photoDialogueRoutine = null;
        }

        homeGreetingComplete = false;
    }

    private void Apply17F04FinalChoiceInputProfile()
    {
        if (firstPersonHudInput == null)
        {
            return;
        }

        if (!hasSavedFinalChoiceInputProfile)
        {
            savedFinalChoiceInputProfile = firstPersonHudInput.GetFinalChoiceInputProfile();
            hasSavedFinalChoiceInputProfile = true;
        }

        firstPersonHudInput.SetFinalChoiceInputProfile(
            new HearthFinalChoiceInputProfile(
                HearthFinalChoiceNavigationAxis.Vertical,
                false,
                false));
    }

    private void RestoreFinalChoiceInputProfile()
    {
        if (!hasSavedFinalChoiceInputProfile || firstPersonHudInput == null)
        {
            return;
        }

        firstPersonHudInput.SetFinalChoiceInputProfile(savedFinalChoiceInputProfile);
        hasSavedFinalChoiceInputProfile = false;
    }

    private IEnumerator PlaySceneSequence(HearthDialogueSequence sequence)
    {
        if (sceneSubtitlePlayer != null && sequence != null)
        {
            yield return sceneSubtitlePlayer.PlaySequenceAsset(sequence);
        }
    }

    private IEnumerator PlayTerminalNarration(
        HearthDialogueSequence sequence,
        HearthDialogueSurface surface,
        HearthDialogueSurface messageSurface = null)
    {
        if (sceneSubtitlePlayer == null || sequence == null)
        {
            yield break;
        }

        if (surface == null)
        {
            yield return sceneSubtitlePlayer.PlaySequenceAsset(sequence);
            yield break;
        }

        HearthDialoguePlaybackContext playbackContext = messageSurface != null
            ? HearthDialoguePlaybackContext.Embedded(
                surface,
                messageSurface,
                HearthSubtitleContext.Terminal)
            : HearthDialoguePlaybackContext.Embedded(
                surface,
                HearthSubtitleContext.Terminal);
        yield return sceneSubtitlePlayer.PlaySequenceAsset(
            sequence,
            playbackContext);
    }

    private IEnumerator FadeTo(float targetAlpha, float duration)
    {
        if (blackoutCanvasGroup == null)
        {
            yield break;
        }

        float start = blackoutCanvasGroup.alpha;
        blackoutCanvasGroup.blocksRaycasts = true;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += useUnscaledTime ? HearthGameClock.UnscaledDeltaTime : Time.deltaTime;
            float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
            SetBlackoutAlpha(Mathf.Lerp(start, targetAlpha, t));
            yield return null;
        }

        SetBlackoutAlpha(targetAlpha);
    }

    private IEnumerator Wait(float seconds)
    {
        if (seconds <= 0f)
        {
            yield break;
        }

        if (useUnscaledTime)
        {
            yield return HearthGameClock.WaitRealtime(seconds);
        }
        else
        {
            yield return new WaitForSeconds(seconds);
        }
    }

    private void SetBlackoutAlpha(float alpha)
    {
        if (blackoutCanvasGroup == null)
        {
            return;
        }

        blackoutCanvasGroup.alpha = Mathf.Clamp01(alpha);
        blackoutCanvasGroup.blocksRaycasts = alpha > 0.001f;
        blackoutCanvasGroup.interactable = false;
    }

    private void SetHumanControls(bool movement, bool look, bool interaction)
    {
        HearthPlayerControlMask mask = HearthPlayerControlMask.None;
        if (!movement) mask |= HearthPlayerControlMask.Movement;
        if (!look) mask |= HearthPlayerControlMask.Look;
        if (!interaction) mask |= HearthPlayerControlMask.Interaction;

        if (playerControlLock != null)
        {
            playerControlLock.SetControlMask(this, mask);
        }
        else
        {
            if (humanMovement != null) humanMovement.enabled = movement;
            if (humanLook != null) humanLook.enabled = look;
            if (humanInteraction != null)
            {
                humanInteraction.SetInteractionEnabled(interaction);
            }
        }

        if (!movement)
        {
            HearthPlayerRigService.ClearVelocity(humanRigidbody);
        }
    }

    public void CaptureCurrentHumanCameraPivot()
    {
        hasCachedHumanCameraPivot = false;
        CacheHumanCameraPivot();
    }

    private void CacheHumanCameraPivot()
    {
        if (humanCamera == null)
        {
            return;
        }

        Transform cameraTransform = humanCamera.transform;
        if (hasCachedHumanCameraPivot && cachedHumanCameraParent == cameraTransform.parent)
        {
            return;
        }

        cachedHumanCameraParent = cameraTransform.parent;
        cachedHumanCameraLocalPosition = cameraTransform.localPosition;
        hasCachedHumanCameraPivot = true;
    }

    private void TeleportHuman(Transform rootAnchor, Transform cameraAnchor)
    {
        if (humanRoot == null || rootAnchor == null)
        {
            Debug.LogWarning("[Hearth17F04FinaleController] A human destination anchor is missing.", this);
            return;
        }

        bool hasCameraPose = humanCamera != null && cameraAnchor != null;
        ApplyHumanPose(
            rootAnchor.position,
            rootAnchor.rotation,
            hasCameraPose,
            hasCameraPose ? cameraAnchor.position : Vector3.zero,
            hasCameraPose ? cameraAnchor.rotation : Quaternion.identity);
    }

    private void ApplyHumanPose(
        Vector3 rootPosition,
        Quaternion rootRotation,
        bool hasCameraPose,
        Vector3 cameraPosition,
        Quaternion cameraRotation)
    {
        CacheHumanCameraPivot();

        if (hasCameraPose)
        {
            Vector3 flatForward = Vector3.ProjectOnPlane(cameraRotation * Vector3.forward, Vector3.up);
            if (flatForward.sqrMagnitude > 0.0001f)
            {
                rootRotation = Quaternion.LookRotation(flatForward.normalized, Vector3.up);
            }
        }

        HearthPlayerRigService.ClearVelocity(humanRigidbody);

        // Set the Transform first. Rigidbody.position is not guaranteed to update child transforms
        // until the next physics step, which can otherwise create a large camera local offset.
        humanRoot.SetPositionAndRotation(rootPosition, rootRotation);

        if (humanCamera != null)
        {
            Transform cameraTransform = humanCamera.transform;
            if (hasCachedHumanCameraPivot && cameraTransform.parent == cachedHumanCameraParent)
            {
                cameraTransform.localPosition = cachedHumanCameraLocalPosition;
            }

            if (hasCameraPose)
            {
                cameraTransform.rotation = cameraRotation;

                if (hasCachedHumanCameraPivot && cameraTransform.parent == cachedHumanCameraParent)
                {
                    cameraTransform.localPosition = cachedHumanCameraLocalPosition;
                    humanRoot.position += cameraPosition - cameraTransform.position;
                }
                else
                {
                    cameraTransform.position = cameraPosition;
                }
            }
        }

        if (humanLook != null)
        {
            humanLook.ForceLookFromCurrentTransforms();
        }

        if (humanRigidbody != null)
        {
            humanRigidbody.position = humanRoot.position;
            humanRigidbody.rotation = humanRoot.rotation;
        }

        Physics.SyncTransforms();
    }

    private void SaveCorridorPose()
    {
        if (humanRoot == null)
        {
            return;
        }

        savedCorridorPosition = humanRoot.position;
        savedCorridorRotation = humanRoot.rotation;
        if (humanCamera != null)
        {
            savedCorridorCameraPosition = humanCamera.transform.position;
            savedCorridorCameraRotation = humanCamera.transform.rotation;
        }

        hasSavedCorridorPose = true;
    }

    private void RestoreCorridorPose()
    {
        if (corridorReturnAnchor != null)
        {
            TeleportHuman(corridorReturnAnchor, corridorReturnCameraAnchor);
            return;
        }

        if (!hasSavedCorridorPose || humanRoot == null)
        {
            return;
        }

        ApplyHumanPose(
            savedCorridorPosition,
            savedCorridorRotation,
            humanCamera != null,
            savedCorridorCameraPosition,
            savedCorridorCameraRotation);
    }

    private bool EvaluateHighTrust()
    {
        if (trustPreviewOverride == TrustPreviewOverride.ForceHigh) return true;
        if (trustPreviewOverride == TrustPreviewOverride.ForceLow) return false;

        int score = trustState != null
            ? trustState.CurrentTrust
            : firstPersonHud != null ? firstPersonHud.TrustScore : 0;

        if (score == 0)
        {
            Debug.LogWarning("[Hearth17F04FinaleController] Trust is 0; using the high-trust preview branch. Use Trust Preview Override to force either branch.", this);
            return true;
        }

        return score > 0;
    }

    private HearthDialogueSequence GetEpilogueSequence()
    {
        if (currentHighTrust)
        {
            return selectedAnswerSelf ? epilogueHighShutdown : epilogueHighRetain;
        }

        return selectedAnswerSelf ? epilogueLowShutdown : epilogueLowRetain;
    }

    private void SetHomeUnitAvailable(bool value)
    {
        if (homeUnit != null)
        {
            homeUnit.SetAvailable(value);
        }
    }
}
