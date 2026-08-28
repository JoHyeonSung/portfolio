using System.Collections.Generic;
using TMPro;
using UnityEngine;
using DG.Tweening;
using MiniGameUtils;
using System.Linq;

namespace CupBlast
{
    public class CupHolder : HMonoBehaviour
    {
        private CellEntry cell;
        [Header("CupHolder Mesh")]
        public MeshRenderer cupBody;
        public MeshRenderer cupOutline;
        public SpriteRenderer cupBall;
        public TextMeshPro txtBallCount;

        public List<Color> cupColors = new List<Color>();
        private List<Color> emissionColors = new List<Color>();
        public int ballCount;
        public int colorIndex;

        [Space, Header("CupHolder Lid")]
        public bool IsHide = false;

        [Space, Header("Gimmick")]
        [SerializeField] bool IsSecret;
        [SerializeField] TextMeshPro IsSecretQuestion_Text;
        [SerializeField] bool IsIce;
        [SerializeField] Transform IceObj;
        [SerializeField] TextMeshPro IceCount_Text;
        [SerializeField] int IsIceCount;
        [SerializeField] bool IsLink;
        [SerializeField] int linkGroupId = -1;
        [SerializeField] Transform linkGroupRopeObj;
        [SerializeField] bool IsColorChange;
        [SerializeField] int colorChangeCupId = -1;
        [SerializeField] GameObject colorChange_Obj;


        private Material outlineMat;

        [Space, Header("Common")]
        private bool isGetBalls = false;
        [Space, Header("Burst Visual Balls (3D)")]
        [SerializeField]
        private List<Vector3> burstBallLocalPositions = new List<Vector3>
        {
            new Vector3(0.9270741f, 0.9355302f, 2.002285f),
            new Vector3(0.02f, 0.75f, 0.69f),
            new Vector3(-1.21f, 2.94f, -0.57f),
            new Vector3(0.83f, 2.9f, 1.26f),
            new Vector3(-1.931303f, 0.5147834f, -0.9336282f),
            new Vector3(-1.044011f, 1.688545f, 0.3702787f),
            new Vector3(2.099643f, 1.172076f, -0.8460885f),
            new Vector3(0.5413236f, 1.606536f, -2.27726f),
            new Vector3(2.201861f, 1.965419f, 0.9157752f),
            new Vector3(-1.348686f, 2.044699f, -1.997122f),
            new Vector3(-0.4762553f, 3.500068f, 0.8926739f),
            new Vector3(0.02204288f, 3.429091f, -1.7487f),
            new Vector3(-2.516034f, 2.617545f, -0.5374361f),
            new Vector3(1.83f, 2.59f, -0.83f),
            new Vector3(0.6889677f, 2.358582f, -0.2204256f),
            new Vector3(-0.4507442f, 2.245851f, 2.38708f),
            new Vector3(-2.144286f, 2.781706f, 1.57433f),
        };
        [SerializeField, Min(0.01f)] private float burstBallLocalScale = 170f;
        [SerializeField] private bool useBurstVisualBalls = true;
        [Space, Header("Depleted Animation")]
        [SerializeField, Min(0.01f)] private float depletedRiseDistance = 1.5f;
        [SerializeField, Min(0.01f)] private float depletedDuration = 0.25f;

        private Transform _burstBallRoot;
        private readonly List<GameObject> _burstVisualBallsSortedByTop = new List<GameObject>();
        private Material _burstBallMaterialInstance;
        private int _nextBurstVisualOffIndex;
        private bool _isDepletedAnimating;


        private Collider collide;

        public (int colorIndex, int ballCount, bool isGetBalls) GetCupBalls()
        {
            return (colorIndex, ballCount, isGetBalls);
        }

        [Space, Header("Animation")]
        private static readonly Vector3 OpenRotationEuler = new(8f, -90f, 0f);
        private static readonly Vector3 CloseRotationEuler = new(0f, 90f, 180f);
        private float OPEN_DURATION = 0.8f;
        private Sequence _openSequence;
        private Sequence _closeSequqnce;
        private Tween _fingerIdleScaleTween;
        private Vector3 _fingerIdleBaseScale;
        private bool _hasFingerIdleBaseScale;
        [Space, Header("Full Slot Feedback")]
        [SerializeField, Min(0f)] private float fullSlotShakeMaxAngle = 12f;
        private const float FullSlotShakeDuration = 0.45f;
        private const float FullSlotShakeCycles = 2f;
        private const float FullSlotShakeDamping = 2.8f;
        private Tween _fullSlotShakeTween;
        private bool isOpen = false;
        public bool GetIsOpen() => isOpen;
        private bool IsExit = false;


