using UnityEngine;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;

public class ChainSimulatorLoadTest : MonoBehaviour
{
    private const int MAX_FORMATION_PATTERN_COUNT = 25;
    private const int MAX_NORMAL_PATTERN_COUNT = 25;
    private const int MIN_NORMAL_PATTERN_COUNT = 20;

    [SerializeField] private List<ChainData> chains = new List<ChainData>();
    #if UNITY_EDITOR
    [SerializeField] private List<List<BranchCalculateData>> branchCalculateDatas = new List<List<BranchCalculateData>>();
    #endif
    
    [SerializeField] private List<Turn> testTurns = new List<Turn>();
    [SerializeField] private int formationId = 1;
    [SerializeField] private bool isDebug = true;

    private ChainManagerBehaviour chainManager;

    private void Start()
    {
        chainManager = ChainManagerBehaviour.Instance;
        LoadTest();
    }

    private async void LoadTest()
    {
        // 포메이션 체인 데이터 로드 (동기)
        LoadFormationChainData();
        
        // 일반 체인 데이터 로드 (동기)
        LoadNormalChainData();

        // Turn 데이터 비동기 로드
        await LoadTurnsAsync();

        if (isDebug)
        {
            Debug.Log($"Total loaded chains: {chains.Count}");
            Debug.Log($"Total loaded turns: {testTurns.Count}");
        }
    }

    private void LoadFormationChainData()
    {
        var formationChains = ChainData.Get(CHAINTYPE.Formation)
            .Where(x => x.FORMATION_ID == formationId)
            .ToList();
        
        chains.AddRange(formationChains);

        if (isDebug)
        {
            Debug.Log($"Loaded formation chains: {formationChains.Count}");
        }
    }

    private void LoadNormalChainData()
    {
        var normalChains = ChainData.Get(CHAINTYPE.Normal)
            .Where(x => x.FORMATION_ID == 0)
            .ToList();
            
        chains.AddRange(normalChains);

        if (isDebug)
        {
            Debug.Log($"Loaded normal chains: {normalChains.Count}");
        }
    }

    private async Task LoadTurnsAsync()
    {
        foreach (var chain in chains)
        {
            var turn = await chainManager.GetTurnAsync(chain.ID);
            if (turn != null)
            {
                testTurns.Add(turn);
            }
        }
    }

    private void OnDestroy()
    {
        // 리소스 해제
        if (chainManager != null)
        {
            chainManager.ReleaseAllTurns();
        }
    }
} 