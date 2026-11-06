using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Shorts {
    [CreateAssetMenu(fileName = "GameListTimeline", menuName = "FinalFlow/Table/GameListTimeline")]
    public class GameListTimeline : FinalFlow.Table.TableData<GameListTimelineRow> { }

    [System.Serializable]
    public class GameListTimelineRow
    {
        public int seq;
        public int game_1;
        public int game_2;
        public int game_3;
                
    }
}