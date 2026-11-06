// FM24 UI 진입 | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: FM24_Backup/Assets/Scripts/UI/ChainUICurrentTurn.cs
// 읽는 순서: 포메이션 준비 await → 재계산 → 재개
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 1347-1386행
    public async void OnClickGoIndex(int index)
    {
        Debug.Log("[Instruction] OnClickGoIndex started");
        InstructionTransition.SetActive(true);
        TurnManager.Instance.IsOnGameSkip = true;
        InstructionLoadingBar.fillAmount = 0f;

        if (duration < 3f)
        {
            duration = 3f;
        }

        // 포메이션 변경이 있었는지 정확히 확인하고 새로운 Turn 데이터 로드
        var managerInstructionPage = UIManager.Instance.subPageManager.GetComponent<SubPageManager>()
            .GetComponentInChildren<ManagerInstructionPage>(true);

        if (managerInstructionPage != null && managerInstructionPage.HasFormationChanged())
        {
            // 포메이션이 변경된 경우 새로운 포메이션의 Turn 데이터 로드
            FormationType newFormation = managerInstructionPage.GetChangedFormation();
            Debug.Log($"[Instruction] Loading new formation turns for: {newFormation}");
            await managerInstructionPage.LoadNewFormationTurnsAsync(newFormation);
        }

        // 모든 변경사항(포메이션, 교체, 강도)에 대해 ReSimulation 실행
        ChainSimulator.Instance.ReSimulation(index);

        InGameTimer.Instance.AddTimer(duration + 0.1f,
                    onComplete: () =>
                    {
                        InstructionTransition.SetActive(false);
                        UIManager.Instance.ShowAndHideTransition(false, true);
                        TurnManager.Instance.ResumeGame();
                        Debug.Log("[Instruction] OnClickGoIndex completed");
                    },
                    onUpdate: (remainingTime) =>
                    {
                        InstructionLoadingBar.fillAmount = 1 - (remainingTime / duration);
                    });
    }
