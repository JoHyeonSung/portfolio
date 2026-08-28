using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class FollowCamera : MonoBehaviour
{
    private static FollowCamera _instance;
    public static FollowCamera Instance
    {
        get { return _instance; }
    }

    public List<Transform> targets = new List<Transform>(); // 카메라가 포함해야 할 타겟들
    private List<Transform> previousTargets = new List<Transform>();

    public float padding = 2.0f; // 여유 공간
    public float shootPadding = 0.5f; // 슛시 여유 공간
    public Vector3 offset; // 카메라 오프셋

    private Camera cam;

    public float centeringSpeed = 1.0f;
    public float normalZoomSpeed = 1f;
    public float transitionSpeed = 1f; // 트랜지션 지속 시간
    public float endShootDuration = 0.5f;

    public float minFOV = 15f; // 최소 FOV 값
    public float maxFOV = 90f; // 최대 FOV 값
    public float maxZ = 10f; // 최대 Z값

    public float maxBoundsSize = 50f; // 최대 경계 크기

    public bool isShoot = false;

    private Vector3 previousCenterPoint;
    private bool _skipZoomLerpNextFrame = false;
    private const float MinCameraDistance = 0.01f;

    public Camera Cam => cam;

    private void Awake()
    {
        _instance = this;
        cam = GetComponent<Camera>();
        SetupPhysicalCamera();
        previousCenterPoint = transform.position;
    }

    void Start()
    {
        
    }

    void LateUpdate()
    {
        if (targets.Count == 0)
            return;

        {
            if(isShoot)
            {
                MoveCamera();
            }
            else
            {
                MoveCameraImmediately();
            }
            if (_skipZoomLerpNextFrame)
            {
                _skipZoomLerpNextFrame = false;
                return;
            }
            ZoomCamera();
        }

        //UpdatePreviousTargets();
    }

    void MoveCamera()
    {
        Vector3 centerPoint = isShoot ? GetCenterPoint() : GetCenterPointForTransition();
        Vector3 newPosition = centerPoint + offset;

        newPosition.z = Mathf.Clamp(newPosition.z, -maxZ, maxZ);

        float t = Time.deltaTime * transitionSpeed;
        transform.position = Vector3.Lerp(transform.position, newPosition, t);

        if ((transform.position - newPosition).sqrMagnitude > 0.0001f)
        {
            transform.LookAt(centerPoint);
        }
    }

    [ContextMenu(nameof(MoveCameraImmediately))]
    public void MoveCameraImmediately()
    {
        Vector3 centerPoint = GetCenterPoint(true);
        Vector3 newPosition = centerPoint + offset;
        if (Mathf.Abs(newPosition.z) > maxZ)
        {
            newPosition.z = newPosition.z < 0 ? -maxZ : maxZ;
        }
        transform.position = newPosition;

        transform.LookAt(centerPoint);
    }

    void ZoomCamera()
    {
        Bounds bounds = GetTargetBounds();
        float boundsSize = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z, 1);

        float distance = (cam.transform.position - bounds.center).magnitude;
        if (distance < MinCameraDistance) distance = MinCameraDistance;

        float requiredFOV = 2f * Mathf.Rad2Deg * Mathf.Atan(boundsSize / (2f * distance));
        float targetFOV = Mathf.Clamp(requiredFOV + (isShoot ? shootPadding : padding), minFOV, maxFOV);

        //DOTween.To(() => cam.fieldOfView, x => cam.fieldOfView = x, targetFOV, Time.deltaTime * normalZoomSpeed)
        //    .SetEase(Ease.InOutQuad);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFOV, Time.deltaTime * normalZoomSpeed);
    }

    public void ZoomCameraImmediately()
    {
        if (targets == null || targets.Count == 0)
            return;

        Bounds bounds = GetTargetBounds();
        float boundsSize = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z, 1);
        float distance = (cam.transform.position - bounds.center).magnitude;
        if (distance < MinCameraDistance) distance = MinCameraDistance;
        float requiredFOV = 2f * Mathf.Rad2Deg * Mathf.Atan(boundsSize / (2f * distance));
        float targetFOV = Mathf.Clamp(requiredFOV + (isShoot ? shootPadding : padding), minFOV, maxFOV);
        cam.fieldOfView = targetFOV;
        _skipZoomLerpNextFrame = true;
    }

    void SetupPhysicalCamera()
    {
        cam.usePhysicalProperties = true;
        cam.sensorSize = new Vector2(36, 24); // 35mm Full-Frame
        cam.focalLength = 70; // 50mm - 100mm 사이값
        cam.lensShift = Vector2.zero;
        cam.aperture = 2.8f; // f/2.8 - f/5.6 사이값
        cam.iso = 200; // 100 - 400 사이값
        cam.shutterSpeed = 1 / 60.0f; // 1/50 - 1/100 사이값
    }

    Bounds GetTargetBounds()
    {
        if (targets == null || targets.Count == 0)
            return new Bounds(transform.position, Vector3.zero);

        var bounds = new Bounds(targets[0].position, Vector3.zero);
        foreach (var target in targets)
        {
            bounds.Encapsulate(target.position);
        }

        // 경계 크기 제한
        Vector3 boundsSize = bounds.size;
        if (boundsSize.x > maxBoundsSize) boundsSize.x = maxBoundsSize;
        if (boundsSize.y > maxBoundsSize) boundsSize.y = maxBoundsSize;
        if (boundsSize.z > maxBoundsSize) boundsSize.z = maxBoundsSize;
        bounds.size = boundsSize;

        return bounds;
    }

    Vector3 GetCenterPoint(bool isImmediately = false)
    {
        if (targets.Count == 0)
            return transform.position;

        Vector3 currentCenterPoint;

        if (targets.Count >= 1)
        {

            if (targets.Count == 1)
            {
                currentCenterPoint = targets[0].position;
            }
            else
            {
                Bounds bounds = GetTargetBounds();
                currentCenterPoint = bounds.center;
            }

            if ((isImmediately))
            {
                previousCenterPoint = currentCenterPoint;
                return currentCenterPoint;
            }

            // 이전 centerPoint와 현재 centerPoint를 보간하여 부드럽게 전환
            // 이전 centerPoint와 현재 centerPoint를 DoTween으로 보간

            //Vector3 lerpedCenterPoint = Vector3.zero;

            //DOTween.To(() => previousCenterPoint, x => previousCenterPoint = x, currentCenterPoint, Time.deltaTime * centeringSpeed).SetEase(Ease.InOutQuad);

            Vector3 lerpedCenterPoint = Vector3.Lerp(previousCenterPoint, currentCenterPoint, Time.deltaTime * centeringSpeed);

            // 이전 centerPoint 업데이트
            previousCenterPoint = lerpedCenterPoint;

            return lerpedCenterPoint;
        }

        return transform.position;
    }

    Vector3 GetCenterPointForTransition()
    {
        if (targets.Count == 0)
            return transform.position;
        Vector3 currentCenterPoint;
        if (targets.Count >= 1)
        {
            if (targets.Count == 1)
            {
                currentCenterPoint = targets[0].position;
            }
            else
            {
                Bounds bounds = GetTargetBounds();
                currentCenterPoint = bounds.center;
            }
            previousCenterPoint = currentCenterPoint;
            return currentCenterPoint;
        }
        return transform.position;
    }

    bool IsTargetsEqual(List<Transform> list1, List<Transform> list2)
    {
        if (list1.Count != list2.Count)
            return false;

        for (int i = 0; i < list1.Count; i++)
        {
            if (list1[i] != list2[i])
                return false;
        }
        return true;
    }

    void UpdatePreviousTargets()
    {
        previousTargets.Clear();
        previousTargets.AddRange(targets);
    }
}
