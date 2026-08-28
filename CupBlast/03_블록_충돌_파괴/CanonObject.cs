using System;
using DG.Tweening;
using UnityEngine;

namespace CupBlast
{
    public class CanonObject : MonoBehaviour
    {
        public Transform foldObject;
        public Transform CupPosTarget;
        [Header("Focus Outline")]
        [SerializeField] private Renderer[] outlineRenderers;
        [SerializeField, Min(0)] private int outlineMaterialIndex = 1;
        [SerializeField] private string outlineColorProperty = "_Color";
        [SerializeField] private Color focusOutlineColor = Color.white;
        [SerializeField, Min(0.01f)] private float focusOutlinePulseDuration = 0.35f;
        [SerializeField] private SpriteRenderer focusOutlineSprite;

        public bool isFolded = false;

        /// <summary>컨베이어 벨트 위에서 이동·래핑 처리 대상일 때 true. 대기열에 있으면 false.</summary>
        public bool isOnConveyor = true;

        /// <summary><see cref="OnUnfold"/>에서 isFolded를 false로 설정한 뒤 한 번 호출된다.</summary>
        public event Action OnUnfolded;

        private MaterialPropertyBlock _outlinePropertyBlock;
        private Color[] _defaultOutlineColors = Array.Empty<Color>();
        private int _outlineColorPropertyId = -1;
        private Tween _focusOutlineTween;
        private bool _isFocusOutlineActive;

        private void Awake()
        {
            _outlinePropertyBlock = new MaterialPropertyBlock();
            _outlineColorPropertyId = string.IsNullOrEmpty(outlineColorProperty)
                ? -1
                : Shader.PropertyToID(outlineColorProperty);
            //CacheDefaultOutlineColors();
            focusOutlineSprite.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            //SetFocusOutlineHighlighted(false);
            focusOutlineSprite.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            //KillFocusOutlineTween();
        }

        public void OnFold()
        {
            foldObject.DOScaleZ(0.3f, 0.5f).SetEase(Ease.InOutSine);
            isFolded = true;
        }

        public void OnUnfold()
        {
            foldObject.DOScaleZ(0.9f, 0.5f).SetEase(Ease.InOutSine);
            isFolded = false;
            OnUnfolded?.Invoke();
        }

        public void SetFocusOutlineHighlighted(bool isHighlighted)
        {
            if (_isFocusOutlineActive == isHighlighted)
                return;

            _isFocusOutlineActive = isHighlighted;

            if (_isFocusOutlineActive)
            {
                StartFocusOutlinePulse();
                return;
            }

            StopFocusOutlinePulse();
        }

        private void StartFocusOutlinePulse()
        {
            if (!HasValidOutlineTarget())
                return;

            focusOutlineSprite.gameObject.SetActive(true);

            // KillFocusOutlineTween();
            // ApplyFocusOutlineLerp(0f);

            // float pulseValue = 0f;
            // _focusOutlineTween = DOTween.To(() => pulseValue, value =>
            //     {
            //         pulseValue = value;
            //         ApplyFocusOutlineLerp(pulseValue);
            //     }, 1f, focusOutlinePulseDuration)
            //     .SetEase(Ease.InOutSine)
            //     .SetLoops(-1, LoopType.Yoyo);
        }

        private void StopFocusOutlinePulse()
        {
            // KillFocusOutlineTween();
            // ApplyFocusOutlineLerp(0f);
            focusOutlineSprite.gameObject.SetActive(false);
        }

        private void KillFocusOutlineTween()
        {
            if (_focusOutlineTween == null) return;
            _focusOutlineTween.Kill(false);
            _focusOutlineTween = null;
        }

        private bool HasValidOutlineTarget()
        {
            return _outlineColorPropertyId >= 0 &&
                   _outlinePropertyBlock != null &&
                   outlineRenderers != null &&
                   outlineRenderers.Length > 0;
        }

        private void CacheDefaultOutlineColors()
        {
            if (outlineRenderers == null)
            {
                _defaultOutlineColors = Array.Empty<Color>();
                return;
            }

            _defaultOutlineColors = new Color[outlineRenderers.Length];
            for (int i = 0; i < outlineRenderers.Length; i++)
            {
                _defaultOutlineColors[i] = ResolveOutlineBaseColor(outlineRenderers[i]);
            }
        }

        private Color ResolveOutlineBaseColor(Renderer renderer)
        {
            if (renderer == null || _outlineColorPropertyId < 0)
                return Color.white;

            Material[] sharedMaterials = renderer.sharedMaterials;
            if (sharedMaterials == null ||
                outlineMaterialIndex < 0 ||
                outlineMaterialIndex >= sharedMaterials.Length)
            {
                return Color.white;
            }

            Material targetMaterial = sharedMaterials[outlineMaterialIndex];
            if (targetMaterial == null || !targetMaterial.HasProperty(_outlineColorPropertyId))
                return Color.white;

            return targetMaterial.GetColor(_outlineColorPropertyId);
        }

        private void ApplyFocusOutlineLerp(float t)
        {
            if (!HasValidOutlineTarget())
                return;

            for (int i = 0; i < outlineRenderers.Length; i++)
            {
                Renderer renderer = outlineRenderers[i];
                if (renderer == null) continue;

                Material[] sharedMaterials = renderer.sharedMaterials;
                if (sharedMaterials == null ||
                    outlineMaterialIndex < 0 ||
                    outlineMaterialIndex >= sharedMaterials.Length)
                {
                    continue;
                }

                Material targetMaterial = sharedMaterials[outlineMaterialIndex];
                if (targetMaterial == null || !targetMaterial.HasProperty(_outlineColorPropertyId))
                    continue;

                Color baseColor = i < _defaultOutlineColors.Length
                    ? _defaultOutlineColors[i]
                    : targetMaterial.GetColor(_outlineColorPropertyId);
                Color appliedColor = Color.Lerp(baseColor, focusOutlineColor, t);

                renderer.GetPropertyBlock(_outlinePropertyBlock, outlineMaterialIndex);
                _outlinePropertyBlock.SetColor(_outlineColorPropertyId, appliedColor);
                renderer.SetPropertyBlock(_outlinePropertyBlock, outlineMaterialIndex);
            }
        }
    }
}
