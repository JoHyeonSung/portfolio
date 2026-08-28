using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using TMPro;

public class MatchResultViewerWindow : EditorWindow
{
    private Vector2 scrollPosition;
    private MatchResult matchResult;
    private bool showHomeStats = true;
    private bool showAwayStats = true;
    private bool showPlayerStats = true;
    private List<PlayerStatData> homePlayerStats = new List<PlayerStatData>();
    private List<PlayerStatData> awayPlayerStats = new List<PlayerStatData>();
    private List<PlayerStatData> homeSubPlayerStats = new List<PlayerStatData>();
    private List<PlayerStatData> awaySubPlayerStats = new List<PlayerStatData>();
    private Dictionary<int, bool> homePlayerFoldouts = new Dictionary<int, bool>();
    private Dictionary<int, bool> awayPlayerFoldouts = new Dictionary<int, bool>();
    private Dictionary<int, bool> homeSubPlayerFoldouts = new Dictionary<int, bool>();
    private Dictionary<int, bool> awaySubPlayerFoldouts = new Dictionary<int, bool>();

    [MenuItem("Window/Match Result Viewer")]
    public static void ShowWindow()
    {
        GetWindow<MatchResultViewerWindow>("Match Result Viewer");
    }

    private void OnGUI()
    {
        if (GUILayout.Button("Load Match Result"))
        {
            if (ChainSimulator.Instance != null)
            {
                matchResult = ChainSimulator.Instance.matchResult;
                LoadPlayerStats();
            }
        }

        if (matchResult == null)
        {
            EditorGUILayout.HelpBox("매치 결과가 없습니다. ChainSimulator에서 매치를 시뮬레이션 해주세요.", MessageType.Info);
            return;
        }

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        DrawScoreSection();
        DrawTeamStatsSection("Home Team", matchResult.HomeMatchResultData, ref showHomeStats);
        DrawTeamStatsSection("Away Team", matchResult.AwayMatchResultData, ref showAwayStats);
        DrawPlayerStatsSection();

        EditorGUILayout.EndScrollView();
    }

    private void LoadPlayerStats()
    {
        homePlayerStats.Clear();
        awayPlayerStats.Clear();
        homeSubPlayerStats.Clear();
        awaySubPlayerStats.Clear();

        // 홈팀 선수 정보 로드
        foreach (var player in TeamManager.Instance.UserPlayersData)
        {
            homePlayerStats.Add(player.stat);
        }
        foreach (var player in TeamManager.Instance.UserSubPlayersData)
        {
            homeSubPlayerStats.Add(player.stat);
        }

        // 원정팀 선수 정보 로드
        foreach (var player in TeamManager.Instance.OpponentPlayersData)
        {
            awayPlayerStats.Add(player.stat);
        }
        foreach (var player in TeamManager.Instance.OpponentSubPlayersData)
        {
            awaySubPlayerStats.Add(player.stat);
        }
    }

