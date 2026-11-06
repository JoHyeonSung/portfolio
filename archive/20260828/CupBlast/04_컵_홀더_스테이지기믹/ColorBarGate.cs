using UnityEngine;
using DG.Tweening;
namespace CupBlast
{
    public class ColorBarGate : MonoBehaviour
    {
        public DirectionType damagableDirType;
        public MeshRenderer header_Mat;
        public MeshRenderer headerOutline_Mat;

        public SkinnedMeshRenderer bar_mat;
        public SkinnedMeshRenderer lid_mat;
        public Vector3 headerScaleOffset = Vector3.one;
        public Vector3 barScaleOffset = Vector3.one;
        private Tweener _blendShapeTween;
        private Vector3 _barInitialScale;
        private Vector3 _barLidInitialScale;
        private Vector3 _headerInitialLocalScale;
        private bool _barScaleInitialized = false;
        private bool _barLidScaleInitialized = false;
        private bool _headerScaleInitialized = false;
        public float testoffSetY;
        public float testoffSetZ;
        private float cellCount;
        public bool LidAnimating => _lidAnimating;
        private float offSetTwo = 2f;
        private float offSetThree = 3f;

        public float barRotation = 10f;

        private float offSetTilling = 0.2f;

        public void SetBarGateMat(StageColorEntry colorEntry)
        {
            Color baseColor = colorEntry.BallColor;
            Color emissionColor = colorEntry.BlockHdrColor;
            header_Mat.material.color = baseColor;
            header_Mat.material.SetColor("_ColorDimExtra", colorEntry.BlockShadeColor);
            header_Mat.material.SetColor("_FlatSpecularColor", colorEntry.BlockHdrColor);

            bar_mat.materials[1].color = baseColor;
            bar_mat.materials[1].SetColor("_EmissionColor", emissionColor);
            lid_mat.materials[0].color = baseColor;
        }

        public void SetBarBoundsSize(float targetLength, float targetCrossSize)
        {
            if (bar_mat == null) return;

            if (!_barScaleInitialized)
            {
                _barInitialScale = bar_mat.transform.localScale;
                _barScaleInitialized = true;
            }

            Mesh sharedMesh = bar_mat.sharedMesh;
            if (sharedMesh == null) return;

            Vector3 meshSize = sharedMesh.bounds.size;
            Transform barTransform = bar_mat.transform;
            Transform parentTransform = barTransform.parent;
            Vector3 parentLossyScale = parentTransform != null ? parentTransform.lossyScale : Vector3.one;

            float targetLocalScaleY = targetCrossSize / Mathf.Max(0.0001f, meshSize.y * Mathf.Abs(parentLossyScale.y));
            float targetLocalScaleZ = targetLength / Mathf.Max(0.0001f, meshSize.z * Mathf.Abs(parentLossyScale.z));

            Vector3 computedScale = new Vector3(
                _barInitialScale.x,
                Mathf.Sign(_barInitialScale.y) * targetLocalScaleY,
                Mathf.Sign(_barInitialScale.z) * targetLocalScaleZ
            );
            barTransform.localScale = Vector3.Scale(computedScale, barScaleOffset);
        }

        public void SetHeaderBoundsSize(Vector2 targetSize)
        {
            if (header_Mat == null) return;

            if (!_headerScaleInitialized)
            {
                _headerInitialLocalScale = header_Mat.transform.localScale;
                _headerScaleInitialized = true;
            }

            MeshFilter meshFilter = header_Mat.GetComponent<MeshFilter>();
            if (meshFilter == null || meshFilter.sharedMesh == null) return;

            Vector3 meshSize = meshFilter.sharedMesh.bounds.size;
            Transform headerTransform = header_Mat.transform;
            Transform parentTransform = headerTransform.parent;
            Vector3 parentLossyScale = parentTransform != null ? parentTransform.lossyScale : Vector3.one;

            float targetLocalScaleZ = targetSize.x / Mathf.Max(0.0001f, meshSize.z * Mathf.Abs(parentLossyScale.z));
            float targetLocalScaleY = targetSize.y / Mathf.Max(0.0001f, meshSize.y * Mathf.Abs(parentLossyScale.y));

            Vector3 computedScale = new Vector3(
                _headerInitialLocalScale.x,
                Mathf.Sign(_headerInitialLocalScale.y) * targetLocalScaleY,
                Mathf.Sign(_headerInitialLocalScale.z) * targetLocalScaleZ
            );
            headerTransform.localScale = Vector3.Scale(computedScale, headerScaleOffset);
        }

        public void SetDamageableDirection(int quarterTurns)
        {
            switch ((quarterTurns % 4 + 4) % 4)
            {
                case 0:
                    damagableDirType = DirectionType.Left;
                    break;
                case 1:
                    damagableDirType = DirectionType.Up;
                    break;
                case 2:
                    damagableDirType = DirectionType.Right;
                    break;
                case 3:
                    damagableDirType = DirectionType.Down;
                    break;
            }
        }

        private float _currentBlendProgress = 0f; // 0~1, HP 소모 비율

