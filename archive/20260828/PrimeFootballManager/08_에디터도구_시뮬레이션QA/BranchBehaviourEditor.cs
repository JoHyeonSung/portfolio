#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor.Experimental.SceneManagement;
using System;
using System.Linq;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

[CustomEditor(typeof(BranchBehaviour)), CanEditMultipleObjects]
public class BranchBehaviourEditor : Editor
{
    private bool isDragging = false;
    private Vector3 offset;
    private int selectedGizmoIndex = -1;

    // 현재 열려 있는 PrefabStage를 추적
    private PrefabStage currentPrefabStage = null;

    // 프리팹 경로를 동적으로 관리하기 위한 SerializedFields
    [SerializeField]
    private string playerBasePrefabPath = "Assets/3D_Prefabs/Player/Renewal_Player/Renewal_Player_M.prefab";
    [SerializeField]
    private string stadiumPrefabPath = "Assets/3D_Prefabs/Stadium/Stadium_v3.prefab";

    // Editor 환경에서만 사용하는 EditorConditionSuccess 필드 추가
    private bool EditorConditionSuccess = true;

    private void OnEnable()
    {
        PrefabStage.prefabStageOpened += PrefabStage_prefabStageOpened;
        Undo.undoRedoPerformed += Refresh;

        // 초기 PrefabStage 상태 설정
        currentPrefabStage = PrefabStageUtility.GetCurrentPrefabStage();

        EditorConditionSuccess = true;
    }

    private void OnDisable()
    {
        PrefabStage.prefabStageOpened -= PrefabStage_prefabStageOpened;
        Undo.undoRedoPerformed -= Refresh;
    }

    static BranchBehaviourEditor()
    {
        PrefabStage.prefabStageClosing += OnPrefabStageClosing;

        // 에디터가 로드될 때(스크립트가 컴파일된 직후 등) 자동으로 이벤트 등록
        PrefabStage.prefabSaved += OnPrefabSaved;
    }

    private static void OnPrefabSaved(GameObject prefabRoot)
    {
        // 이벤트로 전달된 GameObject는 저장된 Prefab의 루트
        Debug.Log($"[PrefabSaved] '{prefabRoot.name}'이(가) 저장되었습니다.");

        // Prefab 루트 GameObject에서 PrefabStage 정보를 가져오고 싶다면
        PrefabStage stage = PrefabStageUtility.GetPrefabStage(prefabRoot);

        if (stage != null)
        {
            // 저장된 Prefab의 경로나 기타 정보
            string prefabPath = stage.assetPath;
            Debug.Log($"경로: {prefabPath}");

            // 필요한 후처리 로직 수행
            // (검증, 자동 빌드, 리소스 업데이트 등)
        }
        else
        {
            // stage가 null인 경우: 일반 씬 오브젝트이거나(에디터 상황에 따라)
            // Prefab 에디터 스테이지가 이미 닫힌 직후일 수 있음
            Debug.LogWarning("PrefabStage 정보를 가져올 수 없습니다.");
        }
    }

    /// <summary>
    /// OnPrefabStageClosing을 static으로 변경하고, 내부 로직은 static 헬퍼로 분리하였습니다.
    /// </summary>
    private static void OnPrefabStageClosing(PrefabStage stage)
    {
        try
        {
            // 현재 closing되는 PrefabStage의 루트에서 BranchBehaviour를 가져옴
            var branchBehaviour = stage.prefabContentsRoot.GetComponent<BranchBehaviour>();
            if (branchBehaviour != null)
            {
                // 플레이어의 branchPos를 수정 후 저장 처리
                PerformTestStatic(branchBehaviour, stage);
            }
            CheckActionsStatic(branchBehaviour);
        }
        catch (Exception ex)
        {
            Debug.LogError($"PrefabStage 닫기 중 오류 발생: {ex.Message}");
            EditorUtility.ClearProgressBar();
        }
    }

    // 기존 PerformTest를 static으로 분리
    private static void PerformTestStatic(BranchBehaviour branchBehaviour, PrefabStage stage)
    {
        // PrefabStage 내 편집이므로 branchBehaviour 수정 후 변경사항 기록
        ModifyPlayersBranchPosStatic(branchBehaviour);
        // 불필요한 모델 제거
        ClearModel(stage.prefabContentsRoot, stage.assetPath);
    }

