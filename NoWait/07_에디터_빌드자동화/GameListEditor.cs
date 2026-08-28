using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;


namespace Shorts {
    [CustomEditor(typeof(GameList))]
    public class GameListEditor : Editor
    {
        public override async void OnInspectorGUI()
        {
            // 기본 Inspector 표시
            base.OnInspectorGUI();

            // 버튼 추가
            GameList data = (GameList)target;
            if (GUILayout.Button("리스트 소팅"))
            {
                data.SortListOrderByType();
            }

            if (GUILayout.Button("가능한 게임목록 테스트목록에 채우기"))
            {
                data.FillTestListAsPossible();
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
            }

            if (GUILayout.Button("플레이 게임목록 지우기"))
            {
                data.RemoveAllPlayedList();
            }

            if (GUILayout.Button("테스트 - 타임라인 마지막 스테이지"))
            {
                string result = $"작업이 성공적으로 끝났습니다!\n";

                List<string> changedList = new();
                foreach (var gameBaseProperty in data.list)
                {
                    PlayerPrefs.SetInt($"LastStageId{(int)gameBaseProperty.type}", gameBaseProperty.stageCount);
                }
                AssetDatabase.SaveAssets();

                EditorUtility.DisplayDialog(
                    "완료",                // 타이틀
                    result, // 메시지
                    "확인"                 // 버튼
                );
            }

            if (GUILayout.Button("게임목록 스테이지 카운트 업데이트"))
            {
                List<string> changedList = new();
                foreach (var gameBaseProperty in data.list)
                {
                    if(gameBaseProperty.UpdateStageCount() == true)
                    {
                        changedList.Add(gameBaseProperty.GetGameName());
                        EditorUtility.SetDirty(gameBaseProperty);
                    }
                }
                AssetDatabase.SaveAssets();

                string result = $"작업이 성공적으로 끝났습니다! 업데이트 갯수 = {changedList.Count}\n";
                foreach(var name in changedList)
                    result += $"{name}\n";
                EditorUtility.DisplayDialog(
                    "완료",                // 타이틀
                    result, // 메시지
                    "확인"                 // 버튼
                );
            }

            
        }
    }
}