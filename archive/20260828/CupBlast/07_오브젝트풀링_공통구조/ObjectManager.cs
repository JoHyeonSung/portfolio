using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BF;
//using RotaryHeart.Lib.SerializableDictionary;

public class ObjectManager : MonoSingleton<ObjectManager> {

    //[System.Serializable]
    //public class PrefabInfo {
    //    public string name;
    //    public GameObject obj;
    //    public int count = 10;
    //}

    //[System.Serializable]
    //public class PrefabDictionary : SerializableDictionaryBase<string, PrefabInfo> {
    //}

    //[SerializeField, ID("name")]
    //public PrefabDictionary prefabInfos;

    //public List<PrefabInfo> prefabInfos;
	
	public int preCount = 0;
	public ObjectPoolTargets objectPoolTargets;
    // public GameObject[] prefabList;
    //public Directory[] prefabList;

    // public Object[] objectList;

	[SerializeField] private bool bUseDontDestroy = true;

	public static bool usePreShow = false;

	Dictionary<string, ObjectPool> poolList = new Dictionary<string, ObjectPool>();

	public class PoolInfo {
		public string name {get; set;}
		public int count {get; set;}
	};

	static private Dictionary<string, GameObject> prefabDict = 
		new Dictionary<string, GameObject>();

	void Awake() {
		if(bUseDontDestroy == true) {
			if(_instance != null) {
				// Destroy(gameObject);
				return;
			}

			_instance = this;

			transform.SetParent(null);

			DontDestroyOnLoad(gameObject);

        	Init();
		}
	}

	void InitPrefabs() {
		if(objectPoolTargets == null) {
			// GameInfo.Property.
			Debug.LogError("ObjectManager - objectPoolTargets is null");
			return;
		}
        for(int i = 0; i < objectPoolTargets.prefabList.Length; ++i) {
            prefabDict[objectPoolTargets.prefabList[i].name] = objectPoolTargets.prefabList[i];
        }
	}

    void InitObject() {
        //for(int i = 0; i < objectList.Length; ++i) {
        //    Resources.
        //    objectList[i]
        //}
    }

	public void Init() {
		Clear();

		InitPrefabs();

        List<PoolInfo> poolNames = new List<PoolInfo>();

        foreach(var value in prefabDict) {
            poolNames.Add(new PoolInfo(){name=value.Key, count = preCount});
        }

		foreach(var info in poolNames) {
			GameObject pool = new GameObject();
			pool.transform.SetParent(transform);
			pool.transform.localPosition = new Vector3(-1000, 0, 0);
//			pool.transform.position = new Vector3(-1000, 0, 0);
			pool.AddComponent<ObjectPool>();
			pool.name = info.name;
			pool.GetComponent<ObjectPool>().poolCount = info.count;
			poolList.Add(info.name, pool.GetComponent<ObjectPool>());
		}

	

		foreach(KeyValuePair<string, ObjectPool> p in poolList) {
			var pool = p.Value;
//			pool.poolCount = p.Value.poolCount;
			pool.prefab = GetPrefab(p.Key);
			pool.poolItemName = p.Key;
			pool.Initialize(pool.transform);
		}

		usePreShow = false;
	}

	public void Clear() {
		foreach(var entry in poolList) {
			Destroy(entry.Value.gameObject);
		}
		poolList.Clear();
		prefabDict.Clear();
//		transform.DetachChildren();
//		while(transform.childCount > 0) {
//			Destroy(transform.GetChild(0).gameObject);
//		}
	}

    public void OnLoadScene() {
        //StopAllCoroutines();
        HideAll();
    }


	GameObject GetPrefab(string name) {
		return prefabDict[name];
	}

	public GameObject GetObject(string name) {

//		Debug.Log(string.Format("GetObject {0}", name));
		if(poolList.ContainsKey(name) == true) {
            var obj = poolList[name].PopFromPool();
            //obj.SetActive(true);
            return obj;
		} else {
			return null;
		}
	}

	public T GetObject<T>(string name) where T : class  {
		var obj = GetObject(name);
		if(obj != null) {
			return obj.GetComponent<T>();
		}
		return null;
	}

	public void PushObject(string name, GameObject obj, bool hide = true) {
		if(poolList.ContainsKey(name) == true) {
			poolList[name].PushToPool(obj, null, hide);
		} else {
			Destroy(obj);
		}
	}

    public void PushObject(string name, GameObject obj, float delayTime) {
        dcUtil.DelayCallback(delayTime, ()=>{
            PushObject(name, obj);
        });
        //StartCoroutine(Push(name, obj, delayTime));
    }

    IEnumerator Push(string name, GameObject obj, float delayTime) {
        yield return new WaitForSeconds(delayTime);
        PushObject(name, obj);
    }

	public void HideAll() {
		foreach(var entry in poolList) {
			entry.Value.HideAll();
		}
	}

    public void HideAll(string name) {
        if(poolList.ContainsKey(name) == true) {
            poolList[name].HideAll();
        } 
    }

	
	public GameObject ActivateObject(string name, Vector3 pos, float duration, Transform parent = null, float delay = 0f) {
		var fx = GetObject(name);
		if(fx != null) {
			DG.Tweening.TweenCallback func = ()=>{
				fx.SetActive(true);
				if(parent != null) {
					fx.transform.SetParent(parent);
				}
				fx.transform.position = pos;
				if(duration > 0f)
					PushObject(fx.name, fx, duration);
			};
			
			if(delay > 0)
				dcUtil.DelayCallback(delay, func);
			else
				func();
		}
		return fx;
	}

	public GameObject ActivateObjectLocalPos(string name, Vector3 pos, float duration, Transform parent = null, float delay = 0f) {
		var fx = GetObject(name);
		if(fx != null) {
			DG.Tweening.TweenCallback func = ()=>{
				fx.SetActive(true);
				if(parent != null) {
					fx.transform.SetParent(parent);
				}
				fx.transform.localPosition = pos;
				if(duration > 0f)
					PushObject(fx.name, fx, duration);
			};
			
			if(delay > 0)
				dcUtil.DelayCallback(delay, func);
			else
				func();
		}
		return fx;
	}

	public GameObject ActivateObject(string name, Vector3 pos, Quaternion rot, float duration, Transform parent = null, float delay = 0f) {
		var obj = ActivateObject(name, pos, duration, parent, delay);
		if(obj != null) {
			obj.transform.rotation = rot;
		}
		return obj;
	}

	public GameObject ActivateObject(string name, Vector3 pos, float scale, float duration, Transform parent = null, float delay = 0f) {
		var obj = ActivateObject(name, pos, duration, parent, delay);
		if(obj != null) {
			obj.transform.localScale = new Vector3(scale, scale, scale);
		}
		return obj;
	}
}
