using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BlockParticleManager))]
public class BlockParticleManagerEditor : Editor
{
    private List<HpBlockTemplate> _templatesToAdd = new();

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("HpTemplate 자동 등록", EditorStyles.boldLabel);

        // 리스트 UI
        for (int i = 0; i < _templatesToAdd.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            _templatesToAdd[i] = (HpBlockTemplate)EditorGUILayout.ObjectField(
                $"Template [{i}]", _templatesToAdd[i], typeof(HpBlockTemplate), false);
            if (GUILayout.Button("-", GUILayout.Width(24)))
            {
                _templatesToAdd.RemoveAt(i);
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndHorizontal();
        }

        if (GUILayout.Button("+ Template 슬롯 추가"))
            _templatesToAdd.Add(null);

        EditorGUILayout.Space(4);

        // 드래그 앤 드롭 영역
        var dropRect = GUILayoutUtility.GetRect(0, 40, GUILayout.ExpandWidth(true));
        GUI.Box(dropRect, "HpBlockTemplate 에셋을 여기에 드래그 앤 드롭");
        HandleDragAndDrop(dropRect);

        EditorGUILayout.Space(4);

        bool hasAny = _templatesToAdd.Exists(t => t != null);
        using (new EditorGUI.DisabledScope(!hasAny))
        {
            if (GUILayout.Button("Entries에 일괄 추가"))
                AddAllTemplates();
        }
    }

    private void HandleDragAndDrop(Rect dropRect)
    {
        var evt = Event.current;
        if (!dropRect.Contains(evt.mousePosition)) return;

        if (evt.type == EventType.DragUpdated)
        {
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            evt.Use();
        }
        else if (evt.type == EventType.DragPerform)
        {
            DragAndDrop.AcceptDrag();
            foreach (var obj in DragAndDrop.objectReferences)
            {
                if (obj is HpBlockTemplate tpl && !_templatesToAdd.Contains(tpl))
                    _templatesToAdd.Add(tpl);
            }
            evt.Use();
        }
    }

    private void AddAllTemplates()
    {
        var entriesProp = serializedObject.FindProperty("_entries");

        // 기존에 등록된 HpTemplate 참조 수집
        var existing = new HashSet<Object>();
        for (int i = 0; i < entriesProp.arraySize; i++)
        {
            var elem      = entriesProp.GetArrayElementAtIndex(i);
            var typeProp  = elem.FindPropertyRelative("Type");
            var hpTplProp = elem.FindPropertyRelative("HpTemplate");

            if (typeProp.enumValueIndex == (int)CellType.HpCell && hpTplProp.objectReferenceValue != null)
                existing.Add(hpTplProp.objectReferenceValue);
        }

        int addedCount = 0;
        int skippedCount = 0;

        serializedObject.Update();

        foreach (var template in _templatesToAdd)
        {
            if (template == null) continue;

            if (existing.Contains(template))
            {
                Debug.Log($"[BlockParticleManager] '{template.TemplateId}' 은(는) 이미 등록되어 있습니다. 건너뜁니다.");
                skippedCount++;
                continue;
            }

            int newIndex = entriesProp.arraySize;
            entriesProp.InsertArrayElementAtIndex(newIndex);

            var newElem = entriesProp.GetArrayElementAtIndex(newIndex);
            newElem.FindPropertyRelative("Type").enumValueIndex              = (int)CellType.HpCell;
            newElem.FindPropertyRelative("HpTemplate").objectReferenceValue  = template;
            newElem.FindPropertyRelative("Prefab").objectReferenceValue      = template.ViewPrefab;
            newElem.FindPropertyRelative("InitialCapacity").intValue         = 0;
            newElem.FindPropertyRelative("ApplyBlockColor").boolValue        = false;

            existing.Add(template); // 같은 배치 내 중복 방지
            addedCount++;
        }

        serializedObject.ApplyModifiedProperties();
        EditorUtility.SetDirty(target);

        Debug.Log($"[BlockParticleManager] {addedCount}개 추가, {skippedCount}개 스킵.");
        _templatesToAdd.Clear();
    }
}
