// RealWith / PINOPLAY | 실제 원본 발췌
// 출처: MetaverseR/Assets/RW/Scripts/Runtime/RND/Contents/TutorialContents.cs
// 읽는 순서: 이벤트 구독 → 테이블 조건 → 페이지·콘텐츠 제어
// 핵심 흐름의 읽기 자료이며 독립 실행 파일이 아닙니다.

// 원본 95-98행
        public void RegisterHandler(GlobalEvent<TutorialEventParam>.IEventHandler InHandler)
        {
            GlobalEvent.RegisterHandler(InHandler);
        }

// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 101-104행
        public void UnRegisterHandler(GlobalEvent<TutorialEventParam>.IEventHandler InHandler)
        {
            GlobalEvent.UnRegisterHandler(InHandler);
        }

// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 241-309행
        private bool playStep(int InStep)
        {
            bool bPossible = false;
            if (InStep >= Tutorials.Count)
            {
                return bPossible;
            }
            else
            {
                CurrentRecord = Tutorials[InStep];
                
                if ( ECondition.None == CurrentRecord.GetCondition() ||
                     ECondition.MoveControl == CurrentRecord.GetCondition())
                {
                    bPossible = true;                    
                }
                else if (ECondition.CreatePage == CurrentRecord.GetCondition())
                {
                    bPossible = true;
                    IsCreatePage = true;
                    TutorialDatabase.main.SetTutorialStep(strPrefsKey, CurrentRecord.GroupID, CurrentRecord.StepGroup);
                }                
                else if(ECondition.UserCheck == CurrentRecord.GetCondition())
                {
                    if (UserManager.main.Users.Count >= 2)
                    {
                        bPossible = true;
                    }
                }
                else if (ECondition.ContentsStop == CurrentRecord.GetCondition())
                {
                    bPossible = true;
                    GlobalEvent.Send(new TutorialEventParam(TutorialEventParam.EType.ContentsStop, CurrentRecord.Action));
                }
                else if (ECondition.ContentsMaster == CurrentRecord.GetCondition())
                {
                    bool isMasterUser = (UserManager.main.ActiveUser == null);
                    if(isMasterUser)
                    {
                        bPossible = true;
                    }
                }
                else if (ECondition.ContentsActive == CurrentRecord.GetCondition())
                {
                    bool isMasterUser = (UserManager.main.ActiveUser != null);
                    if (isMasterUser)
                    {
                        bPossible = true;
                    }
                }
                else if (ECondition.HidePage == CurrentRecord.GetCondition())
                {
                    bPossible = true;
                    GlobalEvent.Send(new TutorialEventParam(TutorialEventParam.EType.HidePage, CurrentRecord.Action));
                }
                else if (ECondition.ShowPage == CurrentRecord.GetCondition())
                {
                    bPossible = true;
                    GlobalEvent.Send(new TutorialEventParam(TutorialEventParam.EType.ShowPage, CurrentRecord.Action));
                }                

                if (bPossible == true)
                {   
                    UIManager.main.Navigator.GoAsync(CurrentRecord.TutorialPageType);
                }
                
                return bPossible;
            }
        }