        /// <summary>
        /// Finger 아이템 등에서 열림 애니메이션 없이, 열린 컵과 동일한 최종 상태로 스냅합니다.
        /// (DOTween 제거 → 회전·스케일·Y·아웃라인·스프라이트·카운트 표시)
        /// </summary>
        public void ApplyFingerBurstOpenVisualState()
        {
            if (GameManager.Instance == null || GameManager.Instance.stage == null) return;

            StopFullSlotRejectShake();
            StopFingerIdleScaleTween();
            _openSequence?.Kill();
            _closeSequqnce?.Kill();

            bool alreadyOpen = isOpen && !GetIsHideFlag();

            SetIsHideFlag(false);
            SetColliderActive(true);
            UpdateCupCountText();
            CupCountTextActive(true);
            SetCupBallSpriteVisible(true);

            var dp = GameManager.Instance.stage.directionProperty;
            float scale = dp.fCupHolderScale;
            float h = dp.fCupHolderHeight;

            if (!alreadyOpen)
            {
                transform.localRotation = Quaternion.Euler(OpenRotationEuler);
                transform.localScale = Vector3.one * scale;
                var lp = transform.localPosition;
                lp.y = h;
                transform.localPosition = lp;
            }

            if (cupBody != null && cupBody.materials.Length == 1 && outlineMat != null)
                AddCupOutlineColor();

            if (cupColors.Count > 0)
                ApplyOutlineColor(cupColors[0]);

            isOpen = true;
        }

        public void ApplyShuffleVisualState(bool shouldOpen, bool showCountText = true)
        {
            if (GameManager.Instance == null || GameManager.Instance.stage == null) return;

            StopFullSlotRejectShake();
            StopFingerIdleScaleTween();
            _openSequence?.Kill();
            _closeSequqnce?.Kill();

            var dp = GameManager.Instance.stage.directionProperty;

            if (shouldOpen)
            {
                SetIsHideFlag(false);
                SetColliderActive(true);
                UpdateCupCountText();
                CupCountTextActive(showCountText);
                SetCupBallSpriteVisible(true);

                transform.localRotation = Quaternion.Euler(OpenRotationEuler);
                transform.localScale = Vector3.one * dp.fCupHolderScale;

                RemoveOutlineMaterials();
                AddCupOutlineColor();

                if (cupColors.Count > 0)
                    ApplyOutlineColor(cupColors[0]);

                isOpen = true;
                return;
            }

            SetIsHideFlag(true);
            SetColliderActive(false);
            UpdateCupCountText();
            CupCountTextActive(showCountText);
            SetCupBallSpriteVisible(false);

            transform.localRotation = Quaternion.Euler(CloseRotationEuler);
            transform.localScale = dp.vHideCupHolderLocalScale;

            RemoveOutlineMaterials();

            isOpen = false;
        }

        //== Hide된 컵홀더 열리는 애니메이션 함수 == 
        public void OpenCupHolderAnimation(System.Action cb = null)
        {
            StopFullSlotRejectShake();
            StopFingerIdleScaleTween();
            SetIsHideFlag(false);
            SetColliderActive(true);
            UpdateCupCountText();
            CupCountTextActive(true);

            _openSequence?.Kill();
            transform.localRotation = Quaternion.Euler(CloseRotationEuler);

            var duration = GameManager.Instance?.stage.directionProperty.OpenCupHolderDuration ?? 0.4f;
            var scale = GameManager.Instance?.stage.directionProperty.fCupHolderScale ?? 0.24f;
            float fHegiht = GameManager.Instance.stage.directionProperty.fCupHolderHeight;

            var openRotationCurve = GameManager.Instance.stage.directionProperty.OpenCupHolderRotationCurve;
            var openMoveCurve = GameManager.Instance.stage.directionProperty.OpenCupHolderMoveCurve;

            _openSequence = DOTween.Sequence()
              .Append(transform.DOLocalRotate(
            OpenRotationEuler, duration).SetEase(openRotationCurve))
            .Join(transform.DOScale(new Vector3(scale, scale, scale), duration / 2))
            .Join(transform.DOLocalMoveY(fHegiht + 0.5f, 0.2f).SetEase(openMoveCurve))
            .JoinCallback(() =>
            {
                SetCupBallSpriteVisible(true);
                if (GetIsSecretCupHolderFlag())
                    ProcessDepeletedSecretCupHolder();
                else
                    AddCupOutlineColor();
            })
            .Append(transform.DOLocalMoveY(fHegiht, 0.2f).SetEase(openMoveCurve))
            .AppendInterval(0.1f)
            .OnComplete(() =>
            {
                cb?.Invoke();
                isOpen = true;
            });
        }

