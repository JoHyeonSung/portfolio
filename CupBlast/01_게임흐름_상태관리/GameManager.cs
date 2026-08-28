using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using FinalFlow;
namespace CupBlast
{
    public class GameManager : MonoSingleton<GameManager>
    {
        public Stage stage;
        public StageColorize stageColorize;
        public BallManager ballManager;
        public BallSpawner ballSpawner;
        public BlockManager blockManager;
        private int _preparedSceneHandle = -1;
        [Space, Header("Stage Block Property")]
        public GameBlockStageProperty gameBlockStageProeprty;
        [Space, Header("Current Stage Index")]
        public int currentStageIndex = 1;
        [Space, Header("Time Scale")]
        [SerializeField, Min(1f)] private float clearTimeScale = 3f;
        [SerializeField, Min(0f)] private float longPressDetectionTime = 0.5f;
        [SerializeField, Min(1f)] private float longPressTimeScale = 1.5f;
        [SerializeField, Min(0f)] private float longPressTweenDuration = 0.15f;
        private int _addedSlotCountThisStage;
        private bool _isPauseRequested;
        private bool _isGuaranteedClearSpeedActive;
        private Tween _longPressTimeScaleTween;
        private bool _isLongPressTracking;
        private bool _isLongPressSpeedActive;
        private float _longPressStartedUnscaledTime;
        private float _longPressOriginalTimeScale = 1f;

        public bool IsPauseRequested => _isPauseRequested;

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            CancelLongPressTimeScale(restoreOriginalTimeScale: false);
        }

        private void Start()
        {
            TryPrepareGameScene(SceneManager.GetActiveScene());
        }

        private void Update()
        {
            HandleLongPressTimeScale();
            EnsureManagedTimeScale();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TryPrepareGameScene(scene);
        }

        private void TryPrepareGameScene(Scene scene)
        {
            if (scene.name != "GameScene") return;
            if (_preparedSceneHandle == scene.handle) return;
            _preparedSceneHandle = scene.handle;
            StartCoroutine(CoPrepareGameSceneWithLoading());
        }

        private IEnumerator CoPrepareGameSceneWithLoading()
        {
            if (InGameUI.Instance != null)
                yield return InGameUI.Instance.RunLoadingSequence(OnGameReadyCore);
            else
                OnGameReadyCore();
        }

        //== 게임오버 ==
        public void OnGameOver(bool clear = false, bool rewardDouble = false)
        {
            if (clear == true)
            {
                var data = GameInfo.Instance.table.stageData.Get(currentStageIndex);
                var coin = data.GetCoin;
                if (rewardDouble == true)
                    coin *= 2;
                GameInfo.Instance.IncreaseCoin(coin);

                // 승리 이벤트 로그
                EventLog.GameEnd(LogEventGamePlayResult.Win, GameInfo.Instance.RetryCount.Value);

                GameInfo.Instance.IncreaseCurrentStageValue();
            }
            else
            {
                // 패배 이벤트 로그 (OnClickGiveUp 등에서 호출됨)
                EventLog.GameEnd(LogEventGamePlayResult.Lose, GameInfo.Instance.RetryCount.Value);
                GameInfo.Instance.IncreaseRetryCount();
            }

            currentStageIndex = GameInfo.Instance.CurrentStage.Value;
            GameInfo.Instance.Save();
        }

        //== 게임 스테이지 준비 (로딩 UI 포함: 씬 최초 진입·다음 스테이지 등) ==
        public void OnGameReady()
        {
            StartCoroutine(CoOnGameReadyWithLoading());
        }

        private IEnumerator CoOnGameReadyWithLoading()
        {
            if (InGameUI.Instance != null)
                yield return InGameUI.Instance.RunLoadingSequence(OnGameReadyCore);
            else
                OnGameReadyCore();
        }

        private void OnGameReadyCore()
        {
            if (gameBlockStageProeprty.blockData.stageDataList.Count < GameInfo.Instance.CurrentStage.Value)
            {
                LoadUIsScene();
                return;
            }
            StageData currentStageData = GetCurrentStageDataProperty();
            blockManager.LoadStage(currentStageData);
            // 게임 시작 로그 (최초 플레이로 기록, 재도전 데이터는 현재 부재하여 스킵)
            EventLog.GameStart(LogEventGamePlayEntryType.FirstPlay);
            stage.Init();
            SetPassKeyCount();

            if (InGameUI.Instance != null)
                InGameUI.Instance.InitUI();
        }


