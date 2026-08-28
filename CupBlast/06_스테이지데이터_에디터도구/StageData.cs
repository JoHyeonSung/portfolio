using System.Collections.Generic;
using CupBlast;
using UnityEngine;

// ================================================================
//  StageData — 스테이지 하나를 정의하는 ScriptableObject.
//
//  에디터 툴(StageEditorWindow)에서 생성/편집하고,
//  런타임에 BlockManager.LoadStage()가 읽어서 NativeArray를 구성.
//
//  [Create] 메뉴: Assets > CupBlast > Stage Data
// ================================================================
[CreateAssetMenu(menuName = "CupBlast/Stage Data", fileName = "Stage_000")]
public class StageData : ScriptableObject
{
    [Header("기본 정보")]
    public int StageId;
    public string StageName;

    [Header("그리드 설정")]
    [Tooltip("그리드 원점 (월드 좌표)")]
    // GridOrigin.y = 레일에서 첫 번째 행 중심까지의 거리.
    // 미러 사용 시 (cellSize.y + cellGap.y) * 0.5 = 0.35f 로 설정하면
    // 레일 위아래 첫 행이 간격 없이 바로 붙음.
    public Vector3 GridOrigin = new Vector3(-7f, 0.35f, 0f);
    [Tooltip("셀 하나의 크기")]
    public Vector3 CellSize = new Vector3(1.6f, 0.5f, 1f);
    [Tooltip("셀 간격")]
    public Vector3 CellGap = new Vector3(0.2f, 0.2f, 0f);
    [Tooltip("그리드 열 수")]
    public int Cols = 8;
    [Tooltip("그리드 행 수 (레일 위)")]
    public int Rows = 5;
    [Tooltip("레일 Y 좌표 (대칭 기준)")]
    public float RailY = 0f;
    [Tooltip("레일 아래 대칭 배치 여부")]
    public bool MirrorBelow = true;
    
    [Header("볼 설정")]
    [Tooltip("스테이지별 볼 크기 배율 (기본 1)")]
    [Min(0.1f)]
    public float BallScaleRatio = 1f;

    [Header("색상 팔레트 (ColorIndex)")]
    public List<StageColorEntry> ColorPalette = CreateDefaultPalette();

    [Header("배치 데이터")]
    public List<CellDef> Cells = new();
    public List<HpBlockDef> HpBlocks = new();
    public List<CurtainDef> Curtains = new();
    [Tooltip("프리팹 기반 HP 템플릿 배치(신규 워크플로우용).")]
    public List<PlacedHpTemplateDef> PlacedHpTemplates = new();
    [Tooltip("프리팹 기반 커튼 템플릿 배치.")]
    public List<PlacedCurtainTemplateDef> PlacedCurtainTemplates = new();

    public static List<StageColorEntry> CreateDefaultPalette()
    {
        return new List<StageColorEntry>
        {
            new StageColorEntry
            {
                Name = "Red",
                BallColor = new Color(1f, 0.27f, 0.4f, 1f),
                BlockBaseColor = new Color(1f, 0.27f, 0.4f, 1f),
                BlockShadeColor = new Color(0.75f, 0.18f, 0.30f, 1f),
                BlockHdrColor = new Color(1.8f, 0.55f, 0.75f, 1f),
            },
            new StageColorEntry
            {
                Name = "Blue",
                BallColor = new Color(0f, 0.8f, 1f, 1f),
                BlockBaseColor = new Color(0f, 0.8f, 1f, 1f),
                BlockShadeColor = new Color(0f, 0.45f, 0.65f, 1f),
                BlockHdrColor = new Color(0.35f, 1.7f, 2f, 1f),
            },
            new StageColorEntry
            {
                Name = "Yellow",
                BallColor = new Color(1f, 0.8f, 0f, 1f),
                BlockBaseColor = new Color(1f, 0.8f, 0f, 1f),
                BlockShadeColor = new Color(0.68f, 0.52f, 0f, 1f),
                BlockHdrColor = new Color(2f, 1.6f, 0.3f, 1f),
            },
            new StageColorEntry
            {
                Name = "Green",
                BallColor = new Color(0.27f, 1f, 0.53f, 1f),
                BlockBaseColor = new Color(0.27f, 1f, 0.53f, 1f),
                BlockShadeColor = new Color(0.16f, 0.62f, 0.33f, 1f),
                BlockHdrColor = new Color(0.75f, 2f, 1.1f, 1f),
            },
        };
    }
}

[System.Serializable]
public class StageColorEntry
{
    public string Name = "Color";
    public Color BallColor = Color.white;
    public Color BallEmissionColor = Color.white;
    public Color BlockBaseColor = Color.white;
    public Color BlockShadeColor = new Color(0.85f, 0.85f, 0.85f, 1f);
    [ColorUsage(true, true)] public Color BlockHdrColor = new Color(1.2f, 1.2f, 1.2f, 1f);
}

// ================================================================
//  개별 셀 정의
// ================================================================
[System.Serializable]
public class CellDef
{
    [Tooltip("그리드 좌표 (col, row). row 0 = 레일에 가장 가까운 행.")]
    public Vector2Int GridPos;

    [Tooltip("ColorPalette 배열 인덱스")]
    public int ColorIndex;

    public CellType Type = CellType.Normal;

    [Tooltip("HpCell → HpBlockDef.Id, Normal → -1")]
    public int GroupId = -1;

    [Tooltip("해당 HP 그룹이 파괴될 때 나타나는 숨김 일반 블럭. -1이면 사용 안 함.")]
    public int HiddenByHpGroupId = -1;

    [Tooltip("이 셀을 덮고 있는 CurtainDef.Id. -1이면 커튼 없음.")]
    public int CoveredByCurtainId = -1;
}

// ================================================================
//  HP 블럭 그룹 정의 (에디터용 직렬화 데이터)
// ================================================================
[System.Serializable]
public class HpBlockDef
{
    public int Id;
    [Tooltip("최대 HP")]
    public int MaxHp = 3;

    [Tooltip("HP 블럭 종류")]
    public HpBlockKind Kind = HpBlockKind.Color;

    [Tooltip("true면 색상 구분 없이 모든 공에 데미지를 받음")]
    public bool DamageByAnyColor = false;
    [Tooltip("DamageByAnyColor=false일 때 데미지를 줄 수 있는 색상 인덱스 (ColorPalette 기준)")]
    public int DamageColorIndex = 0;

}

// ================================================================
//  커튼 정의 (에디터용 직렬화 데이터)
// ================================================================
[System.Serializable]
public class CurtainDef
{
    public int Id;
    [Tooltip("감시할 색상 인덱스 (ColorPalette 기준)")]
    public int TargetColorIndex;
    [Tooltip("해제에 필요한 해당 색상 블럭 제거 수")]
    public int RequiredCount;

    [Tooltip("커튼이 덮고 있는 Normal/HP 셀 좌표 목록")]
    public List<Vector2Int> CoveredCells = new();
    [Tooltip("커튼이 통째로 덮고 있는 HP 그룹 Id 목록")]
    public List<int> CoveredHpGroupIds = new();

    [Tooltip("커튼 형태 템플릿 (선택 사항)")]
    public CurtainTemplate Template;
}
