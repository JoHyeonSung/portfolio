using System;
using System.Collections.Generic;
using UnityEngine;

public class ScriptableObjectTableData : ScriptableObject
{
    #region 변수
    [SerializeField, HideInInspector] private List<string> tableNames = new List<string>();
    [SerializeField, HideInInspector] private int selectedTableIndex = 0;
    [TextArea(10, 20)]
    private string excelData = "";
    #endregion // 변수

    #region 프로퍼티
    public List<string> TableNames
    {
        get { return tableNames; }
        set { tableNames = value; }
    }

    public int SelectedTableIndex
    {
        get { return selectedTableIndex; }
        set { selectedTableIndex = value; }
    }

    public string ExcelData
    {
        get { return excelData; }
        set { excelData = value; }
    }

    public string SelectedTableName
    {
        get
        {
            if (tableNames != null && selectedTableIndex >= 0 && selectedTableIndex < tableNames.Count)
                return tableNames[selectedTableIndex];
            return "";
        }
    }
    #endregion // 프로퍼티

    #region 사용예시
    // public override void ImportExcelData()
    // {
    //     try
    //     {
    //         switch (SelectedTableName)
    //         {
    //             case "Define":
    //                 var data = GetKeyValueDictionary();
    //                 itemPrice1 = GetInt(data, "1ItemPrice");
    //                 itemPrice2 = GetInt(data, "2ItemPrice");
    //                 itemPrice3 = GetInt(data, "3ItemPrice");
    //                 itemTime3 = GetInt(data, "3ItemTime");
    //                 touchIndution = GetInt(data, "TouchIndution");
    //                 break;
    //             case "StageData":
    //                 var dataRows = GetDataRowsAsDictionary();
    //                 foreach (var row in dataRows)
    //                 {
    //                     MatchFactoryStageData stageData = new MatchFactoryStageData
    //                     (
    //                         GetInt(row, "Id"),
    //                         GetInt(row, "Time"),
    //                         GetInt(row, "GetCoin")
    //                     );

    //                     stageDataList.Add(stageData);
    //                 }
    //                 break;
    //         }
    //     }
    //     catch (System.Exception ex)
    //     {
    //         Debug.LogError($"Error importing data: {ex.Message}");
    //     }
    // }
    #endregion // 사용예시

    #region NonPublic 함수
    #endregion NonPublic 함수

    #region Public 함수
    public virtual void ImportExcelData()
    {
        if (string.IsNullOrEmpty(excelData))
        {
            Debug.LogWarning("Excel data is empty!");
            return;
        }

        if (string.IsNullOrEmpty(SelectedTableName))
        {
            Debug.LogWarning("No table selected!");
            return;
        }

        Debug.Log($"Importing data for table: {SelectedTableName}");
        Debug.Log($"Excel data length: {excelData.Length}");

        // 상속받은 클래스에서 구체적인 임포트 로직 구현
    }

    public void AddTableName(string tableName)
    {
        if (!tableNames.Contains(tableName))
        {
            tableNames.Add(tableName);
        }
    }

    public void RemoveTableName(int index)
    {
        if (index >= 0 && index < tableNames.Count)
        {
            tableNames.RemoveAt(index);
            if (selectedTableIndex >= tableNames.Count)
                selectedTableIndex = Mathf.Max(0, tableNames.Count - 1);
        }
    }

    public bool HasExcelData()
    {
        return !string.IsNullOrEmpty(excelData) && !string.IsNullOrWhiteSpace(excelData);
    }
    #endregion // Public 함수

    #region Protected 
    protected string[] GetDataLines()
    {
        return excelData.Split('\n');
    }

    protected string[] GetHeaders()
    {
        string[] lines = GetDataLines();
        if (lines.Length > 0)
        {
            string[] headers = lines[0].Split('\t');
            // 헤더 정리 (공백 제거)
            for (int i = 0; i < headers.Length; i++)
            {
                headers[i] = headers[i].Trim();
            }
            return headers;
        }
        return new string[0];
    }