    // 기존 CheckActions를 static으로 분리
    private static void CheckActionsStatic(BranchBehaviour branchBehaviour)
    {
        if (branchBehaviour == null) return;
        string logMessage = $"{branchBehaviour.name} Check Action\n";
        var playersList = branchBehaviour.GetComponentsInChildren<Player>();
        foreach (var player in playersList)
        {
            foreach (var action in player.actionList)
            {
                if (action.action == CB2PlayerActionType.stand ||
                    action.action >= CB2PlayerActionType.____TACKLE____)
                    continue;

                if (action.target == null &&
                    (action.action == CB2PlayerActionType.walking ||
                     action.action == CB2PlayerActionType.jogging ||
                     action.action == CB2PlayerActionType.running ||
                     action.action == CB2PlayerActionType.fast_running ||
                     action.action == CB2PlayerActionType.dribble ||
                     action.action == CB2PlayerActionType.dribble_walking ||
                     action.action == CB2PlayerActionType.dribble_jogging ||
                     action.action == CB2PlayerActionType.dribble_running ||
                     action.action == CB2PlayerActionType.dribble_fast_running ||
                     action.action == CB2PlayerActionType.bodycheck_run_L ||
                     action.action == CB2PlayerActionType.bodycheck_run_R))
                {
                    logMessage += $"\nPlayer '{player.name}'의 {action.action}의 Target이 비어있습니다.";
                    continue;
                }

                if (action.target != null)
                {
                    Player targetPlayer = action.target.GetComponent<Player>();
                    if (targetPlayer != null)
                    {
                        logMessage += $"\nPlayer '{player.name}'의 {action.action}이 Player '{targetPlayer.name}'을 target으로 설정하고 있습니다.";
                    }
                }
            }
        }
        if (logMessage != $"{branchBehaviour.name} Check Action\n")
        {
            Debug.Log(logMessage);
        }
        EditorUtility.ClearProgressBar();
    }

    // 기존 ModifyPlayersBranchPos를 static으로 분리 (내부 로직은 동일)
    public static void ModifyPlayersBranchPosStatic(BranchBehaviour branchScript)
    {
        var players = branchScript.GetComponentsInChildren<Player>();
        foreach (var player in players)
        {
            if (player.formationPos == 0)
            {
                string tempName = player.name.Contains("_A") ? player.name.Substring(0, player.name.Length - 2) : player.name;
                switch (tempName)
                {
                    case "ST":
                        player.branchPos = PlayerPositionInBranch.ST;
                        break;
                    case "LW":
                        player.branchPos = PlayerPositionInBranch.LW;
                        break;
                    case "RW":
                        player.branchPos = PlayerPositionInBranch.RW;
                        break;
                    case "RCM":
                        player.branchPos = PlayerPositionInBranch.RCM;
                        break;
                    case "LCM":
                        player.branchPos = PlayerPositionInBranch.LCM;
                        break;
                    case "CDM":
                        player.branchPos = PlayerPositionInBranch.CDM;
                        break;
                    case "RCB":
                        player.branchPos = PlayerPositionInBranch.RCB;
                        break;
                    case "LCB":
                        player.branchPos = PlayerPositionInBranch.LCB;
                        break;
                    case "RB":
                        player.branchPos = PlayerPositionInBranch.RB;
                        break;
                    case "LB":
                        player.branchPos = PlayerPositionInBranch.LB;
                        break;
                    case "GK":
                        player.branchPos = PlayerPositionInBranch.GK;
                        break;
                    default:
                        Debug.LogWarning($"알 수 없는 플레이어 이름: {tempName}");
                        break;
                }
            }
        }


        EditorUtility.SetDirty(branchScript);
        PrefabUtility.RecordPrefabInstancePropertyModifications(branchScript);
    }


    public static void BranchChildrenPosInitialize(BranchBehaviour branchScript)
    {
        branchScript.homeObject.localRotation = Quaternion.identity;
        branchScript.awayObject.localRotation = Quaternion.identity;
        branchScript.Transforms.localRotation = Quaternion.identity;

        EditorUtility.SetDirty(branchScript);
        PrefabUtility.RecordPrefabInstancePropertyModifications(branchScript);
    }

    private void PrefabStage_prefabStageOpened(PrefabStage stage)
    {
        try
        {
            currentPrefabStage = stage;

            //Debug.Log($"PrefabStage 열림: {stage.assetPath}");

            // 프리팹 경로에서 오브젝트 로드
            GameObject playerBasePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(playerBasePrefabPath);
            if (playerBasePrefab == null)
            {
                Debug.LogError($"경로에 오브젝트가 없습니다: {playerBasePrefabPath}");
                return;
            }

            // PrefabStage의 루트 오브젝트에서 Player 컴포넌트 찾기
            var players = stage.prefabContentsRoot.GetComponentsInChildren<Player>();
            foreach (var player in players)
            {
                GameObject instantiatedObject = (GameObject)PrefabUtility.InstantiatePrefab(playerBasePrefab, player.transform);
                if (instantiatedObject != null)
                {
                    instantiatedObject.transform.localPosition = Vector3.zero;
                    instantiatedObject.transform.localRotation = Quaternion.identity;
                    instantiatedObject.transform.localScale = Vector3.one;
                }
                else
                {
                    Debug.LogError("PlayerBase 프리팹 인스턴스화에 실패했습니다.");
                }
            }

            // Stadium 프리팹 로드 및 인스턴스화
            GameObject stadiumPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(stadiumPrefabPath);
            if (stadiumPrefab == null)
            {
                Debug.LogError($"경로에 오브젝트가 없습니다: {stadiumPrefabPath}");
                return;
            }

            GameObject stadium = (GameObject)PrefabUtility.InstantiatePrefab(stadiumPrefab, stage.prefabContentsRoot.transform);
            if (stadium != null)
            {
                stadium.transform.localPosition = Vector3.zero;
                stadium.transform.localRotation = Quaternion.Euler(0, -90, 0);
                stadium.transform.localScale = Vector3.one;
            }
            else
            {
                Debug.LogError("Stadium 프리팹 인스턴스화에 실패했습니다.");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"PrefabStage 열기 중 오류 발생: {ex.Message}");
        }
    }


