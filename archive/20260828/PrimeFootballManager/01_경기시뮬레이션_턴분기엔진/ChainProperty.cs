using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Playables;

[Serializable]
public class SkillChainPreset
{
    public BranchBehaviour targetBranch;
    public Vector3 cameraOffset;
    public float cameraPadding;
    public float presetDelay;
    public CB2PlayerActionType skillActionType;
}


[CreateAssetMenu(menuName = "Chain/ChainProperty")]
public class ChainProperty : ScriptableObject
{
    public static ChainProperty Load() => Resources.Load<ChainProperty>("ChainProperty");

    public BranchBehaviour EntryBranch;
    public List<BranchBehaviour> KickOffBranches;

    public List<CelebrationBranch> Celebrations;

    public PlayableDirector EntryTimeline;

    public List<Turn> turns = new List<Turn>();
    public List<TurnData> turnDatas = new List<TurnData>();
    public SkillChainPreset defaultPreset;
    public List<SkillChainPreset> SkillChains = new List<SkillChainPreset>();
    public List<BranchBehaviour> FormationPreset = new List<BranchBehaviour>();
    public Vector3 FormationPresetCameraOffset = Vector3.zero;
    public float FormationPresetDuration = 2f;

    [ContextMenu(nameof(Save))]
    public void Save()
    {
#if UNITY_EDITOR
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
#endif
    }

    public void CopyTurnToData()
    {
#if UNITY_EDITOR
        turnDatas.Clear();
        foreach (var turn in turns)
        {
            TurnData turnData = new TurnData();
            turnData.turnID = turn.turnID;
            // Convert BranchBehaviour arrays to AssetReference arrays
            turnData.branchReferences = turn.branches
                .Select(b =>
                {
                    string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(b));
                    if (string.IsNullOrEmpty(guid))
                    {
                        Debug.LogError($"Branch {b.name} has no valid path");
                        return null;
                    }
                    Debug.Log($"Branch {b.name} has valid path: {guid}");
                    return new AssetReference(guid);
                })
                .ToArray();
            turnData.shootingBranchReferences = turn.ShootingBranches
                .Select(b =>
                {
                    string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(b));
                    if (string.IsNullOrEmpty(guid))
                    {
                        Debug.LogError($"Branch {b.name} has no valid path");
                        return null;
                    }
                    Debug.Log($"Branch {b.name} has valid path: {guid}");
                    return new AssetReference(guid);
                })
                .ToArray();

            turnData.dribble80BranchReferences = turn.Dribble80Branches
                .Select(b =>
                {
                    string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(b));
                    if (string.IsNullOrEmpty(guid))
                    {
                        Debug.LogError($"Branch {b.name} has no valid path");
                        return null;
                    }
                    Debug.Log($"Branch {b.name} has valid path: {guid}");
                    return new AssetReference(guid);
                })
                .ToArray();

            turnData.dribble90BranchReferences = turn.Dribble90Branches
                .Select(b =>
                {
                    string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(b));
                    if (string.IsNullOrEmpty(guid))
                    {
                        Debug.LogError($"Branch {b.name} has no valid path");
                        return null;
                    }
                    Debug.Log($"Branch {b.name} has valid path: {guid}");
                    return new AssetReference(guid);
                })
                .ToArray();

            turnDatas.Add(turnData);
        }
#endif
    }

    public bool IsContainSkillChain(BranchBehaviour branch)
    {
        foreach (var skillChain in SkillChains)
        {
            if (skillChain.targetBranch == branch)
            {
                return true;
            }
        }

        return false;
    }

    public SkillChainPreset GetSkillPreset(BranchBehaviour branch)
    {
        foreach (var skillChain in SkillChains)
        {
            if (skillChain.targetBranch == branch)
            {
                return skillChain;
            }
        }

        return null;
    }

    public BranchBehaviour GetFormationPreset(FormationType type)
    {
        return GetFormationPreset((int)type);
    }

    public BranchBehaviour GetFormationPreset(int type)
    {
        return FormationPreset[type - 1];
    }

