
using DG.Tweening;
using MiniGameUtils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.Assertions;

namespace Shorts {
    public class PopupBase : HMonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private PopupUIs popupUIs = null;
        public Image imgBox;
    

        [Header("=====> Show 애니메이션 <=====")]
        [SerializeField] private bool isTweenShow = true;
        [SerializeField] private float showUpDuration = 0.2f;
        [SerializeField] private float showDownDuration = 0.1f;
        [SerializeField] private float showUpScale = 1.1f;

        [Header("=====> Hide 애니메이션 <=====")]
        [SerializeField] private bool isTweenHide = false;
        [SerializeField] private float hideScaleUpDuration = 0.1f;
        [SerializeField] private float hideScaleDownDuration = 0.25f;
        [SerializeField] private float hideScaleUp = 1f;

        [Header("=====> 콜백 <=====")]
        public UnityEvent onOK = new();
        public UnityEvent onCancel = new();

        // protected DropAway.GameManager gameManager;
        // protected DropAway.GameInfo gameInfo;

        // void Awake()
        // {
        //     gameManager = FindObjectOfType<DropAway.GameManager>();
        //     Assert.IsNotNull(gameManager, $"PopupBase: Cannot find GameManager in the scene.");

        //     gameInfo = FindObjectOfType<DropAway.GameInfo>();
        //     Assert.IsNotNull(gameInfo, $"PopupBase: Cannot find GameInfo in the scene.");
        // }

        public virtual void RefreshUI() { }

        public virtual bool NeedBG() => true;

        public virtual void Show(PopupUIs popupUIs) 
        {
            this.popupUIs = popupUIs;

            // if(gameManager == null)
            // {
            //     gameManager = FindObjectOfType<GameManager>();
            //     Assert.IsNotNull(gameManager, $"PopupBase: Cannot find GameManager in the scene.");
            // }

            // if(gameInfo == null)
            // {
            //     gameInfo = FindObjectOfType<GameInfo>();
            //     Assert.IsNotNull(gameInfo, $"PopupBase: Cannot find GameInfo in the scene.");
            // }




            popupUIs?.PushPopup(this);

            if(isTweenShow)
            {
                gameObject.SetActive(true);
                TweenWindow(imgBox.gameObject ?? gameObject);
            }
            else
            {
                this.transform.localScale = Vector3.one;
                this.gameObject.SetActive(true);
            }
        }

        public virtual void Hide() {

            if (isTweenHide)
            {
                TweenHide(imgBox.gameObject ?? gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }

            popupUIs?.PopPopup(this);
        }

        public void OnOK() {
            Hide();
            dcUtil.DelayCallbackUnscaledTime(0.3f, ()=>onOK?.Invoke());
        }
        public void OnCancel() {
            Hide();
            dcUtil.DelayCallbackUnscaledTime(0.3f, ()=>onCancel?.Invoke());
        }

        private void TweenWindow(GameObject obj, System.Action callback = null)
        {
            obj.SetActive(true);
            obj.transform.DOKill();
            obj.transform.localScale = new Vector3(0.1f, 0.1f);

            var seq = DOTween.Sequence();
            seq.Append(obj.transform.DOScale(showUpScale, showUpDuration).SetUpdate(true));
            seq.Append(obj.transform.DOScale(1.0f, showDownDuration).SetUpdate(true));
            seq.SetUpdate(true);
            seq.OnComplete(() => callback?.Invoke());
        }

        private void TweenHide(GameObject obj, System.Action callback = null)
        {
            obj.transform.DOKill();
            obj.transform.localScale = Vector3.one;

            var seq = DOTween.Sequence();
            seq.Append(obj.transform.DOScale(hideScaleUp, hideScaleUpDuration).SetUpdate(true));
            seq.Append(obj.transform.DOScale(0f, hideScaleDownDuration).SetUpdate(true));
            seq.SetUpdate(true);
            seq.OnComplete(() => callback?.Invoke());
        }
    }
}