using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class LeagueChallengeWindow : EditorWindow
{
    public enum ELeagueChallengeWindowType
    {
        Single, // 단일
        Multi, // 멀티
    }

    #region 변수
    private ELeagueChallengeWindowType windowType = ELeagueChallengeWindowType.Single;

    // 단일 모드용
    private int stageId;
    private BF.Data.LeagueOpponentInfo info;

    // 멀티 모드용
    private int startStageId = 1;
    private int endStageId = 10;
    private List<BF.Data.LeagueOpponentInfo> infoList = new List<BF.Data.LeagueOpponentInfo>();
    private List<int> stageIdList = new List<int>();

    // UI 관련 변수
    private Vector2 scrollPosition;
    private GUIStyle headerStyle;
    private GUIStyle infoBoxStyle;
    private GUIStyle labelStyle;
    private GUIStyle valueStyle;
    private GUIStyle tabStyle;
    private GUIStyle activeTabStyle;
    private bool stylesInitialized = false;
    #endregion // 변수

    #region 함수
    [MenuItem("FinalFlow/LeagueChallenge Opp OVR Check")]
    public static void ShowWindow()
    {
        LeagueChallengeWindow window = GetWindow<LeagueChallengeWindow>("League Challenge Info");
        window.minSize = new Vector2(450, 400);
        window.maxSize = new Vector2(800, 800);
    }

    private void InitializeStyles()
    {
        if (stylesInitialized) return;

        // 헤더 스타일
        headerStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 16,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };

        // 정보 박스 스타일
        infoBoxStyle = new GUIStyle(GUI.skin.box)
        {
            padding = new RectOffset(15, 15, 10, 10),
            margin = new RectOffset(5, 5, 5, 5)
        };

        // 라벨 스타일
        labelStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 12,
            normal = { textColor = new Color(0.8f, 0.8f, 0.8f) }
        };

        // 값 스타일
        valueStyle = new GUIStyle(EditorStyles.label)
        {
            fontSize = 12,
            normal = { textColor = Color.white }
        };

        // 탭 스타일
        tabStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fixedHeight = 30
        };

        // 활성 탭 스타일
        activeTabStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fixedHeight = 30,
            normal = { background = Texture2D.whiteTexture, textColor = Color.black }
        };

        stylesInitialized = true;
    }

    private void OnGUI()
    {
        InitializeStyles();

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        // 전체 컨테이너
        EditorGUILayout.BeginVertical(GUI.skin.box);

        // 헤더
        DrawHeader();

        GUILayout.Space(10);

        // 탭 섹션
        DrawTabSection();

        GUILayout.Space(10);

        // 입력 섹션
        DrawInputSection();

        GUILayout.Space(15);

        // 정보 표시 섹션
        DrawResultSection();

        EditorGUILayout.EndVertical();
        EditorGUILayout.EndScrollView();
    }

    private void DrawHeader()
    {
        // 헤더 배경
        Rect headerRect = GUILayoutUtility.GetRect(0, 40, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(headerRect, new Color(0.2f, 0.4f, 0.6f, 0.8f));

        GUILayout.Space(-40);
        GUILayout.Label("League Challenge Opponent Info", headerStyle, GUILayout.Height(40));
    }

    private void DrawTabSection()
    {
        EditorGUILayout.BeginVertical(infoBoxStyle);

        GUILayout.Label("Mode Selection", EditorStyles.boldLabel);
        GUILayout.Space(5);

        EditorGUILayout.BeginHorizontal();

        // Single 탭
        GUIStyle singleTabStyle = windowType == ELeagueChallengeWindowType.Single ? activeTabStyle : tabStyle;
        if (GUILayout.Button("Single Mode", singleTabStyle, GUILayout.Width(120)))
        {
            windowType = ELeagueChallengeWindowType.Single;
            ClearResults();
        }

        GUILayout.Space(10);

        // Multi 탭
        GUIStyle multiTabStyle = windowType == ELeagueChallengeWindowType.Multi ? activeTabStyle : tabStyle;
        if (GUILayout.Button("Multi Mode", multiTabStyle, GUILayout.Width(120)))
        {
            windowType = ELeagueChallengeWindowType.Multi;
            ClearResults();
        }

        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
    }

    private void DrawInputSection()
    {
        EditorGUILayout.BeginVertical(infoBoxStyle);

        string sectionTitle = windowType == ELeagueChallengeWindowType.Single ? "Single Stage Configuration" : "Multi Stage Configuration";
        GUILayout.Label(sectionTitle, EditorStyles.boldLabel);
        GUILayout.Space(5);

        if (windowType == ELeagueChallengeWindowType.Single)
        {
            DrawSingleModeInput();
        }
        else
        {
            DrawMultiModeInput();
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawSingleModeInput()
    {
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("Stage ID:", GUILayout.Width(80));
        stageId = EditorGUILayout.IntField(stageId, GUILayout.Width(100));

        GUILayout.FlexibleSpace();

        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fixedHeight = 25
        };

        if (GUILayout.Button("Load Opponent Info", buttonStyle, GUILayout.Width(150)))
        {
            GetSingleOppInfo();
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawMultiModeInput()
    {
        // 시작 스테이지 ID
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("Start Stage ID:", GUILayout.Width(100));
        startStageId = EditorGUILayout.IntField(startStageId, GUILayout.Width(100));
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(5);

        // 끝 스테이지 ID
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("End Stage ID:", GUILayout.Width(100));
        endStageId = EditorGUILayout.IntField(endStageId, GUILayout.Width(100));
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(10);

        // 로드 버튼
        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fixedHeight = 25
        };

        if (GUILayout.Button("Load Range Opponent Info", buttonStyle, GUILayout.Width(180)))
        {
            GetMultiOppInfo();
        }
        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();

        // 범위 정보 표시
        if (startStageId <= endStageId)
        {
            int count = endStageId - startStageId + 1;
            GUILayout.Space(5);
            GUILayout.Label($"Range: {startStageId} ~ {endStageId} (Total: {count} stages)", EditorStyles.miniLabel);
        }
        else
        {
            GUILayout.Space(5);
            GUILayout.Label("Invalid range: Start ID must be <= End ID", EditorStyles.miniLabel);
        }
    }

    private void DrawResultSection()
    {
        if (windowType == ELeagueChallengeWindowType.Single)
        {
            if (info != null)
            {
                DrawSingleInfoSection();
            }
        }
        else
        {
            if (infoList.Count > 0)
            {
                DrawMultiInfoSection();
            }
        }
    }

    private void DrawSingleInfoSection()
    {
        EditorGUILayout.BeginVertical(infoBoxStyle);

        // 정보 헤더
        Rect infoHeaderRect = GUILayoutUtility.GetRect(0, 30, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(infoHeaderRect, new Color(0.3f, 0.5f, 0.3f, 0.6f));
        GUILayout.Space(-30);

        GUIStyle infoHeaderStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 14,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
        GUILayout.Label("Opponent Information", infoHeaderStyle, GUILayout.Height(30));

        GUILayout.Space(10);

        // 정보 그리드
        DrawSingleInfoGrid();

        EditorGUILayout.EndVertical();
    }

    private void DrawMultiInfoSection()
    {
        EditorGUILayout.BeginVertical(infoBoxStyle);

        // 정보 헤더
        Rect infoHeaderRect = GUILayoutUtility.GetRect(0, 30, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(infoHeaderRect, new Color(0.5f, 0.3f, 0.5f, 0.6f));
        GUILayout.Space(-30);

        GUIStyle infoHeaderStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 14,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
        GUILayout.Label($"Opponent Information List ({infoList.Count} stages)", infoHeaderStyle, GUILayout.Height(30));

        GUILayout.Space(10);

        // 리스트 정보 그리드
        DrawMultiInfoGrid();

        EditorGUILayout.EndVertical();
    }

    private void DrawSingleInfoGrid()
    {
        DrawInfoRow("Stage ID", stageId.ToString());
        GUILayout.Space(5);
        DrawInfoRow("Nickname", info.nick);
        GUILayout.Space(5);
        DrawInfoRow("Emblem ID", info.emblem.ToString());
        GUILayout.Space(5);
        string overallText = info.deck != null ? info.deck.GetOverall().ToString() : "N/A";
        DrawInfoRow("Overall", overallText);

        List<LeagueChallengeStatData> mainPlayerStat = new();
        List<LeagueChallengeStatData> subPlayerStat = new();

        for (int i = 0; i < info.deck.main.Count; i++)
        {
            LeagueChallengeStatData statData = new();
            for (int j = 0; j < 11; j++)
            {
                int stat = info.deck.main[i].Stat(j+ 1);
                statData.statList.Add(stat);
            }
            statData.playerId = info.deck.main[i].stat.ID;
            mainPlayerStat.Add(statData);
        }

        for (int i = 0; i < info.deck.sub.Count; i++)
        {
            LeagueChallengeStatData statData = new();
            for (int j = 0; j < 11; j++)
            {
                int stat = info.deck.sub[i].Stat(j + 1);
                statData.statList.Add(stat);
            }

            statData.playerId = info.deck.main[i].stat.ID;
            subPlayerStat.Add(statData);
        }

        GUILayout.Space(10);
        DrawPlayerStatList("Main Players", mainPlayerStat);
        GUILayout.Space(10);
        DrawPlayerStatList("Sub Players", subPlayerStat);
    }

    private void DrawPlayerStatList(string title, List<LeagueChallengeStatData> statList)
    {
        GUILayout.Label(title, EditorStyles.boldLabel);
        GUILayout.Space(5);

        // 헤더 행
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("Player ID", EditorStyles.label, GUILayout.Width(80));
        for (int i = 0; i < 11; i++)
        {
            GUILayout.Label($"Stat{i + 1}", EditorStyles.label, GUILayout.Width(50));
        }
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(3);

        for (int i = 0; i < statList.Count; i++)
        {
            var statData = statList[i];

            // 배경 (짝수행)
            Color bgColor = i % 2 == 0 ? new Color(0.25f, 0.25f, 0.25f, 0.3f) : new Color(0.15f, 0.15f, 0.15f, 0.2f);
            Rect rowRect = GUILayoutUtility.GetRect(0, 20, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rowRect, bgColor);
            GUILayout.Space(-20); // 겹치지 않게

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(statData.playerId.ToString(), GUILayout.Width(80));
            for (int j = 0; j < statData.statList.Count; j++)
            {
                GUILayout.Label(statData.statList[j].ToString(), GUILayout.Width(50));
            }
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(2);
        }
    }

    private void DrawMultiInfoGrid()
    {
        // 헤더 행
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("Stage ID", EditorStyles.boldLabel, GUILayout.Width(80));
        GUILayout.Label("Nickname", EditorStyles.boldLabel, GUILayout.Width(120));
        GUILayout.Label("Emblem", EditorStyles.boldLabel, GUILayout.Width(80));
        GUILayout.Label("Overall", EditorStyles.boldLabel, GUILayout.Width(80));
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(5);

        // 구분선
        Rect separatorRect = GUILayoutUtility.GetRect(0, 2, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(separatorRect, new Color(0.5f, 0.5f, 0.5f, 0.5f));

        GUILayout.Space(5);

        // 데이터 행들
        for (int i = 0; i < infoList.Count; i++)
        {
            var oppInfo = infoList[i];
            var stageIdValue = stageIdList[i];

            EditorGUILayout.BeginHorizontal();

            // 배경색 (짝수/홀수 구분)
            Color bgColor = i % 2 == 0 ? new Color(0.3f, 0.3f, 0.3f, 0.2f) : new Color(0.2f, 0.2f, 0.2f, 0.2f);
            Rect rowRect = GUILayoutUtility.GetRect(0, 20, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rowRect, bgColor);
            GUILayout.Space(-rowRect.width);

            GUILayout.Label(stageIdValue.ToString(), GUILayout.Width(80));
            GUILayout.Label(oppInfo?.nick ?? "N/A", GUILayout.Width(120));
            GUILayout.Label(oppInfo?.emblem.ToString() ?? "N/A", GUILayout.Width(80));

            string overall = "N/A";
            if (oppInfo?.deck != null)
            {
                overall = oppInfo.deck.GetOverall().ToString();
            }
            GUILayout.Label(overall, GUILayout.Width(80));

            EditorGUILayout.EndHorizontal();
            GUILayout.Space(2);
        }
    }

    private void DrawInfoRow(string label, string value)
    {
        EditorGUILayout.BeginHorizontal();

        // 라벨 배경
        Rect labelRect = GUILayoutUtility.GetRect(120, 20, GUILayout.Width(120));
        EditorGUI.DrawRect(labelRect, new Color(0.4f, 0.4f, 0.4f, 0.3f));

        GUILayout.Space(-120);
        GUILayout.Label(label + ":", labelStyle, GUILayout.Width(120));

        GUILayout.Space(10);

        // 값 배경
        Rect valueRect = GUILayoutUtility.GetRect(0, 20, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(valueRect, new Color(0.2f, 0.2f, 0.2f, 0.2f));

        GUILayout.Space(-valueRect.width);
        GUILayout.Label(value, valueStyle, GUILayout.ExpandWidth(true));

        EditorGUILayout.EndHorizontal();
    }

    private void ClearResults()
    {
        info = null;
        infoList.Clear();
        stageIdList.Clear();
    }

    public void GetSingleOppInfo()
    {
        if (!EditorApplication.isPlaying)
        {
            LeagueChallengeTeamData.Load();
            PositionOVRData.Load();
        }

        try
        {
            info = new BF.Data.LeagueOpponentInfo();
            info.SetData(LeagueChallengeTeamData.Get(stageId).CreateOpponentInfoJsonNode());

            Debug.Log($"Successfully loaded opponent info for Stage ID: {stageId}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to load opponent info for Stage ID {stageId}: {e.Message}");
            info = null;
        }

        Repaint();
    }

    public void GetMultiOppInfo()
    {
        if (startStageId > endStageId)
        {
            Debug.LogError("Start Stage ID must be less than or equal to End Stage ID");
            return;
        }

        if (!EditorApplication.isPlaying)
        {
            LeagueChallengeTeamData.Load();
            PositionOVRData.Load();
        }

        infoList.Clear();
        stageIdList.Clear();

        int successCount = 0;
        int totalCount = endStageId - startStageId + 1;

        for (int id = startStageId; id <= endStageId; id++)
        {
            try
            {
                var oppInfo = new BF.Data.LeagueOpponentInfo();
                oppInfo.SetData(LeagueChallengeTeamData.Get(id).CreateOpponentInfoJsonNode());

                infoList.Add(oppInfo);
                stageIdList.Add(id);
                successCount++;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Failed to load opponent info for Stage ID {id}: {e.Message}");
                // null을 추가하여 인덱스 유지
                infoList.Add(null);
                stageIdList.Add(id);
            }
        }

        Debug.Log($"Loaded {successCount}/{totalCount} opponent info entries from Stage ID {startStageId} to {endStageId}");
        Repaint();
    }
    #endregion // 함수

    [System.Serializable]
    public class LeagueChallengeStatData
    {
        public int playerId;
        public List<int> statList = new();
    }
}