using MiniGameUtils;
using UnityEngine;
namespace CupBlast
{
    public class CupHolderDoor : HMonoBehaviour
    {
        private GameDirectionProperty directionProperty;
        private CupHolder parentHolder;
        public void SetCupHolderDoor(CupHolder parentHolder, GameDirectionProperty directionProperty, bool IsOpen = false)
        {
            this.directionProperty = directionProperty;
            this.parentHolder = parentHolder;
            if (IsOpen)
                OpenDoor();
            else
                CloseDoor();
        }

        [Button, Tooltip("== 처음 문 아예 열린 상태로 만들기 == BlendShape값 0")]
        public void OpenDoor()
        {
#if UNITY_EDITOR
            Debug.Log("도어 기믹 열림");
#endif
        }

        [Button, Tooltip("== 처음 문 아예 닫힌 상태로 만들기 == BlendShape값 100")]
        public void CloseDoor()
        {
#if UNITY_EDITOR
            Debug.Log("도어 기믹 닫힘");
#endif

        }
        public void OpenAnimDoor(bool IsAdjacentDoor, System.Action cb = null)
        {
            if (IsAdjacentDoor)
                OpenAnimationAdjacentDoor(cb);
            else
                OpenAnimationDoor(cb);
        }

        private void OpenAnimationAdjacentDoor(System.Action cb = null)
        {

        }

        private void OpenAnimationDoor(System.Action cb = null)
        {
            OpenAdjacentDoorBlendShape();
        }

        public void CloseAnimDoor(bool IsAdjacentDoor, System.Action cb = null)
        {
            if (IsAdjacentDoor)
                CloseAnimationAdjacentDoor(cb);
            else
                CloseAnimationDoor(cb);
        }

        private void CloseAnimationAdjacentDoor(System.Action cb = null)
        {
            CloseAdjacentDoorBlendShape();
        }
        private void CloseAnimationDoor(System.Action cb = null)
        {

        }

        //== 도어 열리는 애니메이션 == 
        public void OpenAdjacentDoorBlendShape()
        {
            // DOTween.Kill(this);

            // var animationCurve = directionProperty.lidOpenTweenCurve;
            // float duration = directionProperty.fLidOpenDuration;
            // float testCupHolderHeight = directionProperty.fCupHolderHeight;

            // parentHolder.transform.localPosition = new Vector3(parentHolder.transform.localPosition.x, directionProperty.fLidCloseCupHolderHeight, parentHolder.transform.localPosition.z);
            // parentHolder.gameObject.SetActive(true);
            // Vector3 targetPos = new Vector3(parentHolder.transform.localPosition.x, testCupHolderHeight, parentHolder.transform.localPosition.z);
            // parentHolder.transform.DOLocalMove(targetPos, duration).SetEase(animationCurve).SetUpdate(true);
        }

        //== 도어 닫히는 애니메이션 ==
        public void CloseAdjacentDoorBlendShape()
        {
            // float duration = directionProperty.fLidCloseDuration;
            // float testCupHolderHeight = directionProperty.fLidCloseCupHolderHeight;
            // var animationCurve = directionProperty.lidCloseTweenCurve;
            // parentHolder.transform.localPosition = new Vector3(parentHolder.transform.localPosition.x, directionProperty.fLidCloseCupHolderHeight, parentHolder.transform.localPosition.z);
            // parentHolder.gameObject.SetActive(true);
            // Vector3 targetPos = new Vector3(parentHolder.transform.localPosition.x, testCupHolderHeight, parentHolder.transform.localPosition.z);
            // parentHolder.transform.DOLocalMove(targetPos, duration).SetEase(animationCurve).SetUpdate(true);

        }

    }
}
