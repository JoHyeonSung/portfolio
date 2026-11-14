// RealWith / PINOPLAY | 실제 원본 발췌
// 출처: MetaverseR/Assets/RW/Scripts/Runtime/UI/Utils/TutorialDatabase.cs
// 읽는 순서: Excel import → 레코드 변환 → 단계 조회
// 핵심 흐름의 읽기 자료이며 독립 실행 파일이 아닙니다.

// 원본 180-191행
        public void Load()
        {
#if UNITY_EDITOR
            string listtsv = ExcelTool.ReadExcel(LISTEXCEL_FILE_PATH);
            Listscripts = JsonCsvConvert.ToArrayTabsv<TutorialListEntity>(listtsv);

            string tsv = ExcelTool.ReadExcel(EXCEL_FILE_PATH);
            scripts = JsonCsvConvert.ToArrayTabsv<TutorialEntity>(tsv);
            UnityEditor.EditorUtility.SetDirty(this);

#endif
        }

// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 307-326행
        public TutorialEntity[] GetTutorialRecord(int ID, int Step)
        {
            List<TutorialEntity> TutorialRecordlist = new();

            for (int i = 0; i < scripts.Length; ++i)
            {
                if (scripts[i].GroupID == ID)
                {
                    if (scripts[i].StepGroup >= Step)
                    {
                        if(this.CheckUILevelType(scripts[i]))
                        {
                            TutorialRecordlist.Add(scripts[i]);
                        }
                    }
                }
            }            

            return TutorialRecordlist.ToArray();
        }