        //== Open된 컵 아웃라인 추가 == 
        public void AddCupOutlineColor()
        {
            if (GetIsSecretCupHolderFlag()) return;
            if (cupBody == null || cupOutline == null) return;
            if (cupBody.materials.Length > 1 && cupOutline.materials.Length > 1) return;

            Material bodyOutlineMaterial = outlineMat ?? cupBodyOutlineMat;
            Material outlineRendererMaterial = cupOutlineMat ?? outlineMat ?? bodyOutlineMaterial;
            if (bodyOutlineMaterial == null || outlineRendererMaterial == null) return;

            var mats = cupBody.materials;
            if (mats.Length == 1)
            {
                var newMats = new Material[mats.Length + 1];
                mats.CopyTo(newMats, 0);
                newMats[newMats.Length - 1] = bodyOutlineMaterial;
                cupBody.materials = newMats;
            }

            var outlineMats = cupOutline.materials;
            if (outlineMats.Length == 1)
            {
                var newOutlineMats = new Material[outlineMats.Length + 1];
                outlineMats.CopyTo(newOutlineMats, 0);
                newOutlineMats[newOutlineMats.Length - 1] = outlineRendererMaterial;
                cupOutline.materials = newOutlineMats;
            }
        }

        //== 컬러체인지 컵에서 닫히는 애니메이션 처리 함수 ==
        public void CloseOpenCupHolderAnimation()
        {
            StopFullSlotRejectShake();
            StopFingerIdleScaleTween();
            SetIsHideFlag(true);
            SetColliderActive(false);
            UpdateCupCountText();
            CupCountTextActive(false);

            _closeSequqnce?.Kill();
            var originY = GameManager.Instance.stage.directionProperty.fCupHolderHeight;
            var originScale = GameManager.Instance.stage.directionProperty.vHideCupHolderLocalScale;
            Vector3 rotation = CloseRotationEuler;
            var closeRotationCurve = GameManager.Instance.stage.directionProperty.CloseCupHolderRotationCurve;
            var closeMoveCurve = GameManager.Instance.stage.directionProperty.CloseCupHolderMoveCurve;
            var closeDuration = GameManager.Instance.stage.directionProperty.CloseCupHolderDuration;
            _closeSequqnce = DOTween.Sequence()
                .Append(transform.DOLocalRotate(rotation, closeDuration).SetEase(closeRotationCurve))
                .Join(transform.DOScale(originScale, closeDuration / 2))
                .Join(transform.DOLocalMoveY(originY + 0.5f, closeDuration / 4).SetEase(closeMoveCurve))
                .AppendCallback(() =>
                {
                    HideCupRemoveOutlineColor();
                })
                .OnComplete(() => transform.DOLocalMoveY(originY, closeDuration / 4).SetEase(closeMoveCurve));
        }


        //== hide된 컵 아웃라인 제거 ==
        public void HideCupRemoveOutlineColor()
        {
            if (GetIsHideFlag())
            {
                if (GetIsHideFlag() && !GetIsSecretCupHolderFlag())
                {
                    RemoveOutlineMaterials();
                }
            }
        }

        //== Hide된 컵홀더는 아웃라인 제거 == 
        private void RemoveOutlineMaterials()
        {
            if (cupBody != null)
            {
                var mats = cupBody.materials;
                if (mats.Length > 1)
                {
                    outlineMat = mats[1];
                    cupBodyOutlineMat = mats[1];
                    cupBody.materials = mats.Where((_, i) => i != 1).ToArray();
                }
            }

            if (cupOutline != null)
            {
                var outlineMats = cupOutline.materials;
                if (outlineMats.Length > 1)
                {
                    cupOutlineMat = outlineMats[1];
                    cupOutline.materials = outlineMats.Where((_, i) => i != 1).ToArray();
                }
            }
        }

        //== 숨겨져 있는 컵홀더는 콜라이더를 꺼서, 클릭을 방지시킴(GetIsHideFlag)과 함께 이중 방지 == 
        public void SetColliderActive(bool IsActive)
        {
            if (IsActive)
            {
                if (GetIsIceCupHolderFlag() || GetIsSecretCupHolderFlag())
                {
                    GetComponent<Collider>().enabled = false;
                }
                else
                {
                    GetComponent<Collider>().enabled = true;
                }
            }
            else
                GetComponent<Collider>().enabled = IsActive;
        }

        public void SetIsGetBalls(bool isGetBalls)
        {
            this.isGetBalls = isGetBalls;
        }

        public void SetIsFirstRow(bool IsFirstRow)
        {
            if (IsFirstRow)
            {
                if (GetIsIceCupHolderFlag() || GetIsSecretCupHolderFlag())
                    SetIsHideFlag(true);
            }
        }

        public void SetIsHideFlag(bool IsActive)
        {
            IsHide = IsActive;
        }

