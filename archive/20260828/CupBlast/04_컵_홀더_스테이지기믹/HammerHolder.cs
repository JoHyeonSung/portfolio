using UnityEngine;
using DG.Tweening;
using System.Collections.Generic;
using System.Linq;
namespace CupBlast
{
    public class HammerHolder : MonoBehaviour
    {
        public Vector3 cellLocalPos;
        public MeshRenderer matHead;
        public MeshRenderer matBody;
        public Transform childParent;
        public StoneColor hammerColor;

        public bool IsHitCollide = false;

        public Animator Hammeranim;

        public void SetHammerHolder(CellEntry db, float fScale, float fHeight, Vector3 offSet)
        {
            transform.localScale = transform.localScale * fScale;
            transform.localPosition = new Vector3(transform.localPosition.x + offSet.x, fHeight, transform.localPosition.z + offSet.z);
            hammerColor = db.hammerColor;
            Hammeranim.enabled = true;
            Hammeranim.SetTrigger("Idle");
            //SetHammerMat(hammerColor);
        }

        //== 같은색깔의 돌을 찾는 함수 == 
        public StoneHolder SameColorFindStone()
        {
            var list = GameManager.Instance.stage.gimmickList;

            foreach (var gimmick in list)
            {
                if (gimmick == null) continue;

                var stoneHolder = gimmick.GetComponent<StoneHolder>();
                if (stoneHolder == null) continue;

                if (stoneHolder.stoneColor == hammerColor)
                {
                    return stoneHolder;
                }
            }
            return null;
        }

        public void SetHammerLocalPos(Vector3 pos)
        {
            cellLocalPos = pos;
        }

