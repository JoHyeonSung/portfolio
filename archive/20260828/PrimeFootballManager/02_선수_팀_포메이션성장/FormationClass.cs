using UnityEngine;
using System.Collections;
using System;
using System.Collections.Generic;
using System.Configuration;

public enum PlayerPositionInBranch
{
    None = 0,
    ST = 1,
    LW,
    RW,
    LCM,
    RCM,
    CDM,
    LB,
    LCB,
    RCB,
    RB,
    GK
}

public static class BranchPositionExtension

{ 
    public static bool IsAttacker(this PlayerPositionInBranch position) => position <= PlayerPositionInBranch.RW && position >= PlayerPositionInBranch.ST;
    public static bool IsMidfielder(this PlayerPositionInBranch position) => position >= PlayerPositionInBranch.LCM && position <= PlayerPositionInBranch.CDM;
    public static bool IsDefender(this PlayerPositionInBranch position) => position >= PlayerPositionInBranch.LB && position <= PlayerPositionInBranch.RB;
}


public static class PlayerPositionExtension
{ 
    public static bool IsAttacker(this PlayerPositionsInServer position) => (position <= PlayerPositionsInServer.RW) || position == PlayerPositionsInServer.Attacker;

    public static bool IsMidfielder(this PlayerPositionsInServer position) => (position >= PlayerPositionsInServer.CAM && position <= PlayerPositionsInServer.CDM) || position == PlayerPositionsInServer.Midfielder;

    public static bool IsDefender(this PlayerPositionsInServer position) => (position >= PlayerPositionsInServer.LWB && position <= PlayerPositionsInServer.CB) || position == PlayerPositionsInServer.Defender ;
    public static bool IsALL(this PlayerPositionsInServer position) => position == PlayerPositionsInServer.All;
}


[Serializable]
public enum PlayerPositionsInServer
{
    ST = 1,
    LW,
    RW,
    /// <summary>
    /// 사용안함
    /// </summary>
    LW_RW,
    CAM,
    CM,
    LM,
    RM,
    CDM,
    LWB,
    RWB,
    /// <summary>
    /// 사용안함
    /// </summary>
    LWB_RWB,
    LB,
    RB,
    /// <summary>
    /// 사용안함
    /// </summary>
    LB_RB,
    CB,
    GK,
    /// <summary>
    /// 클라에서만 씀
    /// </summary>
    Attacker = 18,
    /// <summary>
    /// 클라에서만 씀
    /// </summary>
    Midfielder,
    /// <summary>
    /// 클라에서만 씀
    /// </summary>
    Defender,
    /// <summary>
    /// 클라에서만 씀
    /// </summary>
    All
}


public enum PlayerPositions
{
    GK = 1,
    LWB,
    LB,
    LCB,
    CB,
    RCB,
    RB,
    RWB,
    CDM,
    LM,
    LCM,
    CM,
    RCM,
    RM,
    CAM,
    LW,
    RW,
    ST,
    LS,
    RS
}

public class TeamObject
{
    /// <summary>
    /// Position Key, Player ID Value
    /// </summary>
    public Dictionary<PlayerPositions, int> players = new Dictionary<PlayerPositions, int>();
}

public class FormationClass
{
    public static string[] DefaultPositionName_433 = { "ST", "LW", "RW", "LCM", "RCM", "CDM", "LB", "LCB", "RCB", "RB", "GK" };

    public Dictionary<PlayerPositions, Player> defaultPlayers = new Dictionary<PlayerPositions, Player>();
    public Dictionary<PlayerPositions, int> defaultPlayerIds = new Dictionary<PlayerPositions, int>();
    TeamObject testTeam = new TeamObject();

    //public TeamObject InitTeamPlayerIDs(FormationType type)
    //{

    //}

