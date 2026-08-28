using System.Collections;
using System.Collections.Generic;
using Shorts.Table;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Shorts {
    public enum AppStartType {
        Timeline,
        HomeFirst,
    }
    public enum StageListType {
        Full,
        Page,
    }
    [CreateAssetMenu(menuName = "FinalFlow/Base/Property/GameList")]
    public class GameList : ScriptableObject
    {
    #region 프로모션
        [Header("프로모션")]
        public List<GameBaseProperty> promotionList;
        public GameBaseProperty promotionPage;
        public GameBaseProperty promotionNoAds;
        public GameBaseProperty promotionPremiumPack;
        public GameBaseProperty promotionAttendance;
        public GameBaseProperty promotionInterstitial;
        public GameBaseProperty promotionRewardAds;
        public GameBaseProperty promotionAddNewGame;
        public GameBaseProperty promotionShop;
        public int intervalInterstitial = 120;

        public AppStartType appStartType = AppStartType.Timeline;
        public bool bPreloadTimelineNextGame = true;

        public StageListType stageListType = StageListType.Full;
        public int stageCountPerPage = 16;
        
    #endregion
    #region 게임 리스트
        [Header("게임리스트")]
        public List<GameBaseProperty> list;
        public GameListBegin beginList;
        public GameListTimeline timelineGame3List;
        public FeaturedGameData featuredGameData;
        public FavoriteGameData favoriteGameData;
        public List<GameType> testList;
        public bool bTestList;
        public bool bTestAllStage;
        public bool bTestButtonOnSetting;
    #endregion

#if UNITY_EDITOR
        public void SortListOrderByType() {
            list.Sort((a,b) => {
                return a.type-b.type;
            });
        }

        public async void FillTestListAsPossible() {
            testList.Clear();
            foreach(var prop in list) {
                if(prop.type == GameType.NA) {
                    dcUtil.Log($"[{prop.type}] - 타입이 입력되지 않았습니다.");
                    continue;
                }
                if(prop.prefabRef == null) {
                    dcUtil.Log($"[{prop.type}] - 프리팹이 연결되지 않았습니다.");
                    continue;
                }
                string path = AssetDatabase.GUIDToAssetPath(prop.prefabRef.AssetGUID);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(asset == null)
                {
                    dcUtil.Log($"[{prop.prefabRef.SubObjectName}] - 어셋 로드를 실패했습니다.");
                    continue;
                }

                var prefab = asset;
                var target = (GameObject) prefab;
                var gameBase = target.GetComponent<GameBase>();
                if(gameBase == null) {
                    dcUtil.Log($"[{prop.type}] - GameBase가 연결되지 않았습니다.");
                    continue;
                }
                if(gameBase.GetType() == typeof(GameBase)) {
                    dcUtil.Log($"[{prop.type}] - GameBase가 상속되지 않았습니다.");
                    continue;
                }
                testList.Add(prop.type);
            }
            dcUtil.Log($"테스트 가능한 게임 - {testList.Count}, 테스트에서 제외된 게임 - {list.Count - testList.Count}");
        }

        public void RemoveAllPlayedList() {
            for(var i = 0; i < list.Count; ++i) {
                PlayerPrefs.DeleteKey($"PlayedGame{i+1}");
            }
        }
#endif
    }
}