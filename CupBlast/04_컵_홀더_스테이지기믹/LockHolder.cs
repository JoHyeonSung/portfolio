using UnityEngine;

namespace CupBlast
{
    public class LockHolder : MonoBehaviour
    {
        private Vector3 cellLocalPos;
        private bool IsOccupied = false;

        //== 자물쇠 포지션 처리함수 GameDirecionProperty에서 OffSet도 설정== 
        public void LockHolderSet(float fScale, float fHeight, float fOffSetX, float fOffSetZ)
        {
            transform.localPosition = new Vector3(transform.localPosition.x + fOffSetX, fHeight, transform.localPosition.z + fOffSetZ);
            transform.localScale = transform.localScale * fScale;
        }
        public void OriginalLockLocalPos(Vector3 pos)

        {
            cellLocalPos = new Vector3(pos.x, pos.y, pos.z);
        }

        public Vector3 GetOriginalLockLocalPos() => cellLocalPos;

        public void SetIsOccupied(bool IsOccupy)
        {
            IsOccupied = IsOccupy;
        }

        public bool GetIsOccupied()
        {
            return IsOccupied;
        }

       
    }
}