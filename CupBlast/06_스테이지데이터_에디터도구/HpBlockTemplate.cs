using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "CupBlast/HP Block Template", fileName = "HpBlockTemplate")]
public class HpBlockTemplate : ScriptableObject
{
    [Header("Identity")]
    public string TemplateId = "hp_template";
    public HpBlockKind Kind = HpBlockKind.Color;

    [Header("Visual")]
    public GameObject ViewPrefab;
    public Vector3 ViewOffset = Vector3.zero;
    [Tooltip("활성화 시 HP 그룹 AABB에 맞춰 프리팹을 자동 스케일링.")]
    public bool FitViewToGroupBounds = true;
    [Tooltip("뷰 회전 보정(Euler). 템플릿 배치 회전에 추가로 적용.")]
    public Vector3 ViewEulerOffset = Vector3.zero;
    [Tooltip("최종 스케일 배율(1,1,1 = 원본).")]
    public Vector3 ViewScaleMultiplier = Vector3.one;

    [Header("Shape")]
    [Tooltip("Anchor 기준 점유 셀 목록")]
    public List<Vector2Int> OccupiedCells = new() { Vector2Int.zero };
    [Tooltip("Anchor 기준 피격 판정 셀 목록")]
    public List<Vector2Int> DamageableCells = new() { Vector2Int.zero };
}

[System.Serializable]
public class PlacedHpTemplateDef
{
    public HpBlockTemplate Template;
    public Vector2Int AnchorGridPos;
    [Range(0, 3)] public int RotationQuarterTurns;
    public int HpGroupId = -1;
    public int MaxHpOverride = 3;
    public bool DamageByAnyColor = false;
    public int DamageColorIndex = 0;
}
