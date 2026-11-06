using UnityEngine;

namespace CupBlast
{
    public class Wall : MonoBehaviour
    {
        public SpriteRenderer wall;
        public SpriteRenderer wallchild;
        [Header("==긴 자물쇠 부분==")]
        public bool IsLongKey = false;  //== 긴자물쇠 ==
        public bool IsLongKeyHeader = false;    //== 긴 자물쇠 머리 부분 ==
        public bool IsLongKeySetUpStone = false;    //== 긴 자물쇠 중 돌 부분 ==
        public DirectionType IsLongKeyDirType; //== 긴 자물쇠 방향 == 

        //== 스테이지 벽 컬러 입히기 ==
        public void SetColorizeWall(DifficultyType type)
        {
            var prop = GameManager.Instance.stageColorize.inGameDifficultyProperty;

            Color wallColor = type switch
            {
                DifficultyType.Hard => prop.hardLevel.wallColor,
                DifficultyType.VeryHard => prop.veryHardLevel.wallColor,
                _ => prop.normalLevel.wallColor,
            };

            Color wallchildColor = type switch
            {
                DifficultyType.Hard => prop.hardLevel.wallchildColor,
                DifficultyType.VeryHard => prop.veryHardLevel.wallchildColor,
                _=> prop.normalLevel.wallchildColor,
            };

            if (wall != null) wall.color = wallColor;
            if (wallchild != null) wallchild.color = wallchildColor;
        }

        public void SetLongKey(CellEntry db)
        {
            IsLongKey = db.IsKey;
            IsLongKeyHeader = db.IskeyHeader;
            IsLongKeySetUpStone = db.IsKeySetUpStone;
            IsLongKeyDirType = db.IsKeyDirType;
        }
    }
}
