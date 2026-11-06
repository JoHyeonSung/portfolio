using System.Collections.Generic;
using MiniGameUtils;
using UnityEngine;
using DG.Tweening;
using TMPro;
namespace CupBlast
{
    public class PipeLine : HMonoBehaviour
    {
        public MeshRenderer[] body;     //== 파이프의 머테리얼 입힐 메시렌더러 == 
        public TextMeshPro PipeCount_Text;
        public List<Transform> pipeExtractTrack_Obj;    //== 트윈으로 움직일 경로 ==
        [HideInInspector] public DirectionType direction;   //== 파이프 경로 ==
        public List<PipeColorSet> colors = new List<PipeColorSet>();    //== data에서 받아올 컬러 (순서대로 추출한다.)==

        public Color originBodyColor;

        //== 파이프 라인 설정
        public void SetPipeLine(PipeData pipeData)
        {
            direction = pipeData.direction;
            colors = new List<PipeColorSet>(pipeData.colors);
            SetDirectionPipeRotationWay();
            SetPipeColors();
            UpdatePipeCountText();
            SetDirectionPipeCountText();
            SetPipeOffSet();
        }

        //== DirectionProperty에서 가져와서 OffSet 처리해주는 함수 ==
        public void SetPipeOffSet()
        {
            var property = GameManager.Instance.stage.directionProperty;
            Vector3 offSet = property.vPipeOffSetPosition;
            float fPipeScale = property.fPipeScale;
            
            transform.localPosition = new Vector3(transform.localPosition.x + offSet.x, transform.localPosition.y + offSet.y, transform.localPosition.z + offSet.z);
            transform.localScale = new Vector3(fPipeScale, fPipeScale, fPipeScale);
        }

        //== 파이프라인 카운트 텍스트 업데이트 ==
        public void UpdatePipeCountText()
        {
            PipeCount_Text.text = colors.Count.ToString();
        }

        public void SetPipeCountTextActive(bool IsActive)
        {
            PipeCount_Text.gameObject.SetActive(IsActive);
        }

        //== 파이프에 들어있는 컵홀더 컬러 가져오는 함수 ==
        public List<PipeColorSet> GetPipeListColor()
        {
            return colors;
        }

        //== 파이프 로테이션 처리에 따른 텍스트 로테이션 처리 함수 ==
        public void SetDirectionPipeCountText()
        {
            float rotY = direction switch
            {
                DirectionType.Left => 90f,
                DirectionType.Right => 270f,
                DirectionType.Up => 0f,
                DirectionType.Down => 180f,
                _ => 0f,
            };

            PipeCount_Text.transform.localRotation = Quaternion.Euler(90f, rotY, 0f);
        }

        //== 파이프라인 로테이션 설정 == 
        private void SetDirectionPipeRotationWay()
        {
            float rotY = direction switch
            {
                DirectionType.Left => 180f,
                DirectionType.Right => 0f,
                DirectionType.Up => 270f,
                DirectionType.Down => 90f,
                _ => 0f,
            };

            transform.localEulerAngles = new Vector3(0f, rotY, 0f);
        }

        //== 파이프 색상 입히는 함수 ==
        private void SetPipeColors()
        {
            if (colors == null || body == null) return;

            for (int i = 0; i < body.Length; i++)
            {
                if(i == 1) continue;
                if (body[i] == null) continue;
                var mat = body[i].materials[i];
                mat.SetColor("_BaseColor", colors[0].BaseColor);
                body[i].materials[0] = mat;
            }
        }

        //== 파이프의 Colors리스트가 없어지면 기본 베이스 색상으로 변경하는 함수 ==
        private void SetInitPipeColors()
        {
            if (colors == null || body == null) return;

            for (int i = 0; i < body.Length; i++)
            {
                if(i == 1) continue;
                if (body[i] == null) continue;
                var mat = body[i].materials[i];
                mat.SetColor("_BaseColor", originBodyColor);
                body[i].materials[0] = mat;
            }
        }

        //== 리스트에 있는 컵이 나오는 함수 ==
        public void ExtractProductionAnim(CupHolder cup, System.Action cb)
        {
            cup.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);
            cup.transform.rotation = Quaternion.identity;
            cup.transform.localEulerAngles = new Vector3(180f, -90f, 0f);
            cup.SetCupColorPipe(colors[0].BaseColor, colors[0].emissionColor, colors[0].colorIndex);
            cup.SetCupPipeCount(colors[0].ballCount);
            cup.SetPipeCupHolder();
            cup.SetSecretTextActive(false);
            if (pipeExtractTrack_Obj == null || pipeExtractTrack_Obj.Count == 0)
            {
                cb?.Invoke();
                return;
            }

