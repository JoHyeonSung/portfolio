using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DG.Tweening;
using System.Collections;
using System;
using TMPro;
using UnityEngine.Serialization;
namespace CupBlast
{
    public enum FingerItemModeAvailability
    {
        Available,
        NoAvailableCup,
        NoEmptySlot
    }

    public class Stage : MonoBehaviour
    {
        [Header("Ball Spawner")]
        public BallSpawner ballSpawner;
        public Conveyor conveyor;

        [Space, Header("Direction Property")]
        public GameDirectionProperty directionProperty;
        [Space, Header("Prefab Property")]
        public GamePrefabProperty prefabProperty;
        [Space, Header("Stage UI")]
        [SerializeField] private TextMeshPro slotCount_Text;

        [Space, Header("Object Parent")]
        public Transform wallParent;
        public Transform floorParent;
        public Transform slotParent;
        public Transform pipeParent;
        public Transform lockParent;
        public Transform gimmickParent;
        public Transform fxParent;

        /// <summary>버스트 이동 목표·레인 수 — BallSpawner.CupHolderPositionList와 동일.</summary>
        List<Transform> BurstPositionList => ballSpawner != null ? ballSpawner.CupHolderPositionList : null;

        /// <summary>해당 레인(CupHolderPositionList 인덱스)의 캐논이 접혀 있으면 true. unfold 전 실제 스폰을 미룰 때 사용한다.</summary>
        private bool IsBurstLaneCanonFolded(int lane)
        {
            if (conveyor == null || ballSpawner == null) return false;
            return conveyor.IsCanonFoldedForSlot(lane);
        }

        /// <summary>
        /// 해당 슬롯의 캐논이 fold 상태인지. <see cref="Conveyor.IsCanonFoldedForSlot"/>과 동일하며 UI·디버그·다른 스크립트에서 조회 가능 (배정·입력은 fold와 무관).
        /// </summary>
        public bool IsBurstCanonFoldedForLane(int laneIndex)
        {
            return IsBurstLaneCanonFolded(laneIndex);
        }

        /// <summary>
        /// 버스트용 슬롯 Transform이 하나라도 정의되어 있으면 true (캐논 fold 여부는 입력 허용과 무관).
        /// </summary>
        private bool HasAnyUnfoldedBurstLane()
        {
            if (BurstPositionList == null || BurstPositionList.Count == 0) return true;
            for (int i = 0; i < BurstPositionList.Count; i++)
            {
                if (BurstPositionList[i] != null) return true;
            }
            return false;
        }

        /// <summary>버스트 슬롯이 하나라도 있으면 true (fold 여부 무관).</summary>
        public bool HasAnyBurstCanonUnfoldedLane() => HasAnyUnfoldedBurstLane();

        /// <summary>
        /// 컵홀더 클릭 시 버스트를 진행할 수 있는지.
        /// CupHolderPositionList가 없으면 레거시 즉시 스폰 경로로 true.
        /// 슬롯이 있으면: 버스트 대기/진행·큐 점유·남은 공 추적이 없는 레인이 하나라도 있으면 true.
        /// </summary>
        private bool IsCupHolderToBurst()
        {
            if (ballSpawner == null) return false;
            if (BurstPositionList == null || BurstPositionList.Count == 0)
                return true;

            return GetBurstLaneForClick() >= 0;
        }

        /// <summary>
        /// 클릭 시점 기준으로 새 컵을 놓을 수 있는 레인인지:
        /// 버스트 슬롯이 있고, Stage 대기 요청이 없고, BallSpawner 큐/공 추적이 비어 있을 때.
        /// </summary>
        private bool IsLaneAvailableForNewBurstClick(int lane)
        {
            if (ballSpawner == null) return false;
            EnsureBurstFlowInitialized();
            if (_activeBurstRequests == null || lane < 0 || lane >= _activeBurstRequests.Length) return false;
            if (BurstPositionList == null || lane >= BurstPositionList.Count || BurstPositionList[lane] == null)
                return false;
            if (_activeBurstRequests[lane] != null) return false;
            return ballSpawner.IsLaneFreeForNewBurst(lane);
        }

        /// <summary>
        /// 배정 가능한 레인 중 우선순위: unfold + 월드 X 낮은 순 → unfold 나머지 → fold + X 낮은 순 → fold 나머지.
        /// </summary>
        private int FindFirstAvailableBurstLane()
        {
            EnsureBurstFlowInitialized();
            if (BurstPositionList == null || ballSpawner == null) return -1;
            int n = Mathf.Min(_activeBurstRequests.Length, BurstPositionList.Count);

            var unfoldedLanes = new List<int>();
            var foldedLanes = new List<int>();
            for (int lane = 0; lane < n; lane++)
            {
                if (!IsLaneAvailableForNewBurstClick(lane)) continue;
                if (IsBurstLaneCanonFolded(lane))
                    foldedLanes.Add(lane);
                else
                    unfoldedLanes.Add(lane);
            }

            int CompareBurstWorldX(int a, int b)
            {
                float xa = ballSpawner.GetBurstWorldPosition(a).x;
                float xb = ballSpawner.GetBurstWorldPosition(b).x;
                return xa.CompareTo(xb);
            }

            unfoldedLanes.Sort(CompareBurstWorldX);
            foldedLanes.Sort(CompareBurstWorldX);

            if (unfoldedLanes.Count > 0) return unfoldedLanes[0];
            if (foldedLanes.Count > 0) return foldedLanes[^1];
            return -1;
        }

        private int FindFirstAvailableUnfoldedBurstLane()
        {
            EnsureBurstFlowInitialized();
            if (BurstPositionList == null || ballSpawner == null) return -1;
            int n = Mathf.Min(_activeBurstRequests.Length, BurstPositionList.Count);

            var unfoldedLanes = new List<int>();
            for (int lane = 0; lane < n; lane++)
            {
                if (!IsLaneAvailableForNewBurstClick(lane)) continue;
                if (IsBurstLaneCanonFolded(lane)) continue;
                unfoldedLanes.Add(lane);
            }

            int CompareBurstWorldX(int a, int b)
            {
                float xa = ballSpawner.GetBurstWorldPosition(a).x;
                float xb = ballSpawner.GetBurstWorldPosition(b).x;
                return xa.CompareTo(xb);
            }

            unfoldedLanes.Sort(CompareBurstWorldX);
            return unfoldedLanes.Count > 0 ? unfoldedLanes[0] : -1;
        }

        private int GetBurstLaneForClick()
        {
            if (_focusedBurstLane >= 0 && IsLaneAvailableForNewBurstClick(_focusedBurstLane))
                return _focusedBurstLane;

            _focusedBurstLane = FindFirstAvailableBurstLane();
            if (_pendingVisualFocusRefreshCount <= 0)
                SyncVisualFocusArrowToLogicalTarget();
            return _focusedBurstLane;
        }

        /// <summary>슬롯 Transform + BallSpawner 버스트 로컬 오프셋을 반영한 버스트 목표 월드 좌표.</summary>
        Vector3 GetBurstTargetWorldPosition(int lane)
        {
            if (ballSpawner == null) return Vector3.zero;
            return ballSpawner.GetBurstWorldPosition(lane);
        }

        private List<Transform> wallLists = new List<Transform>();
        private List<StageFloor> stageFloorLists = new List<StageFloor>();
        private List<CupHolder> cupHolderList = new List<CupHolder>();
        private List<PipeLine> pipeList = new List<PipeLine>();
        private List<LockHolder> lockList = new List<LockHolder>();
        private List<StoneHolder> cupHolderStoneList = new List<StoneHolder>();
        public List<Transform> gimmickList = new List<Transform>();
        private BlockManager _blockManager;
        private int _firstRowCount;     //== 첫줄에 몇개의 컵홀더가 있는지 체크 ==
        private int _maxRowCount;       //== 컵홀더 중 가로로 가장 긴것 == 
        private int _maxColCount;       //== 컵홀더 중 세로로 가장 긴것 == 
        private bool _bFirstTouch;      //== 첫 터치가 이루어졌는지 체크하고 게임상태 -> 게임시작으로 변경 == 
        private int continueAddCoinCount = 0;

        /// <summary>Finger 아이템: 일반 컵만 선택해 버스트. UI에서 EnterFingerItemMode 호출 후 활성.</summary>
        private bool _fingerItemModeActive;
        private bool _superCupItemModeActive;
        private Dictionary<CupHolder, bool> _fingerModeColliderRestore;
        private readonly List<CupHolder> _fingerModeEligibleCups = new List<CupHolder>();
        [SerializeField] private FingerItemOverlayController fingerItemOverlayController;
        [Space, Header("Shuffle Item")]
        [SerializeField] private Transform shuffleGatherTarget;
        [SerializeField] private float shuffleGatherDuration = 0.45f;
        [FormerlySerializedAs("shuffleRedistributeDuration")]
        [SerializeField] private float shuffleRedistributeTotalDuration = 0.45f;
        [SerializeField] private float shuffleMoveDuration = 0.5f;
        [SerializeField] private float shuffleWaitDuration = 1f;
        [SerializeField] private float shuffleGatherHeightOffset = 4f;
        [SerializeField] private float shuffleVisualFadeDuration = 0.3f;
        [SerializeField] private float shuffleVisualRotationDegrees = 1080f;
        [SerializeField] private float shuffleContinuousHapticInterval = 0.08f;

        [SerializeField] private Transform _shuffleEffectTransform;
        [SerializeField] private Transform _shuffleImageTransform;

        [Space, Header("Super Cup Item")]
        [Tooltip("선택된 블록 청크들이 최종적으로 빨려 들어갈 월드 기준 타깃 위치.")]
        [SerializeField] private Transform superCupBlockMoveTarget;
        [Tooltip("슈퍼컵 선택이 진행 중일 때 표시할 보조 오브젝트.")]
        [SerializeField] private GameObject superCupSelectedObject;
        [Tooltip("각 블록이 준비 연출 이후 타깃까지 이동하는 흡입 시간. 실제 블록별 적용값은 이 기준의 0.8~1.2배로 랜덤 적용된다.")]
        [SerializeField] private float superCupBlockMoveDuration = 0.35f;
        [FormerlySerializedAs("superCupBlockEdgeStartDelay")]
        [Tooltip("같은 청크 내부 블록들이 흡입을 시작할 때 적용할 최대 랜덤 지연 시간.")]
        [SerializeField] private float superCupDelayPerBlock = 0.04f;
        [FormerlySerializedAs("superCupBlockNextRowDelay")]
        [Tooltip("한 청크의 연출이 시작된 뒤 다음 청크 연출을 시작하기까지의 간격.")]
        [SerializeField] private float superCupDelayPerChunk = 0.06f;
        [Tooltip("선택된 전체 같은 색 블록을 여러 청크로 쪼갤 때 청크 하나에 담을 최대 블록 수. 연결되지 않은 블록도 같은 청크에 들어갈 수 있다.")]
        [SerializeField, Min(1)] private int superCupMaxBlocksPerChunk = 4;
        [Tooltip("슈퍼컵 연출 시작 시 메인 카메라의 Y 위치를 얼마나 올릴지 지정.")]
        [SerializeField] private float superCupCameraOffsetY = 4f;
        [Tooltip("슈퍼컵 연출 시작/종료 시 카메라 Y 이동에 사용할 시간.")]
        [SerializeField] private float superCupCameraTweenDuration = 0.35f;
        [Tooltip("슈퍼컵 연출 시작/종료 시 카메라 Y 이동에 적용할 Ease.")]
        [SerializeField] private Ease superCupCameraTweenEase = Ease.OutQuad;
        [Tooltip("블록이 컵으로 빨려 들어갈 때 XY 이동에 적용할 Ease.")]
        [SerializeField] private Ease superCupBlockMoveEase = Ease.InOutQuad;
        [Tooltip("블록이 컵으로 빨려 들어갈 때 Z 이동에 따로 적용할 Ease.")]
        [SerializeField] private Ease superCupBlockMoveZEase = Ease.OutCubic;
        [SerializeField] private float superCupContinuousHapticInterval = 0.08f;

        [Space, Header("Focus Arrow")]
        [SerializeField] private CupSlotFocusArrow focusArrowPrefab;
        [Space, Header("Game Over Grace")]
        [SerializeField] private float gameOverGraceDuration = 3f;

        private int _reservedBurstCupCount;
        private bool _burstFlowInitialized;
        private bool _isLoseResultTriggered;
        private bool _isNoBreakableCheckPending;
        private bool _isShuffleInProgress;
        private bool _isGameOverGraceActive;
        private bool _isGuaranteedClearState;
        private float _gameOverGraceRemaining;
        private PendingGameOverReason _pendingGameOverReason = PendingGameOverReason.None;
        private BurstCupRequest[] _activeBurstRequests = Array.Empty<BurstCupRequest>();
        private CupSlotFocusArrow _focusArrowInstance;
        private CanonObject _focusedCanonHighlight;
        private int _focusedBurstLane = -1;
        private int _visualFocusedBurstLane = -1;
        private int _pendingVisualFocusRefreshCount;
        private readonly HashSet<CupHolder> _remainingCupScratch = new HashSet<CupHolder>();
        private readonly HashSet<CupHolder> _trackedCupScratch = new HashSet<CupHolder>();
        private SpriteRenderer _shuffleEffectRenderer;
        private SpriteRenderer _shuffleImageRenderer;
        private Quaternion _shuffleEffectInitialLocalRotation;
        private Quaternion _shuffleImageInitialLocalRotation;
        private Vector3 _shuffleEffectInitialLocalScale;
        private bool _shuffleVisualInitialized;
        private bool _isSuperCupSelectionResolving;
        private Tween _superCupFlowTween;
        private Tween _superCupCameraTween;
        private Transform _superCupCameraTransform;
        private Vector3 _superCupCameraOriginalPosition;
        private bool _hasSuperCupCameraOriginalPosition;
        private bool _hasPendingSuperCupModeExit;
        private bool _pendingSuperCupModeExitResumeGame;
        private Animator _superCupAnimator;
        private AnimatorUpdateMode _superCupAnimatorOriginalUpdateMode;
        private bool _hasSuperCupAnimatorOriginalUpdateMode;

        private const string SuperCupOnEnableClipName = "OnEnable";
        private const string SuperCupProcessingClipName = "Processing";
        private const string SuperCupOnDisableClipName = "OnDisable";

        private class BurstCupRequest
        {
            public CupHolder Cup;
            public int ColorIndex;
            public int BallCount;
            public int LaneIndex;
            public bool IsTriggered;
            /// <summary>슬롯으로 이동 후 기울기 트윈을 태웠으면 true (펀치 후속 연출 대상).</summary>
            public bool TiltFollowUpScheduled;
            public bool TiltTweenComplete;
            public bool BurstPunchFollowUpStarted;
            public CanonObject BurstUnfoldCanon;
            public Action BurstUnfoldHandler;
        }

        private enum PendingGameOverReason
        {
            None,
            Overflow,
            NoBreakableBlock,
        }

        private static readonly Vector3[] AdjacentDirections =
        {
            new Vector3( 2f, 0f,  0f),
            new Vector3(-2f, 0f,  0f),
            new Vector3( 0f, 0f,  2f),
            new Vector3( 0f, 0f, -2f),
        };

        private void Awake()
        {
            _blockManager = FindAnyObjectByType<BlockManager>();
            if (_blockManager != null)
            {
                _blockManager.OnStageReloaded += Init;
                _blockManager.OnBlockKilled += OnBlockStateChanged;
                _blockManager.RegisterOnKeyTemplateDestroyed(OnKeyTemplateDestroyed);
            }
            if (ballSpawner != null)
            {
                ballSpawner.OnCupQueueStateChanged += HandleBurstFocusRecoveryOnQueueChanged;
                ballSpawner.OnCupQueueStateChanged += RequestNoBreakableCheck;
                ballSpawner.OnCupQueueStateChanged += RefreshSlotCountUI;
            }
        }

        private void OnDestroy()
        {
            CancelPendingBurstRequestsAndDestroyCups();
            DestroyFocusArrowImmediate();
            ResetSuperCupPresentationState(true);
            GameManager.Instance?.SetGuaranteedClearSpeedActive(false);
            if (_blockManager != null)
            {
                _blockManager.OnStageReloaded -= Init;
                _blockManager.OnBlockKilled -= OnBlockStateChanged;
                _blockManager.UnregisterOnKeyTemplateDestroyed(OnKeyTemplateDestroyed);
            }
            if (ballSpawner != null)
            {
                ballSpawner.OnCupQueueStateChanged -= HandleBurstFocusRecoveryOnQueueChanged;
                ballSpawner.OnCupQueueStateChanged -= RequestNoBreakableCheck;
                ballSpawner.OnCupQueueStateChanged -= RefreshSlotCountUI;
            }
        }



        public float fConveyorStopTimeScale = 1f;

        public bool IsFingerItemModeActive => _fingerItemModeActive;
        public bool IsSuperCupItemModeActive => _superCupItemModeActive;
        public bool IsSuperCupSelectionResolving => _isSuperCupSelectionResolving;
        public bool IsShuffleInProgress => _isShuffleInProgress;

        public FingerItemModeAvailability GetFingerItemModeAvailability()
        {
            if (!HasEligibleFingerItemCup())
                return FingerItemModeAvailability.NoAvailableCup;

            if (!IsCupHolderToBurst())
                return FingerItemModeAvailability.NoEmptySlot;

            return FingerItemModeAvailability.Available;
        }

        public bool HasEnoughCupsForShuffleItem()
        {
            if (_isShuffleInProgress)
                return false;

            return CollectShuffleEntries().Count >= 2;
        }

        /// <summary>Finger 아이템 설명 팝업에서 확인 시 호출. 일반 컵만 레이캐스트로 선택 가능하도록 콜라이더를 켭니다.</summary>
        public void EnterFingerItemMode()
        {
            ExitFingerItemMode();
            _fingerItemModeActive = true;
            _fingerModeColliderRestore = new Dictionary<CupHolder, bool>();
            _fingerModeEligibleCups.Clear();
            foreach (var cup in cupHolderList)
            {
                if (cup == null) continue;
                if (!IsCupHolderEligibleForFingerBurst(cup)) continue;
                var col = cup.GetComponent<Collider>();
                if (col == null) continue;
                _fingerModeEligibleCups.Add(cup);
                _fingerModeColliderRestore[cup] = col.enabled;
                col.enabled = true;
            }

            SetFingerModeIdleTweenActive(true);
            fingerItemOverlayController?.EnterMode(_fingerModeEligibleCups);
            InGameUI.Instance?.UpdateItemGameBtn();
        }

        /// <summary>Finger 모드 종료(취소·버스트 완료·스테이지 리셋 시). 콜라이더를 진입 전 상태로 복구합니다.</summary>
        public void ExitFingerItemMode()
        {
            SetFingerModeIdleTweenActive(false);
            if (_fingerModeColliderRestore != null)
            {
                foreach (var kv in _fingerModeColliderRestore)
                {
                    if (kv.Key == null) continue;
                    if (!kv.Key.GetIsHideFlag()) continue;

                    var col = kv.Key.GetComponent<Collider>();
                    if (col != null)
                        col.enabled = kv.Value;
                }
                _fingerModeColliderRestore = null;
            }
            _fingerModeEligibleCups.Clear();
            fingerItemOverlayController?.ExitMode();
            _fingerItemModeActive = false;
            InGameUI.Instance?.popupUI?.ingameSkillActivePopup?.HideFromSkillMode();
            InGameUI.Instance?.UpdateItemGameBtn();
        }