        public void SetBarGateBlendShape(int currentHp, int maxHp, float duration = 0.15f)
        {
            if (bar_mat == null || maxHp <= 0) return;
            float targetProgress = 1f - (float)currentHp / maxHp;

            _blendShapeTween?.Kill();

            float startProgress = _currentBlendProgress;
            Vector3 lidStartPos = lid_mat != null ? lid_mat.transform.localPosition : Vector3.zero;
            float lidTargetPosZ = targetProgress - 0.5f;
            float lidStartPosZ = lidStartPos.z;

            _lidAnimating = true;

            _blendShapeTween = DOTween.To(
                () => _currentBlendProgress,
                x =>
                {
                    if (bar_mat == null) return;
                    _currentBlendProgress = x;
                    bar_mat.SetBlendShapeWeight(0, x * 100f);
                    Vector2 tiling = bar_mat.materials[1].GetTextureScale("_BaseMap");
                    tiling.x = 1f - x - offSetTilling;
                    bar_mat.materials[1].SetTextureScale("_BaseMap", tiling);
                },
                targetProgress,
                duration
            ).SetEase(Ease.OutCubic);
        }
        public void OnGateDestroyed()
        {
            _blendShapeTween?.Kill();
            _blendShapeTween = null;
            bar_mat = null;
        }

        public void SetColorBarGate(int count)
        {
            if (_barScaleInitialized) return;

            count -= 1;
            _barInitialScale = bar_mat.transform.localScale;
            _barScaleInitialized = true;

            bar_mat.transform.localScale = new Vector3(
                _barInitialScale.x,
                _barInitialScale.y,
                _barInitialScale.z * count
            );
        }

        public void SetColorBarGetMaxRow(int count)
        {
            if (_barScaleInitialized) return;

            count -= 3;
            _barInitialScale = bar_mat.transform.localScale;
            _barScaleInitialized = true;

            bar_mat.transform.localScale = new Vector3(
                _barInitialScale.x,
                _barInitialScale.y,
                _barInitialScale.z * count
            );
        }
        private bool _lidAnimating = false;

        public void SetColorBarLid(int count)
        {
            if (!_barLidScaleInitialized)
            {
                _barLidScaleInitialized = true;
                _barLidInitialScale = lid_mat.transform.localScale;
                lid_mat.transform.localPosition = new Vector3(0f, 0f, count - 0.5f);
                lid_mat.transform.localScale = new Vector3(_barLidInitialScale.x, _barLidInitialScale.y, _barLidInitialScale.z / count);
                lid_mat.transform.SetParent(bar_mat.transform);
                return;
            }
        }

        public void SetColorBottomPosOffSet(bool IsLeft = true)
        {

            float scale;
            damagableDirType = DirectionType.Up;
            scale = transform.localScale.x;
            transform.localRotation = Quaternion.Euler(0f, 180f, 0);
            if (IsLeft)
                transform.localPosition = new Vector3(scale * offSetTwo, -scale * 4, scale);
            else
                transform.localPosition = new Vector3(scale * offSetThree, 0, 0f);
        }

        public void SetColorTopPosOffSet(bool IsLeft = false)
        {
            float scale;
            damagableDirType = DirectionType.Down;
            scale = transform.localScale.x;
            transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            if (IsLeft)
                transform.localPosition = new Vector3(scale * offSetTwo, scale * 4, scale);
            else
                transform.localPosition = new Vector3(scale * offSetThree, 0, 0f);

            bar_mat.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
        }

        public void SetColorLeftPosOffSet(bool IsBottom = false)
        {
            //오른쪽 아래 
            damagableDirType = DirectionType.Right;
            var scale = transform.localScale.x;
            if (!IsBottom)  //== 위쪽일때 == 
                transform.localPosition = new Vector3(scale * offSetTwo, 0f, 0f);
            else
                transform.localPosition = new Vector3(scale * offSetTwo, -scale * offSetThree, 0);
        }


        public void SetColorRightPosOffset(bool IsBottom = false)
        {
            damagableDirType = DirectionType.Left;
            var scale = transform.localScale.x;
            if (IsBottom)
                transform.localPosition = new Vector3(scale * offSetTwo, scale * offSetThree, 0);
            else
                transform.localPosition = new Vector3(scale * offSetTwo, 0f, 0f);

            bar_mat.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);

        }

        bool isKill = false;
        //== 컬러바 게이트 소멸시 애니메이션 == 
        public void PlayDestroyPunchScale(Transform root, Vector3 baseScale, float duration, System.Action onComplete)
        {
            if (isKill)
                return;
            isKill = true;

            root.localScale = baseScale;

            Bounds b = new Bounds(root.position, Vector3.zero);
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            Vector3 worldCenter = b.center;

            Sequence seq = DOTween.Sequence();
            seq.Append(root.DOScale(baseScale * 1.3f, duration / 2).SetEase(Ease.Linear))
               .Append(root.DOScale(Vector3.zero, duration / 2).SetEase(Ease.Linear))
               .OnUpdate(() =>
               {
                   Bounds cur = new Bounds(root.position, Vector3.zero);
                   foreach (var r in renderers) cur.Encapsulate(r.bounds);
                   root.localPosition += worldCenter - cur.center;
               })
               .OnComplete(() =>
               {
                   root.localScale = baseScale;
                   onComplete?.Invoke();
               })
               .OnKill(() =>
               {
                   root.localScale = baseScale;
               });
        }

    }
}
