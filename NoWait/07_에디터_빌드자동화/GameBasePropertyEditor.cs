using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;


namespace Shorts {
    [CustomEditor(typeof(GameBaseProperty)), CanEditMultipleObjects]
    public class GameBasePropertyEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            // 기본 Inspector 표시
            base.OnInspectorGUI();

            // 버튼 추가
            GameBaseProperty data = (GameBaseProperty)target;
            if (GUILayout.Button("스테이지 카운트 업데이트"))
            {
                if(data.UpdateStageCount() == true)
                {
                    EditorUtility.SetDirty(data);
                    AssetDatabase.SaveAssets();
                }

                EditorUtility.DisplayDialog(
                    "완료",                // 타이틀
                    "작업이 성공적으로 끝났습니다!", // 메시지
                    "확인"                 // 버튼
                );

            }

        }
    }
}