        /// <summary>
        /// 인게임 씬에서 UI씬으로 이동 
        /// </summary>
        /// <param name="IsPopup"> -> 인게임에서 UI로 넘어올때, 열어야 할 팝업이 있다면 Flag -> true </param>
        /// <param name="cb"> -> 인게임에서 UI로 넘어올때, 콜백 처리</param>
        public void LoadUIsScene(bool IsPopup = false, System.Action cb = null)
        {
            LoadSceneWithInGameLoading("UIs", IsPopup, cb);
        }

        public void LoadSceneWithInGameLoading(string sceneName, bool IsPopup = false, System.Action cb = null)
        {
            if (!isActiveAndEnabled)
            {
                SceneManager.LoadScene(sceneName);
                return;
            }

            StartCoroutine(CoLoadSceneWithInGameLoading(sceneName, IsPopup, cb));
        }

        // GameManager.cs
        private IEnumerator CoLoadSceneWithInGameLoading(string sceneName, bool IsPopup = false, System.Action cb = null)
        {
            if (InGameUI.Instance != null)
            {
                yield return InGameUI.Instance.RunSceneLoadSequence(sceneName, IsPopup, cb);
                yield break;
            }

            SceneManager.LoadScene(sceneName);
          
        }
        private void SetPassKeyCount()
        {
            DifficultyType difficultyType = GameInfo.Instance.GetDifficultyType(currentStageIndex);
            GameInfo.Instance.SetPassKeyCount(GameInfo.Instance.GetPassKeyCount(difficultyType));
        }

        public void SetItemAppearPopup()
        {
            InGameUI.Instance.popupUI.OpenInGameNewFeaturePopup();
        }

        //== 스테이지 관리하는 프로퍼티 ==
        public GameBlockStageProperty GetStageProperty()
        {
            return gameBlockStageProeprty;
        }

        //== 상단 현재 블록 스테이지 데이터 가져오는 함수 == 
        public StageData GetCurrentStageDataProperty()
        {
            int currentIndex = GameInfo.Instance.CurrentStage.Value;
            StageData currentStageData = GetStageProperty().blockData.stageDataList[currentIndex - 1];
            return currentStageData;
        }
        //CupBlast.StageInfo에서 StageData로 변환
        // public PaintInfo GetCurrentPaintDataProperty()
        // {
        //     int currentIndex = GameInfo.Instance.CurrentStage.Value;
        //     PaintInfo currentPaintData = GetStageProperty().cupHolderData.cupHolderInfoList[currentIndex - 1];
        //     return currentPaintData;
        // }

        //== Common Functions ==

        /// ==<summary>==
        /// ==특정 리스트에서 해당 객체를 탐색 후 제거== 
        /// ==</summary>==
        /// ==<param name="list"></param> : 리스트를 넣어줄 것==
        /// ==<param name="target"></param> : 리스트에서 탐색할 객체 ==
        public void RemoveFromList(List<Transform> list, Transform target)
        {
            if (list.Contains(target))
            {
                list.Remove(target);
                if (target != null) DestroyImmediate(target.gameObject);
            }
        }

        /// <summary>
        /// 특정 오브젝트들의 머테리얼을 일괄 변경
        /// </summary>
        /// <param name="renderers">머테리얼을 변경할 Meshrednerer 배열</param>
        /// <param name="material">적용할 머테리얼</param>
        /// <param name="materialIndex">변경할 머테리얼 슬롯 인덱스 (기본값 0)</param>
        public void ChangeMaterial(List<MeshRenderer> renderers, Material material, int materialIndex = 0)
        {
            if (material == null) return;

            foreach (var renderer in renderers)
            {
                if (renderer == null) continue;
                var mats = renderer.materials;
                if (materialIndex >= mats.Length) continue;
                mats[materialIndex] = material;
                renderer.materials = mats;
            }
        }

        //== 인게임 타임스케일 조절 == 
        public void SetPause(bool isPause)
        {
            _isPauseRequested = isPause;
            if (isPause)
                CancelLongPressTimeScale(restoreOriginalTimeScale: false);
            ApplyManagedTimeScale();
        }

