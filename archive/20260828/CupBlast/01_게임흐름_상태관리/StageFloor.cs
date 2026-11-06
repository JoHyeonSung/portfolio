using DG.Tweening;
using UnityEngine;

namespace CupBlast
{
    public class StageFloor : MonoBehaviour
    {
        [Header("Full Slot Feedback")]
        [SerializeField] private SpriteRenderer floorSpriteRenderer;
        [SerializeField] private Color floorAlertColor = new(1f, 0.35f, 0.35f, 1f);

        private const float FullSlotFlashHalfDuration = 0.1f;

        private CupHolder cupHolder;
        private PipeLine pipeHolder;
        private LockHolder lockHolder;
        private HammerHolder hammerHolder;
        private StoneHolder stoneHolder;
        private Transform longKeyHeaderHolder;
        private Transform longkeyHoler;
        private Tween _floorAlertTween;
        private Color _defaultFloorColor;
        private bool _hasDefaultFloorColor;
        public bool IsSlotB;
        public bool IsSlotA;

        private void Awake()
        {
            CacheFloorSpriteRenderer();
            CaptureDefaultFloorColor();
        }

        private void OnDestroy()
        {
            RestoreFloorColor();
        }

        /// <summary>
        /// == StageFloor에 각 Holder를 넣는 이유 : 각각 홀더들의 에셋들의 OffSet과 Scale의 처리로 제대로된 Cell의 위치를 반환하기 어려움 == 
        /// == Stage스크립트의 StageFloorLists.Find를 통해 해당 셀의 LocalPosition값을 가져오기 쉬워짐 == 
        /// </summary>
        
        //============================================= 컵홀더 =================================================
        public void SetCupHolder(CupHolder cupholder)
        {
            this.cupHolder = cupholder;
        }

        public CupHolder GetCupHolder() => cupHolder;
        public void ReleaseCupHolder()
        {
            cupHolder = null;
        }


        //============================================= 파이프 =================================================
        public void SetPipeHolder(PipeLine pipe)
        {
            pipeHolder = pipe;
        }

        public PipeLine GetPipeHolder()
        {
            return pipeHolder;
        }

        //============================================= 자물쇠 =================================================
        public void SetLockHolder(LockHolder trans)
        {
            lockHolder = trans;
        }

        public LockHolder GetLockHolder() => lockHolder;

        public void ReleaseLockHolder()
        {
            lockHolder = null;
        }
        //============================================= 망치 =================================================
        public void SetHammerHolder(HammerHolder hammer)
        {
            hammerHolder = hammer;
        }

        public HammerHolder GetHammerHolder() => hammerHolder;

        public void ReleaseHammerHolder()
        {
            hammerHolder = null;
        }
        //============================================= 돌 =================================================
        public void SetStoneHolder(StoneHolder stone)
        {
            stoneHolder = stone;
        }

        public StoneHolder GetStoneHolder() => stoneHolder;

        public void ReleaseStoneHolder()
        {
            stoneHolder = null;
        }
        //============================================= 긴 열쇠 =================================================
        public void SetLongKeyHeadHolder(Transform longKeyHead)
        {
            this.longKeyHeaderHolder =longKeyHead;
        }
        public Transform GetLongKeyHeadHolder() => longKeyHeaderHolder;
        
        public void ReleaseLongKeyHeadHolder()
        {
            longKeyHeaderHolder = null;
        }
        //== 몸통 부분
        public void SetLongKeyHolder(Transform longKey)
        {
            longkeyHoler = longKey;
        }
        public Transform GetLongKeyHolder() => longkeyHoler;

        public void ReleaseLongKeyHolder()
        {
            longkeyHoler = null;
        }

        //============================================= SlotB설정 =================================================
        public void SetCupHolderSlotB(bool IsActive)
        {
            IsSlotB = IsActive;
            IsSlotA = !IsActive;
        }

    
        public bool GetIsSlotA() => IsSlotA;
        public bool GetIsSlotB() => IsSlotB;

        //== 슬롯이 Max치일때 처리하는 함수== 
        public void PlayFullSlotRejectFeedback()
        {
            cupHolder?.PlayFullSlotRejectShake(this);
            PlayFloorAlertFlash();
        }

        //== 슬롯이 Max치일때, 바닥 색 변경하는 함수 ==
        private void PlayFloorAlertFlash()
        {
            CacheFloorSpriteRenderer();
            CaptureDefaultFloorColor();
            if (floorSpriteRenderer == null) return;

            RestoreFloorColor();

            _floorAlertTween = DOTween.Sequence()
                .Append(floorSpriteRenderer.DOColor(floorAlertColor, FullSlotFlashHalfDuration))
                .Append(floorSpriteRenderer.DOColor(_defaultFloorColor, FullSlotFlashHalfDuration))
                .SetUpdate(true)
                .OnKill(() =>
                {
                    if (floorSpriteRenderer != null && _hasDefaultFloorColor)
                        floorSpriteRenderer.color = _defaultFloorColor;
                    _floorAlertTween = null;
                })
                .OnComplete(() => _floorAlertTween = null);
        }

        private void CacheFloorSpriteRenderer()
        {
            if (floorSpriteRenderer != null) return;

            floorSpriteRenderer = GetComponent<SpriteRenderer>();
            if (floorSpriteRenderer == null)
                floorSpriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void CaptureDefaultFloorColor()
        {
            if (_hasDefaultFloorColor || floorSpriteRenderer == null) return;

            _defaultFloorColor = floorSpriteRenderer.color;
            _hasDefaultFloorColor = true;
        }

        private void RestoreFloorColor()
        {
            if (_floorAlertTween != null)
            {
                _floorAlertTween.Kill();
                _floorAlertTween = null;
                return;
            }

            if (floorSpriteRenderer != null && _hasDefaultFloorColor)
                floorSpriteRenderer.color = _defaultFloorColor;
        }

    }
}
