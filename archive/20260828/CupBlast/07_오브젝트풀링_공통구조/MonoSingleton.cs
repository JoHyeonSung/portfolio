using System.Collections;
using System.Collections.Generic;
using MiniGameUtils;
using UnityEngine;

public abstract class MonoSingleton<T> : HMonoBehaviour where T : MonoBehaviour {

	protected static T _instance = null;
	public static T Instance {
		get {
			if(_instance == null)
				_instance = FindObjectOfType(typeof(T)) as T;
			return _instance;
		}
	}


    protected virtual async void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this as T;

        if(IsDontdestroy())
            DontDestroyOnLoad(gameObject);

        // await Task.Yield();
    }

    protected virtual bool IsDontdestroy() => false;
}