        public void EnterSuperCupItemMode()
        {
            ExitFingerItemMode();
            ExitSuperCupItemMode(false);
            _superCupItemModeActive = true;
            SetSuperCupSelectedObjectActive(false);
            fingerItemOverlayController?.EnterDimOnlyMode();
            GameManager.Instance?.SetPause(true);
            GameInfo.Instance?.SetGameState(InGameState.Pause);
            StartSuperCupCameraFocusTween();
            InGameUI.Instance?.UpdateItemGameBtn();
        }

        public void ExitSuperCupItemMode(bool resumeGame = true)
        {
            _superCupItemModeActive = false;
            _isSuperCupSelectionResolving = false;
            _hasPendingSuperCupModeExit = false;
            ResetSuperCupPresentationState(true);
            SetSuperCupSelectedObjectActive(false);
            fingerItemOverlayController?.ExitMode();
            InGameUI.Instance?.popupUI?.ingameSkillActivePopup?.HideFromSkillMode();

            if (!resumeGame)
            {
                InGameUI.Instance?.UpdateItemGameBtn();
                return;
            }

            GameManager.Instance?.SetPause(false);
            GameInfo.Instance?.SetGameState(GetFirstTouchFlag() ? InGameState.Playing : InGameState.Ready);
            InGameUI.Instance?.UpdateItemGameBtn();
        }

        /// <summary>
        /// 슈퍼컵 모드 취소 요청. 카메라 진입 tween이 남아 있으면 완료 후 종료한다.
        /// </summary>
        public void RequestExitSuperCupItemMode(bool resumeGame = true)
        {
            if (!_superCupItemModeActive)
                return;

            if (_isSuperCupSelectionResolving)
            {
                ExitSuperCupItemMode(resumeGame);
                return;
            }

            _hasPendingSuperCupModeExit = true;
            _pendingSuperCupModeExitResumeGame = resumeGame;
            StartPendingSuperCupModeExit();
        }

        private bool IsCupHolderEligibleForFingerBurst(CupHolder cup)
        {
            if (cup == null) return false;
            if (!cupHolderList.Contains(cup)) return false;
            if (cup.GetIsLinkCupHolderFlag()) return false;
            if (cup.GetIsSecretCupHolderFlag()) return false;
            if (cup.GetIsIceCupHolderFlag()) return false;
            var (_, ballCount, isGetBalls) = cup.GetCupBalls();
            if (isGetBalls || ballCount <= 0) return false;
            return true;
        }

        private bool HasEligibleFingerItemCup()
        {
            if (cupHolderList == null)
                return false;

            for (int i = 0; i < cupHolderList.Count; i++)
            {
                CupHolder cup = cupHolderList[i];
                if (cup != null && IsCupHolderEligibleForFingerBurst(cup))
                    return true;
            }

            return false;
        }

        private bool TryProcessFingerItemBurst(CupHolder cup)
        {
            if (!_fingerItemModeActive || cup == null) return false;
            if (!IsCupHolderEligibleForFingerBurst(cup)) return false;

            var (colorIndex, ballCount, isGetBalls) = cup.GetCupBalls();
            if (isGetBalls || ballCount <= 0) return false;

            if (!IsCupHolderToBurst())
            {
                Debug.LogWarning("[FingerItemMode] Burst failed: no available lane for finger burst.");
                InGameUI.Instance?.ShowFingerItemNoEmptySlotToast();
                return false;
            }

            if (InGameUI.Instance != null && !InGameUI.Instance.TryConsumeFingerItem())
            {
                Debug.LogWarning("[FingerItemMode] Burst failed: finger item could not be consumed.");
                return false;
            }

            if (!GetFirstTouchFlag()) SetFirstTouchFlag(true);

            SetFingerModeIdleTweenActive(false);
            cup.ApplyFingerBurstOpenVisualState();

            if (conveyor != null)
                conveyor.conveyorTimeScale = fConveyorStopTimeScale;

            cup.SetIsGetBalls(true);
            PlayBurstCupAnimation(cup, colorIndex, ballCount);
            HandleClickedCupBurstSideEffects(cup, true);

            ExitFingerItemMode();
            return true;
        }

        private void SetFingerModeIdleTweenActive(bool isActive)
        {
            for (int i = 0; i < _fingerModeEligibleCups.Count; i++)
            {
                CupHolder cup = _fingerModeEligibleCups[i];
                if (cup == null) continue;

                if (isActive) cup.StartFingerIdleScaleTween();
                else cup.StopFingerIdleScaleTween();
            }
        }

        /// <summary>
        /// CupHolder.OnMouseDown에서 호출. Finger 모드일 때는 해당 흐름만, 아니면 일반 컵 버스트를 처리합니다.
        /// </summary>
        public void TryHandleCupHolderClick(CupHolder cup)
        {
            if (cup == null) return;
            if (_isShuffleInProgress) return;
            if (_superCupItemModeActive) return;
            if (_fingerItemModeActive)
            {
                TryProcessFingerItemBurst(cup);
                return;
            }
            TryNormalCupBurstClick(cup);
        }

        private void TryNormalCupBurstClick(CupHolder cupHolder)
        {
            var (colorIndex, ballCount, isGetBalls) = cupHolder.GetCupBalls();
            if (isGetBalls) return;
            if (!GetFirstTouchFlag()) SetFirstTouchFlag(true);
            if (!cupHolder.GetIsOpen()) return;
            if (!IsCupHolderToBurst())
            {
                if (BurstPositionList != null && BurstPositionList.Count > 0)
                    PlayFullSlotRejectFeedback(cupHolder);
                return;
            }
            if (conveyor != null)
                conveyor.conveyorTimeScale = fConveyorStopTimeScale;

            if (cupHolder.GetIsExitFlag()) return;
            cupHolder.StopFullSlotRejectShake();
            cupHolder.SetIsExitFlag(true);
            cupHolder.SetIsGetBalls(true);
            PlayBurstCupAnimation(cupHolder, colorIndex, ballCount);
            HandleClickedCupBurstSideEffects(cupHolder);
        }

        private void PlayFullSlotRejectFeedback(CupHolder cupHolder)
        {
            if (cupHolder == null) return;

            GameInfo.Instance?.Vibrate(VibrateLevel.Medium);

            StageFloor floor = stageFloorLists?.Find(slot => slot != null && slot.GetCupHolder() == cupHolder);
            floor?.PlayFullSlotRejectFeedback();
        }

        private void Update()
        {
            ProcessBurstLaneQueues();
            UpdateGameOverFlow();
            UpdateGuaranteedClearState();

            if (Input.GetKeyDown(KeyCode.Escape) && _fingerItemModeActive)
            {
                InGameUI.Instance?.CancelFingerItemModeAndRefundFingerItem();
            }

            if (Input.GetKeyDown(KeyCode.Escape) && _superCupItemModeActive && !_isSuperCupSelectionResolving)
            {
                InGameUI.Instance?.CancelSuperCupItemMode();
            }

            if (_fingerItemModeActive && TryHandleFingerOverlayPointerDown())
                return;

            if (_superCupItemModeActive && TryHandleSuperCupPointerDown())
                return;

            if (_isShuffleInProgress)
                return;

            if (Input.GetMouseButtonDown(0))
            {
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit))
                {
                    // Finger 모드: 컵 선택은 CupHolder.OnMouseDown에서 처리. 여기서는 망치/슬롯을 막기만 함.
                    if (_fingerItemModeActive)
                        return;
                    var addSlot = hit.collider.GetComponent<AddSlot>();
                    if (addSlot != null)
                    {
                        addSlot.OnClickShowAddSlotPopup();
                    }
                }
            }


#if UNITY_EDITOR
            if (GameManager.Instance == null) return;
            if (GameManager.Instance.gameBlockStageProeprty == null) return;
            if (GameManager.Instance.gameBlockStageProeprty.cupHolderData == null) return;

            var list = GameManager.Instance.gameBlockStageProeprty.cupHolderData.cupHolderInfoList;
            if (list == null || list.Count == 0) return;

            int stageIndex = GameManager.Instance.currentStageIndex - 1;
            if (stageIndex < 0 || stageIndex >= list.Count) return;