    //private void OnPrefabStageClosing(PrefabStage stage)
    //{
    //    try
    //    {
    //        // 현재 닫히는 PrefabStage가 추적 중인 PrefabStage인지 확인
    //        if (currentPrefabStage == null || currentPrefabStage != stage)
    //            return;

    //        var branchBehaviour = stage.prefabContentsRoot.GetComponent<BranchBehaviour>();
    //        if (branchBehaviour != null)
    //        {
    //            // 저장 시 PerformTest()를 먼저 호출하여 branchPos를 설정합니다.
    //            PerformTest();

    //            // 그 후 ClearModel()을 호출하여 불필요한 모델들을 제거합니다.
    //            ClearModel(stage.prefabContentsRoot, stage.assetPath);
    //        }

    //        // 필요에 따라 액션 체크도 진행
    //        CheckActions();

    //        currentPrefabStage = null;
    //    }
    //    catch (Exception ex)
    //    {
    //        Debug.LogError($"PrefabStage 닫기 중 오류 발생: {ex.Message}");
    //        EditorUtility.ClearProgressBar();
    //    }
    //}


    [SearchableEnum]
    private CB2PlayerActionType actionToFind = CB2PlayerActionType.stand;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Action Debugger", EditorStyles.boldLabel);

        // Enum 선택 필드
        actionToFind = (CB2PlayerActionType)EditorGUILayout.EnumPopup("Action to Find", actionToFind);

        BranchBehaviour myScript = (BranchBehaviour)target;
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Fill Failed Action"))
        {
            FillFailedAction();
        }
        if (GUILayout.Button("Fill Action For TargetPlayers"))
        {
            FillActionForTargetPlayers();
        }
        GUILayout.EndHorizontal();
        if (GUILayout.Button("Set Player BranchPos"))
        {
            PerformTest();
        }
        if (GUILayout.Button("Run SetActionList"))
        {
            RunSetActionList(myScript);
        }
        if (GUILayout.Button("ClearModel"))
        {
            ClearModelForSelectedTargets();
        }
        if (GUILayout.Button("Check Actions"))
        {
            CheckActions();
        }
        if (GUILayout.Button("Branch Rot Initialize"))
        {
            BranchChildrenPosInitialize(myScript);
        }
        if (GUILayout.Button("Set Last Position"))
        {
            SetLastPosition(myScript);
        }
        if (GUILayout.Button("Reset Branch"))
        {
            ResetBranch(myScript);
        }
        // 디버그 버튼
        if (GUILayout.Button("Find and Log Actions"))
        {
            PerformActionDebug();
        }
        if (GUILayout.Button("Get Default Ball Position Force"))
        {
            myScript.GetDefaultBallPosition(true);
        }
        if (GUILayout.Button("Get Default Ball Position"))
        {
            GetDefaultBallPosition();
        }

        //GUILayout.BeginHorizontal();

        //if (GUILayout.Button("Push Failed"))
        //{
        //    PushFailedActions(myScript);
        //}

        //if (GUILayout.Button("Push Success"))
        //{
        //    PushSuccessActions(myScript);
        //}

        //GUILayout.EndHorizontal();
        //GUILayout.BeginHorizontal();

        //if (GUILayout.Button("Pull Failed"))
        //{
        //    PullFailedActions(myScript);
        //}

        //if (GUILayout.Button("Pull Success"))
        //{
        //    PullSuccessActions(myScript);
        //}