    protected Dictionary<string, string>[] GetDataRowsAsDictionary()
    {
        string[] lines = GetDataLines();
        if (lines.Length < 2) return new Dictionary<string, string>[0];

        string[] headers = GetHeaders();
        List<Dictionary<string, string>> rows = new List<Dictionary<string, string>>();

        // 첫 번째 줄(헤더) 건너뛰고 데이터 행 처리
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line)) continue;

            string[] values = line.Split('\t');
            Dictionary<string, string> row = new Dictionary<string, string>();

            // 헤더와 값을 매핑
            for (int j = 0; j < headers.Length && j < values.Length; j++)
            {
                row[headers[j]] = values[j].Trim();
            }

            rows.Add(row);
        }

        return rows.ToArray();
    }

    /// <summary>
    /// 엑셀 데이터를 딕셔너리 배열로 반환합니다.
    /// 헤더가 있으면 기존 테이블 방식, 헤더가 없으면 Key-Value 방식으로 처리합니다.
    /// </summary>
    protected Dictionary<string, string>[] GetDataRowsUnified()
    {
        string[] lines = GetDataLines();
        List<Dictionary<string, string>> rows = new List<Dictionary<string, string>>();

        if (lines.Length == 0) return rows.ToArray();

        // 첫 줄 기준으로 헤더 여부 판단: 탭 구분 후 값이 2개 이상이면 Key-Value, 아니면 테이블
        string[] firstLine = lines[0].Split('\t');

        bool isKeyValueTable = firstLine.Length == 2 && !string.IsNullOrWhiteSpace(firstLine[0]) && !string.IsNullOrWhiteSpace(firstLine[1]);

        if (isKeyValueTable)
        {
            // Key-Value 방식
            foreach (var line in lines)
            {
                string trimmedLine = line.Trim();
                if (string.IsNullOrEmpty(trimmedLine)) continue;

                string[] kv = trimmedLine.Split('\t');
                if (kv.Length >= 2)
                {
                    Dictionary<string, string> row = new Dictionary<string, string>();
                    row[kv[0].Trim()] = kv[1].Trim();
                    rows.Add(row);
                }
            }
        }
        else
        {
            // 기존 헤더 테이블 방식
            string[] headers = GetHeaders();
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (string.IsNullOrEmpty(line)) continue;

                string[] values = line.Split('\t');
                Dictionary<string, string> row = new Dictionary<string, string>();

                for (int j = 0; j < headers.Length && j < values.Length; j++)
                {
                    row[headers[j]] = values[j].Trim();
                }

                rows.Add(row);
            }
        }

        return rows.ToArray();
    }

    /// <summary>
    /// 단일 Key-Value 테이블에서 바로 딕셔너리 반환 (한 줄에 key-value)
    /// 여러 개 key-value가 있을 경우에도 대응 가능
    /// </summary>
    protected Dictionary<string, string> GetKeyValueDictionary()
    {
        var rows = GetDataRowsUnified();
        Dictionary<string, string> dict = new Dictionary<string, string>();

        foreach (var row in rows)
        {
            foreach (var kv in row)
            {
                dict[kv.Key] = kv.Value;
            }
        }

        return dict;
    }

    protected int GetInt(Dictionary<string, string> row, string columnName, int defaultValue = 0)
    {
        if (row.ContainsKey(columnName) && int.TryParse(row[columnName], out int result))
            return result;
        return defaultValue;
    }

    protected float GetFloat(Dictionary<string, string> row, string columnName, float defaultValue = 0f)
    {
        if (row.ContainsKey(columnName) && float.TryParse(row[columnName], out float result))
            return result;
        return defaultValue;
    }

    protected string GetString(Dictionary<string, string> row, string columnName, string defaultValue = "")
    {
        if (row.ContainsKey(columnName))
            return row[columnName];
        return defaultValue;
    }

    protected bool GetBool(Dictionary<string, string> row, string columnName, bool defaultValue = false)
    {
        if (row.ContainsKey(columnName) && bool.TryParse(row[columnName], out bool result))
            return result;
        return defaultValue;
    }

    protected T GetEnum<T>(Dictionary<string, string> row, string columnName, T defaultValue = default(T)) where T : struct
    {
        if (row.ContainsKey(columnName) && System.Enum.TryParse<T>(row[columnName], out T result))
            return result;
        return defaultValue;
    }
    #endregion // Protected

    #region 유틸
#if UNITY_EDITOR
    public virtual void OnValidate()
    {
        // 인덱스 범위 확인
        if (selectedTableIndex >= tableNames.Count)
            selectedTableIndex = Mathf.Max(0, tableNames.Count - 1);
    }
#endif // UNITY_EDITOR
    #endregion // 유틸
}