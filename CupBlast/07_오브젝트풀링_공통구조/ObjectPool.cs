using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using DG.Tweening;

//[System.Serializable]
public class ObjectPool : MonoBehaviour {
	public string poolItemName = string.Empty;
	public GameObject prefab = null;
	public int poolCount = 0;
    GameObject obj = null;

	[SerializeField]
	private List<GameObject> poolList = new List<GameObject>();

	public void Initialize(Transform parent = null) {
		for(int i = 0; i < poolCount; ++i) {
			poolList.Add(CreateItem(parent));
		}

		if(ObjectManager.usePreShow == true) {
			DOTween.Sequence().AppendInterval(0.1f).AppendCallback(()=>{
				for(int i = 0; i < poolList.Count; ++i) {
					poolList[i].SetActive(false);
				}
			});
        } else {
            for(int i = 0; i < poolList.Count; ++i) {
                poolList[i].SetActive(false);
            }
        }

        if(obj == null) {
            obj = CreateItem(parent);
            obj.SetActive(false);
        }
	}

	public void PushToPool(GameObject item, Transform parent = null, bool hide = true) {
		if(poolList.Count >= 500) {
			Destroy(item);
			return;
		}
		if(hide == false) {
			if(parent != null)
				item.transform.SetParent(parent);
			else
				item.transform.SetParent(transform);
		} else {
			if(parent != null)
				item.transform.SetParent(parent, false);
			else
				item.transform.SetParent(transform, false);	
		}
		

        if(obj != null) {
            item.SendMessage("Recycle", obj, SendMessageOptions.DontRequireReceiver);
        }
		if(hide == true)
			item.SetActive(false);

		poolList.Add(item);
	}

	public GameObject PopFromPool(Transform parent = null) {
		if(poolList.Count == 0)
//			return null;
			poolList.Add(CreateItem(parent));

		GameObject item = poolList[0];
		poolList.RemoveAt(0);

		if(parent == null) {
			item.transform.SetParent(null);
			SceneManager.MoveGameObjectToScene(item, SceneManager.GetActiveScene());
		}

		return item;
	}

	private GameObject CreateItem(Transform parent = null) {
		GameObject item = Object.Instantiate(prefab) as GameObject;
		item.name = poolItemName;
        if(parent == null)
            item.transform.SetParent(transform, false);          
        else
		    item.transform.SetParent(parent, false);
		item.transform.localPosition = new Vector3(-1000, 0, 0);

		return item;
	}

	public void HideAll() {
		poolList.Clear();

        for(int i = 0; i < transform.childCount; ++i) {
            var child = transform.GetChild(i);
            if(poolList.IndexOf(child.gameObject) < 0) {
                poolList.Add(child.gameObject);
            }
        }
            
		for(int i = 0; i < poolList.Count; ++i) {
			poolList[i].SetActive(false);
		}
	}

	// public void ClearNullObject() {
	// 	for(int i = 0; i < poolList.Count; ++i) {
	// 		if(poolList[i] == null)
	// 	}
	// }
}
