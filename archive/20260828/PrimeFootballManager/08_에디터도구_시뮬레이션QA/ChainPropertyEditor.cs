#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ChainProperty))]
public class ChainPropertyEditor : Editor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        ChainProperty chainProperty = (ChainProperty)target;
        if (GUILayout.Button("Copy Turn to Data"))
        {
            chainProperty.CopyTurnToData();
        }

        if (GUILayout.Button("Get First Branch Position"))
        {
            chainProperty.GetFirstBranchPosition();
        }

        if (GUILayout.Button("Set Branch Player Pos"))
        {
            chainProperty.SetBranchPlayerPos();
        }
        if (GUILayout.Button("Check Actions"))
        {
            chainProperty.CheckActions();
        }
        if (GUILayout.Button("Clear Models"))
        {
            chainProperty.ClearModels();
        }
        if (GUILayout.Button("Check Turn is Valid"))
        {
            chainProperty.CheckTurnIsValid();
        }
        if(GUILayout.Button("Modify Branches"))
        {
            chainProperty.ModifyPatterns();
            chainProperty.ClearModels();
        }
        if (GUILayout.Button("Check UIFloating"))
        {
            chainProperty.CheckUIFloating();
        }


        if (GUILayout.Button("Select Using Turn"))
        {
            SelectUsingTurn(chainProperty);
        }
    }

    private void SelectUsingTurn(ChainProperty chainProperty)
    {
        var selectedObjects = new List<Object>();

        foreach (var turnData in chainProperty.turnDatas)
        {
            // 일반 브랜치 처리
            if (turnData.branchReferences != null)
            {
                foreach (var branchRef in turnData.branchReferences)
                {
                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;
                    
                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);
                    
                    if (branch != null)
                    {
                        selectedObjects.Add(branch.gameObject);
                    }
                }
            }
            
            // 슈팅 브랜치 처리
            if (turnData.shootingBranchReferences != null)
            {
                foreach(var branchRef in turnData.shootingBranchReferences)
                {
                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;
                    
                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);
                    
                    if (branch != null)
                    {
                        selectedObjects.Add(branch.gameObject);
                    }
                }
            }
            
            // 드리블 90 브랜치 처리
            if (turnData.dribble90BranchReferences != null)
            {
                foreach(var branchRef in turnData.dribble90BranchReferences)
                {
                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;
                    
                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);
                    
                    if (branch != null)
                    {
                        selectedObjects.Add(branch.gameObject);
                    }
                }
            }
            
            // 드리블 80 브랜치 처리
            if (turnData.dribble80BranchReferences != null)
            {
                foreach (var branchRef in turnData.dribble80BranchReferences)
                {
                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;
                    
                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);
                    
                    if (branch != null)
                    {
                        selectedObjects.Add(branch.gameObject);
                    }
                }
            }
        }

        foreach (var skillChain in chainProperty.SkillChains)
        {
            if (skillChain.targetBranch != null)
            {
                selectedObjects.Add(skillChain.targetBranch.gameObject);
            }
        }

        Selection.objects = selectedObjects.ToArray();
    }
}
#endif