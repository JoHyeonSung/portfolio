using MiniGameUtils;
using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using DG.Tweening;
namespace CupBlast
{
    public class CupHolderLid : HMonoBehaviour
    {
        private GameDirectionProperty directionProperty;
        public SkinnedMeshRenderer[] skinnedmeshRender;    //== 하단 자식객체
        private CupHolder parentHolder;        //== 아래 숨겨져있는 컵홀더 == 

        public void SetCupHolderLid(CupHolder parentHolder, GameDirectionProperty directionProperty)
        {
            this.directionProperty = directionProperty;
            this.parentHolder = parentHolder;

            CloseLid();
            ChangeChildColor();
        }

        //== 홀더 색상 설정 ==
        private void ChangeChildColor()
        {
            if (parentHolder == null) return;
            parentHolder.gameObject.SetActive(false);
            List<Color> childColors = parentHolder.GetCupColor();
            if (childColors.Count == 0) return;

            Color baseColor = childColors[0];

            foreach (var smr in skinnedmeshRender)
            {
                if (smr == null) continue;
                var mat = smr.material;
                mat.SetColor("_BaseColor", baseColor);
                smr.material = mat;
            }
        }

        //== 처음에 블렌드 쉐입 0으로 초기화 ==
        public void CloseLid()
        {
            foreach (var smr in skinnedmeshRender)
            {
                if (smr == null) continue;
                smr.SetBlendShapeWeight(0, 0f);
            }
        }

        public void OpenLid()
        {
            foreach (var smr in skinnedmeshRender)
            {
                if (smr == null) continue;
                smr.SetBlendShapeWeight(0, 100);
            }
        }

        //== 블렌드 쉐입 열리는 처리 (완료후 콜백처리로 인해 컵 애니메이션 재생)==
        public void OpenLid(float duration, System.Action onComplete = null)
        {
            StartCoroutine(BlendShapeRoutine(0f, 100f, duration, onComplete));
        }

        public void CloseLid(float duration, System.Action onComplete = null)
        {
            StartCoroutine(BlendShapeRoutine(100, 0, duration, onComplete));
        }

        private IEnumerator BlendShapeRoutine(float from, float to, float duration, System.Action onComplete = null)
        {
            float elapsed = 0f;
            onComplete?.Invoke();
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float weight = Mathf.Lerp(from, to, elapsed / duration);
                foreach (var smr in skinnedmeshRender)
                {
                    if (smr == null) continue;
                    smr.SetBlendShapeWeight(0, weight);
                }
                yield return null;
            }

            foreach (var smr in skinnedmeshRender)
            {
                if (smr == null) continue;
                smr.SetBlendShapeWeight(0, to);
            }

        }

        //== 컵홀더 뚜껑 열리는 처리 애니메이션 == 
        public void OpenBlendShape()
        {
            // DOTween.Kill(this);
            // CloseLid();
            // var animationCurve = directionProperty.lidOpenTweenCurve;
            // float duration = directionProperty.fLidOpenDuration;
            // float testCupHolderHeight = directionProperty.fCupHolderHeight;
            // OpenLid(duration, () =>
            // {
            //     parentHolder.transform.localPosition = new Vector3(parentHolder.transform.localPosition.x, directionProperty.fLidCloseCupHolderHeight, parentHolder.transform.localPosition.z);
            //     parentHolder.gameObject.SetActive(true);
            //     Vector3 targetPos = new Vector3(parentHolder.transform.localPosition.x, testCupHolderHeight, parentHolder.transform.localPosition.z);
            //     parentHolder.transform.DOLocalMove(targetPos, duration).SetEase(animationCurve).SetUpdate(true);

            // });
        }
        //== 컵홀더 뚜껑 닫히는 애니메이션
        public void CloseBlendShape()
        {
            // DOTween.Kill(this);
            // OpenLid();
            // var animationCurve = directionProperty.lidCloseTweenCurve;
            // float duration = directionProperty.fLidCloseDuration;
            // CloseLid(duration, () =>
            // {
            // });

        }
    }
}