    private void DrawScoreSection()
    {
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Score", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Home: {matchResult.GetHomeScore}", GUILayout.Width(100));
        EditorGUILayout.LabelField($"Away: {matchResult.GetAwayScore}", GUILayout.Width(100));
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(10);
    }

    private void DrawTeamStatsSection(string teamName, Dictionary<MatchResultDataType, int> stats, ref bool showStats)
    {
        showStats = EditorGUILayout.Foldout(showStats, teamName, true);
        if (!showStats) return;

        EditorGUI.indentLevel++;

        // 공격 통계
        EditorGUILayout.LabelField("공격 통계", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("왼쪽 공격", GUILayout.Width(100));
        EditorGUILayout.LabelField(stats[MatchResultDataType.LeftOffense].ToString(), GUILayout.Width(50));
        EditorGUILayout.LabelField("중앙 공격", GUILayout.Width(100));
        EditorGUILayout.LabelField(stats[MatchResultDataType.CenterOffense].ToString(), GUILayout.Width(50));
        EditorGUILayout.LabelField("오른쪽 공격", GUILayout.Width(100));
        EditorGUILayout.LabelField(stats[MatchResultDataType.RightOffense].ToString(), GUILayout.Width(50));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("팀 패스", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{stats[MatchResultDataType.TeamPass]}", GUILayout.Width(100));
        EditorGUILayout.LabelField("패스 성공", GUILayout.Width(100));
        EditorGUILayout.LabelField(stats[MatchResultDataType.TeamPassSuccess].ToString(), GUILayout.Width(50));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("슈팅", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{stats[MatchResultDataType.Shoot]}", GUILayout.Width(100));
        EditorGUILayout.LabelField("유효 슈팅", GUILayout.Width(100));
        EditorGUILayout.LabelField(stats[MatchResultDataType.ValidShot].ToString(), GUILayout.Width(50));
        EditorGUILayout.EndHorizontal();

        // 수비 통계
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("수비 통계", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("전방 수비", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{stats[MatchResultDataType.ForwardDeffenseCount]} ({stats[MatchResultDataType.ForwardDeffenseSuccess]})", GUILayout.Width(100));
        EditorGUILayout.LabelField("중앙 수비", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{stats[MatchResultDataType.MidDeffenseCount]} ({stats[MatchResultDataType.MidDeffenseSuccess]})", GUILayout.Width(100));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("후방 수비", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{stats[MatchResultDataType.BackDeffenseCount]} ({stats[MatchResultDataType.BackDeffenseSuccess]})", GUILayout.Width(100));
        EditorGUILayout.LabelField("골키퍼 수비", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{stats[MatchResultDataType.GKDeffenseCount]} ({stats[MatchResultDataType.GKDeffenseSuccess]})", GUILayout.Width(100));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("골키퍼 세이브", GUILayout.Width(100));
        EditorGUILayout.LabelField(stats[MatchResultDataType.GkSave].ToString(), GUILayout.Width(50));
        EditorGUILayout.EndHorizontal();

        // 세트피스 통계
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("세트피스 통계", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("코너킥", GUILayout.Width(100));
        EditorGUILayout.LabelField(stats[MatchResultDataType.CornerKick].ToString(), GUILayout.Width(50));
        EditorGUILayout.LabelField("프리킥", GUILayout.Width(100));
        EditorGUILayout.LabelField(stats[MatchResultDataType.FreeKick].ToString(), GUILayout.Width(50));
        EditorGUILayout.LabelField("패널티킥", GUILayout.Width(100));
        EditorGUILayout.LabelField(stats[MatchResultDataType.PenaltyKick].ToString(), GUILayout.Width(50));
        EditorGUILayout.EndHorizontal();

        EditorGUI.indentLevel--;
        EditorGUILayout.Space(10);
    }

    private void DrawPlayerStatsSection()
    {
        showPlayerStats = EditorGUILayout.Foldout(showPlayerStats, "Player Statistics", true);
        if (!showPlayerStats) return;

        EditorGUI.indentLevel++;
        // 홈팀 주전 선수 통계
        EditorGUILayout.LabelField("홈팀 주전 선수", EditorStyles.boldLabel);
        foreach (var playerStat in homePlayerStats)
        {
            if (!homePlayerFoldouts.ContainsKey(playerStat.ID))
                homePlayerFoldouts[playerStat.ID] = false;
            string foldoutLabel = $"{playerStat.PlayerLocalizeName} ({GetPositionName(playerStat.POSITION)})";
            homePlayerFoldouts[playerStat.ID] = EditorGUILayout.Foldout(homePlayerFoldouts[playerStat.ID], foldoutLabel, true);
            if (homePlayerFoldouts[playerStat.ID])
            {
                DrawPlayerStats(playerStat);
            }
        }
        // 홈팀 후보 선수 통계
        EditorGUILayout.LabelField("홈팀 후보 선수", EditorStyles.boldLabel);
        foreach (var playerStat in homeSubPlayerStats)
        {
            if (!homeSubPlayerFoldouts.ContainsKey(playerStat.ID))
                homeSubPlayerFoldouts[playerStat.ID] = false;
            string foldoutLabel = $"{playerStat.PlayerLocalizeName} ({GetPositionName(playerStat.POSITION)})";
            homeSubPlayerFoldouts[playerStat.ID] = EditorGUILayout.Foldout(homeSubPlayerFoldouts[playerStat.ID], foldoutLabel, true);
            if (homeSubPlayerFoldouts[playerStat.ID])
            {
                DrawPlayerStats(playerStat);
            }
        }
        EditorGUILayout.Space(10);
        // 원정팀 주전 선수 통계
        EditorGUILayout.LabelField("원정팀 주전 선수", EditorStyles.boldLabel);
        foreach (var playerStat in awayPlayerStats)
        {
            if (!awayPlayerFoldouts.ContainsKey(playerStat.ID))
                awayPlayerFoldouts[playerStat.ID] = false;
            string foldoutLabel = $"{playerStat.PlayerLocalizeName} ({GetPositionName(playerStat.POSITION)})";
            awayPlayerFoldouts[playerStat.ID] = EditorGUILayout.Foldout(awayPlayerFoldouts[playerStat.ID], foldoutLabel, true);
            if (awayPlayerFoldouts[playerStat.ID])
            {
                DrawPlayerStats(playerStat);
            }
        }
        // 원정팀 후보 선수 통계
        EditorGUILayout.LabelField("원정팀 후보 선수", EditorStyles.boldLabel);
        foreach (var playerStat in awaySubPlayerStats)
        {
            if (!awaySubPlayerFoldouts.ContainsKey(playerStat.ID))
                awaySubPlayerFoldouts[playerStat.ID] = false;
            string foldoutLabel = $"{playerStat.PlayerLocalizeName} ({GetPositionName(playerStat.POSITION)})";
            awaySubPlayerFoldouts[playerStat.ID] = EditorGUILayout.Foldout(awaySubPlayerFoldouts[playerStat.ID], foldoutLabel, true);
            if (awaySubPlayerFoldouts[playerStat.ID])
            {
                DrawPlayerStats(playerStat);
            }
        }
        EditorGUI.indentLevel--;
    }

    private void DrawPlayerStats(PlayerStatData playerStat)
    {
        var matchResult = playerStat.PlayerMatchResult;
        if (matchResult == null) return;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField($"{playerStat.PlayerLocalizeName} ({playerStat.BACK_NUM}번)", EditorStyles.boldLabel);

        // 공격 통계
        EditorGUILayout.LabelField("공격 통계", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("득점", GUILayout.Width(100));
        EditorGUILayout.LabelField(matchResult.goalCount.ToString(), GUILayout.Width(50));
        EditorGUILayout.LabelField("도움", GUILayout.Width(100));
        EditorGUILayout.LabelField(matchResult.assistCount.ToString(), GUILayout.Width(50));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("슈팅", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{matchResult.shootCount} ({matchResult.validShotCount})", GUILayout.Width(100));
        EditorGUILayout.LabelField("패스", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{matchResult.passCount} ({matchResult.successPassCount})", GUILayout.Width(100));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("드리블", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{matchResult.dribbleCount} ({matchResult.successDribbleCount})", GUILayout.Width(100));
        EditorGUILayout.EndHorizontal();

        // 수비 통계
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("수비 통계", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("태클", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{matchResult.tackleCount} ({matchResult.successTackleCount})", GUILayout.Width(100));
        EditorGUILayout.LabelField("몸싸움", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{matchResult.shoulderChargeCount} ({matchResult.successShoulderChargeCount})", GUILayout.Width(100));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("가로채기", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{matchResult.interceptCount} ({matchResult.successInterceptCount})", GUILayout.Width(100));
        EditorGUILayout.EndHorizontal();

        if (playerStat.POSITION == (int)PlayerPositionsInServer.GK)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("골키퍼 수비", GUILayout.Width(100));
            EditorGUILayout.LabelField($"{matchResult.gkDeffenseCount} ({matchResult.gkSaveCount})", GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("프리킥 방어", GUILayout.Width(100));
            EditorGUILayout.LabelField($"{matchResult.freeKickDefenseCount} ({matchResult.freeKickSuccessDefenseCount})", GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("패널티 방어", GUILayout.Width(100));
            EditorGUILayout.LabelField($"{matchResult.pkCount} ({matchResult.successPKCount})", GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();
        }

        // 세트피스 통계
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("세트피스", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("프리킥", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{matchResult.freeKickCount} ({matchResult.successFreeKickCount})", GUILayout.Width(100));
        EditorGUILayout.LabelField("코너킥", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{matchResult.cornerKickCount} ({matchResult.successCornerKickCount})", GUILayout.Width(100));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("패널티킥", GUILayout.Width(100));
        EditorGUILayout.LabelField($"{matchResult.pkCount} ({matchResult.successPKCount})", GUILayout.Width(100));
        EditorGUILayout.EndHorizontal();

        // 기타 통계
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("기타 통계", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("옐로카드", GUILayout.Width(100));
        EditorGUILayout.LabelField(matchResult.yellowCardCount.ToString(), GUILayout.Width(50));
        EditorGUILayout.LabelField("레드카드", GUILayout.Width(100));
        EditorGUILayout.LabelField(matchResult.redCardCount.ToString(), GUILayout.Width(50));
        EditorGUILayout.EndHorizontal();

        // 매치 평점
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("매치 평점", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Rating", GUILayout.Width(100));
        EditorGUILayout.LabelField(matchResult.matchRating.ToString("F1"), GUILayout.Width(50));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(10);
    }

    // 포지션 int를 한글 포지션명으로 변환
    private static string GetPositionName(int position)
    {
        return UIManager.Instance.GetPositionString(position);
    }
} 