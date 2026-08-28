using System;
using UnityEngine;

[Serializable]
public enum CB2PlayerActionType
{
    [InspectorName("=============== 기본 상태 ===============")]
    ____STATE____ = 0,
    stand,
    walking,
    jogging,
    running,
    backstep,
    sidestep_R,
    sidestep_L,
    jump,
    jumpHeader,
    point,
    wavingTwoHands,
    wavingOneHands,
    wall_idle,
    wall_jump,
    fast_running,
    [HideInInspector]
    ____STATE_END____ = ____PASS____ - 1,

    [InspectorName("=============== 패스 주기 ===============")]
    ____PASS____ = 100,
    shortPass,
    throughPass,
    longPass,
    running_pass,
    passAndRun,
    cross,
    headerCross,
    headerPass,


    ____PASS_END____ = ____SHOOT____ - 1,
    [InspectorName("=============== 슛 ===============")]
    ____SHOOT____ = 200,
    shoot,
    running_shoot,
    shoot_rightCurve1,
    shoot_straight,
    
    dive_header,
    scissors_kick,

    ____SHOOT_END____ = 299,

    [InspectorName("=============== 드리블 ===============")]
    ____DRIBBLE____ = 300,
    dribble,
    dribble_walking,
    dribble_jogging,
    dribble_running,

    bodycheck_run_L,
    bodycheck_run_R,
    bodycheck_run_L_NoBall,
    bodycheck_run_R_NoBall,

    dragback,
    flipflop,
    marseilleTurn,
    stepover,

    defender_chase_3,
    defender_chase_5,
    dribble_fast_running,

    [InspectorName("=============== 태클 ===============")]
    ____TACKLE____ = 400,
    tackle,
    tackle_stand,
    tackle_slide_success,
    tackle_stand_success,
    sliding_takle_2,
    sliding_takle_2_success,


    [InspectorName("=============== 패스 받기 ===============")]
    ____GET_PASS____ = 500,
    getPass,

    [InspectorName("=============== 골키퍼 ===============")]
    ____GOALKEEPER____ = 600,
    gk_diving_L,
    gk_diving_R,
    gk_stand_L,
    gk_stand_R,

    [InspectorName("=============== 세레모니 ===============")]
    ____Celebration____ = 700,
    celebration03 = ____Celebration____ + 3,
    celebration05 = ____Celebration____ + 5,
    celebration08 = ____Celebration____ + 8,
    celebration17 = ____Celebration____ + 17,
    celebration23 = ____Celebration____ + 23,
    celebration48 = ____Celebration____ + 48,
    celebration55 = ____Celebration____ + 55,
    celebration46 = ____Celebration____ + 46,
    celebration12 = ____Celebration____ + 12,
    celebration06 = ____Celebration____ + 6,
    celebration33 = ____Celebration____ + 33,
    celebration37 = ____Celebration____ + 37,
    celebration57 = ____Celebration____ + 57,
    celebration58 = ____Celebration____ + 58,
    celebration22 = ____Celebration____ + 22,
    celebration45 = ____Celebration____ + 45,
    celebration59 = ____Celebration____ + 59,
    celebration26 = ____Celebration____ + 26,
    celebration15 = ____Celebration____ + 15,
    celebration21 = ____Celebration____ + 21,

    [InspectorName("=============== 감정표현 ===============")]
    ____Emotion____ = 800,
    emotion_sad_1,
    emotion_sad_2,
    fail01,
    angry,
    fail02,
    fail03,
    afterShot_run,
    afterShot_run_openArm,
    afterShot_run_praying,
    afterShot_run_punching,
    afterShot_happy,
    afterShot_happy_01,
    afterShot_happy_02,
    afterShot_happy_03,
    afterShot_happy_04,
    afterShot_happy_idle,
    afterShot_sad,
    afterShot_sad_01,
    afterShot_sad_03,
    afterShot_sad_04,
    afterShot_sad_05,
    afterShot_sad_02,


    [InspectorName("=============== 넘어짐 ===============")]
    ____FALLDOWN____ = 1000,
    fallDownFront,
    lossbalanceB,
    lossbalanceF,
    lossbalanceB_Move,
    lossbalanceF_Move,
}

public static class ActionTypeExtension
{
    public static bool IsPass(this CB2PlayerActionType actionType)
    {
        return actionType >= CB2PlayerActionType.shortPass && actionType <= CB2PlayerActionType.passAndRun;
    }
    public static bool IsShoot(this CB2PlayerActionType actionType)
    {
        return actionType >= CB2PlayerActionType.shoot && actionType <= CB2PlayerActionType.running_shoot;
    }
    public static bool IsDribble(this CB2PlayerActionType actionType)
    {
        return actionType >= CB2PlayerActionType.dribble && actionType <= CB2PlayerActionType.dribble_running;
    }
    public static bool IsAfterShotRun(this CB2PlayerActionType actionType)
    {
        return actionType >= CB2PlayerActionType.afterShot_run && actionType <= CB2PlayerActionType.afterShot_run_punching;
    }
    public static bool IsAfterShotHappy(this CB2PlayerActionType actionType)
    {
        return actionType >= CB2PlayerActionType.afterShot_happy && actionType <= CB2PlayerActionType.afterShot_happy_idle;
    }
    public static bool IsAfterShotSad(this CB2PlayerActionType actionType)
    {
        return actionType >= CB2PlayerActionType.afterShot_sad && actionType <= CB2PlayerActionType.afterShot_sad_02;
    }

    public static bool IsGKDiving(this CB2PlayerActionType actionType) => actionType == CB2PlayerActionType.gk_diving_L || actionType == CB2PlayerActionType.gk_diving_R;
}