#if UNITY_EDITOR
    public void LoadTurns()
    {
        //turns.Clear();
        //SkillChains.Clear();

        //// 1. ChainData의 Load를 실행하여 데이터 로드
        //ChainData.Load();

        //// 2. ChainData의 CHAIN_PATH 경로에 있는 프리팹들을 가져와 Turn에 추가
        //foreach (var chain in ChainData.list)
        //{
        //    // CHAIN_PATH에서 폴더 경로를 가져온다.
        //    string folderPath = chain.CHAIN_PATH;

        //    // 해당 경로에서 프리팹 파일을 로드 (Resources 폴더를 사용하는 경우)
        //    //BranchBehaviour[] branchPrefabs = Resources.LoadAll<BranchBehaviour>(folderPath);

        //    var prefabs = AssetDatabase.LoadAllAssetsAtPath(folderPath);

        //    List<BranchBehaviour> branches = new();
        //    //for (int i = 0; i < prefabs.Length; i++)
        //    //{
        //    //    BranchBehaviour branch = prefabs[i] as BranchBehaviour;
        //    //    if (branch != null)
        //    //    {
        //    //        branches.Add(branch);
        //    //    }
        //    //}



        //    string[] prefabPaths = System.IO.Directory.GetFiles(folderPath, "*.prefab", System.IO.SearchOption.AllDirectories);

        //    foreach (string prefabPath in prefabPaths)
        //    {
        //        // 프리팹 로드
        //        BranchBehaviour branchPrefab = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(prefabPath);

        //        if (branchPrefab != null)
        //        {
        //            // Turn 객체의 BranchBehaviours 리스트에 각 프리팹을 추가
        //            branches.Add(branchPrefab);
        //        }
        //        else
        //        {
        //            Debug.LogWarning($"Prefab at {prefabPath} could not be loaded.");
        //        }
        //    }

        //    // Turn 객체 생성
        //    Turn newTurn = new Turn();
        //    newTurn.turnID = chain.ID;
        //    newTurn.branches = branches.ToArray();

        //    if (chain.CHAIN_TYPE == (int)CHAINTYPE.Skill)
        //    {
        //        SkillChainPreset preset = new SkillChainPreset();
        //        preset.targetBranch = branches[0];
        //        if (branches.Count == 1)
        //        {
        //            preset.skillActionType = CB2PlayerActionType.____SHOOT____;
        //        }
        //        else
        //        {
        //            preset.skillActionType = CB2PlayerActionType.____PASS____;
        //        }

        //        SkillChains.Add(preset);
        //    }

        //    // 생성된 Turn을 turns 리스트에 추가
        //    turns.Add(newTurn);
        //}

        //// 모든 Turn 데이터가 로드 완료
        //Debug.Log("Turns Loaded Successfully");
    }

    [ContextMenu(nameof(GetFirstBranchPosition))]
    public void GetFirstBranchPosition()
    {
        foreach (var turnData in turnDatas)
        {
            if (turnData.branchReferences != null)
            {
                foreach (var branchRef in turnData.branchReferences)
                {
                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;

                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);

                    if (branch == null) continue;

                    if (branch.Transforms.name == "Positions")
                        continue;
                    Debug.Log(branch.name + " : " + branch.Transforms.name);
                }
            }
        }
    }

    public void SetBranchPlayerPos()
    {
        foreach (var turnData in turnDatas)
        {
            if (turnData.branchReferences != null)
            {
                foreach (var branchRef in turnData.branchReferences)
                {
                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;

                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);

                    if (branch == null) continue;

                    var players = branch.GetComponentsInChildren<Player>();

                    foreach (var player in players)
                    {
                        if (player.formationPos == 0)
                        {
                            string tempName = player.name.Contains("_A") ? player.name.Substring(0, player.name.Length - 2) : player.name;

                            for (int i = 1; i <= 17; i++)
                            {
                                if (tempName == ((PlayerPositionsInServer)i).ToString())
                                {
                                    player.formationPos = (PlayerPositionsInServer)i;
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    public void CheckActions()
    {
        int totalLength = 0;
        foreach (var turnData in turnDatas)
        {
            totalLength += turnData.branchReferences?.Length ?? 0;
        }
        int index = 0;
        foreach (var turnData in turnDatas)
        {
            if (turnData.branchReferences != null)
            {
                foreach (var branchRef in turnData.branchReferences)
                {
                    EditorUtility.DisplayProgressBar("Check Actions", $"Processing {index + 1} of {totalLength}", (float)index / totalLength);

                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;

                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour t = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);

                    if (t == null) continue;

                    string test = "";
                    test += $"{t.name} Check Action\n";

                    foreach (var action in t.conditionTargetPlayer.actionList)
                    {
                        if (action == null || action.target == null) continue;

                        if (action.action == CB2PlayerActionType.stand
                            || action.action >= CB2PlayerActionType.____TACKLE____) continue;

                        // action.target이 Player 클래스를 가지고 있는지 확인
                        Player targetPlayer = action.target.GetComponent<Player>();
                        if (targetPlayer != null)
                        {
                            test += $"\n'targetPlayerSuccessActions'의 {action.action}이 Player '{targetPlayer.name}'을 target으로 설정하고 있습니다.";
                        }
                    }

                    foreach (var action in t.conditionTargetPlayer.failedActionList)
                    {
                        if (action == null || action.target == null) continue;

                        if (action.action == CB2PlayerActionType.stand
                            || action.action >= CB2PlayerActionType.____TACKLE____) continue;

                        // action.target이 Player 클래스를 가지고 있는지 확인
                        Player targetPlayer = action.target.GetComponent<Player>();
                        if (targetPlayer != null)
                        {
                            test += $"\n'targetPlayerFailedActions'의 {action.action}이 Player '{targetPlayer.name}'을 target으로 설정하고 있습니다.";
                        }
                    }

                    foreach (var action in t.conditionDeffensePlayer.actionList)
                    {
                        if (action == null || action.target == null) continue;

                        if (action.action == CB2PlayerActionType.stand
                            || action.action >= CB2PlayerActionType.____TACKLE____) continue;

                        // action.target이 Player 클래스를 가지고 있는지 확인
                        Player targetPlayer = action.target.GetComponent<Player>();
                        if (targetPlayer != null)
                        {
                            test += $"\n'deffensePlayerSuccessActions'의 {action.action}이 Player '{targetPlayer.name}'을 target으로 설정하고 있습니다.";
                        }
                    }

                    foreach (var action in t.conditionDeffensePlayer.failedActionList)
                    {
                        if (action == null || action.target == null) continue;

                        if (action.action == CB2PlayerActionType.stand
                            || action.action >= CB2PlayerActionType.____TACKLE____) continue;

                        // action.target이 Player 클래스를 가지고 있는지 확인
                        Player targetPlayer = action.target.GetComponent<Player>();
                        if (targetPlayer != null)
                        {
                            test += $"\n'deffensePlayerFailedActions'의 {action.action}이 Player '{targetPlayer.name}'을 target으로 설정하고 있습니다.";
                        }
                    }

                    var players = t.GetComponentsInChildren<Player>();
                    foreach (var player in players)
                    {
                        foreach (var action in player.actionList)
                        {
                            if (action == null || action.target == null) continue;

                            if (action.action == CB2PlayerActionType.stand
                            || action.action >= CB2PlayerActionType.____TACKLE____) continue;

                            // action.target이 Player 클래스를 가지고 있는지 확인
                            Player targetPlayer = action.target.GetComponent<Player>();
                            if (targetPlayer != null)
                            {
                                test += $"\nPlayer '{player.name}'의 {action.action}이 Player '{targetPlayer.name}'을 target으로 설정하고 있습니다.";
                            }
                        }
                    }
                    if (test != $"{t.name} Check Action\n")
                    {
                        Debug.Log(test);
                    }
                    index++;
                }
            }
        }
        // Progress Bar 닫기
        EditorUtility.ClearProgressBar();
    }

    public void ModifyPatterns()
    {
        int totalLength = 0;
        foreach (var turnData in turnDatas)
        {
            totalLength += turnData.branchReferences?.Length ?? 0;
            totalLength += turnData.shootingBranchReferences?.Length ?? 0;
            totalLength += turnData.dribble80BranchReferences?.Length ?? 0;
            totalLength += turnData.dribble90BranchReferences?.Length ?? 0;
        }

        int index = 0;

        foreach (var turnData in turnDatas)
        {
            // 일반 브랜치 처리
            if (turnData.branchReferences != null)
            {
                foreach (var branchRef in turnData.branchReferences)
                {
                    EditorUtility.DisplayProgressBar("Modify Patterns", $"Processing {index + 1} of {totalLength}", (float)index / totalLength);
                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;

                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);

                    if (branch == null) continue;

                    BranchBehaviourEditor.ModifyPlayersBranchPosStatic(branch);
                    BranchBehaviourEditor.BranchChildrenPosInitialize(branch);
                    branch.SetActionList();
                    PrefabUtility.SaveAsPrefabAsset(branch.gameObject, path);
                    index++;
                }
            }

            // 슈팅 브랜치 처리
            if (turnData.shootingBranchReferences != null)
            {
                foreach (var branchRef in turnData.shootingBranchReferences)
                {
                    EditorUtility.DisplayProgressBar("Modify Patterns", $"Processing {index + 1} of {totalLength}", (float)index / totalLength);
                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;

                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);

                    if (branch == null) continue;

                    BranchBehaviourEditor.ModifyPlayersBranchPosStatic(branch);
                    BranchBehaviourEditor.BranchChildrenPosInitialize(branch);
                    branch.SetActionList();
                    PrefabUtility.SaveAsPrefabAsset(branch.gameObject, path);
                    index++;
                }
            }

            // 드리블 80 브랜치 처리
            if (turnData.dribble80BranchReferences != null)
            {
                foreach (var branchRef in turnData.dribble80BranchReferences)
                {
                    EditorUtility.DisplayProgressBar("Modify Patterns", $"Processing {index + 1} of {totalLength}", (float)index / totalLength);
                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;

                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);

                    if (branch == null) continue;

                    BranchBehaviourEditor.ModifyPlayersBranchPosStatic(branch);
                    BranchBehaviourEditor.BranchChildrenPosInitialize(branch);
                    branch.SetActionList();
                    PrefabUtility.SaveAsPrefabAsset(branch.gameObject, path);
                    index++;
                }
            }

            // 드리블 90 브랜치 처리
            if (turnData.dribble90BranchReferences != null)
            {
                foreach (var branchRef in turnData.dribble90BranchReferences)
                {
                    EditorUtility.DisplayProgressBar("Modify Patterns", $"Processing {index + 1} of {totalLength}", (float)index / totalLength);
                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;

                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);

                    if (branch == null) continue;

                    BranchBehaviourEditor.ModifyPlayersBranchPosStatic(branch);
                    BranchBehaviourEditor.BranchChildrenPosInitialize(branch);
                    branch.SetActionList();
                    PrefabUtility.SaveAsPrefabAsset(branch.gameObject, path);
                    index++;
                }
            }
        }
        AssetDatabase.Refresh();

        EditorUtility.ClearProgressBar();

    }

    public void CheckUIFloating()
    {
        foreach (var turnData in turnDatas)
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

                    if (branch == null) continue;
                    if (branch.IsUIFloatingIsWrong())
                    {
                        Debug.LogError($"Turn {turnData.turnID} 의 {branch.name} 의 UI Floating 이 잘못되었습니다.");
                    }
                }
            }

            // 슈팅 브랜치 처리
            if (turnData.shootingBranchReferences != null)
            {
                foreach (var branchRef in turnData.shootingBranchReferences)
                {
                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;

                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);

                    if (branch == null) continue;
                    if (branch.IsUIFloatingIsWrong())
                    {
                        Debug.LogError($"Turn {turnData.turnID} 의 {branch.name} 의 UI Floating 이 잘못되었습니다.");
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

                    if (branch == null) continue;
                    if (branch.IsUIFloatingIsWrong())
                    {
                        Debug.LogError($"Turn {turnData.turnID} 의 {branch.name} 의 UI Floating 이 잘못되었습니다.");
                    }
                }
            }

            // 드리블 90 브랜치 처리
            if (turnData.dribble90BranchReferences != null)
            {
                foreach (var branchRef in turnData.dribble90BranchReferences)
                {
                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;

                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);

                    if (branch == null) continue;
                    if (branch.IsUIFloatingIsWrong())
                    {
                        Debug.LogError($"Turn {turnData.turnID} 의 {branch.name} 의 UI Floating 이 잘못되었습니다.");
                    }
                }
            }
        }
    }

    public void ClearModels()
    {
        int totalLength = 0;
        foreach (var turnData in turnDatas)
        {
            totalLength += turnData.branchReferences?.Length ?? 0;
            totalLength += turnData.shootingBranchReferences?.Length ?? 0;
            totalLength += turnData.dribble80BranchReferences?.Length ?? 0;
            totalLength += turnData.dribble90BranchReferences?.Length ?? 0;
        }
        int index = 0;

        foreach (var turnData in turnDatas)
        {
            // 일반 브랜치 처리
            if (turnData.branchReferences != null)
            {
                foreach (var branchRef in turnData.branchReferences)
                {
                    EditorUtility.DisplayProgressBar("Clear Models", $"Processing {index + 1} of {totalLength}", (float)index / totalLength);

                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;

                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);

                    if (branch == null) continue;

                    BranchBehaviourEditor.ClearModel(branch.gameObject, path);

                    index++;
                }
            }

            // 슈팅 브랜치 처리
            if (turnData.shootingBranchReferences != null)
            {
                foreach (var branchRef in turnData.shootingBranchReferences)
                {
                    EditorUtility.DisplayProgressBar("Clear Models", $"Processing {index + 1} of {totalLength}", (float)index / totalLength);

                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;

                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);

                    if (branch == null) continue;

                    BranchBehaviourEditor.ClearModel(branch.gameObject, path);

                    index++;
                }
            }

            // 드리블 80 브랜치 처리
            if (turnData.dribble80BranchReferences != null)
            {
                foreach (var branchRef in turnData.dribble80BranchReferences)
                {
                    EditorUtility.DisplayProgressBar("Clear Models", $"Processing {index + 1} of {totalLength}", (float)index / totalLength);

                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;

                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);

                    if (branch == null) continue;

                    BranchBehaviourEditor.ClearModel(branch.gameObject, path);

                    index++;
                }
            }

            // 드리블 90 브랜치 처리
            if (turnData.dribble90BranchReferences != null)
            {
                foreach (var branchRef in turnData.dribble90BranchReferences)
                {
                    EditorUtility.DisplayProgressBar("Clear Models", $"Processing {index + 1} of {totalLength}", (float)index / totalLength);

                    if (branchRef == null || !branchRef.RuntimeKeyIsValid()) continue;

                    string guid = branchRef.AssetGUID;
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    BranchBehaviour branch = AssetDatabase.LoadAssetAtPath<BranchBehaviour>(path);

                    if (branch == null) continue;

                    BranchBehaviourEditor.ClearModel(branch.gameObject, path);

                    index++;
                }
            }
        }
        EditorUtility.ClearProgressBar();

    }

    public void CheckTurnIsValid()
    {
        if (turnDatas.Count == 0)
        {
            Debug.LogError("TurnDatas is empty");
            return;
        }

        foreach (ChainData chain in ChainData.list)
        {
            if (turnDatas.Count(x => x.turnID == chain.ID) == 0)
            {
                Debug.LogError($"Turn {chain.ID} is not exist");
            }

            var turnData = turnDatas.FirstOrDefault(x => x.turnID == chain.ID);
            if (turnData != null && (turnData.branchReferences?.Length ?? 0) != chain.CHAIN_NUM)
            {
                Debug.LogError($"Turn {chain.ID} 의 체인 갯수가 맞지 않습니다.");
            }
        }

        foreach (var turnData in turnDatas)
        {
            if (turnData.turnID == 0)
            {
                Debug.LogError($"Turn {turnData.turnID} 의 ID 가 0입니다.");
            }
            if ((turnData.branchReferences?.Length ?? 0) == 0)
            {
                Debug.LogError($"Turn {turnData.turnID} 의 Branch 가 없습니다.");
            }

            // DribbleBranch 체크는 기존 Turn 구조에서 사용되던 것으로 보이므로 주석 처리
            // if (turnData.DribbleBranch != -1 && turnData.DribbleBranch != 0)
            // {
            //     if ((turnData.dribble80BranchReferences?.Length ?? 0) == 0 && (turnData.dribble90BranchReferences?.Length ?? 0) == 0)
            //     {
            //         Debug.LogError($"Turn {turnData.turnID} 의 Dribble Branch 가 없습니다.");
            //     }
            // }

            if (turnData.branchReferences != null)
            {
                for (int i = 0; i < turnData.branchReferences.Length; i++)
                {
                    if (turnData.branchReferences[i] == null || !turnData.branchReferences[i].RuntimeKeyIsValid())
                    {
                        Debug.LogError($"Turn {turnData.turnID} 의 {i + 1}번째 Branch 가 없습니다.");
                    }
                }
            }
        }

    }

    [ContextMenu("Migrate TurnData to Addresses")]
    public async void MigrateTurnDataToAddresses()
    {
        Debug.Log("Starting TurnData migration to string addresses...");

        int migratedCount = 0;

        for (int i = 0; i < turnDatas.Count; i++)
        {
            var turnData = turnDatas[i];

            // AssetReference가 있고 string 주소가 없는 경우만 변환
            if (NeedsMigration(turnData))
            {
                Debug.Log($"Migrating TurnData {turnData.turnID}...");
                turnData.ConvertAssetReferencesToAddresses();
                migratedCount++;
            }
        }

        Debug.Log($"Migration completed. {migratedCount} TurnData entries migrated.");

        // 변경사항 저장
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.AssetDatabase.SaveAssets();
#endif
    }

    [ContextMenu("Reset TurnData Addresses")]
    public void ResetTurnDataAddress()
    {
        foreach (var turnData in turnDatas)
        {
            turnData.ConvertAssetReferencesToAddresses();
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.AssetDatabase.SaveAssets();
#endif  
    }

    private bool NeedsMigration(TurnData turnData)
    {
        // string 주소가 없거나 비어있고, AssetReference가 있는 경우 마이그레이션 필요
        bool hasStringAddresses = turnData.branchAddresses != null && turnData.branchAddresses.Length > 0;
        bool hasAssetReferences = turnData.branchReferences != null && turnData.branchReferences.Length > 0;

        return !hasStringAddresses && hasAssetReferences;
    }

    [ContextMenu("Validate Migration")]
    public void ValidateMigration()
    {
        int stringBased = 0;
        int assetRefBased = 0;
        int needsMigration = 0;

        foreach (var turnData in turnDatas)
        {
            bool hasStringAddresses = turnData.branchAddresses != null && turnData.branchAddresses.Length > 0;
            bool hasAssetReferences = turnData.branchReferences != null && turnData.branchReferences.Length > 0;

            if (hasStringAddresses)
                stringBased++;
            if (hasAssetReferences && !hasStringAddresses)
                assetRefBased++;
            if (NeedsMigration(turnData))
                needsMigration++;
        }

        Debug.Log($"Migration Status:");
        Debug.Log($"- String-based TurnData: {stringBased}");
        Debug.Log($"- AssetReference-based TurnData: {assetRefBased}");
        Debug.Log($"- TurnData needing migration: {needsMigration}");
    }
#endif

}