            var stage = list[stageIndex];
            if (stage == null) return;
            if (stage.IsUpdateScale)
            {
                float stageScale = stage._stageScale;
                float stageXOffSet = stage._stageXOffSet;
                float stageZOffSet = stage._stageZOffSet;

                float offSetScale = stageScale;
                float xOffSet = stageXOffSet;
                float zOffSet = stageZOffSet;
                SetParentScaleAndX(offSetScale, xOffSet, zOffSet, slotParent, wallParent, pipeParent, lockParent, gimmickParent, floorParent, fxParent);
            }
#endif
        }

        private bool TryHandleSuperCupPointerDown()
        {
            if (_isSuperCupSelectionResolving)
                return true;

            if (!Input.GetMouseButtonDown(0)) return false;
            if (UIUtil.IsPointerOverUI()) return true;
            if (_blockManager == null) return true;

            Camera inputCamera = Camera.main;
            if (inputCamera == null) return true;

            Ray ray = inputCamera.ScreenPointToRay(Input.mousePosition);
            if (!_blockManager.TryGetTopAliveBlockIndex(ray, out int blockIndex))
                return true;

            TryProcessSuperCupSelection(blockIndex);
            return true;
        }

        /// <summary>
        /// 선택한 블록의 색상을 기준으로 슈퍼컵 흡입 연출과 실제 제거 처리를 시작한다.
        /// </summary>
        private bool TryProcessSuperCupSelection(int blockIndex)
        {
            if (!_superCupItemModeActive || _blockManager == null || _isSuperCupSelectionResolving) return false;
            if (!_blockManager.TryGetSelectableColorIndexForBlock(blockIndex, out int colorIndex))
                return false;

            if (InGameUI.Instance != null && !InGameUI.Instance.TryConsumeSuperCupItem())
            {
                Debug.LogWarning("[SuperCupItemMode] Clear failed: super cup item could not be consumed.");
                return false;
            }

            _isSuperCupSelectionResolving = true;
            InGameUI.Instance?.popupUI?.ingameSkillActivePopup?.HideSuperCupModeObject();
            float introDelay = BeginSuperCupPresentation();
            if (introDelay > 0f)
            {
                _superCupFlowTween?.Kill();
                _superCupFlowTween = DOVirtual.DelayedCall(introDelay, () =>
                {
                    _superCupFlowTween = null;
                    StartSuperCupGatherSequence(colorIndex);
                }, true)
                .SetUpdate(true)
                .OnKill(() => _superCupFlowTween = null);
            }
            else
            {
                StartSuperCupGatherSequence(colorIndex);
            }

            return true;
        }

        /// <summary>
        /// 모든 블록 흡입이 끝난 뒤 슈퍼컵 오브젝트 종료 연출과 카메라 복귀를 처리한다.
        /// </summary>
        private void ResolveSuperCupSelection(int colorIndex)
        {
            _blockManager?.ClearAllBlocksForColor(colorIndex, false);
            ClearAllCupsAndSpawnedBallsByColor(colorIndex);

            float onDisableDuration = PlaySuperCupAnimatorClip(SuperCupOnDisableClipName);
            Sequence sequence = DOTween.Sequence()
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    _superCupFlowTween = null;
                    CompleteSuperCupSelectionExit();
                })
                .OnKill(() => _superCupFlowTween = null);

            if (onDisableDuration > 0f)
                sequence.AppendInterval(onDisableDuration);

            if (_hasSuperCupCameraOriginalPosition && _superCupCameraTransform != null)
            {
                _superCupCameraTween?.Kill();
                sequence.Append(_superCupCameraTransform.DOMove(
                    _superCupCameraOriginalPosition,
                    Mathf.Max(0f, superCupCameraTweenDuration))
                    .SetEase(superCupCameraTweenEase));
            }

            if (sequence.Duration(false) <= 0f)
            {
                sequence.Kill();
                CompleteSuperCupSelectionExit();
                return;
            }

            _superCupFlowTween?.Kill();
            _superCupFlowTween = sequence;
        }

        /// <summary>
        /// 슈퍼컵 오브젝트 등장 연출과 카메라 포커스 이동을 시작하고, 흡입 시작 전 대기 시간을 반환한다.
        /// </summary>
        private float BeginSuperCupPresentation()
        {
            SetSuperCupSelectedObjectActive(true);
            return PlaySuperCupDefaultAnimation();
        }

        /// <summary>
        /// 슈퍼컵 흡입 시작 시 Processing 애니메이션으로 전환하고 블록 gather를 시작한다.
        /// </summary>
        private void StartSuperCupGatherSequence(int colorIndex)
        {
            if (!_isSuperCupSelectionResolving)
                return;

            PlaySuperCupAnimatorClip(SuperCupProcessingClipName);
            PlayWeakContinuousHaptic(
                superCupBlockMoveDuration + superCupDelayPerBlock + (superCupDelayPerChunk * Mathf.Max(0, superCupMaxBlocksPerChunk - 1)),
                superCupContinuousHapticInterval);

            bool startedGather = superCupBlockMoveTarget != null &&
                _blockManager.TryPlaySuperCupGatherForColor(
                    colorIndex,
                    superCupBlockMoveTarget.position,
                    superCupBlockMoveDuration,
                    superCupDelayPerBlock,
                    superCupDelayPerChunk,
                    Mathf.Max(1, superCupMaxBlocksPerChunk),
                    superCupBlockMoveEase,
                    superCupBlockMoveZEase,
                    () => ResolveSuperCupSelection(colorIndex));

            if (!startedGather)
                ResolveSuperCupSelection(colorIndex);
        }

        private void PlayWeakContinuousHaptic(float duration, float interval)
        {
            if (duration <= 0f)
                return;

            InGameHapticFeedback.PlayLightContinuous(duration, interval);
        }

        /// <summary>
        /// 슈퍼컵 종료 연출까지 끝난 뒤 모드 종료와 후처리를 수행한다.
        /// </summary>
        private void CompleteSuperCupSelectionExit()
        {
            _isSuperCupSelectionResolving = false;
            RestoreSuperCupAnimatorState();
            ClearSuperCupCameraState();
            ExitSuperCupItemMode();
            RequestNoBreakableCheck();
        }

        /// <summary>
        /// 슈퍼컵 선택 중 표시 오브젝트를 켜고 끈다.
        /// </summary>
        private void SetSuperCupSelectedObjectActive(bool isActive)
        {
            if (superCupSelectedObject != null)
                superCupSelectedObject.SetActive(isActive);
        }

        private float StartSuperCupCameraFocusTween()
        {
            Camera targetCamera = Camera.main;
            if (targetCamera == null)
                return 0f;

            Transform cameraTransform = targetCamera.transform;
            if (!_hasSuperCupCameraOriginalPosition || _superCupCameraTransform != cameraTransform)
            {
                _superCupCameraTransform = cameraTransform;
                _superCupCameraOriginalPosition = cameraTransform.position;
                _hasSuperCupCameraOriginalPosition = true;
            }

            _superCupCameraTween?.Kill();

            float duration = Mathf.Max(0f, superCupCameraTweenDuration);
            if (duration <= 0f)
            {
                cameraTransform.position = new Vector3(
                    cameraTransform.position.x,
                    _superCupCameraOriginalPosition.y + superCupCameraOffsetY,
                    cameraTransform.position.z);
                return 0f;
            }

            _superCupCameraTween = cameraTransform
                .DOMoveY(_superCupCameraOriginalPosition.y + superCupCameraOffsetY, duration)
                .SetEase(superCupCameraTweenEase)
                .SetUpdate(true)
                .OnKill(() => _superCupCameraTween = null)
                .OnComplete(() =>
                {
                    _superCupCameraTween = null;
                    StartPendingSuperCupModeExit();
                });

            return duration;
        }

        private void StartPendingSuperCupModeExit()
        {
            if (!_hasPendingSuperCupModeExit)
                return;

            if (_superCupCameraTween != null && _superCupCameraTween.active && _superCupCameraTween.IsPlaying())
                return;

            bool resumeGame = _pendingSuperCupModeExitResumeGame;
            if (!_hasSuperCupCameraOriginalPosition || _superCupCameraTransform == null)
            {
                _hasPendingSuperCupModeExit = false;
                ExitSuperCupItemMode(resumeGame);
                return;
            }

            float duration = Mathf.Max(0f, superCupCameraTweenDuration);
            if (duration <= 0f)
            {
                _superCupCameraTransform.position = _superCupCameraOriginalPosition;
                _hasPendingSuperCupModeExit = false;
                ExitSuperCupItemMode(resumeGame);
                return;
            }

            if (Vector3.Distance(_superCupCameraTransform.position, _superCupCameraOriginalPosition) <= 0.0001f)
            {
                _hasPendingSuperCupModeExit = false;
                ExitSuperCupItemMode(resumeGame);
                return;
            }

            _superCupCameraTween?.Kill();
            _superCupCameraTween = _superCupCameraTransform
                .DOMove(_superCupCameraOriginalPosition, duration)
                .SetEase(superCupCameraTweenEase)
                .SetUpdate(true)
                .OnKill(() => _superCupCameraTween = null)
                .OnComplete(() =>
                {
                    _superCupCameraTween = null;
                    _hasPendingSuperCupModeExit = false;
                    ExitSuperCupItemMode(resumeGame);
                });
        }

        private bool TryGetSuperCupAnimator(out Animator animator)
        {
            animator = null;
            if (superCupSelectedObject == null)
                return false;

            animator = superCupSelectedObject.GetComponent<Animator>();
            if (animator == null)
                animator = superCupSelectedObject.GetComponentInChildren<Animator>(true);

            return animator != null;
        }

        private void PrepareSuperCupAnimatorForPlayback(Animator animator)
        {
            if (animator == null)
                return;

            if (_superCupAnimator != animator)
            {
                RestoreSuperCupAnimatorState();
                _superCupAnimator = animator;
                _superCupAnimatorOriginalUpdateMode = animator.updateMode;
                _hasSuperCupAnimatorOriginalUpdateMode = true;
            }

            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }

        private float PlaySuperCupDefaultAnimation()
        {
            if (!TryGetSuperCupAnimator(out Animator animator))
                return 0f;

            PrepareSuperCupAnimatorForPlayback(animator);
            animator.Rebind();
            animator.Update(0f);
            return GetSuperCupAnimatorClipLength(animator, SuperCupOnEnableClipName);
        }

        private float PlaySuperCupAnimatorClip(string clipName)
        {
            if (!TryGetSuperCupAnimator(out Animator animator))
                return 0f;

            PrepareSuperCupAnimatorForPlayback(animator);
            animator.Play(clipName, 0, 0f);
            animator.Update(0f);
            return GetSuperCupAnimatorClipLength(animator, clipName);
        }

        private static float GetSuperCupAnimatorClipLength(Animator animator, string clipName)
        {
            if (animator == null || animator.runtimeAnimatorController == null || string.IsNullOrEmpty(clipName))
                return 0f;

            var clips = animator.runtimeAnimatorController.animationClips;
            for (int i = 0; i < clips.Length; i++)
            {
                AnimationClip clip = clips[i];
                if (clip != null && string.Equals(clip.name, clipName, StringComparison.Ordinal))
                    return Mathf.Max(0f, clip.length);
            }

            return 0f;
        }

        private void RestoreSuperCupAnimatorState()
        {
            if (_superCupAnimator != null && _hasSuperCupAnimatorOriginalUpdateMode)
                _superCupAnimator.updateMode = _superCupAnimatorOriginalUpdateMode;

            _superCupAnimator = null;
            _hasSuperCupAnimatorOriginalUpdateMode = false;
        }

        private void ClearSuperCupCameraState()
        {
            _superCupCameraTransform = null;
            _hasSuperCupCameraOriginalPosition = false;
        }

        private void ResetSuperCupPresentationState(bool restoreCameraImmediately)
        {
            _superCupFlowTween?.Kill();
            _superCupFlowTween = null;

            _superCupCameraTween?.Kill();
            _superCupCameraTween = null;
            _hasPendingSuperCupModeExit = false;
            _pendingSuperCupModeExitResumeGame = false;

            if (restoreCameraImmediately && _hasSuperCupCameraOriginalPosition && _superCupCameraTransform != null)
                _superCupCameraTransform.position = _superCupCameraOriginalPosition;

            ClearSuperCupCameraState();
            RestoreSuperCupAnimatorState();
        }

        public bool TryUseShuffleItem()
        {
            if (_isShuffleInProgress) return false;

            var shuffleEntries = CollectShuffleEntries();
            if (shuffleEntries.Count < 2)
            {
                Debug.LogWarning("[ShuffleItem] Shuffle failed: not enough eligible cups on stage.");
                InGameUI.Instance?.ShowShuffleNotEnoughCupsToast();
                return false;
            }

            if (InGameUI.Instance != null && !InGameUI.Instance.TryConsumeShuffleItem())
            {
                Debug.LogWarning("[ShuffleItem] Shuffle failed: shuffle item could not be consumed.");
                return false;
            }

            if (_fingerItemModeActive)
                ExitFingerItemMode();

            StartCoroutine(CoShuffleStageCups(shuffleEntries));
            InGameUI.Instance?.UpdateItemGameBtn();
            return true;
        }

        private List<ShuffleCupEntry> CollectShuffleEntries()
        {
            var result = new List<ShuffleCupEntry>();

            foreach (var floor in stageFloorLists)
            {
                if (floor == null) continue;
                if (floor.GetIsSlotB()) continue;

                var cup = floor.GetCupHolder();
                if (!IsCupHolderEligibleForShuffle(cup)) continue;

                result.Add(new ShuffleCupEntry
                {
                    Floor = floor,
                    Cup = cup,
                    OriginalLocalPosition = cup.transform.localPosition,
                    DestinationShouldOpen = !cup.GetIsHideFlag()
                });
            }

            return result;
        }

        private bool IsCupHolderEligibleForShuffle(CupHolder cup)
        {
            if (cup == null) return false;
            if (cup.GetIsLinkCupHolderFlag()) return false;
            if (cup.GetIsSecretCupHolderFlag()) return false;
            if (cup.GetIsIceCupHolderFlag()) return false;
            if (cup.GetIsColorChangeHolderFlag()) return false;

            var (_, ballCount, isGetBalls) = cup.GetCupBalls();
            if (isGetBalls || ballCount <= 0) return false;

            return true;
        }

        private IEnumerator CoShuffleStageCups(List<ShuffleCupEntry> entries)
        {
            _isShuffleInProgress = true;
            Sequence shuffleVisualSequence = PlayShuffleGatherVisualSequence();
            shuffleVisualSequence?.Play();
            PlayWeakContinuousHaptic(
                shuffleGatherDuration + shuffleWaitDuration + shuffleRedistributeTotalDuration,
                shuffleContinuousHapticInterval);

            var cups = new List<CupHolder>(entries.Count);
            foreach (var entry in entries)
            {
                entry.Floor.ReleaseCupHolder();
                if (entry.Cup != null)
                {
                    entry.Cup.transform.DOKill();
                    entry.Cup.CupCountTextActive(false);
                    cups.Add(entry.Cup);
                }
            }

            Vector3 gatherCenter = GetShuffleGatherLocalPosition(entries);
            Sequence gatherSequence = DOTween.Sequence();
            foreach (var cup in cups)
            {
                Vector3 target = new Vector3(gatherCenter.x, gatherCenter.y, gatherCenter.z);
                gatherSequence.Join(cup.transform.DOLocalMove(target, shuffleGatherDuration).SetEase(Ease.InOutQuad));
            }

            yield return gatherSequence.WaitForCompletion();
            yield return new WaitForSeconds(shuffleWaitDuration);

            ShuffleList(cups);

            var orderedEntries = entries
                .OrderBy(entry => entry.OriginalLocalPosition.x)
                .ThenBy(entry => entry.OriginalLocalPosition.z)
                .ToList();

            Sequence redistributeSequence = DOTween.Sequence();
            float redistributeDelayStep = orderedEntries.Count > 0
                ? shuffleRedistributeTotalDuration / orderedEntries.Count
                : 0f;
            for (int i = 0; i < orderedEntries.Count; i++)
            {
                ShuffleCupEntry entry = orderedEntries[i];
                CupHolder shuffledCup = cups[i];
                entry.Floor.SetCupHolder(shuffledCup);
                shuffledCup.ApplyShuffleVisualState(entry.DestinationShouldOpen, false);

                Vector3 target = entry.OriginalLocalPosition;
                float delay = redistributeDelayStep * i;
                float remainingDuration = Mathf.Max(0.05f, shuffleRedistributeTotalDuration - delay);
                float moveDuration = Mathf.Min(shuffleMoveDuration, remainingDuration);
                redistributeSequence.Insert(delay,
                    shuffledCup.transform.DOLocalMove(target, moveDuration).SetEase(Ease.InOutQuad));
            }

            yield return redistributeSequence.WaitForCompletion();
            if (shuffleVisualSequence != null && shuffleVisualSequence.IsActive())
                yield return shuffleVisualSequence.WaitForCompletion();

            foreach (var entry in entries)
            {
                var cup = entry.Floor.GetCupHolder();
                if (cup == null) continue;
                cup.ApplyShuffleVisualState(entry.DestinationShouldOpen, entry.DestinationShouldOpen);
            }

            _isShuffleInProgress = false;
            InGameUI.Instance?.UpdateItemGameBtn();
        }

        private Vector3 GetShuffleGatherLocalPosition(List<ShuffleCupEntry> entries)
        {
            if (shuffleGatherTarget != null)
            {
                Transform parent = slotParent != null ? slotParent : shuffleGatherTarget.parent;
                if (parent != null)
                    return parent.InverseTransformPoint(shuffleGatherTarget.position);
                return shuffleGatherTarget.localPosition;
            }

            float gatherHeight = directionProperty.fCupHolderHeight + shuffleGatherHeightOffset;
            return new Vector3(0f, gatherHeight, 0f);
        }

        private Sequence PlayShuffleGatherVisualSequence()
        {
            if (shuffleGatherTarget == null)
                return null;

            CacheShuffleVisualReferences();

            shuffleGatherTarget.DOKill();
            _shuffleEffectTransform?.DOKill();
            _shuffleImageTransform?.DOKill();
            _shuffleEffectRenderer?.DOKill();
            _shuffleImageRenderer?.DOKill();

            shuffleGatherTarget.gameObject.SetActive(true);
            RestoreShuffleVisualRotation();
            RestoreShuffleVisualScale();
            SetShuffleVisualAlpha(0f);

            float totalDuration = shuffleGatherDuration + shuffleWaitDuration + shuffleRedistributeTotalDuration;
            float fadeDuration = Mathf.Min(shuffleVisualFadeDuration, totalDuration);
            float fadeOutStartTime = Mathf.Max(0f, totalDuration - fadeDuration);

            Sequence sequence = DOTween.Sequence();
            Tween pulseTween = null;
            bool cleanedUp = false;

            if (_shuffleEffectTransform != null)
            {
                pulseTween = _shuffleEffectTransform
                    .DOPunchScale(Vector3.one * 0.2f, 0.5f, 1, 1f)
                    .SetLoops(-1, LoopType.Restart)
                    .Pause();
            }

            void CleanupShuffleVisuals()
            {
                if (cleanedUp)
                    return;

                cleanedUp = true;

                if (pulseTween != null && pulseTween.IsActive())
                    pulseTween.Kill();

                RestoreShuffleVisualRotation();
                RestoreShuffleVisualScale();
                SetShuffleVisualAlpha(0f);
                if (shuffleGatherTarget != null)
                    shuffleGatherTarget.gameObject.SetActive(false);
            }

            sequence.Append(_shuffleImageRenderer.DOFade(1f, fadeDuration).SetEase(Ease.OutQuad));
            sequence.Join(_shuffleEffectRenderer.DOFade(1f, fadeDuration).SetEase(Ease.OutQuad));
            Vector3 targetEuler = _shuffleEffectInitialLocalRotation.eulerAngles;
            targetEuler.z += shuffleVisualRotationDegrees;
            sequence.Join(_shuffleImageTransform.DOLocalRotate(targetEuler, totalDuration, RotateMode.FastBeyond360).SetEase(Ease.InOutQuad));
            sequence.Insert(fadeOutStartTime, _shuffleImageRenderer.DOFade(0f, fadeDuration).SetEase(Ease.InQuad));
            sequence.Insert(fadeOutStartTime, _shuffleEffectRenderer.DOFade(0f, fadeDuration).SetEase(Ease.InQuad));

            sequence.OnPlay(() =>
            {
                if (pulseTween != null && pulseTween.IsActive())
                    pulseTween.Play();
            });
            sequence.OnPause(() =>
            {
                if (pulseTween != null && pulseTween.IsActive())
                    pulseTween.Pause();
            });
            sequence.OnComplete(CleanupShuffleVisuals);
            sequence.OnKill(CleanupShuffleVisuals);

            sequence.Pause();
            return sequence;
        }

        private void CacheShuffleVisualReferences()
        {
            if (_shuffleVisualInitialized)
                return;

            _shuffleEffectRenderer = _shuffleEffectTransform != null ? _shuffleEffectTransform.GetComponent<SpriteRenderer>() : null;
            _shuffleImageRenderer = _shuffleImageTransform != null ? _shuffleImageTransform.GetComponent<SpriteRenderer>() : null;
            _shuffleEffectInitialLocalRotation = _shuffleEffectTransform != null ? _shuffleEffectTransform.localRotation : Quaternion.identity;
            _shuffleImageInitialLocalRotation = _shuffleImageTransform != null ? _shuffleImageTransform.localRotation : Quaternion.identity;
            _shuffleEffectInitialLocalScale = _shuffleEffectTransform != null ? _shuffleEffectTransform.localScale : Vector3.one;

            _shuffleVisualInitialized = true;
        }

        private void RestoreShuffleVisualRotation()
        {
            if (_shuffleEffectTransform != null)
                _shuffleEffectTransform.localRotation = _shuffleEffectInitialLocalRotation;

            if (_shuffleImageTransform != null)
                _shuffleImageTransform.localRotation = _shuffleImageInitialLocalRotation;
        }

        private void RestoreShuffleVisualScale()
        {
            if (_shuffleEffectTransform != null)
                _shuffleEffectTransform.localScale = _shuffleEffectInitialLocalScale;
        }

        private void SetShuffleVisualAlpha(float alpha)
        {
            SetSpriteAlpha(_shuffleEffectRenderer, alpha);
            SetSpriteAlpha(_shuffleImageRenderer, alpha);
        }

        private void SetSpriteAlpha(SpriteRenderer target, float alpha)
        {
            if (target == null) return;
            Color color = target.color;
            color.a = alpha;
            target.color = color;
        }

        private void ShuffleList<T>(List<T> list)
        {
            if (list == null || list.Count <= 1) return;

            for (int i = list.Count - 1; i > 0; i--)
            {
                int randomIndex = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[randomIndex]) = (list[randomIndex], list[i]);
            }
        }

        private class ShuffleCupEntry
        {
            public StageFloor Floor;
            public CupHolder Cup;
            public Vector3 OriginalLocalPosition;
            public bool DestinationShouldOpen;
        }

        private bool TryHandleFingerOverlayPointerDown()
        {
            if (!Input.GetMouseButtonDown(0)) return false;
            if (UIUtil.IsPointerOverUI()) return true;

            CupHolder cup = null;
            bool hitCup = false;

            if (fingerItemOverlayController != null && fingerItemOverlayController.IsActive)
            {
                hitCup = fingerItemOverlayController.TryRaycastCup(Input.mousePosition, out cup);
            }
            else
            {
                Camera inputCamera = Camera.main;
                if (inputCamera != null)
                {
                    Ray ray = inputCamera.ScreenPointToRay(Input.mousePosition);
                    if (Physics.Raycast(ray, out RaycastHit hit))
                    {
                        cup = hit.collider != null ? hit.collider.GetComponentInParent<CupHolder>() : null;
                        hitCup = cup != null;
                    }
                }
            }

            if (!hitCup)
                return true;

            TryProcessFingerItemBurst(cup);
            return true;
        }

        /// <summary>
        /// 컵 클릭 시 버스트 연출의 진입점.
        /// 링크 컵홀더는 그룹 단위로 슬롯 여유를 확인한 뒤 순차적으로, 일반 컵은 단일 요청으로 처리한다.
        /// </summary>
        private void PlayBurstCupAnimation(CupHolder cup, int colorIndex, int ballCount)
        {
            if (BurstPositionList != null && BurstPositionList.Count > 0 && !IsCupHolderToBurst())
                return;

            //== 링크컵 처리 == 
            if (cup.GetIsLinkCupHolderFlag())
            {
                int groupId = cup.GetIsLinkGroupId();

                var linkedCups = cupHolderList
                    .Where(c => c != null && c.GetIsLinkCupHolderFlag() && c.GetIsLinkGroupId() == groupId)
                    .ToList();



                OccurDangerousEnviroment();

                linkedCups.Remove(cup);
                linkedCups.Insert(0, cup);

                float interval = GameManager.Instance.stage.directionProperty.fIntervalLinkCupHolder;

                for (int i = 0; i < linkedCups.Count; i++)
                {
                    var linkedCup = linkedCups[i];

                    float delay = i * interval;
                    int capturedColorIndex = linkedCup.GetCupBalls().colorIndex;
                    int capturedBallCount = linkedCup.GetCupBalls().ballCount;

                    if (linkedCup.GetIsHideFlag())
                    {
                        linkedCup.SetIsHideFlag(false);
                        linkedCup.SetColliderActive(false);
                        linkedCup.SetIsExitFlag(true);


                        dcUtil.DelayCallbackUnscaledTime(delay, () =>
                        {
                            linkedCup.SetLinkGroupObj(false);

                            if (!IsCupHolderToBurst())
                            {
                                linkedCup.SetIsExitFlag(false);
                                linkedCup.SetLinkedHolder(false);
                                linkedCup.ReleaseLinkedHolder();
                                linkedCup.OpenCupHolderAnimation();
                                return;
                            }

                            OpenAdjacentHideCupHolder(linkedCup);
                            PlaySingleBurstAnimation(linkedCup, capturedColorIndex, capturedBallCount, linkedCup.GetIsLinkCupHolderFlag());
                        });
                    }
                    else
                    {
                        dcUtil.DelayCallbackUnscaledTime(delay, () =>
                        {

                            linkedCup.SetLinkGroupObj(false);
                            PlaySingleBurstAnimation(linkedCup, capturedColorIndex, capturedBallCount, linkedCup.GetIsLinkCupHolderFlag());
                        });
                    }
                }
                return;
            }

            if (BurstPositionList == null || BurstPositionList.Count == 0)
            {
                ballSpawner.TriggerColorBurst(cup, colorIndex, ballCount);
                return;
            }

            OccurDangerousEnviroment(); //== 위험상황 연출 == 
            PlaySingleBurstAnimation(cup, colorIndex, ballCount);   //== 컵 버스트 요청 == 
        }

        /// <summary>
        /// 단일 컵의 버스트 요청을 생성해 레인 큐에 등록한다.
        /// 레인 시스템이 비활성인 경우 기존 즉시 버스트 방식으로 폴백한다.
        /// </summary>
        private void PlaySingleBurstAnimation(CupHolder cup, int colorIndex, int ballCount, bool IsLink = false)
        {
            EnsureBurstFlowInitialized();
            if (_activeBurstRequests.Length == 0)
            {
                // 버스트 포지션이 없으면 기존 즉시 생성으로 폴백
                cup?.PrepareBurstVisualBalls(colorIndex);
                ballSpawner.TriggerColorBurst(cup, colorIndex, ballCount, 0);
                return;
            }

            int lane = GetBurstLaneForClick();
            if (lane < 0) return;

            var request = new BurstCupRequest
            {
                Cup = cup,
                ColorIndex = colorIndex,
                BallCount = ballCount,
                LaneIndex = lane,
                IsTriggered = false,
            };

            if (!EnqueueBurstRequest(request, IsLink)) return;
            UpdateGameOverFlow();
        }

        /// <summary>
        /// 현재 활성 컵 + 아직 스폰 전 예약된 컵 수를 합산한다.
        /// 슬롯 가용성/오버플로우 판정의 기준 값으로 사용된다.
        /// </summary>
        private int GetActiveAndReservedCupCount()
        {
            int active = ballSpawner != null ? ballSpawner.ActiveCupCount : 0;
            return active + Mathf.Max(0, _reservedBurstCupCount);
        }

        public int GetOccupiedCupSlotCount()
        {
            return GetActiveAndReservedCupCount();
        }

        private void UpdateGuaranteedClearState()
        {
            bool isGuaranteedClear = IsGuaranteedClearConditionMet();
            if (_isGuaranteedClearState == isGuaranteedClear) return;

            _isGuaranteedClearState = isGuaranteedClear;
            GameManager.Instance?.SetGuaranteedClearSpeedActive(isGuaranteedClear);
        }

        private bool IsGuaranteedClearConditionMet()
        {
            if (_isLoseResultTriggered) return false;
            if (ballSpawner == null || _blockManager == null) return false;

            int maxCupSlotCount = ballSpawner.CupHolderPositionList != null
                ? ballSpawner.CupHolderPositionList.Count
                : 0;
            if (maxCupSlotCount <= 0) return false;

            var blocks = _blockManager.BlocksNative;
            if (!blocks.IsCreated || blocks.Length == 0) return false;

            bool hasAliveBlock = false;
            for (int i = 0; i < blocks.Length; i++)
            {
                if (!blocks[i].IsAlive) continue;
                hasAliveBlock = true;
                break;
            }

            if (!hasAliveBlock) return false;

            int remainingCupCount = GetRemainingCupCountForGuaranteedClear();
            if (remainingCupCount <= 0) return false;

            return remainingCupCount <= maxCupSlotCount;
        }

        private int GetRemainingCupCountForGuaranteedClear()
        {
            _remainingCupScratch.Clear();

            if (cupHolderList != null)
            {
                foreach (var cup in cupHolderList)
                {
                    if (cup == null) continue;
                    var (_, ballCount, isGetBalls) = cup.GetCupBalls();
                    if (ballCount <= 0 || isGetBalls) continue;
                    _remainingCupScratch.Add(cup);
                }
            }

            if (ballSpawner != null && ballSpawner.CupHolderQueue != null)
            {
                foreach (var cup in ballSpawner.CupHolderQueue)
                {
                    if (cup != null)
                        _remainingCupScratch.Add(cup);
                }
            }

            if (_activeBurstRequests != null)
            {
                foreach (var request in _activeBurstRequests)
                {
                    if (request?.Cup != null)
                        _remainingCupScratch.Add(request.Cup);
                }
            }

            int remainingPipeCupCount = 0;
            if (pipeList != null)
            {
                foreach (var pipe in pipeList)
                {
                    if (pipe?.colors == null) continue;
                    remainingPipeCupCount += pipe.colors.Count;
                }
            }

            return _remainingCupScratch.Count + remainingPipeCupCount;
        }

        /// <summary>
        /// 버스트 레인 처리에 필요한 런타임 자료구조를 1회 초기화한다.
        /// </summary>
        private void EnsureBurstFlowInitialized()
        {
            if (_burstFlowInitialized) return;

            int laneCount = BurstPositionList != null ? BurstPositionList.Count : 0;
            if (laneCount <= 0)
            {
                _activeBurstRequests = Array.Empty<BurstCupRequest>();
                _burstFlowInitialized = true;
                return;
            }

            _activeBurstRequests = new BurstCupRequest[laneCount];

            _burstFlowInitialized = true;
            if (_focusedBurstLane < 0)
                _focusedBurstLane = FindFirstAvailableBurstLane();
            SyncVisualFocusArrowToLogicalTarget();
        }

        /// <summary>
        /// <see cref="BallSpawner.TryAppendCupSlot"/> 후 레인 수가 늘어났을 때 버스트용 배열을 확장합니다.
        /// </summary>
        public void OnCupHolderSlotCountChanged()
        {
            RefreshSlotCountUI();

            int laneCount = BurstPositionList != null ? BurstPositionList.Count : 0;
            if (laneCount <= 0) return;

            if (!_burstFlowInitialized)
            {
                EnsureBurstFlowInitialized();
                return;
            }

            if (_activeBurstRequests.Length >= laneCount) return;

            int oldLen = _activeBurstRequests.Length;
            Array.Resize(ref _activeBurstRequests, laneCount);
            for (int i = oldLen; i < laneCount; i++)
                _activeBurstRequests[i] = null;
            if (_focusedBurstLane < 0)
            {
                _focusedBurstLane = FindFirstAvailableBurstLane();
                SyncVisualFocusArrowToLogicalTarget();
            }
        }

        /// <summary>
        /// 신규 버스트 요청을 적절한 레인으로 배치한다.
        /// 사용 가능한 CupHolder 슬롯(활성 버스트 없음)이 없으면 false.
        /// </summary>
        private bool EnqueueBurstRequest(BurstCupRequest request, bool IsLink = false)
        {
            if (request == null || request.Cup == null) return false;

            int lane = request.LaneIndex;
            if (!IsLaneAvailableForNewBurstClick(lane)) return false;

            _reservedBurstCupCount++;

            ActivateBurstRequest(request, IsLink);
            _focusedBurstLane = FindFirstAvailableBurstLane();
            _pendingVisualFocusRefreshCount++;
            return true;
        }

        private void SyncVisualFocusArrowToLogicalTarget()
        {
            _visualFocusedBurstLane = _focusedBurstLane;
            RefreshFocusArrow();
        }

        private void RefreshVisualFocusArrowOnCupArrival()
        {
            if (_pendingVisualFocusRefreshCount <= 0) return;

            _pendingVisualFocusRefreshCount--;
            SyncVisualFocusArrowToLogicalTarget();
        }

        public void RefreshFocusArrow()
        {
            Transform slotTr = BurstPositionList != null &&
                _visualFocusedBurstLane >= 0 &&
                _visualFocusedBurstLane < BurstPositionList.Count
                ? BurstPositionList[_visualFocusedBurstLane]
                : null;
            if (slotTr == null)
                _visualFocusedBurstLane = -1;

            RefreshFocusedCanonHighlight();

            bool shouldShowArrow =
                focusArrowPrefab != null &&
                _visualFocusedBurstLane >= 0 &&
                slotTr != null;

            if (!shouldShowArrow)
            {
                _focusArrowInstance?.Hide(() =>
                {
                    if (_focusArrowInstance != null)
                        Destroy(_focusArrowInstance.gameObject);
                    _focusArrowInstance = null;
                });
                return;
            }

            if (_focusArrowInstance == null)
            {
                _focusArrowInstance = Instantiate(focusArrowPrefab);
                _focusArrowInstance.Show(slotTr);
            }
            else
            {
                _focusArrowInstance.MoveTo(slotTr);
            }
        }

        public void RefreshFocusTargetWhenCurrentLaneFolded(Transform foldedSlotTransform)
        {
            if (_focusedBurstLane < 0) return;
            if (foldedSlotTransform == null) return;
            if (BurstPositionList == null || _focusedBurstLane >= BurstPositionList.Count) return;
            if (BurstPositionList[_focusedBurstLane] != foldedSlotTransform) return;
            if (!IsLaneAvailableForNewBurstClick(_focusedBurstLane)) return;
            if (!IsBurstLaneCanonFolded(_focusedBurstLane)) return;

            int unfoldedLane = FindFirstAvailableUnfoldedBurstLane();
            if (unfoldedLane >= 0)
                _focusedBurstLane = unfoldedLane;

            if (_pendingVisualFocusRefreshCount <= 0)
                SyncVisualFocusArrowToLogicalTarget();
        }

        private void RefreshFocusedCanonHighlight()
        {
            CanonObject targetCanon = null;
            if (conveyor != null &&
                _visualFocusedBurstLane >= 0 &&
                conveyor.TryGetCanonForSlot(_visualFocusedBurstLane, out CanonObject resolvedCanon))
            {
                targetCanon = resolvedCanon;
            }

            if (_focusedCanonHighlight == targetCanon)
            {
                _focusedCanonHighlight?.SetFocusOutlineHighlighted(true);
                return;
            }

            if (_focusedCanonHighlight != null)
                _focusedCanonHighlight.SetFocusOutlineHighlighted(false);

            _focusedCanonHighlight = targetCanon;

            if (_focusedCanonHighlight != null)
                _focusedCanonHighlight.SetFocusOutlineHighlighted(true);
        }

        private void ClearFocusedCanonHighlight()
        {
            if (_focusedCanonHighlight == null) return;

            _focusedCanonHighlight.SetFocusOutlineHighlighted(false);
            _focusedCanonHighlight = null;
        }

        private void HandleBurstFocusRecoveryOnQueueChanged()
        {
            if (_focusedBurstLane >= 0) return;

            int newLane = FindFirstAvailableBurstLane();
            if (newLane < 0) return;

            _focusedBurstLane = newLane;
            if (_pendingVisualFocusRefreshCount <= 0)
                SyncVisualFocusArrowToLogicalTarget();
        }

        /// <summary>
        /// 레인에 요청을 활성 상태로 올리고 컵 이동/연출을 시작한다.
        /// 버스트 포지션이 없으면 즉시 스폰 트리거로 넘어간다.
        /// </summary>
        private void ActivateBurstRequest(BurstCupRequest request, bool IsLink = false)
        {
            if (request == null || request.Cup == null) return;

            int lane = request.LaneIndex;
            if (lane < 0 || lane >= _activeBurstRequests.Length) return;

            _activeBurstRequests[lane] = request;
            request.Cup.PrepareBurstVisualBalls(request.ColorIndex);

            Transform burstPos = BurstPositionList != null && lane < BurstPositionList.Count
                ? BurstPositionList[lane]
                : null;
            if (burstPos == null)
            {
                RefreshVisualFocusArrowOnCupArrival();
                TriggerBurstRequest(request, lane);
                return;
            }

            float moveDuration = directionProperty.fBurstCupMoveDuration;
            AnimationCurve moveCurve = directionProperty.burstCupMoveCurve;
            float originCupHolderSize = 0.575f;
            Vector3 burstLocalOffset = ballSpawner != null ? ballSpawner.BurstCupLocalOffset : Vector3.zero;
            MoveCupUnderSlotTransform(
                request.Cup,
                burstPos,
                burstLocalOffset,
                moveDuration,
                moveCurve,
                originCupHolderSize,
                () => StartBurstTiltAndTrigger(request), IsLink);
        }

        /// <summary>
        /// 슬롯 이동이 끝난 뒤에만 호출된다. 기울기 시작 시점의 fold 여부에 따라 스폰 시점만 다르게 한다:
        /// unfold(또는 캐논 미매칭 폴백)이면 기울기 트윈 직전에 스폰, fold이면 해당 캐논 <see cref="CanonObject.OnUnfolded"/> 시 스폰.
        /// 이동 중에는 이 경로가 호출되지 않으므로 스폰도 불가능하다.
        /// </summary>
        private void StartBurstTiltAndTrigger(BurstCupRequest request)
        {
            if (request == null || request.Cup == null) return;

            RefreshVisualFocusArrowOnCupArrival();

            float tiltAngle = directionProperty.fBurstCupTiltAngle;
            float tiltReturnDuration = directionProperty.fBurstCupTiltReturnDuration;
            float burstTotalDuration = ballSpawner.BurstTotalDuration;

            CupHolder cup = request.Cup;
            Quaternion originalWorldRot = cup.transform.rotation;
            float tiltSign = 1f;
            Vector3 fullTiltEuler = new Vector3(tiltSign * tiltAngle, 0f, 0f);

            request.TiltFollowUpScheduled = true;
            request.TiltTweenComplete = false;
            request.BurstPunchFollowUpStarted = false;

            int lane = request.LaneIndex;
            bool foldedAtTiltStart = lane >= 0 && IsBurstLaneCanonFolded(lane);
            CanonObject canonForSlot = null;
            bool waitForCanonUnfold = foldedAtTiltStart &&
                conveyor != null &&
                conveyor.TryGetCanonForSlot(lane, out canonForSlot) &&
                canonForSlot != null;
            if (waitForCanonUnfold)
            {
                request.BurstUnfoldCanon = canonForSlot;
                Action handler = () => OnBurstCanonUnfolded(request, lane);
                request.BurstUnfoldHandler = handler;
                canonForSlot.OnUnfolded += handler;
            }
            else
            {
                TriggerBurstRequest(request, lane);
            }

            var tiltTween = cup.transform.DORotate(
                originalWorldRot.eulerAngles + fullTiltEuler, burstTotalDuration).SetEase(Ease.OutCubic);
            tiltTween.OnComplete(() =>
            {
                if (request == null || request.Cup == null) return;
                request.TiltTweenComplete = true;
                TryStartBurstPunchFollowUp(request, tiltReturnDuration);
            });
        }

        private void OnBurstCanonUnfolded(BurstCupRequest request, int lane)
        {
            if (request == null) return;
            if (_activeBurstRequests == null || lane < 0 || lane >= _activeBurstRequests.Length) return;
            if (_activeBurstRequests[lane] != request) return;
            if (request.IsTriggered) return;

            CancelBurstUnfoldSubscription(request);
            TriggerBurstRequest(request, lane);
        }

        private void CancelBurstUnfoldSubscription(BurstCupRequest request)
        {
            if (request == null || request.BurstUnfoldCanon == null || request.BurstUnfoldHandler == null) return;
            request.BurstUnfoldCanon.OnUnfolded -= request.BurstUnfoldHandler;
            request.BurstUnfoldCanon = null;
            request.BurstUnfoldHandler = null;
        }

        /// <summary>기울기 트윈이 끝난 뒤이며 이미 스폰이 시작된 경우에만 레일 대기·펀치 연출을 시작한다.</summary>
        private void TryStartBurstPunchFollowUp(BurstCupRequest request, float tiltReturnDuration)
        {
            if (request == null || request.Cup == null) return;
            if (!request.TiltFollowUpScheduled) return;
            if (!request.IsTriggered) return;
            if (request.BurstPunchFollowUpStarted) return;
            if (!request.TiltTweenComplete) return;
            request.BurstPunchFollowUpStarted = true;
            int railIndex = request.LaneIndex >= 0 ? request.LaneIndex : 0;
            StartCoroutine(WaitPendingRailStartAndPunch(request.Cup, tiltReturnDuration, railIndex));
        }

        /// <summary>
        /// 중복 실행을 방지하며 버스트 스폰을 실행하고,
        /// 완료 콜백에서 레인 점유 상태를 해제할 수 있도록 연결한다.
        /// </summary>
        private void TriggerBurstRequest(BurstCupRequest request, int lane)
        {
            if (request == null || request.Cup == null) return;
            if (request.IsTriggered) return;

            if (lane >= 0 && IsBurstLaneCanonFolded(lane))
                return;

            request.IsTriggered = true;
            _reservedBurstCupCount = Mathf.Max(0, _reservedBurstCupCount - 1);
            ballSpawner.TriggerColorBurst(
                request.Cup,
                request.ColorIndex,
                request.BallCount,
                request.LaneIndex,
                () => OnBurstSpawnFinished(request, lane));
            if (lane >= 0 && lane < _activeBurstRequests.Length)
                _activeBurstRequests[lane] = request;

            TryStartBurstPunchFollowUp(request, directionProperty.fBurstCupTiltReturnDuration);
        }

        /// <summary>
        /// 버스트 스폰 완료 후 현재 레인을 비운다.
        /// </summary>
        private void OnBurstSpawnFinished(BurstCupRequest request, int lane)
        {
            if (lane < 0 || lane >= _activeBurstRequests.Length) return;
            if (_activeBurstRequests[lane] == request)
                _activeBurstRequests[lane] = null;

            TryResumeConveyor();
        }

        private void TryResumeConveyor()
        {
            if (conveyor == null) return;
            for (int i = 0; i < _activeBurstRequests.Length; i++)
            {
                if (_activeBurstRequests[i] != null) return;
            }

            //conveyor.isStop = false;
            conveyor.conveyorTimeScale = 1f;
        }

        /// <summary>
        /// 스폰 전(unfold 대기 등) 버스트 요청만 취소하고 해당 컵을 제거한다. 이미 스폰이 시작된 레인은 건드리지 않는다.
        /// </summary>
        private void CancelPendingBurstRequestsAndDestroyCups()
        {
            DestroyFocusArrowImmediate();
            if (_activeBurstRequests == null || _activeBurstRequests.Length == 0) return;
            for (int lane = 0; lane < _activeBurstRequests.Length; lane++)
            {
                var req = _activeBurstRequests[lane];
                if (req == null) continue;
                if (req.IsTriggered) continue;
                var cup = req.Cup;
                CancelBurstUnfoldSubscription(req);
                _activeBurstRequests[lane] = null;
                if (cup != null)
                {
                    cup.transform.DOKill(false);
                    Destroy(cup.gameObject);
                }
                _reservedBurstCupCount = Mathf.Max(0, _reservedBurstCupCount - 1);
            }
            TryResumeConveyor();
        }

        /// <summary>
        /// 컵을 <paramref name="slotParent"/>의 자식으로 두고, 슬롯 로컬 좌표 기준으로 이동/스케일 트윈한다.
        /// (컨베이어 Canon 등 이동하는 슬롯과 함께 월드 위치가 자연스럽게 맞도록 월드 고정 이동을 쓰지 않는다.)
        /// </summary>
        private void MoveCupUnderSlotTransform(
    CupHolder cup,
    Transform slotParent,
    Vector3 localTargetPosition,
    float moveDuration,
    AnimationCurve moveCurve,
    float targetScale,
    Action onComplete = null,
    bool IsLink = false)
        {
            if (cup == null || slotParent == null) return;

            cup.transform.SetParent(slotParent, true);
            cup.transform.DOKill(false);

            Sequence seq = DOTween.Sequence();

            if (moveCurve != null && moveCurve.length > 0)
            {
                seq.Append(cup.transform.DOLocalMove(localTargetPosition, moveDuration).SetEase(moveCurve));
                seq.Join(cup.transform.DOScale(targetScale, moveDuration).SetEase(Ease.Linear));
            }
            else
            {
                seq.Append(cup.transform.DOLocalMove(localTargetPosition, moveDuration).SetEase(Ease.OutQuad));
                seq.Join(cup.transform.DOScale(targetScale, moveDuration).SetEase(Ease.Linear));
            }

            if (IsLink)
            {
                Vector3 openEuler = new Vector3(-14, 0, 0f);
                cup.SetIsHideFlag(false);
                cup.SetColliderActive(false);
                cup.UpdateCupCountText();
                cup.CupCountTextActive(true);
                cup.AddCupOutlineColor();
                float flipDuration = moveDuration * 0.8f;
                seq.Join(cup.transform.DOLocalRotate(openEuler, flipDuration).SetEase(Ease.OutCubic));
            }

            if (onComplete != null)
                seq.OnComplete(() => onComplete.Invoke());
        }

        /// <summary>
        /// 매 프레임: 컵 참조가 사라진 레인만 정리한다. 버스트 스폰은 이동 완료 후 기울기·캐논 unfold 경로에서만 시작한다.
        /// </summary>
        private void ProcessBurstLaneQueues()
        {
            if (!_burstFlowInitialized) return;
            if (_activeBurstRequests == null || _activeBurstRequests.Length == 0) return;

            for (int lane = 0; lane < _activeBurstRequests.Length; lane++)
            {
                var active = _activeBurstRequests[lane];
                if (active == null) continue;

                if (active.Cup == null)
                {
                    if (!active.IsTriggered)
                        _reservedBurstCupCount = Mathf.Max(0, _reservedBurstCupCount - 1);
                    CancelBurstUnfoldSubscription(active);
                    _activeBurstRequests[lane] = null;
                    continue;
                }
            }
        }

        /// <summary>
        /// 슬롯 오버플로우 판정을 위해 추적 대상 컵 수를 중복 없이 계산한다.
        /// (활성 버스트 컵 + 스포너 큐의 컵을 HashSet으로 집계)
        /// </summary>
        private int GetTrackedCupCountForOverflow()
        {
            _trackedCupScratch.Clear();

            if (ballSpawner != null && ballSpawner.CupHolderQueue != null)
            {
                for (int i = 0; i < ballSpawner.CupHolderQueue.Count; i++)
                {
                    var cup = ballSpawner.CupHolderQueue[i];
                    if (cup != null)
                        _trackedCupScratch.Add(cup);
                }
            }

            if (_activeBurstRequests != null)
            {
                for (int i = 0; i < _activeBurstRequests.Length; i++)
                {
                    var active = _activeBurstRequests[i];
                    if (active == null || active.Cup == null) continue;
                    _trackedCupScratch.Add(active.Cup);
                }
            }

            return _trackedCupScratch.Count;
        }

        /// <summary>
        /// 게임오버 조건을 평가하고, 유예 UI/최종 패배 팝업 흐름을 처리한다.
        /// </summary>
        private void UpdateGameOverFlow()
        {
            if (_isLoseResultTriggered) return;

            bool overflow = IsBurstOverflowGameOverConditionMet();
            bool shouldCheckNoBreakable = _isGameOverGraceActive || _isNoBreakableCheckPending;
            bool noBreakable = false;

            if (shouldCheckNoBreakable)
            {
                _isNoBreakableCheckPending = false;
                noBreakable = IsNoBreakableBlockGameOverConditionMet();
            }

            PendingGameOverReason reason = ResolvePendingGameOverReason(overflow, noBreakable);

            if (reason == PendingGameOverReason.None)
            {
                CancelPendingGameOverGrace();
                return;
            }

            if (!_isGameOverGraceActive)
            {
                StartPendingGameOverGrace(reason);
                return;
            }

            _pendingGameOverReason = reason;
            _gameOverGraceRemaining -= Time.deltaTime;
            ShowPendingGameOverUI();

            if (_gameOverGraceRemaining <= 0f)
            {
                TriggerLoseResultPopup();
            }
        }

        private void OnBlockStateChanged(Vector3 pos, CellType type, HpBlockTemplate template, StageColorEntry entry, Quaternion rot)
        {
            RequestNoBreakableCheck();
        }

        /// <summary>
        /// 블록 상태/컵 큐 변경 시 '깨질 블록 없음' 판정을 다음 프레임으로 지연 요청한다.
        /// </summary>
        private void RequestNoBreakableCheck()
        {
            if (_isLoseResultTriggered) return;
            _isNoBreakableCheckPending = true;
        }

        private PendingGameOverReason ResolvePendingGameOverReason(bool overflow, bool noBreakable)
        {
            if (overflow) return PendingGameOverReason.Overflow;
            if (noBreakable) return PendingGameOverReason.NoBreakableBlock;
            return PendingGameOverReason.None;
        }

        /// <summary>
        /// 추적 컵 수가 슬롯 수용량을 초과하면 게임오버 조건으로 본다.
        /// </summary>
        private bool IsBurstOverflowGameOverConditionMet()
        {
            if (_isLoseResultTriggered) return false;
            if (ballSpawner == null) return false;

            int capacity = ballSpawner.CupHolderPositionList != null
                ? ballSpawner.CupHolderPositionList.Count
                : 0;
            if (capacity <= 0) return false;

            int trackedCupCount = GetTrackedCupCountForOverflow();
            return trackedCupCount > capacity;
        }

        /// <summary>
        /// 컵 슬롯이 가득 찬 상태에서 어떤 컵 색도 유효 블록을 깰 수 없으면 게임오버 조건으로 본다.
        /// </summary>
        private bool IsNoBreakableBlockGameOverConditionMet()
        {
            if (_isLoseResultTriggered) return false;
            if (ballSpawner == null || _blockManager == null) return false;
            if (ballSpawner.CupHolderPositionList == null || ballSpawner.CupHolderPositionList.Count == 0) return false;
            if (ballSpawner.ActiveCupCount < ballSpawner.CupHolderPositionList.Count) return false;
            if (!_blockManager.BlocksNative.IsCreated || _blockManager.BlocksNative.Length == 0) return false;
            if (ballSpawner.CupHolderQueue == null || ballSpawner.CupHolderQueue.Count == 0) return false;

            bool noneBreakableBlock = true;

            for (int i = 0; i < ballSpawner.CupHolderQueue.Count; i++)
            {
                CupHolder cup = ballSpawner.CupHolderQueue[i];
                if (cup == null) return false;

                int cupColorIndex = BallManager.ClampColorIndex(cup.colorIndex);
                if (HasBreakableBlockForCupColor(cupColorIndex))
                {
                    return false;
                }
            }

            return noneBreakableBlock;
        }

        /// <summary>
        /// 입력 색상 기준으로 실제로 피해 가능한(생존/도달 가능/피해 가능) 블록이 존재하는지 검사한다.
        /// </summary>
        private bool HasBreakableBlockForCupColor(int cupColorIndex)
        {
            var blocks = _blockManager.BlocksNative;
            for (int i = 0; i < blocks.Length; i++)
            {
                BlockData blk = blocks[i];
                if (!blk.IsAlive || blk.IsCoveredByStone) continue;
                if (blk.ColorIndex != cupColorIndex) continue;
                if (!_blockManager.CanBallDamageBlock(i, cupColorIndex)) continue;
                if (!_blockManager.IsBlockReachable(i)) continue;
                return true;
            }

            return false;
        }

        /// <summary>
        /// 중복 호출을 막고 인게임 패배 결과 팝업을 연다.
        /// </summary>
        private void TriggerLoseResultPopup()
        {
            if (_isLoseResultTriggered) return;
            _isLoseResultTriggered = true;
            _isGuaranteedClearState = false;
            GameManager.Instance?.SetGuaranteedClearSpeedActive(false);
            CancelPendingGameOverGrace();
            CancelPendingBurstRequestsAndDestroyCups();
            InGameUI.Instance?.PrepareForGameResultPopup();
            InGameUI.Instance?.popupUI?.OpenInGameLoseResultPopup();
        }

        public void ContinueAfterLoseResult()
        {
            _isLoseResultTriggered = false;
            _isGuaranteedClearState = false;
            GameManager.Instance?.SetGuaranteedClearSpeedActive(false);
            CancelPendingGameOverGrace();
            RequestNoBreakableCheck();
            RefreshSlotCountUI();
        }

        private void StartPendingGameOverGrace(PendingGameOverReason reason)
        {
            _isGameOverGraceActive = true;
            _pendingGameOverReason = reason;
            _gameOverGraceRemaining = Mathf.Max(0f, gameOverGraceDuration);
            ShowPendingGameOverUI();
        }

        private void CancelPendingGameOverGrace()
        {
            _isGameOverGraceActive = false;
            _gameOverGraceRemaining = 0f;
            _pendingGameOverReason = PendingGameOverReason.None;
            InGameUI.Instance?.HideGameOverGraceUI();
        }

        private void ShowPendingGameOverUI()
        {
            InGameUI.Instance?.ShowGameOverGraceUI(
                Mathf.Max(0f, _gameOverGraceRemaining),
                Mathf.Max(0f, gameOverGraceDuration),
                GetPendingGameOverMessage(_pendingGameOverReason));
        }

        private string GetPendingGameOverMessage(PendingGameOverReason reason)
        {
            return reason switch
            {
                PendingGameOverReason.Overflow => "더 이상 컵 슬롯이 없습니다",
                PendingGameOverReason.NoBreakableBlock => "부술 수 있는 블럭이 없습니다",
                _ => string.Empty,
            };
        }

        /// <summary>
        /// 지정 레일 시작 지연이 해소될 때까지 기다린 뒤 컵의 펀치 스케일 연출을 재생한다.
        /// </summary>
        private IEnumerator WaitPendingRailStartAndPunch(CupHolder cup, float tiltReturnDuration, int railIndex)
        {
            if (ballSpawner == null || cup == null) yield break;

            while (ballSpawner.HasPendingRailStartDelayAtSegmentZero(railIndex))
                yield return null;

            if (cup == null) yield break;
            if (!cup.gameObject.activeInHierarchy) yield break;

            // rail 0번 시작점에서 대기 중이던 공이 모두 출발한 뒤 컵 후속 연출 실행
            cup.transform.DOPunchScale(cup.transform.localScale * 0.3f, tiltReturnDuration, 1, 0.5f);
        }

        public void Init()
        {
            ExitFingerItemMode();
            ExitSuperCupItemMode();
            CancelPendingBurstRequestsAndDestroyCups();
            ResetBurstFlowState();
            _isGuaranteedClearState = false;
            GameManager.Instance?.ResetManagedTimeScale();
            conveyor?.ResetRuntimeAddedCanons();
            ClearStage();               //== 리스트와 생성된 컵홀더 초기화 함수 ==   
            SetFirstTouchFlag(false);   //== 첫 터치가 이루어졌는지 처리 함수 ==
            GetStageColorize();     //== Stage_Frames 컬러라이즈 처리 함수 ==
            GetHolderData();        //== 데이터에서 컵홀더 처리 함수==
            GameManager.Instance?.RegisterStageInitialCupSlotCount();   //== 추가슬롯관련 초기화 함수 ==
            EnsureBurstFlowInitialized();
            RefreshSlotCountUI();   //== 슬롯 카운트 리셋 함수 ==
        }

        public void RefreshSlotCountUI()
        {
            if (slotCount_Text == null) return;

            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                slotCount_Text.text = "0/0";
                return;
            }

            int currentSlotCount = gameManager.GetCurrentCupSlotCount();
            int maxSlotCount = gameManager.GetMaxCupSlotCount();
            slotCount_Text.text = $"{currentSlotCount}/{maxSlotCount}";
        }

        /// <summary>
        /// 스테이지 재초기화 시 버스트 레인 상태/예약 카운터/패배 플래그를 모두 초기화한다.
        /// </summary>
        private void ResetBurstFlowState()
        {
            DestroyFocusArrowImmediate();
            _reservedBurstCupCount = 0;
            _burstFlowInitialized = false;
            _pendingVisualFocusRefreshCount = 0;
            _isLoseResultTriggered = false;
            _isNoBreakableCheckPending = false;
            _isGameOverGraceActive = false;
            _gameOverGraceRemaining = 0f;
            _pendingGameOverReason = PendingGameOverReason.None;
            _activeBurstRequests = Array.Empty<BurstCupRequest>();
            InGameUI.Instance?.HideGameOverGraceUI();
        }

        private void DestroyFocusArrowImmediate()
        {
            ClearFocusedCanonHighlight();
            _focusedBurstLane = -1;
            _visualFocusedBurstLane = -1;
            _pendingVisualFocusRefreshCount = 0;
            if (_focusArrowInstance == null) return;
            _focusArrowInstance.transform.DOKill(false);
            _focusArrowInstance.gameObject.SetActive(false);
            Destroy(_focusArrowInstance.gameObject);
            _focusArrowInstance = null;
        }

        //== 스테이지 시작시, 리셋 하는 함수 == 
        public void ClearStage()
        {
            DestroyWallList();
            DestroyList(stageFloorLists);
            DestroyList(cupHolderList);
            DestroyList(pipeList);
            DestroyList(lockList);
            DestroyList(cupHolderStoneList);
            DestroyList(gimmickList);
        }

        private void DestroyWallList()
        {
            foreach (var item in wallLists)
                if (item != null) DestroyImmediate(item.gameObject);
            wallLists.Clear();
        }

        private void DestroyList<T>(List<T> list) where T : Component
        {
            foreach (var item in list)
                if (item != null) DestroyImmediate(item.gameObject);
            list.Clear();
        }

        //== 슬롯이 ?개 남아있을때, 위험상황 UI 연출 함수==
        public void OccurDangerousEnviroment()
        {
            int emptySlotCount = 0;
            for (int i = 0; i < ballSpawner.CupHolderQueue.Count; i++)
                if (ballSpawner.CupHolderQueue[i] == null) emptySlotCount++;
            int availableSlots = (ballSpawner.CupHolderPositionList.Count - GetActiveAndReservedCupCount());

            // if (availableSlots <= 1)
            //     InGameUI.Instance.DangerousEnviromentActive(true);
            // else
            //     InGameUI.Instance.DangerousEnviromentActive(false);
        }


        //== 데이터에서 들고오는 함수 ==
        private void GetHolderData()
        {
#if UNITY_EDITOR
            if (GameInfo.Instance == null)
            {
                GameManager.Instance.currentStageIndex = 1;
            }
            else
            {
                GameManager.Instance.currentStageIndex = GameInfo.Instance.CurrentStage.Value;
            }
#else
            GameManager.Instance.currentStageIndex = GameInfo.Instance.CurrentStage.Value;
#endif
            var cells = GameManager.Instance.gameBlockStageProeprty.cupHolderData.cupHolderInfoList[GameManager.Instance.currentStageIndex - 1].cells;
            var paintData = GameManager.Instance.gameBlockStageProeprty.cupHolderData.cupHolderInfoList[GameManager.Instance.currentStageIndex - 1];
            //== 첫줄 계산 == 
            _firstRowCount = 0;
            foreach (var db in cells)
                if (db.holderType == HolderType.CupHolderSlot && Mathf.Approximately(db.position.x, 0f))
                    _firstRowCount++;


            //== 최소,최대 X Z 값 계산
            float zOffset = (_firstRowCount % 2 != 0 && _firstRowCount != 7) ? 1f : 0f;
            float minX = float.MaxValue, maxX = float.MinValue;
            float minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var db in cells)
            {
                Vector3 p = db.position + new Vector3(0f, 0f, zOffset);
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.z < minZ) minZ = p.z;
                if (p.z > maxZ) maxZ = p.z;
            }

            //== 셀단위 설정 == 
            foreach (var db in cells)
            {
                Vector3 pos = db.position + new Vector3(0f, 0f, zOffset);
                switch (db.holderType)
                {
                    case HolderType.Empty:
                        SpawnFloor(db, pos);        //== 빈슬롯 생성 함수 == 
                        break;
                    case HolderType.CupHolderSlot: SpawnCupHolder(db, pos); break;      //== 컵홀더 생성 함수== 
                    case HolderType.Wall:
                        if (db.IsUp) SpawnWall(WallUpTable(db.wallUpDirectionType), pos, db);   //== 벽 DB에서 가져와 벽 생성하는 함수(첫줄처리) ==
                        if (db.IsMiddle) SpawnWall(WallMiddleTable(db.wallDirectionType), pos, db); //== 벽 DB에서 가져와 벽 생성하는 함수(첫줄을 제외한 전부) ==
                        if (db.IsDown) SpawnWall(WallDownTable(db.wallDownDirectionType), pos, db);
                        break;
                    case HolderType.Pipe: GimmickUnderFloor(db, pos); SpawnPipes(db, pos); break;   //== 파이프 기믹 생성함수 (DB에 없는 바닥 생성)== 
                    case HolderType.Lock: GimmickUnderFloor(db, pos); SpawnLocks(db, pos); break;   //== 자물쇠 기믹 생성함수 (DB에 없는 바닥 생성)==
                    case HolderType.Stone: GimmickUnderFloor(db, pos); SpawnStone(db, pos); break;  //== 돌 기믹 생성함수 (DB에 없는 바닥 생성) ==
                    case HolderType.Hammer: GimmickUnderFloor(db, pos); SpawnHammer(db, pos); break;//== 망치 기믹 생성함수 (DB에 없는 바닥 생성) ==
                    case HolderType.LongKey:
                        GimmickUnderFloor(db, pos);
                        SpawnLongKeyHeader(db, pos, cells);     //== 긴 열쇠 생성함수 (DB에 없는 바닥 생성)== 
                        break;
                }
            }


            //== 여유분 벽 생성 ==
            SpawnBorderWalls(minX, maxX, minZ, maxZ);
            //== 컬러체인지 컵 설정 == 
            GetColorChangeCup();
            //== 해당 스테이지 하단 사이즈 조정==
            AdjustHolderSize();
            //== 링크 블럭 로프 생성 == 
            AnalyzeLinkGroups();
            
            OpenIsolatedHiddenCupHolders();

            CheckAllPipeFrontCells();
        }


        /// <summary>
        /// == 기획 변경 -> 첫줄이 없더라도 빈 슬롯이 있으면 열린 컵이 됨 ==
        /// </summary>
        private void OpenIsolatedHiddenCupHolders()
        {
            foreach (var cup in cupHolderList)
            {
                if (cup == null) continue;
                if (!cup.GetIsHideFlag()) continue;

                var floor = stageFloorLists.Find(f => f.GetCupHolder() == cup);
                if (floor == null) continue;


                if (IsFloorGimmickFree(floor))
                {
                    cup.SetIsHideFlag(false);
                    cup.OpenCupHolderAnimation();
                }
            }
        }

        private bool IsFloorGimmickFree(StageFloor floor)
        {
            if (floor == null) return false;

            Vector3 origin = floor.transform.localPosition;

            foreach (var dir in AdjacentDirections)
            {
                var adj = stageFloorLists.Find(s =>
                    Vector3.Distance(s.transform.localPosition, origin + dir) < 0.01f);

                // 인접 슬롯 없음 = 벽 = 이 방향은 막힘, 다음 방향 체크
                if (adj == null) continue;

                // SlotB = 막힘, 다음 방향 체크
                if (adj.GetIsSlotB()) continue;

                // 기믹 있음 = 막힘, 다음 방향 체크
                if (adj.GetPipeHolder() != null) continue;
                if (adj.GetLockHolder() != null) continue;
                if (adj.GetHammerHolder() != null) continue;
                if (adj.GetStoneHolder() != null) continue;
                if (adj.GetLongKeyHeadHolder() != null) continue;
                if (adj.GetLongKeyHolder() != null) continue;

                // 다른 컵홀더 있음 = 막힘, 다음 방향 체크
                if (adj.GetCupHolder() != null) continue;

                // 이 방향은 뚫려있음 = 하나라도 열려있으면 open
                return true;
            }

            // 네 방향 전부 막혀있음 = Hide 유지
            return false;
        }
        //== 스테이지 상단 프레임쪽 난이도에 따른 설정 == 
        private void GetStageColorize()
        {
            GameManager.Instance.stageColorize.GetStageColorize();
        }

        private void SpawnFloor(CellEntry db, Vector3 pos)
        {
            Transform objSlot = Spawn(prefabProperty.floorPrefab, pos, HolderType.CupHolderSlot);
            var floor = objSlot.GetComponent<StageFloor>();
            if (floor == null) return;
            floor.SetCupHolderSlotB(db.IsEmptyB);
            stageFloorLists.Add(floor);
        }

        private void SpawnBorderWalls(float minX, float maxX, float minZ, float maxZ)
        {
            const float step = 2f;
            float borderOffSet = 5f;
            float wallY = directionProperty.fStageWallHeight;

            for (int i = 1; i <= borderOffSet; i++)
            {
                float z = minZ - step * i;
                for (float x = minX; x <= maxX + step * borderOffSet + 0.01f; x += step)
                    SpawnBorderWall(new Vector3(x, wallY, z), Mathf.Approximately(x, minX));
            }

            for (int i = 1; i <= borderOffSet; i++)
            {
                float z = maxZ + step * i;
                for (float x = minX; x <= maxX + step * borderOffSet + 0.01f; x += step)
                    SpawnBorderWall(new Vector3(x, wallY, z), Mathf.Approximately(x, minX));
            }

            for (int i = 1; i <= borderOffSet; i++)
            {
                float x = maxX + step * i;
                for (float z = minZ - step * 3; z <= maxZ + step * borderOffSet + 0.01f; z += step)
                    SpawnBorderWall(new Vector3(x, wallY, z), false);
            }
        }


        //== 하단 컵홀더 갯수에 따른 하단 벽, 홀더 부분 OffSet적용 == 
        private void AdjustHolderSize()
        {
            var stage = GameManager.Instance.gameBlockStageProeprty.cupHolderData.cupHolderInfoList[GameManager.Instance.currentStageIndex - 1];

            _maxRowCount = stageFloorLists.GroupBy(s => s.transform.localPosition.x).Max(g => g.Count());
#if UNITY_EDITOR
            Debug.Log($"최대 컵홀더 가로길이 : {_maxRowCount}");
#endif
            float stageScale = stage._stageScale;
            float stageXOffSet = stage._stageXOffSet;
            float stageZOffSet = stage._stageZOffSet;

            float offSetScale = stageScale;
            float xOffSet = stageXOffSet;
            float zOffSet = stageZOffSet;
            SetParentScaleAndX(offSetScale, xOffSet, zOffSet, slotParent, wallParent, pipeParent, lockParent, gimmickParent, floorParent, fxParent);
        }


        // 초기 위치 저장용 딕셔너리 추가
        private Dictionary<Transform, Vector3> _initialParentPositions = new Dictionary<Transform, Vector3>();

        private void SetParentScaleAndX(float scale, float posX, float posZ, params Transform[] parents)
        {
            foreach (var p in parents)
            {
                // 초기 위치 저장 (최초 1회)
                if (!_initialParentPositions.ContainsKey(p))
                    _initialParentPositions[p] = p.localPosition;

                Vector3 basePos = _initialParentPositions[p];
                p.localScale = Vector3.one * scale;
                p.localPosition = new Vector3(basePos.x + posX, basePos.y, basePos.z + posZ);
            }
        }
        // private void SetParentScaleAndX(float scale, float posX, float posZ, params Transform[] parents)
        // {
        //     foreach (var p in parents)
        //     {
        //         p.localScale = Vector3.one * scale;
        //         p.transform.localPosition = new Vector3(p.localPosition.x + posX, p.localPosition.y, p.localPosition.z + posZ);
        //     }
        // }

        private void SpawnBorderWall(Vector3 worldPos, bool isFirstRow)
        {
            int prefabIndex = isFirstRow ? 1 : 0;
            var wall = Instantiate(prefabProperty.wallPrefab[prefabIndex], wallParent);
            if (isFirstRow)
            {
                var e = wall.localEulerAngles;
                wall.localRotation = Quaternion.Euler(e.x, 270, e.z);
            }
            wall.localPosition = worldPos;
            var level = GameInfo.Instance.GetDifficultyType(GameInfo.Instance.CurrentStage.Value);
            Wall wallins = wall.GetComponent<Wall>();
            wallins.SetColorizeWall(level);
            wallLists.Add(wall);
        }

        //== 벽 스폰 ==
        private void SpawnWall((int idx, float rotY) info, Vector3 position, CellEntry db)
        {

            bool IsLongKey = db.IsKey;
            bool IsLongKeyHeader = db.IskeyHeader;
            bool IsLongKeyStone = db.IsKeySetUpStone;

            var wall = Spawn(prefabProperty.wallPrefab[info.idx], position, HolderType.Wall);
            if (wall == null) return;

            var level = GameInfo.Instance.GetDifficultyType(GameInfo.Instance.CurrentStage.Value);
            wall.GetComponent<Wall>().SetColorizeWall(level);

            var e = wall.localEulerAngles;
            wall.localRotation = Quaternion.Euler(e.x, info.rotY, e.z);
            wall.localPosition = new Vector3(position.x, directionProperty.fStageWallHeight, position.z);
            wallLists.Add(wall);
        }

        //== 컵홀더 설정 (기믹도 추가) ==
        private void SpawnCupHolder(CellEntry db, Vector3 pos)
        {
            Transform objSlot = Spawn(prefabProperty.floorPrefab, pos, HolderType.CupHolderSlot);
            var floor = objSlot.GetComponent<StageFloor>();
            if (floor == null) return;
            floor.SetCupHolderSlotB(false);
            Transform obj = Spawn(prefabProperty.cupHolderPrefab, pos, HolderType.CupHolder, db);
            if (obj == null) return;
            var cup = obj.GetComponent<CupHolder>();
            if (floor.GetIsSlotB())
            {
                cup.gameObject.SetActive(false);
                floor.gameObject.SetActive(true);
            }
            else
                floor.SetCupHolder(cup);

            //== 첫줄을 제외한 하이드처리 == 
            bool isFirstRow = Mathf.Approximately(pos.x, 0f);
            cup.HideCupRemoveOutlineColor();
            cup.SetIsHideFlag(!isFirstRow);
            cup.SetIsFirstRow(isFirstRow);  //== 첫줄일때 처리 == 
            cup.SetColliderActive(!isFirstRow); //== 콜라이더 끄기 == 
            cup.SetIsBallCountText(isFirstRow); //== 볼카운트 설정 == 
            GetIsHideCupHolder(cup);
            //================== 기믹 설정 ========================
            //== 물음표 기믹 == 
            GetSecretGimmick(cup);
        }

        //== 스테이지 시작 후 첫줄을 제외한 나머지줄 하이드 처리 함수 == 
        private void GetIsHideCupHolder(CupHolder cup)
        {
            cup.SetColliderActive(false);
            cup.SetCupBallSpriteVisible(false);
            if (!cup.GetIsHideFlag())
            {
                cup.transform.localRotation = Quaternion.Euler(180f, -90f, 0f);
                cup.transform.localScale = directionProperty.vHideCupHolderLocalScale;
                cup.HideCupRemoveOutlineColor();
                dcUtil.DelayCallbackUnscaledTime(0.4f, () =>
                {
                    cup.OpenCupHolderAnimation();
                });
            }

            if (cup.GetIsHideFlag())
            {
                //== 짐벌락 안일어나도록 초기화 == 
                var offSetPosition = directionProperty.vHideCupHolderLocalPositon;
                cup.transform.rotation = Quaternion.identity;
                cup.transform.localPosition = new Vector3(cup.transform.localPosition.x + offSetPosition.x,
                cup.transform.localPosition.y + offSetPosition.y,
                cup.transform.localPosition.z + offSetPosition.z);
                cup.transform.localEulerAngles = new Vector3(180f, -90f, 0f);
                cup.HideCupRemoveOutlineColor();
                cup.transform.localScale = directionProperty.vHideCupHolderLocalScale;
            }
        }

        //== 시크릿 기믹 설정 ==
        private void GetSecretGimmick(CupHolder cup)
        {
            if (!cup.GetIsSecretCupHolderFlag()) return;

            int index = cupHolderList.IndexOf(cup);
            var pos = index >= 0
                ? stageFloorLists[index].transform.localPosition
                : cup.transform.localPosition;
            cup.gameObject.SetActive(true);
        }


        //== 처음 스테이지에서 링크가 존재할때, 그룹끼리 묶고 로프로 묶어주는 함수 == 
        private void AnalyzeLinkGroups()
        {
            var linkGroups = cupHolderList
                .Where(c => c != null && c.GetIsLinkCupHolderFlag())
                .GroupBy(c => c.GetIsLinkGroupId());

            foreach (var group in linkGroups)
            {
                var cups = group.ToList();
                int groupId = group.Key;
                int count = cups.Count;

                var firstCup = cups[0];
                var firstSlot = stageFloorLists.Find(s => s.GetCupHolder() == firstCup);
                if (firstSlot == null) continue;

                Vector3 sumPos = Vector3.zero;
                int validCount = 0;
                foreach (var cup in cups)
                {
                    var slot = stageFloorLists.Find(s => s.GetCupHolder() == cup);
                    if (slot == null) continue;
                    sumPos += slot.transform.localPosition;
                    validCount++;
                }
                Vector3 centerPos = validCount > 0 ? sumPos / validCount : Vector3.zero;

                Debug.Log($" 유효한 갯수 : {validCount} 중앙 위치 {sumPos}");
                if (validCount >= 2)
                {
                    var rope = prefabProperty.linkPrefab[validCount - 2];
                    var direct = GameManager.Instance.stage.directionProperty;
                    if (rope != null)
                    {
                        var ropeGo = Instantiate(rope, gimmickParent);

                        ropeGo.localScale = ropeGo.localScale * direct.fLinkRopeScale;
                        gimmickList.Add(ropeGo);

                        foreach (var cup in cups)
                            cup.SetLinkGroupObj(ropeGo);

                        if (cups.Count >= 2)
                        {
                            var secondCup = cups[1];
                            var secondSlot = stageFloorLists.Find(s => s.GetCupHolder() == secondCup);
                            if (secondSlot != null)
                            {
                                Vector3 delta = secondSlot.transform.localPosition - firstSlot.transform.localPosition;
                                if (Mathf.Approximately(delta.z, 2f))
                                {
                                    ropeGo.localPosition = new Vector3(centerPos.x + direct.vLinkVerticalRopeOffSet.x,
                                    direct.fLinkRopeHeightY + direct.vLinkVerticalRopeOffSet.y,
                                    centerPos.z + direct.vLinkVerticalRopeOffSet.z);
                                    ropeGo.transform.localEulerAngles = new Vector3(ropeGo.transform.localEulerAngles.x, 90f, ropeGo.transform.localEulerAngles.z);
                                }
                                else if (Mathf.Approximately(delta.z, -2f))
                                {
                                    ropeGo.localPosition = new Vector3(centerPos.x + direct.vLinkVerticalRopeOffSet.x,
                                    direct.fLinkRopeHeightY + direct.vLinkVerticalRopeOffSet.y,
                                    centerPos.z + direct.vLinkVerticalRopeOffSet.z);
                                    ropeGo.transform.localEulerAngles = new Vector3(ropeGo.transform.localEulerAngles.x, 90f, ropeGo.transform.localEulerAngles.z);
                                }
                                else if (Mathf.Approximately(delta.x, 2f))
                                {
                                    ropeGo.localPosition = new Vector3(centerPos.x + direct.vLinkHorizontalRopeOffSet.x,
                                    direct.fLinkRopeHeightY + direct.vLinkHorizontalRopeOffSet.y,
                                    centerPos.z + direct.vLinkHorizontalRopeOffSet.z);
                                    ropeGo.transform.localEulerAngles = new Vector3(ropeGo.transform.localEulerAngles.x, 180f, ropeGo.transform.localEulerAngles.z);
                                }
                                else if (Mathf.Approximately(delta.x, -2f))
                                {
                                    ropeGo.localPosition = new Vector3(centerPos.x + direct.vLinkHorizontalRopeOffSet.x,
                                    direct.fLinkRopeHeightY + direct.vLinkHorizontalRopeOffSet.y,
                                    centerPos.z + direct.vLinkHorizontalRopeOffSet.z);
                                    ropeGo.transform.localEulerAngles = new Vector3(ropeGo.transform.localEulerAngles.x, 180f, ropeGo.transform.localEulerAngles.z);
                                }
                            }
                        }
                    }
                }
            }
        }



        //== Instantiate 공통 헬퍼 ==
        private T SpawnComponent<T>(Transform prefab, Transform parent, Vector3 position) where T : Component
        {
            var t = Instantiate(prefab, parent);
            t.localPosition = position;
            return t.GetComponent<T>();
        }

        //== 파이프 라인 생성 ==
        private void SpawnPipes(CellEntry cell, Vector3 pos)
        {
            if (cell?.pipeData == null) return;
            foreach (var pipeData in cell.pipeData)
            {
                var pipe = SpawnComponent<PipeLine>(prefabProperty.pipePrefab, pipeParent, pos);
                if (pipe == null) continue;
                pipe.SetPipeLine(pipeData);
                pipeList.Add(pipe);
                var floor = stageFloorLists.FirstOrDefault(f =>
                    Vector3.Distance(f.transform.position, pipe.transform.position) < 0.1f);
                if (floor != null)
                    floor.SetPipeHolder(pipe);
            }
        }

        /// <summary>
        /// 모든 파이프의 바라보는 방향 앞 셀이 비어있으면 ExtractCup을 호출한다.
        /// </summary>
        private void CheckAllPipeFrontCells()
        {
            foreach (var pipe in pipeList)
            {
                if (pipe == null) continue;
                if (pipe.GetPipeListColor() == null || pipe.GetPipeListColor().Count <= 0) continue;

                Vector3 frontOffset = GetDirectionOffset(pipe.direction);
                Vector3 frontPos = pipe.transform.localPosition + frontOffset;

                var frontFloor = stageFloorLists.FirstOrDefault(f =>
                    f != null && Vector3.Distance(f.transform.localPosition, frontPos) < 0.01f);

                if (frontFloor != null && frontFloor.GetCupHolder() == null)
                {
                    pipe.ExtractCup(frontFloor);
                }
            }
        }
        

        private Vector3 GetDirectionOffset(DirectionType direction)
        {
            return direction switch
            {
                DirectionType.Up => new Vector3(-2f, 0f, 0f),
                DirectionType.Down => new Vector3(2f, 0f, 0f),
                DirectionType.Left => new Vector3(0f, 0f, -2f),
                DirectionType.Right => new Vector3(0f, 0f, 2f),
                _ => Vector3.zero
            };
        }

        //== 자물쇠 생성 ==
        private void SpawnLocks(CellEntry cell, Vector3 pos)
        {
            var z = SpawnComponent<LockHolder>(prefabProperty.lockPrefab, lockParent, pos);
            if (z == null) return;
            z.OriginalLockLocalPos(pos);
            z.LockHolderSet(directionProperty.fLockHolderScale, directionProperty.fLockHolderHeight,
            directionProperty.vLockHolderPositionOffSet.x, directionProperty.vLockHolderPositionOffSet.z);
            var floor = stageFloorLists.FirstOrDefault(f =>
              Vector3.Distance(f.transform.localPosition, pos) < 0.1f);
            if (floor != null)
                floor.SetLockHolder(z);
            lockList.Add(z);


        }

        //== 스테이지에서 탐색해서 가장 가까운 자물쇠를 제거하는 함수 ==
        private LockHolder GetNearestLock()
        {
            return lockList
                .Where(l => l != null && !l.GetIsOccupied())
                .OrderBy(l => l.transform.localPosition.x)
                .FirstOrDefault();
        }

        public void RemoveLock()
        {
            if (lockList.Count == 0) return;

            var target = lockList
                .Where(l => l != null)
                .OrderBy(l => l.transform.localPosition.x)
                .FirstOrDefault();

            if (target == null) return;
            var pos = target.GetOriginalLockLocalPos();
            var floor = stageFloorLists.FirstOrDefault(f =>
               Vector3.Distance(f.transform.localPosition, pos) < 0.1f);
            floor.ReleaseLockHolder();
            lockList.Remove(target);
            DestroyImmediate(target.gameObject);
        }

        //== 열쇠 구독 이벤트 연결 == 
        private void OnKeyTemplateDestroyed(int groupId, HpBlockTemplate keyTemplate)
        {
            //== 파괴된 Key ViewRoot 복제해서 연출용으로 사용 ==
            PlayKeyDestroyAnimation(groupId, keyTemplate);
        }

        //== 열쇠 파괴 애니메이션 == 
        private void PlayKeyDestroyAnimation(int groupId, HpBlockTemplate keyTemplate)
        {
            var blockManager = _blockManager;
            if (blockManager == null) return;

            Transform viewRoot = blockManager.GetKeyViewRoot(groupId);
            if (viewRoot == null) return;

            var clone = Instantiate(viewRoot.gameObject, gimmickParent);

            clone.transform.SetPositionAndRotation(viewRoot.position, viewRoot.rotation);

            Vector3 parentLossyScale = gimmickParent.lossyScale;
            clone.transform.localScale = new Vector3(
                viewRoot.lossyScale.x / parentLossyScale.x,
                viewRoot.lossyScale.y / parentLossyScale.y,
                viewRoot.lossyScale.z / parentLossyScale.z
            );
            Vector3 v = viewRoot.lossyScale;
            StartCoroutine(KeyDestroySequence(clone.transform, v));
        }


        private IEnumerator KeyDestroySequence(Transform clone, Vector3 scale)
        {
            if (clone == null) yield break;


            Quaternion targetRot = Quaternion.Euler(0f, 0, 0f);
            //== 가까운 자물쇠 탐색 ==
            var nearestLockLocalPosition = GetNearestLock().transform.localPosition;
            var nearestLock = GetNearestLock();
            nearestLock.SetIsOccupied(true);

            //== 시간 애니메이션 타입 ==
            float fkeyMoveDuration = directionProperty.fKeyMoveDuration;
            float fkeyRotateDuration = directionProperty.fKeyRotateDuration;
            float fkeyRemoveDuration = directionProperty.fKeyRemoveDuration;
            AnimationCurve curve = directionProperty.fKeyMoveCurve;

            //== 열쇠가 자물쇠로 이동 시퀸스 == 
            Sequence seq = DOTween.Sequence();
            seq.Append(clone.DOLocalMove(nearestLockLocalPosition, fkeyMoveDuration)).SetEase(curve);
            seq.Join(clone.DOScale(scale, fkeyMoveDuration)).SetEase(curve);
            seq.Join(clone.DOLocalRotateQuaternion(targetRot, fkeyMoveDuration)).SetEase(curve);
            seq.AppendCallback(() =>
            {
                clone.localEulerAngles = new Vector3(
                    clone.localEulerAngles.x,
                    0f,
                    clone.localEulerAngles.z);
            });
            //== 열쇠가 자물쇠에서 2바퀴 도는 시퀸스 ==
            seq.Append(clone.DOLocalRotate(
                new Vector3(0f, 360f, 0f),
                fkeyRotateDuration,
                RotateMode.FastBeyond360)
                .SetEase(curve));

            seq.AppendInterval(0.4f);
            seq.Append(clone.transform.DOScale(Vector3.zero, fkeyRemoveDuration)).SetEase(curve);
            seq.Append(nearestLock.transform.DOScale(Vector3.zero, fkeyRemoveDuration)).SetEase(curve);
            seq.OnComplete(() =>
            {
                var nearestLockFloor = stageFloorLists.FirstOrDefault(f =>
                                        f != null && f.GetLockHolder() == nearestLock);
                if (nearestLockFloor != null)
                {
                    GameManager.Instance.ProduceLockFx(fxParent.gameObject, nearestLockFloor.transform.localPosition, Vector3.one);
                }

                if (clone != null)
                {
                    //== nearestLock 위치와 가장 가까운 StageFloor 탐색==
                    var lockPosition = nearestLock.GetOriginalLockLocalPos();
                    var nearestFloor = stageFloorLists.Find(s =>
                    Vector3.Distance(s.transform.localPosition, lockPosition) < 0.1f);

                    //== 자물쇠 제거 ==
                    RemoveLock();
                    if (nearestFloor != null)
                    {
                        //== 근처에 파이프가 있다면 컵홀더 추출 == 
                        CheckAdjacentPipes(nearestFloor, (pipe, slot) =>
                        {
                            pipe.ExtractCup(nearestFloor);
                        });

                        //== 근처 네방향에 긴열쇠 머리가 있다면 제거 == 
                        CheckAdjacentLongKeys(nearestFloor);
                    }

                    Destroy(clone.gameObject);
                }
            });
            yield return seq.WaitForCompletion();
        }

        //== 바위 생성 == 
        private void SpawnStone(CellEntry db, Vector3 pos)
        {
            StoneHolder s = null;
            switch (db.stoneColor)
            {
                case StoneColor.None:
                case StoneColor.Grey:
                    s = SpawnComponent<StoneHolder>(prefabProperty.stoneGrayPrefab.transform, gimmickParent, pos);
                    break;
                case StoneColor.Blue:
                    s = SpawnComponent<StoneHolder>(prefabProperty.stoneBluePrefab.transform, gimmickParent, pos);
                    break;
                case StoneColor.Orange:
                    s = SpawnComponent<StoneHolder>(prefabProperty.stoneOrangePrefab.transform, gimmickParent, pos);
                    break;
            }

            if (s == null) return;

            s.SetStoneHolder(db, directionProperty.fStoneScale, directionProperty.fStoneHeight);
            s.SetStoneCellLocalPos(pos);
            var floor = stageFloorLists.FirstOrDefault(f =>
                Vector3.Distance(f.transform.localPosition, pos) < 0.1f);
            if (floor != null)
                floor.SetStoneHolder(s);
            gimmickList.Add(s.transform);
        }

        //== 해머 생성 ==
        private void SpawnHammer(CellEntry db, Vector3 pos)
        {
            HammerHolder h = null;
            switch (db.hammerColor)
            {
                case StoneColor.None:
                case StoneColor.Grey:
                    h = SpawnComponent<HammerHolder>(prefabProperty.hammerGrayPrefab.transform, gimmickParent, pos);
                    break;
                case StoneColor.Blue:
                    h = SpawnComponent<HammerHolder>(prefabProperty.hammerBluePrefab.transform, gimmickParent, pos);
                    break;
                case StoneColor.Orange:
                    h = SpawnComponent<HammerHolder>(prefabProperty.hammerOrangePrefab.transform, gimmickParent, pos);
                    break;
            }

            if (h == null) return;
            h.SetHammerLocalPos(pos);
            h.SetHammerHolder(db, directionProperty.fHammerScale, directionProperty.fHammerHeight, directionProperty.vHammerPositionOffSet);
            var floor = stageFloorLists.FirstOrDefault(f =>
                        Vector3.Distance(f.transform.localPosition, pos) < 0.1f);
            if (floor != null)
                floor.SetHammerHolder(h);
            gimmickList.Add(h.transform);
        }

        //== 긴 열쇠 생성 == 
        private void SpawnLongKeyHeader(CellEntry db, Vector3 pos, List<CellEntry> allCells)
        {
            CellEntry header = db.IskeyHeader
                ? db
                : allCells.FirstOrDefault(c =>
                    c != db &&
                    c.IsKey &&
                    c.IskeyHeader &&
                    c.IsKeyLinkId == db.IsKeyLinkId);

            CellEntry body = db.IskeyHeader
                ? allCells.FirstOrDefault(c =>
                    c != db &&
                    c.IsKey &&
                    !c.IskeyHeader &&
                    c.IsKeyLinkId == db.IsKeyLinkId)
                : db;

            DirectionType dir = DirectionType.Up;
            if (header != null && body != null)
            {
                Vector3 delta = body.position - header.position;
                if (delta.x > 0.1f) dir = DirectionType.Down;
                else if (delta.x < -0.1f) dir = DirectionType.Up;
                else if (delta.z > 0.1f) dir = DirectionType.Right;
                else if (delta.z < -0.1f) dir = DirectionType.Left;
            }


            int index = 0;
            switch (dir)
            {
                case DirectionType.Down:
                    index = 2;
                    break;
                case DirectionType.Up:
                    index = 0;
                    break;
                case DirectionType.Right:
                    index = 1;
                    break;
                case DirectionType.Left:
                    index = 3;
                    break;
            }
            float height = directionProperty.fLongKeyHeight;
            Vector3 vLongKeyRotation = directionProperty.longKeyRotation[index];
            Vector3 vLongKeyScale = directionProperty.longKeyScale[index];

            Vector3 vLongKeyBarRotation = directionProperty.longKeyBarRotation[index];
            Vector3 vLongKeyBarScale = directionProperty.longKeyBarScale[index];

            var existingHolder = gimmickList
                .Select(t => t.GetComponent<LongKeyHolder>())
                .FirstOrDefault(lk => lk != null && lk.GetLongKeyId() == db.IsKeyLinkId);

            Transform holder;
            if (existingHolder != null)
            {
                holder = existingHolder.transform;
            }
            else
            {
                holder = Instantiate(prefabProperty.longKeyHolderPrefab, gimmickParent).transform;
                holder.localPosition = pos;
                var longKeyParent = holder.GetComponent<LongKeyHolder>();
                longKeyParent.SetLongKeyId(db.IsKeyLinkId);
                longKeyParent.SetDirectionType(dir);
                gimmickList.Add(holder);
            }

            if (db.IskeyHeader)
            {
                var l = SpawnComponent<Transform>(prefabProperty.longKeyHeaderPrefab, gimmickParent, pos);
                if (l == null) return;

                l.localEulerAngles = vLongKeyRotation;
                l.localPosition = new Vector3(l.localPosition.x, height, l.localPosition.z);
                l.localScale = vLongKeyScale;
                var floor = stageFloorLists.FirstOrDefault(f =>
                       Vector3.Distance(f.transform.localPosition, pos) < 0.1f);
                if (floor != null)
                    floor.SetLongKeyHeadHolder(l);
                l.transform.SetParent(holder.transform);
                holder.GetComponent<LongKeyHolder>().AddLongKeyList(l, true);
            }
            else if (db.IsKey)
            {
                var l = SpawnComponent<Transform>(prefabProperty.longKeyBodyPrefab, gimmickParent, pos);
                if (l == null) return;
                l.localPosition = new Vector3(l.localPosition.x, height, l.localPosition.z);
                l.localEulerAngles = vLongKeyBarRotation;
                l.localScale = vLongKeyBarScale;
                var floor = stageFloorLists.FirstOrDefault(f =>
                             Vector3.Distance(f.transform.localPosition, pos) < 0.1f);
                if (floor != null)
                    floor.SetLongKeyHolder(l);
                l.transform.SetParent(holder.transform);
                holder.GetComponent<LongKeyHolder>().AddLongKeyList(l, false);
            }
        }

        private Transform Spawn(Transform prefab, Vector3 position, HolderType type, CellEntry cell = null)
        {
            var parent = type switch
            {
                HolderType.Wall => wallParent,
                HolderType.CupHolderSlot => floorParent,
                HolderType.Pipe => pipeParent,
                HolderType.Lock => lockParent,
                HolderType.LongKey => gimmickParent,
                _ => slotParent,
            };

            var t = Instantiate(prefab, parent);
            t.localPosition = position;

            switch (type)
            {
                case HolderType.CupHolder:
                    var holder = t.GetComponent<CupHolder>();
                    if (holder == null) break;
                    holder.SetCupHolder(cell);
                    cupHolderList.Add(holder);
                    holder.transform.localPosition = new Vector3(
                        holder.transform.localPosition.x,
                        directionProperty.fCupHolderHeight,
                        holder.transform.localPosition.z);
                    holder.transform.localScale = Vector3.one * directionProperty.fCupHolderScale;
                    holder.transform.localEulerAngles = directionProperty.vCupHolderRotation;
                    break;

                case HolderType.CupHolderSlot:
                    var slot = t.GetComponent<StageFloor>();
                    if (slot != null)
                    {
                        stageFloorLists.Add(slot);
                        slot.transform.localScale = directionProperty.vStageFloorlocalScale;
                    }
                    break;
            }
            return t;
        }

        //== 초기 설정 컬러체인지 컵 == 
        private void GetColorChangeCup()
        {
            var colorChangeGroups = cupHolderList
              .Where(cup => cup != null && cup.GetIsColorChangeHolderFlag())
              .GroupBy(cup => cup.GetIsColorChangeCupId());

            foreach (var group in colorChangeGroups)
            {
                var cups = group.ToList();
                if (cups.Count < 2) continue;

                Color tempColor = cups[0].GetCupColor()[0];
                Color tempColorOne = cups[1].GetCupColor()[0];

                cups[0].SetColorChangeObjMat(tempColorOne);
                cups[1].SetColorChangeObjMat(tempColor);
            }
        }

        //== 인접한 네방향의 컬러체인지 컵 ==
        private void AdjacentColorChangeCup(HashSet<CupHolder> adjacentCups, bool IsNotColorChange = false)
        {
            var targetIds = new HashSet<int>(adjacentCups.Select(c => c.GetIsColorChangeCupId()));

            var colorChangeGroups = cupHolderList
                .Where(cup => cup != null && cup.GetIsColorChangeHolderFlag() && targetIds.Contains(cup.GetIsColorChangeCupId()))
                .GroupBy(cup => cup.GetIsColorChangeCupId());

            foreach (var group in colorChangeGroups)
            {
                var cups = group.ToList();
                if (cups.Count < 2) continue;

                // adjacentCups에 포함된 컵을 cups[0]으로 정렬
                if (!adjacentCups.Contains(cups[0]) && adjacentCups.Contains(cups[1]))
                {
                    (cups[0], cups[1]) = (cups[1], cups[0]); // 인접한 컵을 항상 cups[0]으로
                }

                int tempIndex = cups[0].colorIndex;
                Color tempColor = cups[0].GetCupColor()[0];
                Color tempEmissionColor = cups[0].GetEmissionColor()[0];
                int tempBallCount = cups[0].ballCount;

                if (IsNotColorChange)
                {
                    cups[0].SetColorChangeObjMat(tempColor);
                    cups[1].SetColorChangeObjMat(cups[1].GetCupColor()[0]);

                    cups[0].SetChangeCupHolderMat(cups[1].colorIndex, cups[1].GetCupColor()[0], cups[1].GetEmissionColor()[0]);
                    cups[0].SetChangeBallCount(cups[1].ballCount);

                    cups[1].SetChangeCupHolderMat(tempIndex, tempColor, tempEmissionColor);
                    cups[1].SetChangeBallCount(tempBallCount);
                }

                foreach (var cup in cups)
                {
                    if (cup == null) continue;
                    if (adjacentCups.Contains(cup))
                    {
                        if (cup.GetIsHideFlag())
                            cup.OpenCupHolderAnimation();
                        else
                            cup.CloseOpenCupHolderAnimation();
                    }
                }
            }
        }

        //== 컬러체인지가 있는경우 일반 홀더 클릭시, 색만 바꾼다 == 
        private void SwapColorChangeCup()
        {
            var colorChangeGroups = cupHolderList
                .Where(cup => cup != null && cup.GetIsColorChangeHolderFlag())
                .GroupBy(cup => cup.GetIsColorChangeCupId());

            foreach (var group in colorChangeGroups)
            {
                var cups = group.ToList();
                if (cups.Count < 2) continue;

                int tempIndex = cups[0].colorIndex;
                Color tempColor = cups[0].GetCupColor()[0];
                Color tempEmissionColor = cups[0].GetEmissionColor()[0];
                int tempBallCount = cups[0].ballCount;

                cups[0].SetColorChangeObjMat(tempColor);
                cups[1].SetColorChangeObjMat(cups[1].GetCupColor()[0]);

                cups[0].SetChangeCupHolderMat(cups[1].colorIndex, cups[1].GetCupColor()[0], cups[1].GetEmissionColor()[0]);
                cups[0].SetChangeBallCount(cups[1].ballCount);

                cups[1].SetChangeCupHolderMat(tempIndex, tempColor, tempEmissionColor);
                cups[1].SetChangeBallCount(tempBallCount);
            }
        }

        private void RemoveClearedLinkRopes(ISet<CupHolder> removedCups)
        {
            if (removedCups == null || removedCups.Count == 0)
                return;

            var ropesToDestroy = new HashSet<Transform>();
            var clearedLinkGroups = cupHolderList
                .Where(c => c != null && c.GetIsLinkCupHolderFlag())
                .GroupBy(c => c.GetIsLinkGroupId());

            foreach (var group in clearedLinkGroups)
            {
                var linkedCups = group.ToList();
                if (linkedCups.Count == 0 || !linkedCups.Any(removedCups.Contains))
                    continue;

                Transform rope = linkedCups
                    .Select(c => c.GetLinkGroupObj())
                    .FirstOrDefault(r => r != null);

                if (rope != null && ropesToDestroy.Add(rope))
                {
                    RemoveGimmickList(rope);
                }

                foreach (var linkedCup in linkedCups)
                    linkedCup.SetLinkGroupObj((Transform)null);
            }
        }

        private void ResolveSuperCupGimmicks(IEnumerable<StageFloor> releasedFloors)
        {
            if (releasedFloors == null)
                return;

            foreach (var floor in releasedFloors.Distinct())
            {
                if (floor == null) continue;
                if (floor.GetCupHolder() != null) continue;

                CheckAdjacentPipes(floor, (pipe, _) =>
                {
                    if (pipe == null || floor.GetCupHolder() != null)
                        return;

                    pipe.ExtractCup(floor);
                });
            }
        }

        //== 얼음 기믹 카운트 감소 == 
        private void UpdateStageIce(int decreaseAmount = 1, ISet<CupHolder> excludedCups = null)
        {
            if (decreaseAmount <= 0)
                return;

            foreach (var cup in cupHolderList)
            {
                if (cup == null) continue;
                if (!cup.GetIsIceCupHolderFlag()) continue;
                if (excludedCups != null && excludedCups.Contains(cup)) continue;

                cup.DecreaseIceCount(decreaseAmount);
            }
        }

        private void HandleClickedCupBurstSideEffects(CupHolder clickedCup, bool requireFrontAccess = false)
        {
            if (clickedCup == null)
                return;

            StageFloor clickedFloor = stageFloorLists.Find(slot => slot != null && slot.GetCupHolder() == clickedCup);

            UpdateStageIce();
            OpenAdjacentHideCupHolder(clickedCup, true, clickedFloor, requireFrontAccess);
            ClickedCupFloorRelease(clickedCup, clickedFloor);
        }

        private void ClickedCupFloorRelease(CupHolder clicked, StageFloor cachedFloor = null)
        {
            var floor = cachedFloor;
            if (floor == null || floor.GetCupHolder() != clicked)
                floor = stageFloorLists.Find(s => s.GetCupHolder() == clicked);
            if (floor == null || floor.GetCupHolder() != clicked) return;

            floor.ReleaseCupHolder();
        }

        private int ClearAllCupsAndSpawnedBallsByColor(int colorIndex)
        {
            int removedCupCount = 0;
            var removedCups = new HashSet<CupHolder>();
            var targetCupIndices = new HashSet<int>();
            var releasedFloors = new List<StageFloor>();

            void DestroyCup(CupHolder cup)
            {
                if (cup == null || !removedCups.Add(cup))
                    return;

                cup.transform.DOKill(false);
                Destroy(cup.gameObject);
                removedCupCount++;
            }

            if (_activeBurstRequests != null)
            {
                for (int lane = 0; lane < _activeBurstRequests.Length; lane++)
                {
                    var request = _activeBurstRequests[lane];
                    if (request == null || request.Cup == null) continue;
                    if (request.ColorIndex != colorIndex) continue;

                    CancelBurstUnfoldSubscription(request);
                    if (!request.IsTriggered)
                        _reservedBurstCupCount = Mathf.Max(0, _reservedBurstCupCount - 1);
                    else
                    {
                        targetCupIndices.Add(request.LaneIndex);
                        ballSpawner?.TryRemoveCupAtQueueIndex(request.LaneIndex, false, out _);
                    }

                    _activeBurstRequests[lane] = null;
                    DestroyCup(request.Cup);
                }
            }

            if (ballSpawner != null && ballSpawner.CupHolderQueue != null)
            {
                for (int i = 0; i < ballSpawner.CupHolderQueue.Count; i++)
                {
                    CupHolder cup = ballSpawner.CupHolderQueue[i];
                    if (cup == null || cup.colorIndex != colorIndex) continue;

                    targetCupIndices.Add(i);
                    if (ballSpawner.TryRemoveCupAtQueueIndex(i, false, out CupHolder removedCup))
                        DestroyCup(removedCup);
                }
            }

            foreach (var floor in stageFloorLists)
            {
                if (floor == null) continue;
                CupHolder cup = floor.GetCupHolder();
                if (cup == null || cup.colorIndex != colorIndex) continue;
                OpenAdjacentHideCupHolder(cup, false);
                floor.ReleaseCupHolder();
                releasedFloors.Add(floor);
                DestroyCup(cup);
            }

            foreach (var cup in cupHolderList)
            {
                if (cup == null || cup.colorIndex != colorIndex) continue;
                if (removedCups.Contains(cup)) continue;

                var floor = stageFloorLists.Find(s => s.GetCupHolder() == cup);
                if (floor != null)
                {
                    floor.ReleaseCupHolder();
                    releasedFloors.Add(floor);
                }
                DestroyCup(cup);
            }

            if (GameManager.Instance != null && GameManager.Instance.ballManager != null)
                GameManager.Instance.ballManager.KillBallsByTargetCupIndices(targetCupIndices);

            if (pipeList != null)
            {
                foreach (var pipe in pipeList)
                {
                    if (pipe == null) continue;
                    removedCupCount += pipe.RemoveColorsByColorIndex(colorIndex);
                }
            }

            ResolveSuperCupGimmicks(releasedFloors);
            RemoveClearedLinkRopes(removedCups);
            UpdateStageIce(removedCupCount, removedCups);
            TryResumeConveyor();
            return removedCupCount;
        }


        //== BFS 알고리즘 처리 방식과 인근 네방향을 처리하는 컵 언락 기능 ==
        // 클릭한 컵에서 B 슬롯을 경유해 탐색 가능한 범위를 넓히고, 인접 숨김 컵/기믹 컵의 오픈 및 컬러체인지 후처리를 수행한다.
        private void OpenAdjacentHideCupHolder(CupHolder clicked, bool allowPipeExtract = true, StageFloor clickedSlotOverride = null, bool requireFrontAccess = false)
        {
            if (clicked.GetIsHideFlag()) return;
            var clickedSlot = clickedSlotOverride;
            if (clickedSlot == null || clickedSlot.GetCupHolder() != clicked)
                clickedSlot = stageFloorLists.Find(s => s.GetCupHolder() == clicked);
            if (clickedSlot == null) return;

            if (allowPipeExtract && TryExtractPipeCupIntoSlot(clickedSlot))
            {
                ProcessOpenAdjacentColorChangePostEffects(clicked, clickedSlot, null);
                return;
            }

            if (requireFrontAccess && !HasOpenPathToFront(clickedSlot, clicked))
            {
                ProcessOpenAdjacentColorChangePostEffects(clicked, clickedSlot, null);
                return;
            }

            var visited = new HashSet<StageFloor>();
            var queue = new Queue<StageFloor>();
            var adjacentColorChangeCups = new HashSet<CupHolder>();
            queue.Enqueue(clickedSlot);
            visited.Add(clickedSlot);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                Vector3 origin = current.transform.localPosition;
                bool isDirectAdjacent = current == clickedSlot;

                foreach (var dir in AdjacentDirections)
                {
                    var adjSlot = stageFloorLists.Find(s =>
                        Vector3.Distance(s.transform.localPosition, origin + dir) < 0.01f);

                    if (adjSlot == null || visited.Contains(adjSlot)) continue;
                    visited.Add(adjSlot);
                    var LongKey = adjSlot.GetComponent<LongKeyHolder>();

                    var adjHammer = adjSlot.GetHammerHolder();
                    if (adjHammer != null)
                    {
                        TriggerHammerChain(adjHammer);
                        continue;
                    }
                    //== 파이프 슬롯이면 BFS 탐색 중단 ==
                    if (adjSlot.GetPipeHolder() != null) continue;
                    if (adjSlot.GetLockHolder() != null) continue;
                    if (adjSlot.GetHammerHolder() != null) continue;
                    if (adjSlot.GetStoneHolder() != null) continue;
                    if (adjSlot.GetIsSlotB()) continue;
                    if (adjSlot.GetLongKeyHeadHolder() != null)
                    {
                        var parent = adjSlot.GetLongKeyHeadHolder()?.parent;
                        var longKeyparent = parent?.GetComponent<LongKeyHolder>();

                        bool foundPipe = longKeyparent != null &&
                                         CheckLongKeyPipeBlocking(longKeyparent, adjSlot.transform.localPosition);

                        if (!foundPipe && longKeyparent != null)
                        {
                            Vector3 diff = adjSlot.transform.localPosition - clickedSlot.transform.localPosition;
                            bool isHorizontal = Mathf.Abs(diff.x) > 0.01f && Mathf.Abs(diff.z) < 0.01f;
                            bool isVertical = Mathf.Abs(diff.z) > 0.01f && Mathf.Abs(diff.x) < 0.01f;
                            if (isHorizontal || isVertical)
                            {
                                DirectionType adjacentDir;
                                if (diff.z > 0.01f) adjacentDir = DirectionType.Right;
                                else if (diff.z < -0.01f) adjacentDir = DirectionType.Left;
                                else if (diff.x > 0.01f) adjacentDir = DirectionType.Down;
                                else adjacentDir = DirectionType.Up;

                                if (longKeyparent.GetDirectionType() == adjacentDir && clicked.GetIsExitFlag())
                                    longKeyparent.SetLongKeyReleaseAnim();
                            }
                        }
                        continue;
                    }
                    if (adjSlot.GetLongKeyHolder() != null) continue;
                    var adjacent = adjSlot.GetCupHolder();

                    //== CupHolder 없는 SlotA도 BFS 계속 ==
                    if (adjacent == null)
                    {
                        queue.Enqueue(adjSlot);
                        continue;
                    }
                    if (adjacent.GetIsIceCupHolderFlag()) continue;
                    if (adjacent.GetIsColorChangeHolderFlag())
                    {
                        adjacentColorChangeCups.Add(adjacent);
                        continue;
                    }
                    if (!adjacent.GetIsHideFlag()) continue;
                    if (adjacent.GetIsSecretCupHolderFlag())
                    {
                        if (!isDirectAdjacent) continue;
                        adjacent.OpenCupHolderAnimation();
                    }
                    else
                    {

                        adjacent.SetIsHideFlag(false);
                        adjacent.OpenCupHolderAnimation();
                    }

                }
            }

            ProcessOpenAdjacentColorChangePostEffects(clicked, clickedSlot, adjacentColorChangeCups);
        }

        private bool TryExtractPipeCupIntoSlot(StageFloor targetSlot)
        {
            if (targetSlot == null) return false;

            Vector3 targetPos = targetSlot.transform.localPosition;
            var pipeCheckList = new (Vector3 offset, DirectionType dir)[]
            {
                (new Vector3(0f, 0f, -2f), DirectionType.Right),
                (new Vector3(0f, 0f,  2f), DirectionType.Left),
                (new Vector3(-2f, 0f, 0f), DirectionType.Down),
                (new Vector3( 2f, 0f, 0f), DirectionType.Up),
            };

            foreach (var (offset, dir) in pipeCheckList)
            {
                var slot = stageFloorLists.Find(s =>
                    Vector3.Distance(s.transform.localPosition, targetPos + offset) < 0.01f);
                var pipe = slot?.GetPipeHolder();
                if (pipe == null || pipe.direction != dir) continue;
                if (pipe.GetPipeListColor() == null || pipe.GetPipeListColor().Count <= 0) continue;

                pipe.ExtractCup(targetSlot);
                return true;
            }

            return false;
        }

        private bool HasOpenPathToFront(StageFloor origin, CupHolder removedCup)
        {
            if (origin == null) return false;
            if (Mathf.Approximately(origin.transform.localPosition.x, 0f)) return true;

            var visited = new HashSet<StageFloor>();
            var queue = new Queue<StageFloor>();
            visited.Add(origin);
            queue.Enqueue(origin);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                Vector3 currentPos = current.transform.localPosition;

                foreach (var dir in AdjacentDirections)
                {
                    var next = stageFloorLists.Find(s =>
                        Vector3.Distance(s.transform.localPosition, currentPos + dir) < 0.01f);
                    if (next == null || visited.Contains(next)) continue;
                    visited.Add(next);

                    if (!CanPassForFrontAccess(next, origin, removedCup)) continue;
                    if (Mathf.Approximately(next.transform.localPosition.x, 0f)) return true;

                    queue.Enqueue(next);
                }
            }

            return false;
        }

        private bool CanPassForFrontAccess(StageFloor slot, StageFloor origin, CupHolder removedCup)
        {
            if (slot == null) return false;
            if (slot != origin && !slot.GetIsSlotA()) return false;
            if (slot.GetIsSlotB()) return false;
            if (slot.GetPipeHolder() != null) return false;
            if (slot.GetLockHolder() != null) return false;
            if (slot.GetHammerHolder() != null) return false;
            if (slot.GetStoneHolder() != null) return false;
            if (slot.GetLongKeyHeadHolder() != null) return false;
            if (slot.GetLongKeyHolder() != null) return false;

            var cup = slot.GetCupHolder();
            return cup == null || cup == removedCup;
        }

        private void ProcessOpenAdjacentColorChangePostEffects(CupHolder clicked, StageFloor clickedSlot, HashSet<CupHolder> adjacentColorChangeCups)
        {
            if (clicked == null || clickedSlot == null) return;

            if (clicked.GetIsColorChangeHolderFlag())
            {
                int targetId = clicked.GetIsColorChangeCupId();
                var sameGroupCup = cupHolderList
                    .FirstOrDefault(cup => cup != null
                        && cup != clicked
                        && cup.GetIsColorChangeHolderFlag()
                        && cup.GetIsColorChangeCupId() == targetId);

                clicked.ProcessDepeletedChangeCup();
                sameGroupCup?.ProcessDepeletedChangeCup();

                if (sameGroupCup != null && sameGroupCup.GetIsHideFlag())
                {
                    Vector3 clickedPoss = clickedSlot.transform.localPosition;
                    var sameGroupSlot = stageFloorLists.Find(s => s.GetCupHolder() == sameGroupCup);

                    if (sameGroupSlot != null)
                    {
                        Vector3 diff = sameGroupSlot.transform.localPosition - clickedPoss;
                        bool isAdjacent = AdjacentDirections.Any(dir => Vector3.Distance(diff, dir) < 0.01f);

                        if (isAdjacent)
                        {
                            sameGroupCup.OpenCupHolderAnimation();
                        }
                    }
                }
            }

            if (!clicked.GetIsColorChangeHolderFlag())
                SwapColorChangeCup();

            if (adjacentColorChangeCups != null && adjacentColorChangeCups.Count > 0)
                AdjacentColorChangeCup(adjacentColorChangeCups, clicked.GetIsColorChangeHolderFlag());
        }


        private bool CheckLongKeyPipeBlocking(LongKeyHolder longKeyparent, Vector3 adjPos)
        {
            DirectionType longKeyDir = longKeyparent.GetDirectionType();

            // 사선 오프셋
            var diagonalOffsets = new Vector3[]
            {
                new Vector3(-2f, 0f, -2f),
                new Vector3(-2f, 0f,  2f),
                new Vector3( 2f, 0f, -2f),
                new Vector3( 2f, 0f,  2f),
            };

            // 직선 오프셋 (방향별)
            var straightOffsets = longKeyDir switch
            {
                DirectionType.Left => new Vector3[] { new Vector3(0f, 0f, 4f) },
                DirectionType.Right => new Vector3[] { new Vector3(0f, 0f, -4f) },
                DirectionType.Up => new Vector3[] { new Vector3(4f, 0f, 0f) },
                DirectionType.Down => new Vector3[] { new Vector3(-4f, 0f, 0f) },
                _ => new Vector3[] { }
            };

            var validPipeDirs = longKeyDir switch
            {
                DirectionType.Left => new[] { DirectionType.Down, DirectionType.Up, DirectionType.Left },
                DirectionType.Right => new[] { DirectionType.Right, DirectionType.Up, DirectionType.Down },
                DirectionType.Up => new[] { DirectionType.Left, DirectionType.Right, DirectionType.Up },
                DirectionType.Down => new[] { DirectionType.Left, DirectionType.Left, DirectionType.Down },
                _ => new DirectionType[] { }

            };

            bool CheckPipe(Vector3 offset)
            {
                var slot = stageFloorLists.Find(s =>
                    Vector3.Distance(s.transform.localPosition, adjPos + offset) < 0.01f);
                var pipe = slot?.GetPipeHolder();
                if (pipe == null) return false;
                if (!System.Array.Exists(validPipeDirs, d => d == pipe.direction)) return false;
                return pipe.GetPipeListColor().Count > 0;
            }

            foreach (var offset in diagonalOffsets)
                if (CheckPipe(offset)) return true;

            foreach (var offset in straightOffsets)
                if (CheckPipe(offset)) return true;

            return false;
        }


        //== 연쇄 망치 매핑해서 HammerMove실행 == 
        private void TriggerHammerChain(HammerHolder hammer)
        {
            if (hammer == null) return;

            var hammerChain = new List<HammerHolder>();

            var cupOpenMap = new Dictionary<HammerHolder, List<CupHolder>>();
            CollectHammerChain(hammer, hammerChain, cupOpenMap, new HashSet<HammerHolder>());

            float hammerInterval = 0.3f;

            for (int i = 0; i < hammerChain.Count; i++)
            {
                var h = hammerChain[i];
                float delay = i * hammerInterval;

                dcUtil.DelayCallbackUnscaledTime(delay, () =>
                {
                    h.HammerMove(stageFloorLists);


                    if (cupOpenMap.TryGetValue(h, out var cups))
                    {
                        foreach (var cup in cups)
                        {
                            if (cup == null) continue;
                            cup.SetIsHideFlag(false);
                            cup.OpenCupHolderAnimation();
                        }
                    }
                });
            }
        }

        private void CollectHammerChain(
            HammerHolder hammer,
            List<HammerHolder> hammerChain,
            Dictionary<HammerHolder, List<CupHolder>> cupOpenMap,
            HashSet<HammerHolder> visited)
        {
            if (hammer == null || visited.Contains(hammer)) return;
            visited.Add(hammer);
            hammerChain.Add(hammer);

            Vector3 capturedPos = hammer.cellLocalPos;
            var hammerFloor = stageFloorLists.Find(f =>
                Vector3.Distance(f.transform.localPosition, capturedPos) < 0.1f);
            if (hammerFloor == null) return;

            Vector3 hammerPos = hammerFloor.transform.localPosition;
            foreach (var dir in AdjacentDirections)
            {
                var nearSlot = stageFloorLists.Find(s =>
                    Vector3.Distance(s.transform.localPosition, hammerPos + dir) < 0.01f);
                if (nearSlot == null) continue;

                var nearHammer = nearSlot.GetHammerHolder();
                if (nearHammer != null)
                {
                    CollectHammerChain(nearHammer, hammerChain, cupOpenMap, visited);
                    continue;
                }

                var nearCup = nearSlot.GetCupHolder();
                if (nearCup != null && nearCup.GetIsHideFlag())
                {
                    if (!cupOpenMap.ContainsKey(hammer))
                        cupOpenMap[hammer] = new List<CupHolder>();
                    cupOpenMap[hammer].Add(nearCup);
                }
            }
        }
        //== 기준 슬롯의 네 방향을 검사해 파이프가 있으면 콜백을 호출한다. ==
        //== 추가된 기획 - 파이프 옆 자물쇠,망치,바위가 있을때 없어지면 콜백처리로 파이프에서 컵홀더를 꺼내준다.==
        public void CheckAdjacentPipes(StageFloor originSlot, Action<PipeLine, StageFloor> onPipeFound)
        {
            if (originSlot == null) return;

            Vector3 originPos = originSlot.transform.localPosition;

            var pipeCheckList = new (Vector3 offset, DirectionType dir)[]
            {
                (new Vector3( 0f, 0f, -2f), DirectionType.Right),
                (new Vector3( 0f, 0f,  2f), DirectionType.Left),
                (new Vector3(-2f, 0f,  0f), DirectionType.Down),
                (new Vector3( 2f, 0f,  0f), DirectionType.Up),
            };

            foreach (var (offset, dir) in pipeCheckList)
            {
                var slot = stageFloorLists.Find(s =>
                    Vector3.Distance(s.transform.localPosition, originPos + offset) < 0.01f);
                var pipe = slot?.GetPipeHolder();
                if (pipe != null && pipe.direction == dir)
                {
                    onPipeFound?.Invoke(pipe, slot);
                }
            }
        }

        //==기준 슬롯 네방향에 긴열쇠가 제거함수(바위, 망치에 사용) ==
        public void CheckAdjacentLongKeys(StageFloor originSlot)
        {
            if (originSlot == null) return;

            Vector3 originPos = originSlot.transform.localPosition;

            Vector3[] offsets = new Vector3[]
            {
                new Vector3( 0f, 0f, -2f),
                new Vector3( 0f, 0f,  2f),
                new Vector3(-2f, 0f,  0f),
                new Vector3( 2f, 0f,  0f),
            };

            foreach (var offset in offsets)
            {
                var slot = stageFloorLists.Find(s =>
                    Vector3.Distance(s.transform.localPosition, originPos + offset) < 0.01f);
                if (slot == null) continue;

                if (slot.GetLongKeyHeadHolder() != null)
                {
                    var parent = slot.GetLongKeyHeadHolder().parent;
                    var longKeyParent = parent?.GetComponent<LongKeyHolder>();

                    longKeyParent?.SetLongKeyReleaseAnim();
                }
            }
        }


        //== 파이프라인, 자물쇠에서 사용 ==
        private void GimmickUnderFloor(CellEntry cell, Vector3 pos)
        {
            Transform objSlot = Spawn(prefabProperty.floorPrefab, pos, HolderType.CupHolderSlot);
            var floor = objSlot.GetComponent<StageFloor>();
            if (floor == null) return;
            floor.SetCupHolderSlotB(false);
            stageFloorLists.Add(floor);
        }

        //== 첫 터치가 이루어졌는지 체크 ==
        public void SetFirstTouchFlag(bool IsActive)
        {
            _bFirstTouch = IsActive;
            if (_bFirstTouch)
            {
                GameInfo.Instance?.SetGameState(InGameState.Playing);
                InGameUI.Instance?.InitItemGameBtn();
            }
            else
            {
                GameInfo.Instance?.SetGameState(InGameState.Ready);
                InGameUI.Instance?.InitItemGameBtn();
            }
        }

        public bool GetFirstTouchFlag() => _bFirstTouch;

        public List<StageFloor> GetStageFloorList() => stageFloorLists;

        //== 기믹 리스트에서 기믹 제거하는 함수 == 
        public void RemoveGimmickList(Transform target)
        {
            GameManager.Instance.RemoveFromList(gimmickList, target);
        }

        //== 컵홀더 리스트 추가하기 == 
        public void AddCupHolderList(CupHolder cup)
        {
            cupHolderList.Add(cup);
        }

        #region Wall Tables
        private static (int idx, float rotY) WallUpTable(WallUpDirectionType t) => t switch
        {
            WallUpDirectionType.Up => (1, -90f),
            WallUpDirectionType.UpRight => (2, -90f),
            WallUpDirectionType.UpLeft => (2, -180f),
            WallUpDirectionType.UpRightDown => (3, -90f),
            WallUpDirectionType.UpleftDown => (3, 90f),
            WallUpDirectionType.UpDownLeft => (10, -90f),
            WallUpDirectionType.UpDownRight => (9, -90f),
            WallUpDirectionType.AllDirection => (4, 90f),
            WallUpDirectionType.UpDown => (5, -90f),
            WallUpDirectionType.UpRightLeft => (3, 180),
            _ => (0, 0f),
        };

        private static (int idx, float rotY) WallMiddleTable(WallDirectionType t) => t switch
        {
            WallDirectionType.Up => (1, -90f),
            WallDirectionType.Right => (1, 0f),
            WallDirectionType.Down => (1, 90f),
            WallDirectionType.Left => (1, 180f),
            WallDirectionType.UpRight => (2, -90f),
            WallDirectionType.RightDown => (2, 0f),
            WallDirectionType.LeftDown => (2, 90f),
            WallDirectionType.UpLeft => (2, 180f),
            WallDirectionType.UpRightDown => (3, -90f),
            WallDirectionType.RightDownLeft => (3, 0f),
            WallDirectionType.DownLeftUp => (3, 90f),
            WallDirectionType.LeftupRight => (3, 180f),
            WallDirectionType.AllDirection => (4, 0f),
            WallDirectionType.UpDown => (5, -90f),
            WallDirectionType.LeftRight => (5, 0f),
            WallDirectionType.DigonalUpRight => (6, -90f),
            WallDirectionType.DigonalDownRight => (6, 0f),
            WallDirectionType.DigonalDownLeft => (6, 90f),
            WallDirectionType.DigonalUpleft => (6, 180f),
            WallDirectionType.DigonalRightUpDown => (7, -90f),
            WallDirectionType.DigonalDownLeftRight => (7, 0f),
            WallDirectionType.DigonalLeftUpDown => (7, 90f),
            WallDirectionType.DigonalUpLeftRight => (7, 180f),
            WallDirectionType.DigoanlAllDiretion => (8, 0f),
            WallDirectionType.MixUpDigonalDownRight => (9, -90f),
            WallDirectionType.MixRightDigonalDownLeft => (9, 0f),
            WallDirectionType.MixDownDigonalUpLeft => (9, 90f),
            WallDirectionType.MixLeftDigonalUpRight => (9, 180f),
            WallDirectionType.MixRightDigonalUpLeft => (10, 0f),

            WallDirectionType.MixLeftDigonalDownRight => (10, 180f),
            WallDirectionType.CombineUpRightDigonalDownLeft => (11, -90f),
            WallDirectionType.CombineRightDownDigonalUpLeft => (11, 0f),
            WallDirectionType.CombineDownLeftDigonalUpRight => (11, 90f),
            WallDirectionType.CombineLeftupDigonalDownRight => (11, 180f),
            _ => (0, 0f),
        };

        private static (int idx, float rotY) WallDownTable(WallDownDirectionType t) => t switch
        {
            WallDownDirectionType.AllDirection => (4, 0f),
            WallDownDirectionType.Up => (1, -90f),
            WallDownDirectionType.UpRight => (2, -90f),
            WallDownDirectionType.UpLeft => (2, 180f),
            _ => (0, 0f),
        };
        #endregion
    }
}