        public bool GetIsHideFlag() => IsHide;

        public void SetIsExitFlag(bool IsActive)
        {
            IsExit = IsActive;
        }

        public bool GetIsExitFlag() => IsExit;

        //== 기본 세팅 함수 == 
        public void SetCupHolder(CellEntry cell)
        {
            this.cell = cell;
            SetSecretCupHolder(cell);
            SetIceCupHolder(cell);
            SetLinkedHolder(cell);
            SetColorChangeHolder(cell);
            SetCupCount(cell);
            SetCupColor(cell);
            SetCupBallSpriteVisible(true);
            ClearBurstVisualBalls();
        }

        //== Color ==============================================================

        //== 공통 내부 함수 ==
        private void ApplyCupColor(Color baseColor, Color emissionColor, int index)
        {
            cupColors.Clear();
            emissionColors.Clear();
            cupColors.Add(baseColor);
            emissionColors.Add(emissionColor);

            //== 물음표 홀더와 컬러체인지컵 숨겨져있는건 아웃라인 제거 == 
            if (cupBody != null && cupBody.materials.Length > 0 && GetIsSecretCupHolderFlag())
            {
                var secretBaseColor = GameManager.Instance.stage.directionProperty.secretBaseColorMat;
                var secretEmissionColor = GameManager.Instance.stage.directionProperty.secretEmissionColorMat;
                var mats = cupBody.materials;
                mats[0].SetColor("_BaseColor", secretBaseColor);
                mats[0].SetColor("_EmissionColor", secretEmissionColor);
                cupBody.materials = mats;
            }
            else if (cupBody != null && cupBody.materials.Length > 0 && GetIsColorChangeHolderFlag() && GetIsHideFlag())
            {
                var mats = cupBody.materials;
                mats[0].SetColor("_BaseColor", baseColor);
                mats[0].SetColor("_EmissionColor", emissionColor);
                cupBody.materials = mats;
            }
            else if (cupBody != null && cupBody.materials.Length > 0)
            {
                var mats = cupBody.materials;
                mats[0].SetColor("_BaseColor", baseColor);
                mats[0].SetColor("_EmissionColor", emissionColor);
                if (mats.Length < 2 && cupBodyOutlineMat != null)
                {
                    var newMats = new Material[2];
                    newMats[0] = mats[0];
                    newMats[1] = cupBodyOutlineMat;
                    cupBody.materials = newMats;

                    if (cupOutline != null && cupBodyOutlineMat != null)
                    {
                        var outlineMats = cupOutline.materials;
                        if (outlineMats.Length < 2)
                        {
                            var newOutlineMats = new Material[2];
                            newOutlineMats[0] = outlineMats.Length > 0 ? outlineMats[0] : null;
                            newOutlineMats[1] = cupBodyOutlineMat;
                            cupOutline.materials = newOutlineMats;
                        }
                    }
                }
                else
                {
                    cupBody.materials = mats;
                }
            }

            if (cupBall != null && !GetIsSecretCupHolderFlag())
                cupBall.color = baseColor;
            else
                cupBall.color = GameManager.Instance.stage.directionProperty.secretBaseColorMat;

            colorIndex = index;
            if (!GetIsColorChangeHolderFlag())
                ApplyOutlineColor(baseColor);
        }


        private Material cupBodyOutlineMat;
        private Material cupOutlineMat;

        //== 아웃라인 공통 내부 함수 ==
        private void ApplyOutlineColor(Color baseColor)
        {
            if (cupBody == null || cupBody.materials.Length < 2) return;

            if (GetIsSecretCupHolderFlag())
            {
                cupBodyOutlineMat = cupBody.materials[1];
                //cupOutlineMat = cupOutline.materials[1];

                //== 머테리얼 아웃라인 제거 ==
                var bodyMats = cupBody.materials.Where((_, i) => i != 1).ToArray();
                var cupOutlinemats = cupOutline.materials.Where((_, i) => i != 1).ToArray();
                cupBody.materials = bodyMats;
                cupOutline.materials = cupOutlinemats;
                return;
            }
            Color.RGBToHSV(baseColor, out float h, out float s, out float v);
            Color outlineColor = Color.HSVToRGB(h, s, v * 0.33f);
            var mats = cupBody.materials;
            var outlineMats = cupOutline.materials;
            mats[1].SetColor("_Color", outlineColor);
            outlineMats[1].SetColor("_Color", outlineColor);
            cupBody.materials = mats;
            cupOutline.materials = outlineMats;
        }

        //== CellEntry로 세팅 (일반 컵홀더) ==
        public void SetCupColor(CellEntry cell)
        {
            ApplyCupColor(cell.baseColor, cell.emissionColor, cell.paletteColorIndex);
        }

