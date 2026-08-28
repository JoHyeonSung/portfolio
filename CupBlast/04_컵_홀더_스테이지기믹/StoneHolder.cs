using System.Collections.Generic;
using MiniGameUtils;
using UnityEngine;
using System.Linq;
namespace CupBlast
{
    public class StoneHolder : HMonoBehaviour
    {
        private Vector3 cellLocalPos;
        public MeshRenderer meshRenderer;
        public StoneColor stoneColor;

        //== 돌 기믹 == 
        public void SetStoneHolder(CellEntry db, float fScale, float fHeight)
        {
            transform.localScale = transform.localScale * fScale;
            transform.localPosition = new Vector3(transform.localPosition.x, fHeight, transform.localPosition.z);
            transform.localEulerAngles = new Vector3(90f, 270f, Random.Range(-15f, 20f));
            stoneColor = db.stoneColor;
            //SetStoneMat(stoneColor);
        }

        public void SetStoneCellLocalPos(Vector3 pos)
        {
            cellLocalPos = pos;
        }

        //== 돌파괴 시키는 함수 == 
        public void DestroyStone(List<StageFloor> list)
        {
            InGameHapticFeedback.PlayObject();

            var lockPosition = cellLocalPos;
            var nearestFloor = list.Find(s =>
            Vector3.Distance(s.transform.localPosition, lockPosition) < 0.1f);
            if (nearestFloor != null)
            {
                //== 근처에 파이프가 있다면 컵홀더 추출 == 
                GameManager.Instance.stage.CheckAdjacentPipes(nearestFloor, (pipe, slot) =>
                {
                    pipe.ExtractCup(nearestFloor);
                });

                GameManager.Instance.stage.CheckAdjacentLongKeys(nearestFloor);
            }
            var floor = list.FirstOrDefault(f =>
                        Vector3.Distance(f.transform.localPosition, cellLocalPos) < 0.1f);
            if (floor != null)
            {
                floor.ReleaseStoneHolder();
            }

            GameManager.Instance?.stage.RemoveGimmickList(transform);
            Destroy(transform);
        }

        #region  기획변경으로 사용안하는 함수 
        //== 돌기믹 머테리얼 변경함수-> 현재 기획이 변경되어 색깔별로 프리팹으로 가지고 있음 (사용안하는 함수)== 
        private void SetStoneMat(StoneColor color)
        {
            var directionProperty = GameManager.Instance.stage.directionProperty;

            Color outlineColor = directionProperty.fStoneOutlineColor[(int)color - 1];
            Color baseColor = directionProperty.fStoneColor[(int)color - 1];

            ChangeMatOutlineColor(outlineColor, 1);
            ChangeMatBodyColor(baseColor);
        }

        private void ChangeMatOutlineColor(Color color, int matIndex = 0, string colorProperty = "_Color")
        {
            meshRenderer.materials[matIndex].SetColor(colorProperty, color);
        }
        private void ChangeMatBodyColor(Color color, int matIndex = 0, string colorProperty = "_BaseColor")
               => meshRenderer.materials[matIndex].SetColor(colorProperty, color);

        #endregion
    }
}