        //== 해머 애니메이션 함수 == 
        public void HammerMove(List<StageFloor> stageFloorList, System.Action onComplete = null)
        {
            Hammeranim.enabled = false;
            var targetStone = SameColorFindStone();
            if (targetStone == null)
            {
                onComplete?.Invoke();
                return;
            }

            var floor = stageFloorList.FirstOrDefault(f =>
                          Vector3.Distance(f.transform.localPosition, cellLocalPos) < 0.1f);
            if (floor != null)
            {
                floor.ReleaseHammerHolder();
            }
            // 방향 계산
            Vector3 dir = targetStone.transform.localPosition - transform.localPosition;
            Vector3 dirNorm = dir.normalized;

            int dx = dirNorm.x > 0.3f ? 1 : (dirNorm.x < -0.3f ? -1 : 0);
            int dz = dirNorm.z > 0.3f ? 1 : (dirNorm.z < -0.3f ? -1 : 0);

            // 타겟 위 오프셋 위치
            Vector3 stoneLocal = targetStone.transform.localPosition;
            Vector3 aboveTarget = stoneLocal + new Vector3(0f, 1.5f, 0f);
            Quaternion targetRot = Quaternion.identity;

            float moveY = GameManager.Instance.stage.directionProperty.fHammerMoveY;
            float moveOffSet = GameManager.Instance.stage.directionProperty.fHammerMoveOffSet;
            if (dx == 0 && dz == 1)
            {
                //== 앞쪽 (바위 기준 왼쪽)== 
                aboveTarget = new Vector3(stoneLocal.x, stoneLocal.y + moveY, stoneLocal.z - moveOffSet);
                targetRot = Quaternion.Euler(90f, 270f, 0f);
            }
            else if (dx == 1 && dz == 1)
            {
                // 앞 + 오른쪽 (남동)
                aboveTarget = new Vector3(stoneLocal.x - moveOffSet, stoneLocal.y + moveY, stoneLocal.z - moveOffSet);
                targetRot = Quaternion.Euler(90f, 315f, 0f);
            }
            else if (dx == 1 && dz == 0)
            {
                // 오른쪽 (동쪽)
                aboveTarget = new Vector3(stoneLocal.x - moveOffSet, stoneLocal.y + moveY, stoneLocal.z);
                targetRot = Quaternion.Euler(90f, 0f, 0f);
            }
            else if (dx == 1 && dz == -1)
            {
                // 뒤 + 오른쪽 (북동)
                aboveTarget = new Vector3(stoneLocal.x - moveOffSet, stoneLocal.y + moveY, stoneLocal.z + moveOffSet);
                targetRot = Quaternion.Euler(90f, 45f, 0f);
            }
            else if (dx == 0 && dz == -1)
            {
                // 뒤 (북쪽)
                aboveTarget = new Vector3(stoneLocal.x, stoneLocal.y + moveY, stoneLocal.z + moveOffSet);
                targetRot = Quaternion.Euler(90f, 90f, 0f);

            }
            else if (dx == -1 && dz == -1)
            {
                // 뒤 + 왼쪽 (북서)
                aboveTarget = new Vector3(stoneLocal.x + moveOffSet, stoneLocal.y + moveY, stoneLocal.z + moveOffSet);
                targetRot = Quaternion.Euler(90f, 135f, 0f);
            }
            else if (dx == -1 && dz == 0)
            {
                // 왼쪽 (서쪽)
                aboveTarget = new Vector3(stoneLocal.x + moveOffSet, stoneLocal.y + moveY, stoneLocal.z);
                targetRot = Quaternion.Euler(90f, 180f, 0f);
            }
            else if (dx == -1 && dz == 1)
            {
                // 앞 + 왼쪽 (남서)
                aboveTarget = new Vector3(stoneLocal.x + moveOffSet, stoneLocal.y + moveY, stoneLocal.z - moveOffSet);
                targetRot = Quaternion.Euler(90f, 225f, 0f);
            }
            Sequence seq = DOTween.Sequence();
            Sequence seq2 = DOTween.Sequence();
            // 타겟 위로 이동 + 회전
            seq.Append(
                transform.DOLocalMove(aboveTarget, 0.3f)
                    .SetEase(Ease.OutQuad)
                    .SetUpdate(true)
            );
            seq.Join(
                transform.DOLocalRotateQuaternion(targetRot, 0.3f)
                    .SetEase(Ease.OutQuad)
                    .SetUpdate(true)
            );


            float backRotateDuration = GameManager.Instance.stage.directionProperty.fHammerBackRotateDuration;
            float backRotate = GameManager.Instance.stage.directionProperty.fHammerBackRotate;
            AnimationCurve backAnim = GameManager.Instance.stage.directionProperty.animHammerBackCurve;

            float frontRotateDuration = GameManager.Instance.stage.directionProperty.fHammerFrontRotateDuration;
            float frontRotate = GameManager.Instance.stage.directionProperty.fHammerFrontRotate;
            AnimationCurve frontAnim = GameManager.Instance.stage.directionProperty.animhammerFrontCurve;

            float oriRotateDuration = GameManager.Instance.stage.directionProperty.fHammerBackRotateDuration;
            float oriRotate = 0f;

            float destroyDuration = GameManager.Instance.stage.directionProperty.fHammerDestroyDuration;
            AnimationCurve destroyAnim = GameManager.Instance.stage.directionProperty.animHammerDestroyCurve;

            Quaternion backRot = Quaternion.Euler(oriRotate, backRotate, oriRotate);
            Quaternion frontRot = Quaternion.Euler(oriRotate, frontRotate, oriRotate);
            Quaternion oriRot = Quaternion.Euler(oriRotate, oriRotate, oriRotate);

            seq.Append(childParent.DOLocalRotateQuaternion(backRot, backRotateDuration)).SetEase(backAnim).SetUpdate(true);         //== 뒤로 망치 로테이션 (망치 휘두르는 부분) ==
            seq.Append(childParent.DOLocalRotateQuaternion(frontRot, frontRotateDuration).SetEase(frontAnim).SetUpdate(true));      //== 앞으로 망치 로테이션(망치 휘두르는 부분) ==
            seq.AppendCallback(() =>
            {

                var prefabProperty = GameManager.Instance?.stage.prefabProperty;
                var directionProperty = GameManager.Instance?.stage.directionProperty;

                //== 파티클 색깔 별 생성 ==
                var fxPrefab = hammerColor switch
                {
                    StoneColor.Grey => prefabProperty.hammerGrayDepletedFx,
                    StoneColor.Blue => prefabProperty.hammerBlueDepletedFx,
                    StoneColor.Orange => prefabProperty.hammerOrangeDepletedFx,
                    _ => null
                };

                if (fxPrefab != null)
                {
                    var s = Instantiate(fxPrefab, GameManager.Instance?.stage.fxParent.transform);
                    s.transform.localPosition = targetStone.transform.localPosition + directionProperty.vHammerHitFxOffSet;
                    s.transform.localScale = Vector3.one * directionProperty.fHammerFxScale;
                    Destroy(s, 2f);
                }
                //////////////////////////
                targetStone.DestroyStone(stageFloorList);
            });
            seq.Append(childParent.DOLocalRotateQuaternion(oriRot, oriRotateDuration)).SetEase(Ease.Linear).SetUpdate(true);
            seq.OnComplete(() =>
            {
                var lockPosition = cellLocalPos;
                var nearestFloor = stageFloorList.Find(s =>
                Vector3.Distance(s.transform.localPosition, lockPosition) < 0.1f);
                if (nearestFloor != null)
                {
                    //== 근처에 파이프가 있다면 컵홀더 추출 == 
                    GameManager.Instance.stage.CheckAdjacentPipes(nearestFloor, (pipe, slot) =>
                    {
                        pipe.ExtractCup(nearestFloor);
                    });

                    //== 긴열쇠가 있다면 처리 ==
                    GameManager.Instance.stage.CheckAdjacentLongKeys(nearestFloor);
                }
                seq2.Append(transform.DOScale(Vector3.one * 1.08f, destroyDuration).SetEase(Ease.Linear).SetUpdate(true));
                seq2.Append(transform.DOScale(Vector3.zero, destroyDuration).SetEase(Ease.InBack).SetUpdate(true));
                seq2.OnComplete(() =>
                {
                    InGameHapticFeedback.PlayObject();
                    GameManager.Instance?.stage.RemoveGimmickList(transform);
                    Destroy(transform);
                    onComplete?.Invoke();
                });
            });
        }

