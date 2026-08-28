using UnityEngine;

namespace CupBlast
{
    public class CupHolderSlot : MonoBehaviour
    {
        public CupHolder cupHolder;
        public PipeLine pipeHolder;
        public bool IsSlotB;
        public bool IsSlotA;
        public void SetCupHolder(CupHolder cupholder)
        {
            this.cupHolder = cupholder;
        }

        public void SetPipeHolder(PipeLine pipe)
        {
            pipeHolder = pipe;
        }

        public void SetCupHolderSlotB(bool IsActive)
        {
            IsSlotB = IsActive;
            IsSlotA = !IsActive;
        }

        public bool GetIsSlotA()=> IsSlotA;
        public bool GetIsSlotB()=> IsSlotB;

        public CupHolder GetCupHolder()=> cupHolder;
    }
}
