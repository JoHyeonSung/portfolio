using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Shorts {
    [CreateAssetMenu(fileName = "GameListBegin", menuName = "FinalFlow/Table/GameListBegin")]
    public class GameListBegin : FinalFlow.Table.TableData<GameListBeginRow> { }

    [System.Serializable]
    public class GameListBeginRow
    {
        public int ID;
                
    }
}