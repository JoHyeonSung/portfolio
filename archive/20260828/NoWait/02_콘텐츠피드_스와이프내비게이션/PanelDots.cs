using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using Unity.VisualScripting;
using System;

namespace Shorts {
    public class PanelDots : MonoBehaviour
    {
        public GameObject prefabDot;
        [SerializeField] private List<Dot> list;
        [SerializeField] int page = 0;
        [SerializeField] int pageCount = 0;

        public int Page => page;
        public bool IsMinPage => page == 0;
        public bool IsMaxPage => page == pageCount-1;

        public void Init(int count, Color colorBg, Color colorDot) {
            page = 0;
            pageCount = count;
            list.ForEach(x=>x.gameObject.SetActive(false));
            for(int i = 0; i < count; ++i) {
                Dot dotObj = null;
                if(list.Count > i) {
                    dotObj = list[i];
                    dotObj.gameObject.SetActive(true);
                } else {
                    var obj = Instantiate(prefabDot, transform);
                    dotObj = obj.GetComponent<Dot>();
                    list.Add(dotObj);
                }
                if(dotObj != null) {
                    dotObj.imgBG.color = colorBg;
                    dotObj.imgDot.color = colorDot;
                    dotObj.imgDot.gameObject.SetActive(i == page);
                }
            }
        }

        public void SetPage(int p) {
            p = Math.Clamp(p, 0, pageCount-1);
            if(page == p)
                return;
            page = p;
            for(int i = 0; i < pageCount; ++i) {
                list[i].imgDot.gameObject.SetActive(i==p);
            }
        }
        public void ToRight() {
            SetPage(page+1);
        }
        public void ToLeft() {
            SetPage(page-1);
        }
    }
}