            //== 최종 위치 == 
            Vector3 lastTarget = Vector3.zero;
            Quaternion targetRot = Quaternion.Euler(0f, 90f, 180f);
            Quaternion shakeRot = Quaternion.identity;
            int cellSize = 2;
            switch (direction)
            {
                case DirectionType.Left:
                    lastTarget = new Vector3(transform.localPosition.x, transform.localPosition.y, transform.localPosition.z - cellSize);
                    break;
                case DirectionType.Right:
                    lastTarget = new Vector3(transform.localPosition.x, transform.localPosition.y, transform.localPosition.z + cellSize);
                    break;
                case DirectionType.Up:
                    lastTarget = new Vector3(transform.localPosition.x - cellSize, transform.localPosition.y, transform.localPosition.z);
                    break;
                case DirectionType.Down:
                    lastTarget = new Vector3(transform.localPosition.x + cellSize, transform.localPosition.y, transform.localPosition.z);
                    break;
            }

            bool isFirstRow = Mathf.Approximately(lastTarget.x, 0f);

            if (!isFirstRow)
                lastTarget = lastTarget + GameManager.Instance.stage.directionProperty.vHideCupHolderLocalPositon;
            lastTarget.y = 1.05f;

            //== 트랙에 따른 트윈 이동 처리 ==
            cup.transform.position = pipeExtractTrack_Obj[0].position;
            Sequence seq = DOTween.Sequence().SetUpdate(true);
            var duration = GameManager.Instance.stage.directionProperty.fPipeDuration;
            var animationCurve = GameManager.Instance.stage.directionProperty.pipeAnim;
            var targetScale = GameManager.Instance.stage.directionProperty.vHideCupHolderLocalScale;

            for (int i = 1; i < pipeExtractTrack_Obj.Count; i++)
            {
                Vector3 targetPos = i == pipeExtractTrack_Obj.Count - 1
                    ? pipeExtractTrack_Obj[i].position : pipeExtractTrack_Obj[i].position;


                seq.Append(cup.transform.DOMove(targetPos, duration).SetEase(animationCurve));

                //== 파이프 입구쪽 애니메이션 ==
                if (i == pipeExtractTrack_Obj.Count - 2)
                {
                    seq.Append(cup.transform.DOScale(targetScale, duration)).SetEase(animationCurve);
                    cup.transform.localRotation = Quaternion.Euler(0f, 90f, 270f);
                }
                //== 파이프 벗어나서 마지막 지점까지의 애니메이션 == 
                else if (i == pipeExtractTrack_Obj.Count - 1)
                {
                    seq.AppendCallback(() =>
                    {
                        cup.transform.SetParent(GameManager.Instance.stage.slotParent);
                        cup.SetPipeCupHolder();
                        GameManager.Instance.stage.AddCupHolderList(cup);
                    });
                    seq.Append(cup.transform.DOLocalMove(lastTarget, duration).SetEase(animationCurve));
                    seq.Join(cup.transform.DOLocalRotateQuaternion(targetRot, duration).SetEase(animationCurve));
                    seq.Join(cup.transform.DOScale(targetScale, duration).SetEase(animationCurve));

                }
            }
            seq.OnComplete(() => cb?.Invoke());
        }

        //== 바닥 슬롯에 컵홀더 등록하는 함수 == 
        public void RegisterFloorSlot(StageFloor floor, CupHolder clicked)
        {
            floor.SetCupHolder(clicked);
        }

        //== Colors에서 컵홀더 추출하는 함수 == 
        public void ExtractCup(StageFloor floor)
        {
            if (colors.Count > 0)
            {
                Transform obj = Instantiate(GameManager.Instance.stage.prefabProperty.cupHolderPrefab, transform);
                CupHolder cup = obj.GetComponent<CupHolder>();
                if (cup == null) return;
                RegisterFloorSlot(floor, cup);
                ExtractProductionAnim(cup, () =>
                {
                    colors.RemoveAt(0);         
                    if (colors.Count > 0)
                        SetPipeColors();
                    else if(colors.Count == 0)
                    {
                        SetInitPipeColors();
                        SetPipeCountTextActive(false);
                    }
                    UpdatePipeCountText();
                    dcUtil.DelayCallbackUnscaledTime(0.1f, () =>
                    {
                        cup.OpenCupHolderAnimation();
                    });
                });
            }
        }

        public int RemoveColorsByColorIndex(int colorIndex)
        {
            if (colors == null || colors.Count == 0)
                return 0;

            int removedCount = colors.RemoveAll(color => color != null && color.colorIndex == colorIndex);
            if (removedCount <= 0)
                return 0;

            if (colors.Count > 0)
                SetPipeColors();
            else
                SetInitPipeColors();

            UpdatePipeCountText();
            return removedCount;
        }


    }
}
