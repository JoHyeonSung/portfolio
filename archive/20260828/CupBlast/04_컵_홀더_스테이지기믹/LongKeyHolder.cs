using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
namespace CupBlast
{
    public class LongKeyHolder : MonoBehaviour
    {
        private int LongKeyId;
        public List<Transform> longKeyList = new List<Transform>();
        private int LongKeyHeaderIndex;
        private DirectionType dirType;
        public void SetLongKeyId(int id)
        {
            LongKeyId = id;
        }
        public int GetLongKeyId() => LongKeyId;

        public int GetLongKeyHeaderIndex() => LongKeyHeaderIndex;

        //== 머리 부분을 기준으로 꼬리까지 해서 방향 설정하는 함수 ==
        public void SetDirectionType(DirectionType type)
        {
            dirType = type;
        }

    
        public DirectionType GetDirectionType()
        {
            return dirType;
        }

        //== List에 설정 및 긴열쇠의 헤드 부분을 구함 ==
        public void AddLongKeyList(Transform longkey, bool IsHeader = false)
        {
            longKeyList.Add(longkey);
            if (IsHeader)
                LongKeyHeaderIndex = longKeyList.Count - 1;
        }

        //== 긴열쇠 리스트 해제 함수 == 
        public void ClearLongKeyList()
        {
            InGameHapticFeedback.PlayObject();

            var stageFloorLists = GameManager.Instance.stage.GetStageFloorList();
            foreach (var item in longKeyList)
            {
                if (item == null) continue;

                foreach (var floor in stageFloorLists)
                {
                    if (floor == null) continue;
                    if (floor.GetLongKeyHeadHolder() == item)
                    {
                        floor.ReleaseLongKeyHeadHolder();
                    }
                    else if (floor.GetLongKeyHolder() == item)
                    {
                        floor.ReleaseLongKeyHolder();
                    }
                }

                Destroy(item.gameObject);
            }
            longKeyList.Clear();
            Destroy(gameObject);
        }

        //== 풀리는 애니메이션
        // LongKeyHolder가 Stage의 stageFloorLists에 직접 접근할 수 없으니
        // Stage쪽에 public 메서드를 하나 추가하고, 여기서 호출합니다.

        public void SetLongKeyReleaseAnim()
        {
            float duration = 0.3f;

            switch (dirType)
            {
                case DirectionType.Down:
                    foreach (var longkey in longKeyList)
                    {
                        if (longkey == null) continue;
                        Quaternion targetRot = Quaternion.Euler(90f, 0f, 0f) * longkey.transform.localRotation;
                        longkey.transform.DOLocalRotateQuaternion(targetRot, duration).OnComplete(() =>
                        {
                            OpenCupsAdjacentToHeader(); // ← 추가
                            ClearLongKeyList();
                        });
                    }
                    break;

                case DirectionType.Right:
                    foreach (var longkey in longKeyList)
                    {
                        if (longkey == null) continue;
                        Quaternion targetRot = Quaternion.Euler(23f, 90f, -90f);
                        longkey.transform.DOLocalRotateQuaternion(targetRot, duration).OnComplete(() =>
                        {
                            OpenCupsAdjacentToHeader(); // ← 추가
                            ClearLongKeyList();
                        });
                    }
                    break;

                case DirectionType.Left:
                    foreach (var longkey in longKeyList)
                    {
                        if (longkey == null) continue;
                        Quaternion targetRot = Quaternion.Euler(202, 90f, 90f);
                        longkey.transform.DOLocalRotateQuaternion(targetRot, duration).OnComplete(() =>
                        {
                            OpenCupsAdjacentToHeader(); // ← 추가
                            ClearLongKeyList();
                        });
                    }
                    break;

                case DirectionType.Up:
                    foreach (var longkey in longKeyList)
                    {
                        if (longkey == null) continue;
                        Quaternion targetRot = Quaternion.Euler(90f, 0f, 0f) * longkey.transform.localRotation;
                        longkey.transform.DOLocalRotateQuaternion(targetRot, duration).OnComplete(() =>
                        {
                            OpenCupsAdjacentToHeader(); // ← 추가
                            ClearLongKeyList();
                        });
                    }
                    break;
            }
        }

        /// <summary>
        /// 롱키 헤드(LongKeyHeaderIndex)의 월드 위치 기준 인접 네 방향 StageFloor를 탐색해,
        /// Hide 상태인 CupHolder가 있으면 OpenCupHolderAnimation을 호출한다.
        /// ClearLongKeyList 직전에 호출해야 longKeyList가 유효한 상태에서 헤드 위치를 참조할 수 있다.
        /// </summary>
        private void OpenCupsAdjacentToHeader()
        {
            if (longKeyList == null || LongKeyHeaderIndex < 0 || LongKeyHeaderIndex >= longKeyList.Count)
                return;

            Transform header = longKeyList[LongKeyHeaderIndex];
            if (header == null) return;

            var stage = GameManager.Instance?.stage;
            if (stage == null) return;

            var floorList = stage.GetStageFloorList();
            if (floorList == null) return;

            Vector3[] adjacentOffsets = new Vector3[]
            {
        new Vector3( 2f, 0f,  0f),
        new Vector3(-2f, 0f,  0f),
        new Vector3( 0f, 0f,  2f),
        new Vector3( 0f, 0f, -2f),
            };

            var gimmickParent = GameManager.Instance.stage.gimmickParent;

            Vector3 headerLocalPos = gimmickParent.InverseTransformPoint(header.position);
            headerLocalPos.y = 0f;

            foreach (var offset in adjacentOffsets)
            {
                var adjFloor = floorList.Find(f =>
                    f != null &&
                    Vector3.Distance(f.transform.localPosition, headerLocalPos + offset) < 0.01f);

                if (adjFloor == null) continue;

                var cup = adjFloor.GetCupHolder();
                if (cup == null) continue;
                if (!cup.GetIsHideFlag()) continue;

                cup.SetIsHideFlag(false);
                cup.OpenCupHolderAnimation();
            }
        }
    }
}
