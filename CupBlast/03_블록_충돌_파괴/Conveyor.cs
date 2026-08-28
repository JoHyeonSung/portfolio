using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace CupBlast
{
    [DefaultExecutionOrder(-200)]
    public class Conveyor : MonoBehaviour
    {
        public MeshRenderer conveyorBody;
        public List<CanonObject> canonObjects;

        [Tooltip("씬에 비활성 GameObject의 Transform을 연결해도 참조는 유효합니다.")]
        public Transform canonWaitTransform;

        [Tooltip("벨트에서 동시에 이동하는 캐논 수. 나머지는 canonWaitTransform에서 FIFO 대기합니다.")]
        public int maxConcurrentOnBelt = 5;

        public float conveyorSpeed = 1f;
        public float conveyorMaterialSpeed = 1f;
        public float conveyorLength = 10f;
        public float canonFoldOffset = 5f;

        public float conveyorTimeScale = 1f;

        public bool isStop = false;

        public bool isCheckStop = true;

        [Header("Ball / Cup 슬롯")]
        [Tooltip("비우면 GameManager.ballSpawner 사용. 캐논 추가 시 CupHolderPositionList에 CupPosTarget이 붙습니다.")]
        [SerializeField] private BallSpawner ballSpawner;

        [Header("런타임 테스트 (인스펙터 버튼)")]
        [Tooltip("인스펙터 '프리팹으로 캐논 추가' 버튼으로 Instantiate할 프리팹 (CanonObject 필요).")]
        public GameObject runtimeCanonPrefab;
        [Tooltip("인스펙터 '씬 캐논을 대기열에 추가' 버튼으로 대기열에 넣을 씬상의 CanonObject.")]
        public CanonObject runtimeCanonSceneReference;

        private readonly Queue<CanonObject> waitingQueue = new Queue<CanonObject>();
        private readonly HashSet<CanonObject> waitingCanonSet = new HashSet<CanonObject>();
        private readonly List<CanonObject> runtimeSpawnedCanons = new List<CanonObject>();
        private readonly List<CanonSnapshot> initialCanonSnapshots = new List<CanonSnapshot>();

        private struct CanonSnapshot
        {
            public CanonObject canon;
            public Vector3 localPosition;
            public Quaternion localRotation;
            public Vector3 localScale;
            public Vector3 foldLocalScale;
            public bool isFolded;
            public bool isOnConveyor;
        }

        private void Awake()
        {
            CaptureInitialCanonSnapshots();
        }

        private void Start()
        {
            InitializeBeltAndWaitingQueue();
        }

        private void CaptureInitialCanonSnapshots()
        {
            initialCanonSnapshots.Clear();
            if (canonObjects == null) return;

            for (int i = 0; i < canonObjects.Count; i++)
            {
                CanonObject canon = canonObjects[i];
                if (canon == null) continue;

                initialCanonSnapshots.Add(new CanonSnapshot
                {
                    canon = canon,
                    localPosition = canon.transform.localPosition,
                    localRotation = canon.transform.localRotation,
                    localScale = canon.transform.localScale,
                    foldLocalScale = canon.foldObject != null ? canon.foldObject.localScale : Vector3.one,
                    isFolded = canon.isFolded,
                    isOnConveyor = canon.isOnConveyor,
                });
            }
        }

        /// <summary>리스트 순서대로 non-null 캐논 중 앞쪽 maxConcurrentOnBelt개는 벨트, 나머지는 대기열(순서 유지).</summary>
        private void InitializeBeltAndWaitingQueue()
        {
            waitingQueue.Clear();
            waitingCanonSet.Clear();
            int beltCount = 0;
            for (int i = 0; i < canonObjects.Count; i++)
            {
                CanonObject c = canonObjects[i];
                if (c == null) continue;

                if (beltCount < maxConcurrentOnBelt)
                {
                    c.isOnConveyor = true;
                    beltCount++;
                }
                else
                {
                    c.isOnConveyor = false;
                    ApplyWaitPosition(c);
                    if (!c.isFolded)
                        c.OnFold();
                    waitingQueue.Enqueue(c);
                    waitingCanonSet.Add(c);
                    RegisterCupPosTargetIfNeeded(c);
                }
            }
        }

        private BallSpawner ResolveBallSpawner()
        {
            if (ballSpawner != null) return ballSpawner;
            return GameManager.Instance != null ? GameManager.Instance.ballSpawner : null;
        }

        private void RegisterCupPosTargetIfNeeded(CanonObject canon)
        {
            if (canon == null || canon.CupPosTarget == null) return;
            BallSpawner spawner = ResolveBallSpawner();
            if (spawner == null) return;
            spawner.TryAppendCupSlot(canon.CupPosTarget);
        }

        /// <summary>
        /// CupHolderPositionList[slotIndex]와 CupPosTarget이 같은 캐논이 접힌 상태면 true.
        /// 해당 슬롯에 매칭되는 캐논이 없으면 false(버스트 차단하지 않음).
        /// </summary>
        public bool IsCanonFoldedForSlot(int slotIndex)
        {
            BallSpawner spawner = ResolveBallSpawner();
            if (spawner == null || spawner.CupHolderPositionList == null) return false;
            if (slotIndex < 0 || slotIndex >= spawner.CupHolderPositionList.Count) return true;
            Transform slotTr = spawner.CupHolderPositionList[slotIndex];
            if (slotTr == null) return true;
            foreach (var canon in canonObjects)
            {
                if (canon == null || canon.CupPosTarget == null) continue;
                if (canon.CupPosTarget != slotTr) continue;
                return canon.isFolded;
            }
            return false;
        }

        /// <summary>
        /// <see cref="IsCanonFoldedForSlot"/>과 동일한 매칭으로 슬롯에 연결된 캐논을 반환한다.
        /// </summary>
        public bool TryGetCanonForSlot(int slotIndex, out CanonObject canon)
        {
            canon = null;
            BallSpawner spawner = ResolveBallSpawner();
            if (spawner == null || spawner.CupHolderPositionList == null) return false;
            if (slotIndex < 0 || slotIndex >= spawner.CupHolderPositionList.Count) return false;
            Transform slotTr = spawner.CupHolderPositionList[slotIndex];
            if (slotTr == null) return false;
            foreach (var c in canonObjects)
            {
                if (c == null || c.CupPosTarget == null) continue;
                if (c.CupPosTarget != slotTr) continue;
                canon = c;
                return true;
            }
            return false;
        }

        private void ApplyWaitPosition(CanonObject canon)
        {
            if (canonWaitTransform != null)
                canon.transform.position = canonWaitTransform.position;
        }

        /// <summary>아이템 등으로 캐논이 추가될 때 호출. 리스트에 없으면 추가합니다.</summary>
        public void QueueCanonToWait(CanonObject canon)
        {
            if (canon == null) return;
            if (!waitingCanonSet.Add(canon))
                return;

            if (!canonObjects.Contains(canon))
                canonObjects.Add(canon);

            canon.isOnConveyor = false;
            ApplyWaitPosition(canon);
            if (!canon.isFolded)
                canon.OnFold();
            waitingQueue.Enqueue(canon);
            RegisterCupPosTargetIfNeeded(canon);
        }

        /// <summary>인스펙터 버튼: runtimeCanonPrefab을 생성해 대기열에 넣습니다.</summary>
        public void TryQueueRuntimeCanonFromPrefab()
        {
            if (runtimeCanonPrefab == null) return;
            GameObject instance = Instantiate(runtimeCanonPrefab, transform.parent);
            instance.transform.localRotation = Quaternion.identity;
            CanonObject canon = instance.GetComponent<CanonObject>();
            if (canon == null)
            {
                Destroy(instance);
                return;
            }
            runtimeSpawnedCanons.Add(canon);
            QueueCanonToWait(canon);
        }

        /// <summary>인스펙터 버튼: runtimeCanonSceneReference를 대기열에 넣습니다.</summary>
        public void TryQueueRuntimeCanonFromReference()
        {
            if (runtimeCanonSceneReference == null) return;
            QueueCanonToWait(runtimeCanonSceneReference);
        }

        public void ResetRuntimeAddedCanons()
        {
            for (int i = 0; i < runtimeSpawnedCanons.Count; i++)
            {
                CanonObject runtimeCanon = runtimeSpawnedCanons[i];
                if (runtimeCanon == null) continue;

                waitingCanonSet.Remove(runtimeCanon);
                canonObjects.Remove(runtimeCanon);
                Destroy(runtimeCanon.gameObject);
            }

            runtimeSpawnedCanons.Clear();
            RestoreInitialCanonSnapshots();
            waitingQueue.Clear();
            waitingCanonSet.Clear();

            BallSpawner spawner = ResolveBallSpawner();
            spawner?.ResetCupSlotsToInitial();

            InitializeBeltAndWaitingQueue();
        }

        private void RestoreInitialCanonSnapshots()
        {
            if (initialCanonSnapshots.Count == 0)
            {
                CaptureInitialCanonSnapshots();
                return;
            }

            for (int i = 0; i < initialCanonSnapshots.Count; i++)
            {
                CanonSnapshot snapshot = initialCanonSnapshots[i];
                CanonObject canon = snapshot.canon;
                if (canon == null) continue;

                canon.transform.DOKill(false);
                canon.foldObject?.DOKill(false);

                canon.transform.localPosition = snapshot.localPosition;
                canon.transform.localRotation = snapshot.localRotation;
                canon.transform.localScale = snapshot.localScale;

                if (canon.foldObject != null)
                    canon.foldObject.localScale = snapshot.foldLocalScale;

                canon.isFolded = snapshot.isFolded;
                canon.isOnConveyor = snapshot.isOnConveyor;
            }
        }

        private void Update()
        {
            if (conveyorBody != null)
            {
                conveyorBody.material.mainTextureOffset += new Vector2(conveyorMaterialSpeed * conveyorTimeScale * Time.deltaTime, 0);
            }
        }

        private void FixedUpdate()
        {
            if (isStop && isCheckStop) return;

            float halfLength = conveyorLength * 0.5f;
            float foldX = halfLength - canonFoldOffset;
            float unfoldX = -halfLength + canonFoldOffset;
            Vector3 delta = new Vector3(conveyorSpeed * conveyorTimeScale * Time.fixedDeltaTime, 0, 0);

            foreach (var canonObject in canonObjects)
            {
                if (canonObject == null || !canonObject.isOnConveyor) continue;
                canonObject.transform.position += delta;
            }

            foreach (var canonObject in canonObjects)
            {
                if (canonObject == null || !canonObject.isOnConveyor) continue;

                float x = canonObject.transform.position.x;

                // 오른쪽 끝 직전 구간에서 접기 (halfLength - offset 도달)
                if (x >= foldX && !canonObject.isFolded)
                {
                    canonObject.OnFold();
                    GameManager.Instance?.stage?.RefreshFocusTargetWhenCurrentLaneFolded(canonObject.CupPosTarget);
                }

                // 끝을 넘기면 왼쪽 끝으로 래핑 또는 대기열과 교체
                if (x > halfLength && canonObject.isFolded)
                {
                    if (waitingQueue.Count > 0)
                    {
                        CanonObject next = waitingQueue.Dequeue();
                        waitingCanonSet.Remove(next);

                        canonObject.isOnConveyor = false;
                        ApplyWaitPosition(canonObject);

                        next.isOnConveyor = true;
                        next.transform.position = new Vector3(-halfLength, next.transform.position.y, next.transform.position.z);
                        if (!next.isFolded)
                        {
                            next.OnFold();
                            GameManager.Instance?.stage?.RefreshFocusTargetWhenCurrentLaneFolded(next.CupPosTarget);
                        }

                        waitingQueue.Enqueue(canonObject);
                        waitingCanonSet.Add(canonObject);
                    }
                    else
                    {
                        canonObject.transform.position = new Vector3(-halfLength, canonObject.transform.position.y, canonObject.transform.position.z);
                        x = canonObject.transform.position.x;
                    }
                }
                else
                    x = canonObject.transform.position.x;

                // 래핑 후 왼쪽에서 offset만큼 지나면 펼치기 (오른쪽 fold 구간과 구분하려면 x < foldX 필요)
                if (canonObject.isFolded && x >= unfoldX && x < foldX)
                {
                    canonObject.OnUnfold();
                }
            }
        }

        public void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(transform.position, new Vector3(conveyorLength, 1, 1));

            Gizmos.color = Color.blue;
            Gizmos.DrawWireCube(transform.position + new Vector3(conveyorLength * 0.5f - canonFoldOffset*0.5f, 0, 0), new Vector3(canonFoldOffset, 1, 1));
            Gizmos.DrawWireCube(transform.position + new Vector3(-conveyorLength * 0.5f + canonFoldOffset*0.5f, 0, 0), new Vector3(canonFoldOffset, 1, 1));
        }
    }
}