        #region  기획변경으로 사용안하는 함수 
        //== 현재 기획변경으로 각 색상의 프리팹을 가지고 있음 (사용안함)
        private void SetHammerMat(StoneColor color)
        {
            var directionProperty = GameManager.Instance.stage.directionProperty;

            Color outlineColor = directionProperty.fHammerOutlineColor[(int)color - 1];
            Color baseColor = directionProperty.fHammerColor[(int)color - 1];

            ChangeMatOutlineColor(outlineColor, 1);
            ChangeMatBodyColor(baseColor);
        }

        //== 해머 아웃라인 머테리얼 색상 변경 함수(공통) ==
        public void ChangeMatOutlineColor(Color color, int matIndex = 0, string colorProperty = "_Color")
        {
            matHead.materials[matIndex].SetColor(colorProperty, color);
            matBody.materials[matIndex].SetColor(colorProperty, color);
        }

        //== 해머 머리 부분 머테리얼 색상 변경 함수 == 
        public void ChangeMatHeadColor(Color color, int matIndex = 0, string colorProperty = "_BaseColor")
        => matHead.materials[matIndex].SetColor(colorProperty, color);

        public void ChangeMatBodyColor(Color color, int matIndex = 0, string colorProperty = "_BaseColor")
               => matBody.materials[matIndex].SetColor(colorProperty, color);

        #endregion
    }
}