        public void SetGuaranteedClearSpeedActive(bool isActive)
        {
            _isGuaranteedClearSpeedActive = isActive;
            if (isActive)
                CancelLongPressTimeScale(restoreOriginalTimeScale: false);
            ApplyManagedTimeScale();
        }

        public void ResetManagedTimeScale()
        {
            CancelLongPressTimeScale(restoreOriginalTimeScale: false);
            _isPauseRequested = false;
            _isGuaranteedClearSpeedActive = false;
            Time.timeScale = 1f;
        }

        private void EnsureManagedTimeScale()
        {
            if (!_isPauseRequested && !_isGuaranteedClearSpeedActive)
                return;

            float desired = GetManagedTimeScale();
            if (!Mathf.Approximately(Time.timeScale, desired))
                Time.timeScale = desired;
        }

        private void ApplyManagedTimeScale()
        {
            Time.timeScale = GetManagedTimeScale();
        }

        private float GetManagedTimeScale()
        {
            if (_isPauseRequested)
                return 0f;

            if (_isGuaranteedClearSpeedActive)
                return clearTimeScale;

            return 1f;
        }

        public int GetMaxCupSlotCount()
        {
            return ballSpawner != null && ballSpawner.CupHolderPositionList != null
                ? ballSpawner.CupHolderPositionList.Count
                : 0;
        }

        public int GetCurrentCupSlotCount()
        {
            if (stage != null)
                return Mathf.Max(0, stage.GetOccupiedCupSlotCount());

            return ballSpawner != null ? Mathf.Max(0, ballSpawner.ActiveCupCount) : 0;
        }

        public int GetMaxAddSlotCountPerStage()
        {
            GameDefine gameDefine = GameInfo.Instance != null && GameInfo.Instance.table != null
                ? GameInfo.Instance.table.gameDefine
                : null;
            if (gameDefine == null) return 1;
            return Mathf.Max(0, gameDefine.MaxAddSlotCount);
        }

        public void RegisterStageInitialCupSlotCount()
        {
            _addedSlotCountThisStage = 0;
            RefreshAddSlotVisibility();
        }

        public bool HasAddedSlotThisStage()
        {
            return _addedSlotCountThisStage > 0;
        }

        public bool CanAddSlotThisStage()
        {
            if (stage == null || stage.conveyor == null) return false;
            if (stage.conveyor.runtimeCanonPrefab == null) return false;
            return _addedSlotCountThisStage < GetMaxAddSlotCountPerStage();
        }

        public bool CanOpenAddSlotPopup()
        {
            return CanAddSlotThisStage();
        }

        public void RefreshAddSlotVisibility()
        {
            stageColorize?.SetAddSlotVisible(CanAddSlotThisStage());
        }

        //== 추가 슬롯 잠금해제 == 
        public bool UnlockAddSlot(System.Action cb = null)
        {
            return UnlockAddSlotInternal(countAgainstStageLimit: true, cb);
        }

        public bool UnlockAddSlotForContinue(System.Action cb = null)
        {
            return UnlockAddSlotInternal(countAgainstStageLimit: false, cb);
        }

        private bool UnlockAddSlotInternal(bool countAgainstStageLimit, System.Action cb)
        {
            if (countAgainstStageLimit && !CanAddSlotThisStage())
                return false;

            Conveyor conveyor = stage != null ? stage.conveyor : null;
            if (conveyor == null || conveyor.runtimeCanonPrefab == null)
                return false;

            int beforeSlotCount = GetMaxCupSlotCount();
            conveyor.TryQueueRuntimeCanonFromPrefab();

            if (GetMaxCupSlotCount() <= beforeSlotCount)
                return false;

            if (countAgainstStageLimit)
                _addedSlotCountThisStage++;

            bool keepAddSlotVisible = CanAddSlotThisStage();
            stageColorize?.UnlockSlot(keepAddSlotVisible, cb);
            return true;
        }

        private void OnMouseDown()
        {
            BeginLongPressTracking();
        }

        private void OnMouseUp()
        {
            EndLongPressTracking();
        }