        //== 파이프에서 사용 ==
        public void SetCupColorPipe(Color baseColor, Color emissionColor, int index)
        {
            ApplyCupColor(baseColor, emissionColor, index);
        }


        //== 컬러체인지 색 변경 ==
        public void SetChangeCupHolderMat(int changeColorIndex, Color changeColor, Color emissionColor)
        {
            ApplyCupColor(changeColor, emissionColor, changeColorIndex);
        }

        //== 컬러체인지 기믹 오브젝트 색상 변경 ==
        public void SetColorChangeObjMat(Color color)
        {
            if (colorChange_Obj == null) return;
            var renderer = colorChange_Obj.GetComponent<MeshRenderer>();
            if (renderer == null || renderer.materials.Length == 0) return;
            var mats = renderer.materials;
            mats[0].SetColor("_BaseColor", color);
            renderer.materials = mats;
        }

        public List<Color> GetCupColor() => cupColors;
        public List<Color> GetEmissionColor() => emissionColors;

        // == Ball Count =========================================================

        //== 데이터에서 볼카운트 가져오는 함수 == 
        private void SetCupCount(CellEntry cell)
        {
            ballCount = cell.BallCount;
            UpdateCupCountText();
        }

        //== 데이터에서 파이프 볼 카운트 가져오는 함수==
        public void SetCupPipeCount(int ballCount)
        {
            this.ballCount = ballCount;
        }

        //== 데이터에서 컬러체인지 컵 볼카운트 가져오는 함수 == 
        public void SetChangeBallCount(int changeColorBallCount)
        {
            ballCount = changeColorBallCount;
            UpdateCupCountText();
        }

        //== 일반적인 컵홀더 볼카운트 감소 함수 ==
        public void DecreaseCupCount()
        {
            ballCount--;
            UpdateCupCountText();
            ProcessDepletedCupHolder();
        }

        //== 볼카운트 업데이트 함수 == 
        public void UpdateCupCountText()
        {
            txtBallCount.text = ballCount.ToString();
        }

        //== 볼카운트 텍스트 활성화 함수 ==
        public void CupCountTextActive(bool IsActive)
        {
            txtBallCount.gameObject.SetActive(IsActive);
        }

        //== 볼카운트 전부 소진되었을때 함수 == 
        private void ProcessDepletedCupHolder(System.Action cb = null)
        {
            if (ballCount <= 0)
            {
                ballCount = 0;
                UpdateCupCountText();
                cb?.Invoke();
            }
        }

        //== 볼카운트 전부 소진시, 애니메이션 처리 == 
        public void PlayDepletedAnimationAndDestroy()
        {
            if (_isDepletedAnimating)
                return;

            _isDepletedAnimating = true;
            StopFullSlotRejectShake();
            StopFingerIdleScaleTween(false);
            _openSequence?.Kill();
            _closeSequqnce?.Kill();
            transform.DOKill();

            SetColliderActive(false);
            transform.SetParent(null, true);

            Vector3 startWorldPosition = transform.position;
            float duration = Mathf.Max(0.01f, depletedDuration);

            Sequence depletedSequence = DOTween.Sequence();
            depletedSequence.Join(transform.DOMoveY(startWorldPosition.y + depletedRiseDistance, duration).SetEase(Ease.OutQuad));
            depletedSequence.Join(transform.DOScale(Vector3.zero, duration).SetEase(Ease.InBack));
            depletedSequence.OnComplete(() =>
            {
                GameManager.Instance?.ProduceCupDepletedFx(transform.position);
                Destroy(gameObject);
            });
        }



        public void SetIsBallCountText(bool IsActive)
        {
            if (!IsSecret)
                txtBallCount.gameObject.SetActive(IsActive);
        }

        public void SetCupHolderActive(bool IsActive)
        {
            gameObject.SetActive(IsActive);
        }

        //== 파이프 == 
        //== 파이프에서 나오는 컵홀더 처리 함수 ==
        public void SetPipeCupHolder()
        {
            SetIsHideFlag(true);
            SetColliderActive(false);
            CupCountTextActive(false);
            SetColorChangeObjActive(false);
            HideCupRemoveOutlineColor();
            SetCupBallSpriteVisible(false);
        }

        //== 물음표 ==
        //== 데이터에서 물음표 기믹 처리하는 함수 ==
        public void SetSecretCupHolder(CellEntry cell)
        {
            IsSecret = cell.IsSecret;
            if (IsSecret)
            {
                SetSecretTextActive(true);
                CupCountTextActive(false);
            }
            else
            {
                SetSecretTextActive(false);
            }
        }

