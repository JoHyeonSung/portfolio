// FM24 재계산 | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: FM24_Backup/Assets/Scripts/Chain/ChainSimulator.cs
// 읽는 순서: UI 호출 뒤 계산과 상태·결과 갱신
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 728-762행
                var skillId = player.stat.S_SKILL;
                SetPlayerSkillIndex(player, skillId);
            }
        }

        foreach (var player in TeamManager.Instance.OpponentPlayers)
        {
            if (player.skillActiveIndex >= index)
            {
                var skillId = player.stat.S_SKILL;
                SetPlayerSkillIndex(player, skillId, true);
            }
        }
        #endregion

        #region 체인 시뮬레이션
        // 체인 시뮬레이션
        List<string> debugString = new List<string>();
        SaveStamina();

        ChainSimulate(out debugString, index);
        int deleteCount = chainHighlightIndex.Count(x => x >= index);
        chainHighlightIndex.RemoveAll((x) => x >= index);
        chainHighlightPoint.Clear();

        SetSubPlayerStamina();

        RestoreShift(index);
        ChainSimulateActiveSkill(index);
        RestoreStamina();
        GetHighlight(deleteCount, index);
        SetMatchResult(index);
        SetChainToTurnManager(index);
        #endregion
    }
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 1483-1584행
    public void SaveStamina()
    {
        restoreStaminas.Clear();

        foreach (var player in TeamManager.Instance.PlayersWithSubs)
        {
            restoreStaminas.Add(new RestoreStamina()
            {
                player = player,
                stamina = player.stamina
            });
        }
    }

    public void SaveStaminaMap(int index)
    {
        List<RestoreStamina> restoreStaminas = new List<RestoreStamina>();

        if (restoreStaminaMap.ContainsKey(index))
        {
            restoreStaminaMap[index].Clear();
            restoreStaminas = restoreStaminaMap[index];
        }

        foreach (var player in TeamManager.Instance.PlayersWithSubs)
        {
            restoreStaminas.Add(new RestoreStamina()
            {
                player = player,
                stamina = player.stamina
            });
        }

        restoreStaminaMap[index] = restoreStaminas; // Add → 대입으로 변경
    }

    public void GetStaminaFromMap(int index, Player player)
    {
        if (restoreStaminaMap.ContainsKey(index))
        {
            var restoreStamina = restoreStaminaMap[index].Find(x => x.player == player);
            if (restoreStamina != null)
            {
                player.stamina = restoreStamina.stamina;
            }
        }
        else
        {
#if UNITY_EDITOR
            Debug.LogError($"Stamina map does not contain index {index}");
#endif
        }
    }

    public void SetSubPlayerStamina()
    {
        matchResult.InitSubPlayersStamina();
        for (int i = 0; i < TeamManager.Instance.HomeShiftInstances.Count; i++)
        {
            var instance = TeamManager.Instance.HomeShiftInstances[i];
            var target = TeamManager.Instance.GetPlayerById(instance.InPlayerId);
            if (target != null)
            {
                matchResult.subPlayerStaminaList[instance.InPlayerId] = target.StaminaPenalty;
            }
        }
    }

    public void RestoreStamina()
    {
        foreach (var item in restoreStaminas)
        {
            item.player.stamina = item.stamina;
        }
    }

    public void RestoreShift(int index = 0)
    {
        for (int i = 0; i < homeShiftInstances.Count; i++)
        {
            var instance = homeShiftInstances[i];
            if (instance.index < index)
                continue;
            instance.outPlayer.stat = instance.outPlayerStat;
            instance.outPlayer.stamina = instance.outPlayerStamina;
            instance.outPlayer.skillActiveIndex = instance.outPlayerSkillActiveIndex;
            instance.outPlayer.skillCount = instance.outPlayerSkillCount;
            instance.outPlayer.skillSimulateCount = instance.outPlayerSkillSimulateCount;

        }
        for (int i = 0; i < awayShiftInstances.Count; i++)
        {
            var instance = awayShiftInstances[i];
            if (instance.index < index)
                continue;
            instance.outPlayer.stat = instance.outPlayerStat;
            instance.outPlayer.stamina = instance.outPlayerStamina;
            instance.outPlayer.skillActiveIndex = instance.outPlayerSkillActiveIndex;
            instance.outPlayer.skillCount = instance.outPlayerSkillCount;
            instance.outPlayer.skillSimulateCount = instance.outPlayerSkillSimulateCount;

        }
