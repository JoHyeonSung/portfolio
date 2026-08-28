using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CupBlast
{
    /// <summary>
    /// Finger 아이템용 오버레이 렌더링/입력을 관리합니다.
    /// 일반 씬은 MainCamera가 유지하고, 컵만 OverlayCamera로 다시 그립니다.
    /// Dim은 카메라 앞 4장의 Quad로 만들며 Bounce 영역은 비워 둡니다.
    /// </summary>
    public class FingerItemOverlayController : MonoBehaviour
    {
        [Header("Cameras")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Camera overlayCamera;

        [Header("Dim Quads")]
        [SerializeField] private Transform dimQuadRoot;
        [SerializeField, Min(0.01f)] private float dimDistanceFromCamera = 1f;
        [SerializeField, Range(0f, 1f)] private float dimAlpha = 0.7f;
        [SerializeField] private Color dimColor = Color.black;

        [Header("Layers")]
        [SerializeField] private string fingerCupLayerName = "FingerHighlight_Cup";

        private readonly Dictionary<Transform, int> _originalLayers = new();
        private readonly List<Transform> _dimQuads = new();
        private int _fingerCupLayer = -1;
        private int _originalMainCameraMask;
        private bool _hasStoredMainCameraMask;
        private bool _isActive;
        private Material _dimMaterialInstance;

        public bool IsActive => _isActive;
        public Camera InputCamera => overlayCamera != null ? overlayCamera : mainCamera;
        public int FingerCupLayer => _fingerCupLayer;
        public float DimDistanceFromCamera => dimDistanceFromCamera;

        private void OnValidate()
        {
            dimDistanceFromCamera = Mathf.Max(0.01f, dimDistanceFromCamera);
            dimAlpha = Mathf.Clamp01(dimAlpha);
            ApplyDimColor();
        }

        private void Awake()
        {
            ResolveDefaultReferences();
            CacheLayers();
            EnsureDimQuads();
            SetOverlayActive(false);
        }

        private void OnDestroy()
        {
            if (_dimMaterialInstance != null)
            {
                if (Application.isPlaying) Destroy(_dimMaterialInstance);
                else DestroyImmediate(_dimMaterialInstance);
            }
        }

        private void LateUpdate()
        {
            if (_isActive)
                UpdateDimQuads();
        }

        public bool CanEnterMode()
        {
            ResolveDefaultReferences();
            CacheLayers();
            return mainCamera != null && overlayCamera != null && _fingerCupLayer >= 0;
        }

        public bool EnterMode(IEnumerable<CupHolder> cups)
        {
            ResolveDefaultReferences();
            CacheLayers();
            EnsureDimQuads();
            if (!CanEnterMode())
            {
                Debug.LogWarning("FingerItemOverlayController: main/overlay camera or finger cup layer is not configured.");
                return false;
            }

            ExitMode();

            foreach (var cup in cups)
            {
                if (cup == null) continue;
                CacheAndApplyLayerRecursive(cup.transform, _fingerCupLayer);
            }

            if (!_hasStoredMainCameraMask)
            {
                _originalMainCameraMask = mainCamera.cullingMask;
                _hasStoredMainCameraMask = true;
            }

            int fingerMask = 1 << _fingerCupLayer;
            mainCamera.cullingMask = _originalMainCameraMask & ~fingerMask;
            overlayCamera.cullingMask = fingerMask;

            UpdateDimQuads();
            SetOverlayActive(true);
            _isActive = true;
            return true;
        }

        public bool EnterDimOnlyMode()
        {
            ResolveDefaultReferences();
            EnsureDimQuads();
            if (mainCamera == null)
            {
                Debug.LogWarning("FingerItemOverlayController: main camera is not configured.");
                return false;
            }

            ExitMode();

            if (overlayCamera != null)
                overlayCamera.cullingMask = 0;

            UpdateDimQuads();
            SetOverlayActive(true);
            _isActive = true;
            return true;
        }

        public void ExitMode()
        {
            if (_hasStoredMainCameraMask && mainCamera != null)
                mainCamera.cullingMask = _originalMainCameraMask;

            foreach (var kv in _originalLayers)
            {
                if (kv.Key == null) continue;
                kv.Key.gameObject.layer = kv.Value;
            }
            _originalLayers.Clear();

            SetOverlayActive(false);
            _isActive = false;
        }

        public void SetDimDistanceFromCamera(float distance)
        {
            dimDistanceFromCamera = Mathf.Max(0.01f, distance);

            if (_isActive)
                UpdateDimQuads();
        }

        public bool TryRaycastCup(Vector2 screenPosition, out CupHolder cup)
        {
            cup = null;

            Camera rayCamera = InputCamera;
            if (!_isActive || rayCamera == null || _fingerCupLayer < 0)
                return false;

            Ray ray = rayCamera.ScreenPointToRay(screenPosition);
            int layerMask = 1 << _fingerCupLayer;
            if (!Physics.Raycast(ray, out RaycastHit hit, float.MaxValue, layerMask))
                return false;

            cup = hit.collider != null ? hit.collider.GetComponentInParent<CupHolder>() : null;
            return cup != null;
        }

        private void ResolveDefaultReferences()
        {
            if (mainCamera == null)
                mainCamera = Camera.main;
        }

        private void CacheLayers()
        {
            if (_fingerCupLayer < 0)
                _fingerCupLayer = LayerMask.NameToLayer(fingerCupLayerName);
        }

        private void CacheAndApplyLayerRecursive(Transform root, int layer)
        {
            if (root == null) return;

            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (!_originalLayers.ContainsKey(child))
                    _originalLayers[child] = child.gameObject.layer;
                child.gameObject.layer = layer;
            }
        }

        private void SetOverlayActive(bool isActive)
        {
            if (dimQuadRoot != null)
                dimQuadRoot.gameObject.SetActive(isActive);
            if (overlayCamera != null)
                overlayCamera.gameObject.SetActive(isActive);
        }

        private void EnsureDimQuads()
        {
            if (dimQuadRoot == null)
            {
                var root = new GameObject("FingerDimQuads");
                root.transform.SetParent(transform, false);
                dimQuadRoot = root.transform;
            }

            while (_dimQuads.Count < 4)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = $"FingerDimQuad_{_dimQuads.Count}";
                quad.transform.SetParent(dimQuadRoot, false);
                var collider = quad.GetComponent<Collider>();
                if (collider != null)
                {
                    if (Application.isPlaying) Destroy(collider);
                    else DestroyImmediate(collider);
                }

                var renderer = quad.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = GetOrCreateDimMaterial();
                _dimQuads.Add(quad.transform);
            }

            ApplyDimColor();
        }

        private Material GetOrCreateDimMaterial()
        {
            if (_dimMaterialInstance != null)
                return _dimMaterialInstance;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");

            _dimMaterialInstance = new Material(shader);
            _dimMaterialInstance.name = "FingerDimQuadRuntime";
            _dimMaterialInstance.renderQueue = 3000;
            ConfigureDimMaterialTransparency(_dimMaterialInstance);
            ApplyDimColor();
            return _dimMaterialInstance;
        }

        private void ConfigureDimMaterialTransparency(Material material)
        {
            if (material == null) return;

            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = (int)RenderQueue.Transparent;

            if (material.HasProperty("_Surface"))
                material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend"))
                material.SetFloat("_Blend", 0f);
            if (material.HasProperty("_AlphaClip"))
                material.SetFloat("_AlphaClip", 0f);
            if (material.HasProperty("_Cull"))
                material.SetFloat("_Cull", (float)CullMode.Off);
        }

        private void ApplyDimColor()
        {
            if (_dimMaterialInstance == null) return;
            Color color = dimColor;
            color.a = dimAlpha;
            if (_dimMaterialInstance.HasProperty("_Color"))
                _dimMaterialInstance.SetColor("_Color", color);
            if (_dimMaterialInstance.HasProperty("_BaseColor"))
                _dimMaterialInstance.SetColor("_BaseColor", color);
            if (_dimMaterialInstance.HasProperty("_BaseMap"))
                _dimMaterialInstance.SetColor("_BaseColor", color);
        }

        private void UpdateDimQuads()
        {
            if (mainCamera == null || _dimQuads.Count < 4) return;

            Rect visibleRect = CalculateBounceViewportRect();
            float left = Mathf.Clamp01(visibleRect.xMin);
            float right = Mathf.Clamp01(visibleRect.xMax);
            float bottom = Mathf.Clamp01(visibleRect.yMin);
            float top = Mathf.Clamp01(visibleRect.yMax);

            SetQuadViewportRect(_dimQuads[0], new Rect(0f, 0f, left, 1f));
            SetQuadViewportRect(_dimQuads[1], new Rect(right, 0f, 1f - right, 1f));
            SetQuadViewportRect(_dimQuads[2], new Rect(left, top, Mathf.Max(0f, right - left), 1f - top));
            SetQuadViewportRect(_dimQuads[3], new Rect(left, 0f, Mathf.Max(0f, right - left), bottom));
        }

        private Rect CalculateBounceViewportRect()
        {
            BallManager ballManager = GameManager.Instance != null ? GameManager.Instance.ballManager : null;
            if (ballManager == null || mainCamera == null)
                return new Rect(0f, 0f, 1f, 1f);

            Vector3 min = ballManager.BoundsMin;
            Vector3 max = ballManager.BoundsMax;

            Vector3[] corners =
            {
                new Vector3(min.x, min.y, min.z),
                new Vector3(min.x, min.y, max.z),
                new Vector3(min.x, max.y, min.z),
                new Vector3(min.x, max.y, max.z),
                new Vector3(max.x, min.y, min.z),
                new Vector3(max.x, min.y, max.z),
                new Vector3(max.x, max.y, min.z),
                new Vector3(max.x, max.y, max.z),
            };

            float minX = 1f;
            float minY = 1f;
            float maxX = 0f;
            float maxY = 0f;
            bool anyVisible = false;

            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 viewport = mainCamera.WorldToViewportPoint(corners[i]);
                if (viewport.z <= 0f) continue;
                anyVisible = true;
                minX = Mathf.Min(minX, viewport.x);
                minY = Mathf.Min(minY, viewport.y);
                maxX = Mathf.Max(maxX, viewport.x);
                maxY = Mathf.Max(maxY, viewport.y);
            }

            if (!anyVisible)
                return new Rect(0f, 0f, 1f, 1f);

            minX = Mathf.Clamp01(minX);
            minY = Mathf.Clamp01(minY);
            maxX = Mathf.Clamp01(maxX);
            maxY = Mathf.Clamp01(maxY);
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private void SetQuadViewportRect(Transform quad, Rect rect)
        {
            if (quad == null || mainCamera == null) return;

            if (rect.width <= 0f || rect.height <= 0f)
            {
                quad.gameObject.SetActive(false);
                return;
            }

            quad.gameObject.SetActive(true);

            float dimDistance = GetEffectiveDimDistance();
            Vector3 viewportCenter = new Vector3(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.5f, dimDistance);
            Vector3 worldCenter = mainCamera.ViewportToWorldPoint(viewportCenter);
            Vector3 worldBottomLeft = mainCamera.ViewportToWorldPoint(new Vector3(rect.xMin, rect.yMin, dimDistance));
            Vector3 worldBottomRight = mainCamera.ViewportToWorldPoint(new Vector3(rect.xMax, rect.yMin, dimDistance));
            Vector3 worldTopLeft = mainCamera.ViewportToWorldPoint(new Vector3(rect.xMin, rect.yMax, dimDistance));

            float width = Vector3.Distance(worldBottomLeft, worldBottomRight);
            float height = Vector3.Distance(worldBottomLeft, worldTopLeft);

            quad.SetPositionAndRotation(worldCenter, mainCamera.transform.rotation);
            quad.localScale = new Vector3(width, height, 1f);
        }

        private float GetEffectiveDimDistance()
        {
            if (mainCamera == null)
                return Mathf.Max(0.01f, dimDistanceFromCamera);

            float minDistance = Mathf.Max(mainCamera.nearClipPlane + 0.01f, 0.01f);
            float maxDistance = Mathf.Max(minDistance, mainCamera.farClipPlane - 0.01f);
            return Mathf.Clamp(dimDistanceFromCamera, minDistance, maxDistance);
        }
    }
}