        //== 물음표 기믹이 제거되고 실행되는 함수 == 
        public void ProcessDepeletedSecretCupHolder()
        {
            SetSecretCupHolderFlagOff();
            SetSecretTextActive(false);
            SetCupCount(cell);
            SetCupColor(cell);
            SetColliderActive(true);
            SetSecretFx();
            IsSecretQuestion_Text.text = "?";
        }

        public void SetSecretFx()
        {
            var directionproperty = GameManager.Instance.stage.directionProperty;
            ParticleSystem fx = Instantiate(GameManager.Instance.stage.prefabProperty.questionDepletedFx, GameManager.Instance.stage.fxParent);
            if (fx != null)
            {
                fx.transform.localPosition = new Vector3(transform.localPosition.x + directionproperty.secretFxLocalPosOffSet.x,
                transform.localPosition.y + directionproperty.secretFxLocalPosOffSet.y,
                transform.localPosition.z + directionproperty.secretFxLocalPosOffSet.z);
            }

            fx.transform.localScale = Vector3.one * directionproperty.secretFxScale;
        }

        public void SetSecretCupHolderFlagOff() => ForceFlagIsActive(ref IsSecret, false);
        public bool GetIsSecretCupHolderFlag() => IsSecret;
        public void SetSecretTextActive(bool IsActive) => IsSecretQuestion_Text.gameObject.SetActive(IsActive);
        //== 얼음 ==
        //== 데이터에서 얼음 컵홀더 기믹과 얼음 카운트 가져오는 함수 == 
        public void SetIceCupHolder(CellEntry cell)
        {
            IsIce = cell.IsIce;
            IsIceCount = cell.IsIceCount;
            if (IsIce)
            {
                SetIceCupHolderObjActive(true);
                UpdateIceCountText();
            }
            else
                SetIceCupHolderObjActive(false);
        }

        public void SetIceCupHolderActive(bool IsActive) => IsIce = IsActive;
        public bool GetIsIceCupHolderFlag() => IsIce;
        public void SetIceCupHolderObjActive(bool IsActive)
        {
            IceObj.gameObject.SetActive(IsActive);
            IceObj.transform.localScale = Vector3.one * GameManager.Instance.stage.directionProperty.fIceSize;
            IceObj.transform.localPosition = new Vector3(IceObj.transform.localPosition.x, GameManager.Instance.stage.directionProperty.fIceHeightY, IceObj.transform.localPosition.z);
            IceCount_Text.gameObject.SetActive(IsActive);
        }

        public void UpdateIceCountText() => IceCount_Text.text = IsIceCount.ToString();
        public void DecreaseIceCount(int amount = 1)
        {
            if (amount <= 0)
                return;

            IsIceCount = Mathf.Max(0, IsIceCount - amount);
#if UNITY_EDITOR
            Debug.Log($"아이스 블록 카운트 {IsIceCount}");
#endif
            UpdateIceCountText();
            if (IceCount_Text != null)
            {
                Vector3 originScale = new Vector3(0.1965943f, 0.1965943f, 0.1965943f);
                IceCount_Text.transform.DOKill();
                IceCount_Text.transform.localScale = originScale;
                IceCount_Text.transform
                    .DOScale(originScale * 1.3f, 0.15f)
                    .OnComplete(() => IceCount_Text.transform.DOScale(originScale, 0.15f)).SetUpdate(true);
            }

            ProcessDepeletedIce();
        }

        public void ProcessDepeletedIce()
        {
            if (IsIceCount <= 0)
            {
#if UNITY_EDITOR
                Debug.Log("얼음 해제");
#endif

                IsIceCount = 0;
                SetIceBreakFx();
                SetIceCupHolderActive(false);
                SetIceCupHolderObjActive(false);
                OpenCupHolderAnimation();
            }
        }

        public void SetIceBreakFx()
        {
            var fxParent = GameManager.Instance?.stage.fxParent;
            var gamePrefab = GameManager.Instance?.stage.prefabProperty;
            var directionProperty = GameManager.Instance?.stage.directionProperty;
            var i = Instantiate(gamePrefab.iceDepletedFx, fxParent);
            if (i == null) return;
            i.transform.localPosition = new Vector3(transform.localPosition.x + directionProperty.vIceFxLocalOffSet.x,
            transform.localPosition.y + directionProperty.vIceFxLocalOffSet.y,
            transform.localPosition.z + directionProperty.vIceFxLocalOffSet.z);
            i.transform.localScale = Vector3.one * directionProperty.fIceFxScale;
        }

        //== 링크 ==
        public void SetLinkedHolder(CellEntry db)
        {
            IsLink = db.IsLink;
            linkGroupId = db.LinkGroupId;
        }

        public void SetLinkedHolder(bool IsActive)
        {
            IsLink = IsActive;
        }

        public void ReleaseLinkedHolder()
        {
            linkGroupId = -1;
        }