        //GUILayout.EndHorizontal();
    }

    private void GetDefaultBallPosition()
    {
        int totalTargets = targets.Length;
        for (int i = 0; i < totalTargets; i++)
        {
            EditorUtility.DisplayProgressBar("Get Default Ball Position", $"Processing {i + 1} of {totalTargets}", (float)i / totalTargets);
            var targetObject = targets[i];
            var branchBehaviour = targetObject as BranchBehaviour;
            branchBehaviour.GetDefaultBallPosition();
            EditorUtility.SetDirty(branchBehaviour);
            PrefabUtility.RecordPrefabInstancePropertyModifications(branchBehaviour);
        }
        EditorUtility.ClearProgressBar();
    }

    private void FillActionForTargetPlayers()
    {

        //foreach (var targetObject in targets)
        //{
        //    var branchBehaviour = targetObject as BranchBehaviour;
        //    if (branchBehaviour == null) continue;

        //    var offensePlayer = branchBehaviour.conditionTargetPlayer;
        //    var defensePlayer = branchBehaviour.conditionDeffensePlayer;

        //    if (offensePlayer != null)
        //    {
        //        offensePlayer.actionList.Clear();
        //        offensePlayer.failedActionList.Clear();
        //        foreach (var action in branchBehaviour.targetPlayerSuccessActions)
        //        {
        //            offensePlayer.actionList.Add(action.DeepCopy());
        //        }
        //        foreach (var action in branchBehaviour.targetPlayerFailedActions)
        //        {
        //            offensePlayer.failedActionList.Add(action.DeepCopy());
        //        }
        //        offensePlayer.SetActionList();
        //        EditorUtility.SetDirty(offensePlayer);
        //        PrefabUtility.RecordPrefabInstancePropertyModifications(offensePlayer);
        //    }

        //    if (defensePlayer != null)
        //    {
        //        defensePlayer.actionList.Clear();
        //        defensePlayer.failedActionList.Clear();
        //        foreach (var action in branchBehaviour.deffensePlayerSuccessActions)
        //        {
        //            defensePlayer.actionList.Add(action.DeepCopy());
        //        }
        //        foreach (var action in branchBehaviour.deffensePlayerFailedActions)
        //        {
        //            defensePlayer.failedActionList.Add(action.DeepCopy());
        //        }
        //        defensePlayer.SetActionList();
        //        EditorUtility.SetDirty(defensePlayer);
        //        PrefabUtility.RecordPrefabInstancePropertyModifications(defensePlayer);
        //    }

        //    EditorUtility.SetDirty(branchBehaviour);
        //    PrefabUtility.RecordPrefabInstancePropertyModifications(branchBehaviour);
        //}
    }


    private void FillFailedAction()
    {
        foreach (var targetObject in targets)
        {
            string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(targetObject);
            if (!string.IsNullOrEmpty(prefabPath))
            {
                // 프리팹 에셋의 내용을 로드합니다.
                GameObject prefabContents = PrefabUtility.LoadPrefabContents(prefabPath);
                BranchBehaviour prefabScript = prefabContents.GetComponent<BranchBehaviour>();
                if (prefabScript != null)
                {
                    var players = prefabScript.GetComponentsInChildren<Player>();
                    foreach (var player in players)
                    {
                        if (player.failedActionList.Count == 0)
                        {
                            if (player.actionList.Count == 0)
                            {
                                continue;
                            }

                            foreach (var action in player.actionList)
                            {
                                player.failedActionList.Add(action.DeepCopy());
                            }
                            player.SetActionList();
                            // 변경된 Player 오브젝트를 Dirty 체크
                            EditorUtility.SetDirty(player);

                            Debug.Log($"{player.name} 의 Failed Action이 채워졌습니다.");
                        }
                    }
                    // 프리팹 스크립트 자체도 Dirty 체크
                    EditorUtility.SetDirty(prefabScript);
                    // 변경사항을 프리팹 에셋에 저장합니다.
                    PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
                }
                // 사용이 끝난 프리팹 내용을 언로드합니다.
                PrefabUtility.UnloadPrefabContents(prefabContents);
            }
            else
            {
                // 프리팹 에셋과 연결되지 않은 경우엔(씬 오브젝트 등) 일반 수정 처리
                BranchBehaviour branchBehaviour = targetObject as BranchBehaviour;
                if (branchBehaviour != null)
                {
                    var players = branchBehaviour.GetComponentsInChildren<Player>();
                    foreach (var player in players)
                    {
                        if (player.failedActionList.Count == 0)
                        {
                            if (player.actionList.Count == 0)
                            {
                                continue;
                            }

                            foreach (var action in player.actionList)
                            {
                                player.failedActionList.Add(action.DeepCopy());
                            }
                            player.SetActionList();

                            // 변경된 Player 오브젝트를 Dirty 체크
                            EditorUtility.SetDirty(player);

                            Debug.Log($"{player.name} 의 Failed Action이 채워졌습니다.");

                        }
                    }
                    // 브랜치 스크립트도 Dirty 체크
                    EditorUtility.SetDirty(branchBehaviour);
                }
                else
                {
                    Debug.LogWarning("BranchBehaviour 컴포넌트를 찾을 수 없습니다.");
                }
            }
        }
    }

    private void PerformActionDebug()
    {
        foreach (var targetObject in targets)
        {
            var branchBehaviour = targetObject as BranchBehaviour;
            if (branchBehaviour == null) continue;

            // 자식 Player 컴포넌트 찾기
            var players = branchBehaviour.GetComponentsInChildren<Player>();
            foreach (var player in players)
            {
                // actionList에서 일치하는 액션 찾기
                var matchingActions = player.actionList
                    .Where(action => action.action == actionToFind)
                    .ToList();

                // failedActionList에서 일치하는 액션 찾기
                var matchingFailedActions = player.failedActionList
                    .Where(action => action.action == actionToFind)
                    .ToList();

                if (matchingActions.Any() || matchingFailedActions.Any())
                {
                    string logMessage = $"Player: {player.name} has actions matching {actionToFind}.";

                    if (matchingActions.Any())
                    {
                        logMessage += $"\n - actionList count: {matchingActions.Count}";
                    }

                    if (matchingFailedActions.Any())
                    {
                        logMessage += $"\n - failedActionList count: {matchingFailedActions.Count}";
                    }

                    Debug.Log(logMessage, branchBehaviour);
                }
            }
        }
    }
    private void PerformTest()
    {
        foreach (var targetObject in targets)
        {
            var branchBehaviour = targetObject as BranchBehaviour;
            if (branchBehaviour == null) continue;

            // 현재 PrefabStage가 열려 있는지 확인합니다.
            PrefabStage prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null)
            {
                // PrefabStage가 열려 있을 경우, 기존 방식대로 수정 후 Dirty 체크 및 변경 기록
                ModifyPlayersBranchPos(branchBehaviour);
                EditorUtility.SetDirty(branchBehaviour);
                PrefabUtility.RecordPrefabInstancePropertyModifications(branchBehaviour);
            }
            else
            {
                // PrefabStage가 열려 있지 않으면, 실제 프리팹 에셋을 불러와서 수정한 후 저장합니다.
                string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(branchBehaviour.gameObject);
                if (!string.IsNullOrEmpty(prefabPath))
                {
                    // 프리팹 에셋의 내용을 로드합니다.
                    GameObject prefabContents = PrefabUtility.LoadPrefabContents(prefabPath);
                    BranchBehaviour prefabScript = prefabContents.GetComponent<BranchBehaviour>();
                    if (prefabScript != null)
                    {
                        ModifyPlayersBranchPos(prefabScript);
                        EditorUtility.SetDirty(prefabScript);
                        // 변경사항을 프리팹 에셋에 저장합니다.
                        PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
                    }
                    // 사용이 끝난 프리팹 내용을 언로드합니다.
                    PrefabUtility.UnloadPrefabContents(prefabContents);
                }
                else
                {
                    // 프리팹 에셋과 연결되지 않은 경우엔(씬 오브젝트 등) 일반 수정 처리
                    ModifyPlayersBranchPos(branchBehaviour);
                    EditorUtility.SetDirty(branchBehaviour);
                }
            }
        }

        // 모든 변경사항이 완료된 후 에디터를 갱신합니다.
        AssetDatabase.Refresh();
    }


    /// <summary>
    /// 하위의 모든 Player 컴포넌트에서 formationPos가 0인 경우,
    /// 이름을 기반으로 branchPos를 설정하는 로직을 수행합니다.
    /// </summary>
    private void ModifyPlayersBranchPos(BranchBehaviour branchScript)
    {
        var players = branchScript.GetComponentsInChildren<Player>();
        foreach (var player in players)
        {
            if (player.formationPos == 0)
            {
                string tempName = player.name.Contains("_A") ? player.name.Substring(0, player.name.Length - 2) : player.name;
                switch (tempName)
                {
                    case "ST":
                        player.branchPos = PlayerPositionInBranch.ST;
                        break;
                    case "LW":
                        player.branchPos = PlayerPositionInBranch.LW;
                        break;
                    case "RW":
                        player.branchPos = PlayerPositionInBranch.RW;
                        break;
                    case "RCM":
                        player.branchPos = PlayerPositionInBranch.RCM;
                        break;
                    case "LCM":
                        player.branchPos = PlayerPositionInBranch.LCM;
                        break;
                    case "CDM":
                        player.branchPos = PlayerPositionInBranch.CDM;
                        break;
                    case "RCB":
                        player.branchPos = PlayerPositionInBranch.RCB;
                        break;
                    case "LCB":
                        player.branchPos = PlayerPositionInBranch.LCB;
                        break;
                    case "RB":
                        player.branchPos = PlayerPositionInBranch.RB;
                        break;
                    case "LB":
                        player.branchPos = PlayerPositionInBranch.LB;
                        break;
                    case "GK":
                        player.branchPos = PlayerPositionInBranch.GK;
                        break;
                    default:
                        Debug.LogWarning($"알 수 없는 플레이어 이름: {tempName}");
                        break;
                }
            }
        }
    }



    private void RunSetActionList(BranchBehaviour myScript)
    {
        myScript.SetActionList();
        var players = myScript.GetComponentsInChildren<Player>();
        foreach (var player in players)
        {
            EditorUtility.SetDirty(player.transform);
            Undo.RecordObject(player.transform, "Set Last Pos");
        }

        Undo.FlushUndoRecordObjects();
    }

    private void ClearModelForSelectedTargets()
    {
        int totalTargets = targets.Length;
        for (int i = 0; i < totalTargets; i++)
        {
            var t = targets[i];

            // Progress Bar 업데이트
            EditorUtility.DisplayProgressBar("Clearing Models", $"Processing {i + 1} of {totalTargets}", (float)i / totalTargets);

            // 프리팹 경로를 가져옴
            string prefabPath = AssetDatabase.GetAssetPath(t);
            if (string.IsNullOrEmpty(prefabPath)) continue;

            // 원본 프리팹을 GameObject로 로드
            GameObject prefabContents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (prefabContents == null) continue;

            // BranchBehaviour 컴포넌트 가져오기
            BranchBehaviour tempScript = prefabContents.GetComponent<BranchBehaviour>();
            if (tempScript == null)
            {
                PrefabUtility.UnloadPrefabContents(prefabContents);
                continue;
            }

            var players = tempScript.GetComponentsInChildren<Player>();
            foreach (var player in players)
            {
                var anim = player.GetComponentInChildren<Animator>();
                if (anim != null)
                {
                    DestroyImmediate(anim.gameObject, true);
                    EditorUtility.SetDirty(player.transform);
                }
            }

            for (int j = 0; j < tempScript.transform.childCount; j++)
            {
                var child = tempScript.transform.GetChild(j);
                if (child.name == "Stadium_v3")
                {
                    DestroyImmediate(child.gameObject, true);
                    EditorUtility.SetDirty(tempScript.transform);
                    j--; // 삭제된 자식으로 인해 인덱스 재조정
                }
            }

            // 2. prefabContents의 자식 중 "Stadium_v3" 오브젝트 삭제
            for (int j = 0; j < prefabContents.transform.childCount; j++)
            {
                var child = prefabContents.transform.GetChild(j);
                if (child.name == "field_seat_02")
                {
                    DestroyImmediate(child.gameObject, true);
                    j--; // 삭제된 자식으로 인해 인덱스 재조정
                }
            }

            // 프리팹을 저장하고 언로드
            PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
            PrefabUtility.UnloadPrefabContents(prefabContents);
        }

        // Progress Bar 닫기
        EditorUtility.ClearProgressBar();
    }

    private void CheckActions()
    {
        int totalTargets = targets.Length;
        for (int i = 0; i < totalTargets; i++)
        {
            var t = targets[i] as BranchBehaviour;

            // Progress Bar 업데이트
            EditorUtility.DisplayProgressBar("Check Actions", $"Processing {i + 1} of {totalTargets}", (float)i / totalTargets);

            if (t == null) continue;

            string test = "";
            test += $"{t.name} Check Action\n";


            var playersList = t.GetComponentsInChildren<Player>();
            foreach (var player in playersList)
            {
                foreach (var action in player.actionList)
                {
                    if (action.action == CB2PlayerActionType.stand
                    || action.action >= CB2PlayerActionType.____TACKLE____) continue;

                    if (action.target == null && (
                        action.action == CB2PlayerActionType.walking ||
                        action.action == CB2PlayerActionType.jogging ||
                        action.action == CB2PlayerActionType.running ||
                        action.action == CB2PlayerActionType.dribble ||
                        action.action == CB2PlayerActionType.dribble_walking ||
                        action.action == CB2PlayerActionType.dribble_jogging ||
                        action.action == CB2PlayerActionType.dribble_running ||
                        action.action == CB2PlayerActionType.bodycheck_run_L ||
                        action.action == CB2PlayerActionType.bodycheck_run_R
                        ))
                    {
                        test += $"\nPlayer '{player.name}'의 {action.action}의 Target이 비어있습니다.";
                        continue;
                    }

                    if ((action.target != null))
                    {
                        Player targetPlayer = action.target.GetComponent<Player>();
                        if (targetPlayer != null)
                        {
                            test += $"\nPlayer '{player.name}'의 {action.action}이 Player '{targetPlayer.name}'을 target으로 설정하고 있습니다.";
                        }
                    }

                }
            }

            if (test != $"{t.name} Check Action\n")
            {
                Debug.Log(test);
            }
        }

        // Progress Bar 닫기
        EditorUtility.ClearProgressBar();
    }

    private void SetLastPosition(BranchBehaviour myScript)
    {
        myScript.SetLastPosition();
        var players = myScript.GetComponentsInChildren<Player>();
        foreach (var player in players)
        {
            EditorUtility.SetDirty(player.transform);
            Undo.RecordObject(player.transform, "Set Last Pos");
        }

        Undo.FlushUndoRecordObjects();
    }

    private void ResetBranch(BranchBehaviour myScript)
    {
        myScript.ResetPlayers();
        myScript.SetLastPosition();
        var players = myScript.GetComponentsInChildren<Player>();
        foreach (var player in players)
        {
            EditorUtility.SetDirty(player);
        }

        EditorUtility.SetDirty(myScript.Transforms);
    }

    private void CopySuccessActionToFailed(BranchBehaviour myScript)
    {
        var players = myScript.GetComponentsInChildren<Player>();
        foreach (var player in players)
        {
            player.failedActionList.Clear();
            foreach (var action in player.actionList)
            {
                player.failedActionList.Add(action.DeepCopy());
            }
        }
    }

    //private void PushFailedActions(BranchBehaviour myScript)
    //{
    //    if (myScript.conditionTargetPlayer != null)
    //    {
    //        myScript.conditionTargetPlayer.actionList.Clear();

    //        foreach (var action in myScript.targetPlayerFailedActions)
    //        {
    //            myScript.conditionTargetPlayer.actionList.Add(action.DeepCopy());
    //        }

    //        myScript.conditionTargetPlayer.SetActionList();
    //        EditorUtility.SetDirty(myScript.conditionTargetPlayer);
    //    }
    //    if (myScript.conditionDeffensePlayer != null)
    //    {
    //        myScript.conditionDeffensePlayer.actionList.Clear();

    //        foreach (var action in myScript.deffensePlayerFailedActions)
    //        {
    //            myScript.conditionDeffensePlayer.actionList.Add(action.DeepCopy());
    //        }

    //        myScript.conditionDeffensePlayer.SetActionList();
    //        EditorUtility.SetDirty(myScript.conditionDeffensePlayer);
    //    }
    //}

    //private void PushSuccessActions(BranchBehaviour myScript)
    //{
    //    if (myScript.conditionTargetPlayer != null)
    //    {
    //        myScript.conditionTargetPlayer.actionList.Clear();

    //        foreach (var action in myScript.targetPlayerSuccessActions)
    //        {
    //            myScript.conditionTargetPlayer.actionList.Add(action.DeepCopy());
    //        }

    //        myScript.conditionTargetPlayer.SetActionList();
    //        EditorUtility.SetDirty(myScript.conditionTargetPlayer);
    //    }
    //    if (myScript.conditionDeffensePlayer != null)
    //    {
    //        myScript.conditionDeffensePlayer.actionList.Clear();

    //        foreach (var action in myScript.deffensePlayerSuccessActions)
    //        {
    //            myScript.conditionDeffensePlayer.actionList.Add(action.DeepCopy());
    //        }

    //        myScript.conditionDeffensePlayer.SetActionList();
    //        EditorUtility.SetDirty(myScript.conditionDeffensePlayer);
    //    }
    //}

    //private void PullFailedActions(BranchBehaviour myScript)
    //{
    //    if (myScript.conditionTargetPlayer != null)
    //    {
    //        myScript.conditionTargetPlayer.SetActionList();
    //        myScript.targetPlayerFailedActions.Clear();
    //        foreach (var action in myScript.conditionTargetPlayer.actionList)
    //        {
    //            myScript.targetPlayerFailedActions.Add(action.DeepCopy());
    //        }

    //        EditorUtility.SetDirty(myScript);
    //    }
    //    if (myScript.conditionDeffensePlayer != null)
    //    {
    //        myScript.conditionDeffensePlayer.SetActionList();
    //        myScript.deffensePlayerFailedActions.Clear();

    //        foreach (var action in myScript.conditionDeffensePlayer.actionList)
    //        {
    //            myScript.deffensePlayerFailedActions.Add(action.DeepCopy());
    //        }

    //        EditorUtility.SetDirty(myScript);
    //    }
    //}

    //private void PullSuccessActions(BranchBehaviour myScript)
    //{
    //    if (myScript.conditionTargetPlayer != null)
    //    {
    //        myScript.conditionTargetPlayer.SetActionList();
    //        myScript.targetPlayerSuccessActions.Clear();
    //        foreach (var action in myScript.conditionTargetPlayer.actionList)
    //        {
    //            myScript.targetPlayerSuccessActions.Add(action.DeepCopy());
    //        }

    //        EditorUtility.SetDirty(myScript);
    //    }
    //    if (myScript.conditionDeffensePlayer != null)
    //    {
    //        myScript.conditionDeffensePlayer.SetActionList();
    //        myScript.deffensePlayerSuccessActions.Clear();

    //        foreach (var action in myScript.conditionDeffensePlayer.actionList)
    //        {
    //            myScript.deffensePlayerSuccessActions.Add(action.DeepCopy());
    //        }

    //        EditorUtility.SetDirty(myScript);
    //    }
    //}

    /// <summary>
    /// ClearModel 메서드를 수정하여 SaveAsPrefabAsset을 사용하도록 변경했습니다.
    /// </summary>
    public static void ClearModel(GameObject prefabContents, string prefabPath)
    {
        bool anyChanged = false;

        // 1. 모든 Player의 Animator 제거
        var players = prefabContents.GetComponentsInChildren<Player>();
        foreach (var player in players)
        {
            var animators = player.GetComponentsInChildren<Animator>();
            foreach (var a in animators)
            {
                if (a != null)
                {
                    DestroyImmediate(a.gameObject, true);
                    anyChanged = true;
                }
            }
        }

        // 2. prefabContents의 자식 중 "Stadium_v3" 오브젝트 삭제
        for (int i = 0; i < prefabContents.transform.childCount; i++)
        {
            var child = prefabContents.transform.GetChild(i);
            if (child.name == "Stadium_v3")
            {
                DestroyImmediate(child.gameObject, true);
                anyChanged = true;
                i--; // 삭제된 자식으로 인해 인덱스 재조정
            }
        }

        // 2. prefabContents의 자식 중 "Stadium_v3" 오브젝트 삭제
        for (int i = 0; i < prefabContents.transform.childCount; i++)
        {
            var child = prefabContents.transform.GetChild(i);
            if (child.name == "field_seat_02")
            {
                DestroyImmediate(child.gameObject, true);
                anyChanged = true;
                i--; // 삭제된 자식으로 인해 인덱스 재조정
            }
        }
        //Stadium_BranchEditVersion
        for (int i = 0; i < prefabContents.transform.childCount; i++)
        {
            var child = prefabContents.transform.GetChild(i);
            if (child.name == "Stadium_BranchEditVersion")
            {
                DestroyImmediate(child.gameObject, true);
                anyChanged = true;
                i--; // 삭제된 자식으로 인해 인덱스 재조정
            }
        }
        if (anyChanged)
        {
            // 변경사항이 있을 경우 전체 prefabContents에 대해 Dirty 체크
            EditorUtility.SetDirty(prefabContents);

            // Prefab Stage에서 작업 중인지 확인
            if (PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                // Prefab Stage 편집 중이라면, SaveAsPrefabAsset 대신 변경 기록만 남김
                PrefabUtility.RecordPrefabInstancePropertyModifications(prefabContents);
                Debug.Log("Prefab Stage 내에서 변경사항 기록 완료 (자동 저장 처리됨).");
            }
            else if (!string.IsNullOrEmpty(prefabPath))
            {
                // 일반 프리팹 에셋인 경우 변경사항을 저장
                bool saveSuccess = PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
                if (saveSuccess)
                {
                    Debug.Log($"Prefab saved successfully: {prefabPath}");
                }
                else
                {
                    Debug.LogError($"Prefab을 저장할 수 없습니다: {prefabPath}");
                }
                // 에디터가 최신 변경사항을 반영하도록 갱신
                AssetDatabase.Refresh();
            }
            else
            {
                Debug.LogError("Prefab 경로가 유효하지 않습니다.");
            }
        }
    }


    public void OnSceneGUI()
    {
        if (PrefabStageUtility.GetCurrentPrefabStage() == null)
        {
            return;
        }

        BranchBehaviour myScript = (BranchBehaviour)target;
        for (int i = 0; i < myScript.Transforms.childCount; i++)
        {
            Transform pos = myScript.Transforms.GetChild(i).transform;
            Vector3 gizmoPosition = pos.position;
            float gizmoRadius = 1.0f;

            // 선택 상태에 따라 색상 변경
            Handles.color = (selectedGizmoIndex == i) ? Color.yellow : Color.green;
            Handles.SphereHandleCap(0, gizmoPosition, Quaternion.identity, gizmoRadius, EventType.Repaint);

            Event e = Event.current;
            float distanceToHandle = HandleUtility.DistanceToCircle(gizmoPosition, gizmoRadius);

            if (e.type == EventType.MouseDown && e.button == 0 && !isDragging)
            {
                if (distanceToHandle < gizmoRadius) // 클릭 거리 판정
                {
                    isDragging = true;
                    selectedGizmoIndex = i;

                    // 드래그 시작 시 전체 상태를 Undo에 등록
                    Undo.RegisterCompleteObjectUndo(pos, "Move Gizmo");

                    // 마우스 위치와 현재 오브젝트 위치 간 오프셋 저장
                    Plane plane = new Plane(Vector3.up, gizmoPosition);
                    Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
                    if (plane.Raycast(ray, out float enter))
                    {
                        offset = gizmoPosition - ray.GetPoint(enter);
                    }

                    e.Use();
                }
            }

            if (isDragging && selectedGizmoIndex == i)
            {
                Plane plane = new Plane(Vector3.up, gizmoPosition);
                Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);

                if (plane.Raycast(ray, out float enter))
                {
                    Vector3 newPosition = ray.GetPoint(enter) + offset;
                    pos.position = newPosition;

                    // 드래그 중에 프리팹 인스턴스 변경 사항 기록
                    PrefabUtility.RecordPrefabInstancePropertyModifications(pos);
                }
            }

            if (e.type == EventType.MouseUp && e.button == 0 && isDragging && selectedGizmoIndex == i)
            {
                isDragging = false;
                selectedGizmoIndex = -1;

                // 드래그 종료 후 프리팹 인스턴스 변경 사항 기록
                PrefabUtility.RecordPrefabInstancePropertyModifications(pos);

                Refresh(); // 드래그 종료 후 상태를 갱신합니다.
                e.Use();
            }
        }

        // SceneView에 버튼 추가
        Handles.BeginGUI();
        GUILayout.BeginArea(new Rect(44, 2, 150, 200));
        if (GUILayout.Button(EditorConditionSuccess ? "Condition: True" : "Condition: False"))
        {
            EditorConditionSuccess = !EditorConditionSuccess;
            SetPlayerCondition();
        }
        // CopySuccessActionToFailed 버튼 추가
        if (GUILayout.Button("Copy Success Actions"))
        {
            CopySuccessActionToFailed(myScript);
        }

        GUILayout.EndArea();
        Handles.EndGUI();
    }

    public void SetPlayerCondition()
    {
        BranchBehaviour myScript = (BranchBehaviour)target;
        if (myScript == null) { return; }
        var players = myScript.GetComponentsInChildren<Player>();
        foreach (var player in players)
        {
            player.EditorConditionSuccess = EditorConditionSuccess;
        }
    }

    public void Refresh()
    {
        BranchBehaviour myScript = (BranchBehaviour)target;

        if (myScript == null) { return; }
        var players = myScript.GetComponentsInChildren<Player>();
        foreach (var player in players)
        {
            player.SetActionList();
        }
    }
}
#endif