    public void To433(FormationType type)
    {
        switch (type)
        {
            case FormationType.None:
                break;
            case FormationType._4_3_3:
                foreach(var player in testTeam.players)
                {
                    defaultPlayerIds[player.Key] = player.Value;
                }
                break;
            case FormationType._4_4_2:
                foreach (var player in testTeam.players)
                {
                    if (player.Key == PlayerPositions.LS)
                    {
                        defaultPlayerIds[PlayerPositions.ST] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.RS)
                    {
                        defaultPlayerIds[PlayerPositions.RW] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.LM)
                    {
                        defaultPlayerIds[PlayerPositions.LW] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.LCM)
                    {
                        defaultPlayerIds[PlayerPositions.LCM] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.RM)
                    {
                        defaultPlayerIds[PlayerPositions.RCM] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.RCM)
                    {
                        defaultPlayerIds[PlayerPositions.CDM] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.LB)
                    {
                        defaultPlayerIds[PlayerPositions.LB] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.LCB)
                    {
                        defaultPlayerIds[PlayerPositions.LCB] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.RCB)
                    {
                        defaultPlayerIds[PlayerPositions.RCB] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.RB)
                    {
                        defaultPlayerIds[PlayerPositions.RB] = player.Value;
                    }
                }
                break;
            case FormationType._4_2_3_1:
                foreach (var player in testTeam.players)
                {
                    /*
                 * 
                 * 433 변경후	4231
                 * ST	ST
                 * LW	LW
                 * RW	RW
                 * LCM	LCM
                 * RCM	RCM
                 * CM	CAM
                 * LB	LB
                 * LCB	LCB
                 * RCB	RCB
                 * RB	RB
                 * GK	GK
                 */
                    if (player.Key == PlayerPositions.LW)
                    {
                        defaultPlayerIds[PlayerPositions.LW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.ST)
                    {
                        defaultPlayerIds[PlayerPositions.ST] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.RW)
                    {
                        defaultPlayerIds[PlayerPositions.RW] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.LCM)
                    {
                        defaultPlayerIds[PlayerPositions.LCM] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.RCM)
                    {
                        defaultPlayerIds[PlayerPositions.RCM] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.CAM)
                    {
                        defaultPlayerIds[PlayerPositions.CDM] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.LB)
                    {
                        defaultPlayerIds[PlayerPositions.LB] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.LCB)
                    {
                        defaultPlayerIds[PlayerPositions.LCB] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.RCB)
                    {
                        defaultPlayerIds[PlayerPositions.RCB] = player.Value;
                    }

                    else if (player.Key == PlayerPositions.RB)
                    {
                        defaultPlayerIds[PlayerPositions.RB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.GK)
                    {
                        defaultPlayerIds[PlayerPositions.GK] = player.Value;
                    }
                }
                break;
            case FormationType._3_5_2:
                /*
                 * 433 변경후	352
                 * ST	LS
                 * LW	CAM
                 * RW	RS
                 * LCM	LCM
                 * RCM	RCM
                 * CM	CB
                 * LB	LWB
                 * LCB	LCB
                 * RCB	RCB
                 * RB	RWB
                 * GK	GK
                 */
                foreach (var player in testTeam.players)
                {
                    if (player.Key == PlayerPositions.LS)
                    {
                        defaultPlayerIds[PlayerPositions.ST] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.CAM)
                    {
                        defaultPlayerIds[PlayerPositions.LW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RS)
                    {
                        defaultPlayerIds[PlayerPositions.RW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LCM)
                    {
                        defaultPlayerIds[PlayerPositions.LCM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RCM)
                    {
                        defaultPlayerIds[PlayerPositions.RCM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.CB)
                    {
                        defaultPlayerIds[PlayerPositions.CDM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LWB)
                    {
                        defaultPlayerIds[PlayerPositions.LB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LCB)
                    {
                        defaultPlayerIds[PlayerPositions.LCB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RCB)
                    {
                        defaultPlayerIds[PlayerPositions.RCB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RWB)
                    {
                        defaultPlayerIds[PlayerPositions.RB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.GK)
                    {
                        defaultPlayerIds[PlayerPositions.GK] = player.Value;
                    }
                }
                break;
            case FormationType._3_4_3:
                /*
                 * 433 변경후	343
                 * ST	ST
                 * LW	LW
                 * RW	RW
                 * LCM	LCM
                 * RCM	RCM
                 * CM	CB
                 * LB	LWB
                 * LCB	LCB
                 * RCB	RCB
                 * RB	RWB
                 * GK	GK
                 */
                foreach (var player in testTeam.players)
                {
                    if (player.Key == PlayerPositions.LW)
                    {
                        defaultPlayerIds[PlayerPositions.LW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.ST)
                    {
                        defaultPlayerIds[PlayerPositions.ST] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RW)
                    {
                        defaultPlayerIds[PlayerPositions.RW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LCM)
                    {
                        defaultPlayerIds[PlayerPositions.LCM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RCM)
                    {
                        defaultPlayerIds[PlayerPositions.RCM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.CB)
                    {
                        defaultPlayerIds[PlayerPositions.CDM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LWB)
                    {
                        defaultPlayerIds[PlayerPositions.LB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LCB)
                    {
                        defaultPlayerIds[PlayerPositions.LCB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RCB)
                    {
                        defaultPlayerIds[PlayerPositions.RCB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RWB)
                    {
                        defaultPlayerIds[PlayerPositions.RB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.GK)
                    {
                        defaultPlayerIds[PlayerPositions.GK] = player.Value;
                    }
                }
                break;
            case FormationType._5_3_2:
                /*
                 * 433 변경후	532
                 * ST	LS
                 * LW	LCM
                 * RW	RS
                 * LCM	CM
                 * RCM	RCM
                 * CM	CB
                 * LB	LWB
                 * LCB	LCB
                 * RCB	RCB
                 * RB	RWB
                 * GK	GK
                 */
                foreach (var player in testTeam.players)
                {
                    if (player.Key == PlayerPositions.LS)
                    {
                        defaultPlayerIds[PlayerPositions.ST] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LCM)
                    {
                        defaultPlayerIds[PlayerPositions.LW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RS)
                    {
                        defaultPlayerIds[PlayerPositions.RW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.CM)
                    {
                        defaultPlayerIds[PlayerPositions.LCM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RCM)
                    {
                        defaultPlayerIds[PlayerPositions.RCM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.CB)
                    {
                        defaultPlayerIds[PlayerPositions.CDM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LWB)
                    {
                        defaultPlayerIds[PlayerPositions.LB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LCB)
                    {
                        defaultPlayerIds[PlayerPositions.LCB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RCB)
                    {
                        defaultPlayerIds[PlayerPositions.RCB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RWB)
                    {
                        defaultPlayerIds[PlayerPositions.RB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.GK)
                    {
                        defaultPlayerIds[PlayerPositions.GK] = player.Value;
                    }
                }
                break;
            case FormationType._4_1_4_1:
                /*
                 * 433 변경후	4141
                 * ST	ST
                 * LW	LM
                 * RW	RM
                 * LCM	LCM
                 * RCM	RCM
                 * CM	CDM
                 * LB	LB
                 * LCB	LCB
                 * RCB	RCB
                 * RB	RB
                 * GK	GK
                 */
                foreach (var player in testTeam.players)
                {
                    if (player.Key == PlayerPositions.LM)
                    {
                        defaultPlayerIds[PlayerPositions.LW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.ST)
                    {
                        defaultPlayerIds[PlayerPositions.ST] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RM)
                    {
                        defaultPlayerIds[PlayerPositions.RW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LCM)
                    {
                        defaultPlayerIds[PlayerPositions.LCM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RCM)
                    {
                        defaultPlayerIds[PlayerPositions.RCM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.CDM)
                    {
                        defaultPlayerIds[PlayerPositions.CDM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LB)
                    {
                        defaultPlayerIds[PlayerPositions.LB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LCB)
                    {
                        defaultPlayerIds[PlayerPositions.LCB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RCB)
                    {
                        defaultPlayerIds[PlayerPositions.RCB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RB)
                    {
                        defaultPlayerIds[PlayerPositions.RB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.GK)
                    {
                        defaultPlayerIds[PlayerPositions.GK] = player.Value;
                    }
                }
                break;
            case FormationType._4_4_1_1:
                /*
                 * 433 변경후	4411
                 * ST	ST
                 * LW	LM
                 * RW	RM
                 * LCM	LCM
                 * RCM	RCM
                 * CM	CAM
                 * LB	LB
                 * LCB	LCB
                 * RCB	RCB
                 * RB	RB
                 * GK	GK
                 */
                foreach (var player in testTeam.players)
                {
                    if (player.Key == PlayerPositions.LM)
                    {
                        defaultPlayerIds[PlayerPositions.LW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.ST)
                    {
                        defaultPlayerIds[PlayerPositions.ST] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RM)
                    {
                        defaultPlayerIds[PlayerPositions.RW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LCM)
                    {
                        defaultPlayerIds[PlayerPositions.LCM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RCM)
                    {
                        defaultPlayerIds[PlayerPositions.RCM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.CAM)
                    {
                        defaultPlayerIds[PlayerPositions.CDM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LB)
                    {
                        defaultPlayerIds[PlayerPositions.LB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LCB)
                    {
                        defaultPlayerIds[PlayerPositions.LCB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RCB)
                    {
                        defaultPlayerIds[PlayerPositions.RCB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RB)
                    {
                        defaultPlayerIds[PlayerPositions.RB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.GK)
                    {
                        defaultPlayerIds[PlayerPositions.GK] = player.Value;
                    }
                }
                break;
            case FormationType._4_3_1_2:
                /*
                 * 433 변경후	4312
                 * ST	LS
                 * LW	CAM
                 * RW	RS
                 * LCM	LCM
                 * RCM	RCM
                 * CDM	CDM
                 * LB	LB
                 * LCB	LCB
                 * RCB	RCB
                 * RB	RB
                 * GK	GK
                 */
                foreach (var player in testTeam.players)
                {
                    if (player.Key == PlayerPositions.LS)
                    {
                        defaultPlayerIds[PlayerPositions.ST] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.CAM)
                    {
                        defaultPlayerIds[PlayerPositions.LW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RS)
                    {
                        defaultPlayerIds[PlayerPositions.RW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LCM)
                    {
                        defaultPlayerIds[PlayerPositions.LCM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RCM)
                    {
                        defaultPlayerIds[PlayerPositions.RCM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.CDM)
                    {
                        defaultPlayerIds[PlayerPositions.CDM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LB)
                    {
                        defaultPlayerIds[PlayerPositions.LB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LCB)
                    {
                        defaultPlayerIds[PlayerPositions.LCB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RCB)
                    {
                        defaultPlayerIds[PlayerPositions.RCB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RB)
                    {
                        defaultPlayerIds[PlayerPositions.RB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.GK)
                    {
                        defaultPlayerIds[PlayerPositions.GK] = player.Value;
                    }
                }
                break;
            case FormationType._4_2_2_2:
                /*
                 * 433 변경후	4222
                 * ST	LS
                 * LW	LW
                 * RW	RS
                 * LCM	LCM
                 * RCM	RW
                 * CDM	RCM
                 * LB	LB
                 * LCB	LCB
                 * RCB	RCB
                 * RB	RB
                 * GK	GK
                 */

                foreach (var player in testTeam.players)
                {
                    if (player.Key == PlayerPositions.LS)
                    {
                        defaultPlayerIds[PlayerPositions.ST] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RS)
                    {
                        defaultPlayerIds[PlayerPositions.RW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LW)
                    {
                        defaultPlayerIds[PlayerPositions.LW] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LCM)
                    {
                        defaultPlayerIds[PlayerPositions.LCM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RW)
                    {
                        defaultPlayerIds[PlayerPositions.RCM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RCM)
                    {
                        defaultPlayerIds[PlayerPositions.CDM] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LB)
                    {
                        defaultPlayerIds[PlayerPositions.LB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.LCB)
                    {
                        defaultPlayerIds[PlayerPositions.LCB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RCB)
                    {
                        defaultPlayerIds[PlayerPositions.RCB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.RB)
                    {
                        defaultPlayerIds[PlayerPositions.RB] = player.Value;
                    }
                    else if (player.Key == PlayerPositions.GK)
                    {
                        defaultPlayerIds[PlayerPositions.GK] = player.Value;
                    }
                }
                break;
            default:
                break;
        }
    }

    public static List<int> GetPositionLists(int type)
    {
        return GetPositionLists((FormationType)type);
    }

    public static List<int> GetPositionLists(FormationType type)
    {
        List<int> list = new List<int>();
        switch (type)
        {
            case FormationType._4_3_3:
                list.Add(1);
                list.Add(2);
                list.Add(3);
                list.Add(6);
                list.Add(6);
                list.Add(9);
                list.Add(13);
                list.Add(16);
                list.Add(16);
                list.Add(14);
                list.Add(17);
                break;
            case FormationType._4_4_2:
                list.Add(1);
                list.Add(7);
                list.Add(1);
                list.Add(6);
                list.Add(8);
                list.Add(6);
                list.Add(13);
                list.Add(16);
                list.Add(16);
                list.Add(14);
                list.Add(17);
                break;
            case FormationType._4_2_3_1:
                list.Add(1);
                list.Add(2);
                list.Add(3);
                list.Add(6);
                list.Add(6);
                list.Add(5);
                list.Add(13);
                list.Add(16);
                list.Add(16);
                list.Add(14);
                list.Add(17);
                break;
            case FormationType._3_5_2:
                list.Add(1);
                list.Add(5);
                list.Add(1);
                list.Add(6);
                list.Add(6);
                list.Add(10);
                list.Add(16);
                list.Add(16);
                list.Add(16);
                list.Add(11);
                list.Add(17);
                break;
            case FormationType._3_4_3:
                list.Add(1);
                list.Add(2);
                list.Add(3);
                list.Add(6);
                list.Add(6);
                list.Add(10);
                list.Add(16);
                list.Add(16);
                list.Add(16);
                list.Add(11);
                list.Add(17);
                break;
            case FormationType._5_3_2:
                list.Add(1);
                list.Add(6);
                list.Add(1);
                list.Add(6);
                list.Add(6);
                list.Add(13);
                list.Add(16);
                list.Add(16);
                list.Add(16);
                list.Add(14);
                list.Add(17);
                break;
            case FormationType._4_1_4_1:
                list.Add(1);
                list.Add(7);
                list.Add(8);
                list.Add(6);
                list.Add(6);
                list.Add(9);
                list.Add(13);
                list.Add(16);
                list.Add(16);
                list.Add(14);
                list.Add(17);
                break;
            case FormationType._4_3_1_2:
                list.Add(1);
                list.Add(5);
                list.Add(1);
                list.Add(6);
                list.Add(6);
                list.Add(9);
                list.Add(13);
                list.Add(16);
                list.Add(16);
                list.Add(14);
                list.Add(17);
                break;
            case FormationType._4_4_1_1:
                list.Add(1);
                list.Add(7);
                list.Add(8);
                list.Add(6);
                list.Add(6);
                list.Add(5);
                list.Add(13);
                list.Add(16);
                list.Add(16);
                list.Add(14);
                list.Add(17);
                break;
            case FormationType._4_2_2_2:
                list.Add(1);
                list.Add(2);
                list.Add(1);
                list.Add(6);
                list.Add(3);
                list.Add(6);
                list.Add(13);
                list.Add(16);
                list.Add(16);
                list.Add(14);
                list.Add(17);
                break;
        }
        return list;
    }

    public static List<PlayerPositionsInServer> GetFormationPosTypeList(FormationType type)
    {
        List<PlayerPositionsInServer> list = new List<PlayerPositionsInServer>();
        GetPositionLists(type).ForEach(x => list.Add((PlayerPositionsInServer)x));
        return list;
    }
}