        private void HandleLongPressTimeScale()
        {
            if (Input.GetMouseButtonDown(0))
                BeginLongPressTracking();

            if (_isLongPressTracking && !_isLongPressSpeedActive)
            {
                if (!CanTrackLongPressTimeScale())
                {
                    CancelLongPressTimeScale(restoreOriginalTimeScale: false);
                }
                else if (Time.unscaledTime - _longPressStartedUnscaledTime >= longPressDetectionTime)
                {
                    ActivateLongPressTimeScale();
                }
            }

            if (_isLongPressSpeedActive && HasBlockingLongPressTimeScaleState())
                CancelLongPressTimeScale(restoreOriginalTimeScale: false);

            if (Input.GetMouseButtonUp(0))
                EndLongPressTracking();
        }

        private void BeginLongPressTracking()
        {
            if (_isLongPressTracking)
                return;

            if (IsPointerOverUI())
                return;

            if (!CanTrackLongPressTimeScale())
                return;

            _isLongPressTracking = true;
            _isLongPressSpeedActive = false;
            _longPressStartedUnscaledTime = Time.unscaledTime;
            _longPressOriginalTimeScale = Time.timeScale;
        }

        private void EndLongPressTracking()
        {
            if (!_isLongPressTracking)
                return;

            bool shouldRestoreOriginalTimeScale = _isLongPressSpeedActive && !HasBlockingLongPressTimeScaleState();
            CancelLongPressTimeScale(shouldRestoreOriginalTimeScale);
        }

        private void ActivateLongPressTimeScale()
        {
            if (_isLongPressSpeedActive)
                return;

            if (!CanTrackLongPressTimeScale())
            {
                CancelLongPressTimeScale(restoreOriginalTimeScale: false);
                return;
            }

            _isLongPressSpeedActive = true;
            TweenTimeScale(longPressTimeScale);
        }

        private void CancelLongPressTimeScale(bool restoreOriginalTimeScale)
        {
            _isLongPressTracking = false;
            bool wasLongPressSpeedActive = _isLongPressSpeedActive;
            _isLongPressSpeedActive = false;

            _longPressTimeScaleTween?.Kill();
            _longPressTimeScaleTween = null;

            if (restoreOriginalTimeScale && wasLongPressSpeedActive)
                TweenTimeScale(_longPressOriginalTimeScale);
        }

        private void TweenTimeScale(float targetTimeScale)
        {
            _longPressTimeScaleTween?.Kill();
            _longPressTimeScaleTween = DOTween.To(
                    () => Time.timeScale,
                    value => Time.timeScale = value,
                    targetTimeScale,
                    longPressTweenDuration)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true)
                .OnKill(() => _longPressTimeScaleTween = null)
                .OnComplete(() => _longPressTimeScaleTween = null);
        }

        private bool CanTrackLongPressTimeScale()
        {
            return !HasBlockingLongPressTimeScaleState()
                && Mathf.Approximately(Time.timeScale, GetManagedTimeScale());
        }

        private bool HasBlockingLongPressTimeScaleState()
        {
            if (_isPauseRequested || _isGuaranteedClearSpeedActive)
                return true;

            if (stage == null)
                return false;

            return stage.IsFingerItemModeActive || stage.IsSuperCupItemModeActive;
        }

        private bool IsPointerOverUI()
        {
            if (EventSystem.current == null)
                return false;

            if (Input.touchCount > 0)
                return EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId);

            return EventSystem.current.IsPointerOverGameObject();
        }


#if UNITY_EDITOR
        public GameObject ballPrefab;
        public Material ballMaterial;
#endif


        //============================================ FX ===========================================================
        //FX를 한곳에서 관리하기 위함

        public void ProduceLockFx(GameObject parent, Vector3 pos, Vector3 scale)
        {
            ParticleSystem fx = Instantiate(stage.prefabProperty.lockBrokenFx, parent.transform);
            if (fx != null)
            {
                fx.transform.localPosition = pos;
                fx.transform.localScale = scale;

                Destroy(fx, 2f);
            }
        }

        public void ProduceCupDepletedFx(Vector3 worldPosition)
        {
            if (stage == null || stage.prefabProperty == null || stage.prefabProperty.cupDepletedFx == null)
                return;

            ParticleSystem fx = Instantiate(stage.prefabProperty.cupDepletedFx, worldPosition, Quaternion.identity);
            if (fx != null)
                Destroy(fx.gameObject, 2f);
        }
    }
}