        public bool GetIsLinkCupHolderFlag() => IsLink;
        public int GetIsLinkGroupId() => linkGroupId;

        //== 링크 로프 연결 오브젝트 == 
        public void SetLinkGroupObj(Transform linkGroupObj)
        {
            linkGroupRopeObj = linkGroupObj;
        }

        public void SetLinkGroupObj(bool IsActive)
        {
            if (linkGroupRopeObj == null)
                return;

            linkGroupRopeObj.gameObject.SetActive(IsActive);

        }

        //== 연결된 로프 가져오기 == 
        public Transform GetLinkGroupObj()
        {
            return linkGroupRopeObj;
        }

        //== 컬러체인지 ==
        public void SetColorChangeHolder(CellEntry db)
        {
            IsColorChange = db.IsColorChangeCup;
            colorChangeCupId = db.changeCupId;
            SetColorChangeObjActive(IsColorChange);
        }

        public void SetColorChangeFlag(bool IsActive) => IsColorChange = IsActive;

        public void ProcessDepeletedChangeCup()
        {
            SetColorChangeFlag(false);
            colorChangeCupId = -1;
            var list = GameManager.Instance.stage.gimmickList;
            GameManager.Instance.RemoveFromList(list, colorChange_Obj.transform);
            Destroy(colorChange_Obj);
            colorChange_Obj = null;

            if (GetIsHideFlag())
                OpenCupHolderAnimation();
        }

        public void SetColorChangeObjActive(bool IsActive)
        {
            colorChange_Obj.gameObject.SetActive(IsActive);
            if (IsActive)
            {
                var dir = GameManager.Instance.stage.directionProperty;
                var parent = GameManager.Instance.stage.gimmickParent;
                var gimmickList = GameManager.Instance.stage.gimmickList;

                colorChange_Obj.transform.SetParent(parent);
                colorChange_Obj.transform.localPosition = new Vector3(
                    colorChange_Obj.transform.localPosition.x,
                    dir.fColorChangeGimmickHeight,
                    colorChange_Obj.transform.localPosition.z);
                colorChange_Obj.transform.localScale = new Vector3(
                    dir.fColorChangeGimmickScale,
                    colorChange_Obj.transform.localScale.y,
                    dir.fColorChangeGimmickScale);
                gimmickList.Add(colorChange_Obj.transform);

                colorChange_Obj.transform.DOLocalRotate(new Vector3(0f, 360f, 0f), 5f, RotateMode.FastBeyond360)
                    .SetEase(Ease.Linear)
                    .SetLoops(-1, LoopType.Restart);
            }
        }


        public GameObject GetColorChangeObj() => colorChange_Obj;
        public bool GetIsColorChangeHolderFlag() => IsColorChange;
        public int GetIsColorChangeCupId() => colorChangeCupId;

        //== 공통 - 플래그 설정 함수 == 
        public void ForceFlagIsActive(ref bool flag, bool value) => flag = value;

        public void PrepareBurstVisualBalls(int burstColorIndex)
        {
            if (!useBurstVisualBalls) return;
            if (_burstBallRoot != null)
            {
                SetCupBallSpriteVisible(false);
                CupCountTextActive(false);
                return;
            }

            ClearBurstVisualBalls();
            SetCupBallSpriteVisible(false);
            CupCountTextActive(false);


            int spawnCount = burstBallLocalPositions.Count;
            if (spawnCount <= 0) return;

            BallManager ballManager = GameManager.Instance != null ? GameManager.Instance.ballManager : null;
            if (ballManager == null) return;

            Mesh ballMesh = ballManager.GetBallMesh();
            _burstBallMaterialInstance = ballManager.CreateRuntimeBallMaterialInstance(burstColorIndex);
            if (ballMesh == null || _burstBallMaterialInstance == null) return;

            _burstBallRoot = new GameObject("BurstVisualBalls").transform;
            _burstBallRoot.SetParent(transform, false);

            for (int i = 0; i < spawnCount; i++)
            {
                GameObject ballObj = new GameObject($"BurstVisualBall_{i}");
                ballObj.transform.SetParent(_burstBallRoot, false);
                ballObj.transform.localPosition = burstBallLocalPositions[i];
                ballObj.transform.localRotation = Quaternion.identity;
                ballObj.transform.localScale = Vector3.one * burstBallLocalScale;

                var filter = ballObj.AddComponent<MeshFilter>();
                filter.sharedMesh = ballMesh;
                var renderer = ballObj.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _burstBallMaterialInstance;

                _burstVisualBallsSortedByTop.Add(ballObj);
            }

            _burstVisualBallsSortedByTop.Sort((a, b) =>
            {
                float ay = a != null ? a.transform.localPosition.y : float.MinValue;
                float by = b != null ? b.transform.localPosition.y : float.MinValue;
                return by.CompareTo(ay);
            });
            _nextBurstVisualOffIndex = 0;
        }

