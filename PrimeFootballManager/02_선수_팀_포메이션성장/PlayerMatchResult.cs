public class PlayerMatchResult
{
    public int shootCount;
    public int successPassCount;
    public int passCount;
    public int successDribbleCount;
    public int dribbleCount;
    // 태클 수비 성공
    public int successTackleCount;
    public int tackleCount;
    // 몸싸움 성공
    public int successShoulderChargeCount;
    public int shoulderChargeCount;
    // 가로채기 성공
    public int successInterceptCount;
    public int interceptCount;
    public int successPKCount;
    public int pkCount;
    public int yellowCardCount;
    public int redCardCount;

    public int gkDeffenseCount;
    public int gkSaveCount;

    public int goalCount;
    public int assistCount;
    public int validShotCount;
    public int freeKickCount;
    public int successFreeKickCount;
    public int cornerKickCount;
    public int successCornerKickCount;
    public int freeKickDefenseCount;
    public int freeKickSuccessDefenseCount;
    public int penaltyDefenseCount;
    public int penaltySuccessDefenseCount;

    public float matchRating;

    public int failCount;

    public float PassRate => passCount == 0 ? 0 : (float)successPassCount / passCount * 100f;
    public float DribbleRate => dribbleCount == 0 ? 0 : (float)successDribbleCount / dribbleCount * 100f;
    public float TackleRate => tackleCount == 0 ? 0 : (float)successTackleCount / tackleCount * 100f;
    public float ShoulderChargeRate => shoulderChargeCount == 0 ? 0 : (float)successShoulderChargeCount / shoulderChargeCount * 100f;
    public float InterceptRate => interceptCount == 0 ? 0 : (float)successInterceptCount / interceptCount * 100f;
    public float PKRate => pkCount == 0 ? 0 : (float)successPKCount / pkCount * 100f;

    #region 플레이어 기록용 데이터
    public int massagePassCount;
    public int massageSuccessPassCount;
    public int massageDribbleCount;
    public int massageSuccessDribbleCount;
    public int massageTackleCount;
    public int massageSuccessTackleCount;
    public int massageShoulderChargeCount;
    public int massageSuccessShoulderChargeCount;
    public int massageInterceptCount;
    public int massageSuccessInterceptCount;

    public float MassagePassRate => massagePassCount == 0 ? 0 : (float)massageSuccessPassCount / massagePassCount * 100f;
    public float MassageDribbleRate => massageDribbleCount == 0 ? 0 : (float)massageSuccessDribbleCount / massageDribbleCount * 100f;
    public float MassageTackleRate => massageTackleCount == 0 ? 0 : (float)massageSuccessTackleCount / massageTackleCount * 100f;
    public float MassageShoulderChargeRate => massageShoulderChargeCount == 0 ? 0 : (float)massageSuccessShoulderChargeCount / massageShoulderChargeCount * 100f;
    public float MassageInterceptRate => massageInterceptCount == 0 ? 0 : (float)massageSuccessInterceptCount / massageInterceptCount * 100f;
    #endregion

    public void Reset()
    {
        shootCount = 0;
        successPassCount = 0;
        passCount = 0;
        successDribbleCount = 0;
        dribbleCount = 0;
        successTackleCount = 0;
        tackleCount = 0;
        successShoulderChargeCount = 0;
        shoulderChargeCount = 0;
        successInterceptCount = 0;
        interceptCount = 0;
        successPKCount = 0;
        pkCount = 0;
        yellowCardCount = 0;
        redCardCount = 0;

        gkDeffenseCount = 0;
        gkSaveCount = 0;

        goalCount = 0;
        assistCount = 0;

        validShotCount = 0;
        freeKickCount = 0;
        successFreeKickCount = 0;
        cornerKickCount = 0;
        successCornerKickCount = 0;
        freeKickDefenseCount = 0;
        freeKickSuccessDefenseCount = 0;
        penaltyDefenseCount = 0;
        penaltySuccessDefenseCount = 0;

        massagePassCount = 0;
        massageSuccessPassCount = 0;
        massageDribbleCount = 0;
        massageSuccessDribbleCount = 0;
        massageTackleCount = 0;
        massageSuccessTackleCount = 0;
        massageShoulderChargeCount = 0;
        massageSuccessShoulderChargeCount = 0;
        massageInterceptCount = 0;
        massageSuccessInterceptCount = 0;

        matchRating = 0;
        failCount = 0;
    }

    public void SetMassageData(PlayerPositionInBranch position)
    {
        SetMassagePassData(position);
        SetMassageDribbleData(position);
        SetMassageTackleData(position);
        SetMassageShoulderChargeData(position);
        SetMassageInterceptData(position);
    }

    public void SetMassagePassData(PlayerPositionInBranch position)
    {
        // 패스 시도횟수
        int maxPassCount = 0;
        float successPassRate = 0f;
        if (position.IsAttacker())
        {
            maxPassCount = UnityEngine.Random.Range(20, 40);
            switch (successPassCount)
            {
                case 0:
                    successPassRate = UnityEngine.Random.Range(0.5f, 0.53f);
                    break;
                case 1:
                    successPassRate = UnityEngine.Random.Range(0.54f, 0.6f);
                    break;
                case 2:
                    successPassRate = UnityEngine.Random.Range(0.61f, 0.7f);
                    break;
                case 3:
                    successPassRate = UnityEngine.Random.Range(0.71f, 0.8f);
                    break;
                case 4:
                    successPassRate = UnityEngine.Random.Range(0.81f, 0.82f);
                    break;
                case 5:
                    successPassRate = UnityEngine.Random.Range(0.83f, 0.84f);
                    break;
                case 6:
                    successPassRate = UnityEngine.Random.Range(0.85f, 0.86f);
                    break;
                case 7:
                    successPassRate = UnityEngine.Random.Range(0.87f, 0.88f);
                    break;
                case 8:
                    successPassRate = UnityEngine.Random.Range(0.89f, 0.9f);
                    break;
                case 9:
                    successPassRate = UnityEngine.Random.Range(0.91f, 0.92f);
                    break;
                case 10:
                    successPassRate = UnityEngine.Random.Range(0.93f, 0.94f);
                    break;
                default:
                    successPassRate = UnityEngine.Random.Range(0.93f, 0.94f);
                    break;
            }
        }
        else if (position.IsMidfielder())
        {
            maxPassCount = UnityEngine.Random.Range(50, 70);
            switch (successPassCount)
            {
                case 0:
                    successPassRate = UnityEngine.Random.Range(0.6f, 0.62f);
                    break;
                case 1:
                    successPassRate = UnityEngine.Random.Range(0.63f, 0.7f);
                    break;
                case 2:
                    successPassRate = UnityEngine.Random.Range(0.71f, 0.75f);
                    break;
                case 3:
                    successPassRate = UnityEngine.Random.Range(0.76f, 0.8f);
                    break;
                case 4:
                    successPassRate = UnityEngine.Random.Range(0.81f, 0.85f);
                    break;
                case 5:
                    successPassRate = UnityEngine.Random.Range(0.86f, 0.87f);
                    break;
                case 6:
                    successPassRate = UnityEngine.Random.Range(0.88f, 0.89f);
                    break;
                case 7:
                    successPassRate = UnityEngine.Random.Range(0.9f, 0.91f);
                    break;
                case 8:
                    successPassRate = UnityEngine.Random.Range(0.92f, 0.93f);
                    break;
                case 9:
                    successPassRate = UnityEngine.Random.Range(0.94f, 0.95f);
                    break;
                case 10:
                    successPassRate = UnityEngine.Random.Range(0.96f, 0.97f);
                    break;
                default:
                    successPassRate = UnityEngine.Random.Range(0.96f, 0.97f);
                    break;
            }
        }
        else if (position.IsDefender())
        {
            maxPassCount = UnityEngine.Random.Range(60, 80);
            switch (successPassCount)
            {
                case 0:
                    successPassRate = UnityEngine.Random.Range(0.62f, 0.64f);
                    break;
                case 1:
                    successPassRate = UnityEngine.Random.Range(0.65f, 0.72f);
                    break;
                case 2:
                    successPassRate = UnityEngine.Random.Range(0.73f, 0.77f);
                    break;
                case 3:
                    successPassRate = UnityEngine.Random.Range(0.78f, 0.82f);
                    break;
                case 4:
                    successPassRate = UnityEngine.Random.Range(0.83f, 0.87f);
                    break;
                case 5:
                    successPassRate = UnityEngine.Random.Range(0.88f, 0.89f);
                    break;
                case 6:
                    successPassRate = UnityEngine.Random.Range(0.9f, 0.91f);
                    break;
                case 7:
                    successPassRate = UnityEngine.Random.Range(0.92f, 0.93f);
                    break;
                case 8:
                    successPassRate = UnityEngine.Random.Range(0.94f, 0.95f);
                    break;
                case 9:
                    successPassRate = UnityEngine.Random.Range(0.96f, 0.97f);
                    break;
                case 10:
                    successPassRate = UnityEngine.Random.Range(0.98f, 0.99f);
                    break;
                default:
                    successPassRate = UnityEngine.Random.Range(0.98f, 0.99f);
                    break;
            }
        }
        else if (position == PlayerPositionInBranch.GK)
        {
            maxPassCount = UnityEngine.Random.Range(20, 35);
            switch (successPassCount)
            {
                case 0:
                    successPassRate = UnityEngine.Random.Range(0.55f, 0.58f);
                    break;
                case 1:
                    successPassRate = UnityEngine.Random.Range(0.59f, 0.6f);
                    break;
                case 2:
                    successPassRate = UnityEngine.Random.Range(0.61f, 0.62f);
                    break;
                case 3:
                    successPassRate = UnityEngine.Random.Range(0.63f, 0.64f);
                    break;
                case 4:
                    successPassRate = UnityEngine.Random.Range(0.65f, 0.66f);
                    break;
                case 5:
                    successPassRate = UnityEngine.Random.Range(0.67f, 0.68f);
                    break;
                case 6:
                    successPassRate = UnityEngine.Random.Range(0.69f, 0.7f);
                    break;
                case 7:
                    successPassRate = UnityEngine.Random.Range(0.71f, 0.72f);
                    break;
                case 8:
                    successPassRate = UnityEngine.Random.Range(0.73f, 0.74f);
                    break;
                case 9:
                    successPassRate = UnityEngine.Random.Range(0.75f, 0.76f);
                    break;
                case 10:
                    successPassRate = UnityEngine.Random.Range(0.77f, 0.78f);
                    break;
                default:
                    successPassRate = UnityEngine.Random.Range(0.77f, 0.78f);
                    break;
            }
        }

        this.massagePassCount = maxPassCount;
        this.massageSuccessPassCount = (int)(maxPassCount * successPassRate);
    }

    public void SetMassageDribbleData(PlayerPositionInBranch position)
    {
        if (position.IsAttacker())
        {
            switch (successDribbleCount)
            {
                case 0:
                    this.massageDribbleCount = 2;
                    this.massageSuccessDribbleCount = 1;
                    break;
                case 1:
                    this.massageDribbleCount = 3;
                    this.massageSuccessDribbleCount = 2;
                    break;
                case 2:
                    this.massageDribbleCount = 5;
                    this.massageSuccessDribbleCount = 3;
                    break;
                case 3:
                    this.massageDribbleCount = 6;
                    this.massageSuccessDribbleCount = 4;
                    break;
                case 4:
                    this.massageDribbleCount = 7;
                    this.massageSuccessDribbleCount = 5;
                    break;
                case 5:
                    this.massageDribbleCount = 8;
                    this.massageSuccessDribbleCount = 6;
                    break;
                case 6:
                    this.massageDribbleCount = 9;
                    this.massageSuccessDribbleCount = 7;
                    break;
                case 7:
                    this.massageDribbleCount = 10;
                    this.massageSuccessDribbleCount = 8;
                    break;
                case 8:
                    this.massageDribbleCount = 11;
                    this.massageSuccessDribbleCount = 9;
                    break;
                case 9:
                    this.massageDribbleCount = 11;
                    this.massageSuccessDribbleCount = 9;
                    break;
                case 10:
                    this.massageDribbleCount = 12;
                    this.massageSuccessDribbleCount = 10;
                    break;
                default:
                    this.massageDribbleCount = 12;
                    this.massageSuccessDribbleCount = 10;
                    break;
            }
        }
        else if (position.IsMidfielder())
        {
            switch (successDribbleCount)
            {
                case 0:
                    this.massageDribbleCount = 3;
                    this.massageSuccessDribbleCount = 2;
                    break;
                case 1:
                    this.massageDribbleCount = 5;
                    this.massageSuccessDribbleCount = 3;
                    break;
                case 2:
                    this.massageDribbleCount = 6;
                    this.massageSuccessDribbleCount = 4;
                    break;
                case 3:
                    this.massageDribbleCount = 8;
                    this.massageSuccessDribbleCount = 5;
                    break;
                case 4:
                    this.massageDribbleCount = 8;
                    this.massageSuccessDribbleCount = 6;
                    break;
                case 5:
                    this.massageDribbleCount = 9;
                    this.massageSuccessDribbleCount = 7;
                    break;
                case 6:
                    this.massageDribbleCount = 12;
                    this.massageSuccessDribbleCount = 8;
                    break;
                case 7:
                    this.massageDribbleCount = 12;
                    this.massageSuccessDribbleCount = 9;
                    break;
                case 8:
                    this.massageDribbleCount = 12;
                    this.massageSuccessDribbleCount = 9;
                    break;
                case 9:
                    this.massageDribbleCount = 12;
                    this.massageSuccessDribbleCount = 9;
                    break;
                case 10:
                    this.massageDribbleCount = 12;
                    this.massageSuccessDribbleCount = 10;
                    break;
                default:
                    this.massageDribbleCount = 12;
                    this.massageSuccessDribbleCount = 10;
                    break;
            }
        }
        else if (position.IsDefender())
        {
            switch (successDribbleCount)
            {
                case 0:
                    this.massageDribbleCount = 1;
                    this.massageSuccessDribbleCount = 0;
                    break;
                case 1:
                    this.massageDribbleCount = 2;
                    this.massageSuccessDribbleCount = 1;
                    break;
                case 2:
                    this.massageDribbleCount = 3;
                    this.massageSuccessDribbleCount = 2;
                    break;
                case 3:
                    this.massageDribbleCount = 4;
                    this.massageSuccessDribbleCount = 3;
                    break;
                case 4:
                    this.massageDribbleCount = 4;
                    this.massageSuccessDribbleCount = 3;
                    break;
                case 5:
                    this.massageDribbleCount = 4;
                    this.massageSuccessDribbleCount = 3;
                    break;
                case 6:
                    this.massageDribbleCount = 5;
                    this.massageSuccessDribbleCount = 4;
                    break;
                case 7:
                    this.massageDribbleCount = 5;
                    this.massageSuccessDribbleCount = 4;
                    break;
                case 8:
                    this.massageDribbleCount = 5;
                    this.massageSuccessDribbleCount = 4;
                    break;
                case 9:
                    this.massageDribbleCount = 6;
                    this.massageSuccessDribbleCount = 5;
                    break;
                case 10:
                    this.massageDribbleCount = 6;
                    this.massageSuccessDribbleCount = 5;
                    break;
                default:
                    this.massageDribbleCount = 6;
                    this.massageSuccessDribbleCount = 5;
                    break;
            }
        }
        else if (position == PlayerPositionInBranch.GK)
        {
            // 골키퍼는 드리블을 시도하지 않음
            this.massageDribbleCount = 0;
            this.massageSuccessDribbleCount = 0;
        }
    }

    public void SetMassageTackleData(PlayerPositionInBranch position)
    {
        if (position.IsAttacker())
        {
            switch (successTackleCount)
            {
                case 0:
                    this.massageTackleCount = 1;
                    this.massageSuccessTackleCount = 0;
                    break;
                case 1:
                    this.massageTackleCount = 3;
                    this.massageSuccessTackleCount = 1;
                    break;
                case 2:
                case 3:
                case 4:
                case 5:
                case 6:
                    this.massageTackleCount = 4;
                    this.massageSuccessTackleCount = 2;
                    break;
                case 7:
                case 8:
                case 9:
                case 10:
                    this.massageTackleCount = 5;
                    this.massageSuccessTackleCount = 3;
                    break;
                default:
                    this.massageTackleCount = 5;
                    this.massageSuccessTackleCount = 3;
                    break;
            }
        }
        else if (position.IsMidfielder())
        {
            switch (successTackleCount)
            {
                case 0:
                case 1:
                    this.massageTackleCount = 2;
                    this.massageSuccessTackleCount = 1;
                    break;
                case 2:
                    this.massageTackleCount = 3;
                    this.massageSuccessTackleCount = 2;
                    break;
                case 3:
                    this.massageTackleCount = 4;
                    this.massageSuccessTackleCount = 3;
                    break;
                case 4:
                case 5:
                case 6:
                    this.massageTackleCount = 5;
                    this.massageSuccessTackleCount = 4;
                    break;
                case 7:
                case 8:
                case 9:
                case 10:
                    this.massageTackleCount = 6;
                    this.massageSuccessTackleCount = 5;
                    break;
                default:
                    this.massageTackleCount = 6;
                    this.massageSuccessTackleCount = 5;
                    break;
            }
        }
        else if (position.IsDefender())
        {
            switch (successTackleCount)
            {
                case 0:
                    this.massageTackleCount = 2;
                    this.massageSuccessTackleCount = 1;
                    break;
                case 1:
                    this.massageTackleCount = 3;
                    this.massageSuccessTackleCount = 2;
                    break;
                case 2:
                    this.massageTackleCount = 4;
                    this.massageSuccessTackleCount = 3;
                    break;
                case 3:
                    this.massageTackleCount = 5;
                    this.massageSuccessTackleCount = 4;
                    break;
                case 4:
                    this.massageTackleCount = 6;
                    this.massageSuccessTackleCount = 5;
                    break;
                case 5:
                    this.massageTackleCount = 7;
                    this.massageSuccessTackleCount = 6;
                    break;
                case 6:
                    this.massageTackleCount = 8;
                    this.massageSuccessTackleCount = 7;
                    break;
                case 7:
                case 8:
                case 9:
                case 10:
                    this.massageTackleCount = 9;
                    this.massageSuccessTackleCount = 8;
                    break;
                default:
                    this.massageTackleCount = 9;
                    this.massageSuccessTackleCount = 8;
                    break;
            }
        }
        else if (position == PlayerPositionInBranch.GK)
        {
            // 골키퍼는 태클을 시도하지 않음
            this.massageTackleCount = 0;
            this.massageSuccessTackleCount = 0;
        }
    }

    public void SetMassageShoulderChargeData(PlayerPositionInBranch position)
    {
        if (position.IsAttacker())
        {
            switch (successShoulderChargeCount)
            {
                case 0:
                    this.massageShoulderChargeCount = 2;
                    this.massageSuccessShoulderChargeCount = 1;
                    break;
                case 1:
                    this.massageShoulderChargeCount = 4;
                    this.massageSuccessShoulderChargeCount = 2;
                    break;
                case 2:
                    this.massageShoulderChargeCount = 5;
                    this.massageSuccessShoulderChargeCount = 3;
                    break;
                case 3:
                case 4:
                case 5:
                    this.massageShoulderChargeCount = 6;
                    this.massageSuccessShoulderChargeCount = 4;
                    break;
                case 6:
                case 7:
                case 8:
                    this.massageShoulderChargeCount = 7;
                    this.massageSuccessShoulderChargeCount = 5;
                    break;
                case 9:
                case 10:
                    this.massageShoulderChargeCount = 7;
                    this.massageSuccessShoulderChargeCount = 6;
                    break;
                default:
                    this.massageShoulderChargeCount = 7;
                    this.massageSuccessShoulderChargeCount = 6;
                    break;
            }
        }
        else if (position.IsMidfielder())
        {
            switch (successShoulderChargeCount)
            {
                case 0:
                    this.massageShoulderChargeCount = 5;
                    this.massageSuccessShoulderChargeCount = 3;
                    break;
                case 1:
                    this.massageShoulderChargeCount = 6;
                    this.massageSuccessShoulderChargeCount = 4;
                    break;
                case 2:
                    this.massageShoulderChargeCount = 6;
                    this.massageSuccessShoulderChargeCount = 5;
                    break;
                case 3:
                case 4:
                case 5:
                    this.massageShoulderChargeCount = 8;
                    this.massageSuccessShoulderChargeCount = 6;
                    break;
                case 6:
                case 7:
                case 8:
                    this.massageShoulderChargeCount = 9;
                    this.massageSuccessShoulderChargeCount = 7;
                    break;
                case 9:
                case 10:
                    this.massageShoulderChargeCount = 9;
                    this.massageSuccessShoulderChargeCount = 8;
                    break;
                default:
                    this.massageShoulderChargeCount = 9;
                    this.massageSuccessShoulderChargeCount = 8;
                    break;
            }
        }
        else if (position.IsDefender())
        {
            switch (successShoulderChargeCount)
            {
                case 0:
                    this.massageShoulderChargeCount = 6;
                    this.massageSuccessShoulderChargeCount = 4;
                    break;
                case 1:
                    this.massageShoulderChargeCount = 7;
                    this.massageSuccessShoulderChargeCount = 5;
                    break;
                case 2:
                    this.massageShoulderChargeCount = 8;
                    this.massageSuccessShoulderChargeCount = 6;
                    break;
                case 3:
                case 4:
                case 5:
                    this.massageShoulderChargeCount = 9;
                    this.massageSuccessShoulderChargeCount = 7;
                    break;
                case 6:
                case 7:
                case 8:
                    this.massageShoulderChargeCount = 9;
                    this.massageSuccessShoulderChargeCount = 8;
                    break;
                case 9:
                case 10:
                    this.massageShoulderChargeCount = 10;
                    this.massageSuccessShoulderChargeCount = 9;
                    break;
                default:
                    this.massageShoulderChargeCount = 10;
                    this.massageSuccessShoulderChargeCount = 9;
                    break;
            }
        }
        else if (position == PlayerPositionInBranch.GK)
        {
            this.massageShoulderChargeCount = 0;
            this.massageSuccessShoulderChargeCount = 0;
        }
    }

    public void SetMassageInterceptData(PlayerPositionInBranch position)
    {
        if (position.IsAttacker())
        {
            switch (successInterceptCount)
            {
                case 0:
                    this.massageInterceptCount = 1;
                    this.massageSuccessInterceptCount = 0;
                    break;
                case 1:
                    this.massageInterceptCount = 5;
                    this.massageSuccessInterceptCount = 1;
                    break;
                case 2:
                case 3:
                case 4:
                case 5:
                case 6:
                    this.massageInterceptCount = 6;
                    this.massageSuccessInterceptCount = 2;
                    break;
                case 7:
                case 8:
                case 9:
                case 10:
                    this.massageInterceptCount = 7;
                    this.massageSuccessInterceptCount = 3;
                    break;
                default:
                    this.massageInterceptCount = 7;
                    this.massageSuccessInterceptCount = 3;
                    break;
            }
        }
        else if (position.IsMidfielder())
        {
            switch (successInterceptCount)
            {
                case 0:
                case 1:
                    this.massageInterceptCount = 3;
                    this.massageSuccessInterceptCount = 1;
                    break;
                case 2:
                    this.massageInterceptCount = 4;
                    this.massageSuccessInterceptCount = 2;
                    break;
                case 3:
                    this.massageInterceptCount = 6;
                    this.massageSuccessInterceptCount = 3;
                    break;
                case 4:
                case 5:
                case 6:
                    this.massageInterceptCount = 7;
                    this.massageSuccessInterceptCount = 4;
                    break;
                case 7:
                case 8:
                case 9:
                case 10:
                    this.massageInterceptCount = 8;
                    this.massageSuccessInterceptCount = 5;
                    break;
                default:
                    this.massageInterceptCount = 8;
                    this.massageSuccessInterceptCount = 5;
                    break;
            }
        }
        else if (position.IsDefender())
        {
            switch (successInterceptCount)
            {
                case 0:
                    this.massageInterceptCount = 2;
                    this.massageSuccessInterceptCount = 1;
                    break;
                case 1:
                    this.massageInterceptCount = 4;
                    this.massageSuccessInterceptCount = 2;
                    break;
                case 2:
                    this.massageInterceptCount = 6;
                    this.massageSuccessInterceptCount = 3;
                    break;
                case 3:
                    this.massageInterceptCount = 5;
                    this.massageSuccessInterceptCount = 3;
                    break;
                case 4:
                case 5:
                case 6:
                    this.massageInterceptCount = 6;
                    this.massageSuccessInterceptCount = 4;
                    break;
                case 7:
                case 8:
                case 9:
                case 10:
                    this.massageInterceptCount = 7;
                    this.massageSuccessInterceptCount = 5;
                    break;
                default:
                    this.massageInterceptCount = 7;
                    this.massageSuccessInterceptCount = 5;
                    break;
            }
        }
        else if (position == PlayerPositionInBranch.GK)
        {
            this.massageInterceptCount = 0;
            this.massageSuccessInterceptCount = 0;
        }
    }

    public string GetDebugString()
    {
        string result = "";
        result += $"슈팅: {shootCount}\n";
        result += $"유효슈팅: {validShotCount}\n";
        result += $"골: {goalCount}\n";
        result += $"어시스트: {assistCount}\n";
        result += $"패스: {passCount}\n";
        result += $"패스 성공: {successPassCount}\n";
        result += $"드리블: {dribbleCount}\n";
        result += $"드리블 성공: {successDribbleCount}\n";
        result += $"태클: {tackleCount}\n";
        result += $"태클 성공: {successTackleCount}\n";
        result += $"몸싸움: {shoulderChargeCount}\n";
        result += $"몸싸움 성공: {successShoulderChargeCount}\n";
        result += $"가로채기: {interceptCount}\n";
        result += $"가로채기 성공: {successInterceptCount}\n";
        result += $"프리킥: {freeKickCount}\n";
        result += $"프리킥 성공: {successFreeKickCount}\n";
        result += $"코너킥: {cornerKickCount}\n";
        result += $"코너킥 성공: {successCornerKickCount}\n";
        result += $"패널티킥: {pkCount}\n";
        result += $"패널티킥 성공: {successPKCount}\n";
        result += $"옐로카드: {yellowCardCount}\n";
        result += $"레드카드: {redCardCount}\n";
        result += $"골 방어: {gkDeffenseCount}\n";
        result += $"골 방어 성공: {gkSaveCount}\n";
        result += $"프리킥 방어: {freeKickDefenseCount}\n";
        result += $"프리킥 방어 성공: {freeKickSuccessDefenseCount}\n";
        result += $"패널티킥 방어: {penaltyDefenseCount}\n";
        result += $"패널티킥 방어 성공: {penaltySuccessDefenseCount}\n";
        result += $"평점: {matchRating}\n";
        result += $"패스 성공률: {PassRate}\n";
        result += $"드리블 성공률: {DribbleRate}\n";
        result += $"태클 성공률: {TackleRate}\n";
        result += $"몸싸움 성공률: {ShoulderChargeRate}\n";
        result += $"가로채기 성공률: {InterceptRate}\n";
        result += $"패널티킥 성공률: {PKRate}\n";

        result += $"마사지 패스: {massagePassCount}\n";
        result += $"마사지 패스 성공: {massageSuccessPassCount}\n";
        result += $"마사지 드리블: {massageDribbleCount}\n";
        result += $"마사지 드리블 성공: {massageSuccessDribbleCount}\n";
        result += $"마사지 태클: {massageTackleCount}\n";
        result += $"마사지 태클 성공: {massageSuccessTackleCount}\n";
        result += $"마사지 몸싸움: {massageShoulderChargeCount}\n";
        result += $"마사지 몸싸움 성공: {massageSuccessShoulderChargeCount}\n";
        result += $"마사지 가로채기: {massageInterceptCount}\n";
        result += $"마사지 가로채기 성공: {massageSuccessInterceptCount}\n";

        result += $"마사지 패스 성공률: {MassagePassRate}\n";
        result += $"마사지 드리블 성공률: {MassageDribbleRate}\n";
        result += $"마사지 태클 성공률: {MassageTackleRate}\n";
        result += $"마사지 몸싸움 성공률: {MassageShoulderChargeRate}\n";
        result += $"마사지 가로채기 성공률: {MassageInterceptRate}\n";
        return result;
    }
}
