using System;
using System.Collections;
using System.Collections.Generic;

using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;

namespace Shorts
{
    public class LoadingScene : MonoBehaviour
    {
        #region 필드
        [SerializeField] private UILoading uiLoading;
        public Animator animator;
        private AsyncOperation asyncLoad;
        #endregion // 필드

        #region 프로퍼티
        #endregion // 프로퍼티

        private async void Start()
        {
            await InitWithIntro();
        }

        async Task InitWithIntro()
        {
            // List<Func<Task>> tasks = new();
            // tasks.Add(LoadMainScene);

            // await uiLoading.ShowIntro();
            // await uiLoading.ShowLoading(tasks, true);

            await LoadMainScene();
        }

        private async Task LoadMainScene()
        {
            // animator.enabled = true;
            asyncLoad = SceneManager.LoadSceneAsync("Main", LoadSceneMode.Additive);
            asyncLoad.allowSceneActivation = false;

            while (asyncLoad.progress < 0.9f)
            {
                await Task.Delay(10);
            }
            //Debug.Log(animator.GetCurrentAnimatorStateInfo(0).IsName("Intro"));

            while(animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
            {
                await Task.Delay(10);
            }

            asyncLoad.allowSceneActivation = true;

            while (!asyncLoad.isDone)
            {
                await Task.Delay(10);
            }
        }
    }

}