        public void ConsumeBurstVisualBall()
        {
            while (_nextBurstVisualOffIndex < _burstVisualBallsSortedByTop.Count)
            {
                GameObject target = _burstVisualBallsSortedByTop[_nextBurstVisualOffIndex];
                _nextBurstVisualOffIndex++;
                if (target == null) continue;
                target.SetActive(false);
                break;
            }
        }

        public void SetCupBallSpriteVisible(bool isVisible)
        {
            if (cupBall != null)
                cupBall.gameObject.SetActive(isVisible);
        }

        public void StartFingerIdleScaleTween()
        {
            StopFingerIdleScaleTween();

            _fingerIdleBaseScale = transform.localScale;
            _hasFingerIdleBaseScale = true;

            Vector3 targetScale = _fingerIdleBaseScale * 1.1f;
            _fingerIdleScaleTween = transform
                .DOScale(targetScale, 0.45f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }

        public void StopFingerIdleScaleTween(bool restoreScale = true)
        {
            if (_fingerIdleScaleTween != null)
            {
                _fingerIdleScaleTween.Kill();
                _fingerIdleScaleTween = null;
            }

            if (restoreScale && _hasFingerIdleBaseScale)
                transform.localScale = _fingerIdleBaseScale;

            _hasFingerIdleBaseScale = false;
        }

        public void PlayFullSlotRejectShake(StageFloor floor)
        {
            if (floor == null) return;

            StopFullSlotRejectShake();

            Vector3 basePosition = transform.position;
            Quaternion baseRotation = transform.rotation;
            Vector3 pivotPosition = floor.transform.position;

            _fullSlotShakeTween = DOVirtual.Float(0f, 1f, FullSlotShakeDuration, t =>
            {
                float damping = Mathf.Exp(-FullSlotShakeDamping * t);
                float angle = Mathf.Sin(t * Mathf.PI * 2f * FullSlotShakeCycles) * fullSlotShakeMaxAngle * damping;
                ApplyFullSlotRejectPose(basePosition, baseRotation, pivotPosition, angle);
            })
            .SetEase(Ease.Linear)
            .SetUpdate(true)
            .OnKill(() =>
            {
                transform.position = basePosition;
                transform.rotation = baseRotation;
                _fullSlotShakeTween = null;
            })
            .OnComplete(() => _fullSlotShakeTween = null);
        }

        public void StopFullSlotRejectShake()
        {
            if (_fullSlotShakeTween == null) return;

            _fullSlotShakeTween.Kill();
            _fullSlotShakeTween = null;
        }

        private void ApplyFullSlotRejectPose(Vector3 basePosition, Quaternion baseRotation, Vector3 pivotPosition, float angle)
        {
            Quaternion deltaRotation = Quaternion.AngleAxis(angle, Vector3.forward);
            transform.position = pivotPosition + deltaRotation * (basePosition - pivotPosition);
            transform.rotation = deltaRotation * baseRotation;
        }

        private void ClearBurstVisualBalls()
        {
            if (_burstBallRoot != null)
            {
                if (Application.isPlaying) Destroy(_burstBallRoot.gameObject);
                else DestroyImmediate(_burstBallRoot.gameObject);
                _burstBallRoot = null;
            }
            _burstVisualBallsSortedByTop.Clear();
            _nextBurstVisualOffIndex = 0;

            if (_burstBallMaterialInstance != null)
            {
                if (Application.isPlaying) Destroy(_burstBallMaterialInstance);
                else DestroyImmediate(_burstBallMaterialInstance);
                _burstBallMaterialInstance = null;
            }
        }

        private void OnDestroy()
        {
            StopFullSlotRejectShake();
            StopFingerIdleScaleTween(false);
            ClearBurstVisualBalls();
        }

        private void OnMouseDown()
        {
            if (UIUtil.IsPointerOverUI()) return;
            if (!Application.isPlaying) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.stage == null) return;
            if (gm.stage.IsFingerItemModeActive) return;
            gm.stage.TryHandleCupHolderClick(this);
        }

#if UNITY_EDITOR
        [Button]
        public void SpawnBall()
        {
            var ball = Instantiate(GameManager.Instance.ballPrefab, transform);
            ball.transform.localPosition = new Vector3(0, 10, 0);
            ball.transform.localScale = Vector3.one * 170f;
            ball.GetComponent<MeshRenderer>().material = GameManager.Instance.ballMaterial;
            ball.AddComponent<SphereCollider>();
            ball.AddComponent<Rigidbody>();
        }

#endif
    }
}
