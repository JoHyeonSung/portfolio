using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.EditorCoroutines.Editor;

public class TabSeparatedToJsonEditor : EditorWindow
{
    // 기존 탭 구분 입력 텍스트
    private string tabSeparatedText = "";
    // JSON 파일 저장 경로 및 파일명
    private string jsonSavePath = Application.dataPath + "/Resources/Table";
    private string jsonFileName = "convertedData.json";

    // 스크롤 위치 변수들
    private Vector2 inputScrollPosition;
    private Vector2 jsonTreeScrollPosition;
    private Vector2 folderTreeScrollPosition;

    // 변환된 JSON 데이터를 보관 (JToken 사용)
    private JToken _jsonToken;

    // Foldout 상태 저장 (JSON 트리 전용)
    private Dictionary<string, bool> _jsonFoldouts = new Dictionary<string, bool>();
    // Foldout 상태 저장 (폴더 트리 전용)
    private Dictionary<string, bool> _folderFoldouts = new Dictionary<string, bool>();

    [MenuItem("Tools/TabSeparated to JSON")]
    public static void ShowWindow()
    {
        GetWindow<TabSeparatedToJsonEditor>("TabSeparated to JSON");
    }

    private void OnGUI()
    {
        // 상단 영역: 기존 입력 및 저장 관련 컨트롤
        GUILayout.Label("Tab-separated String Input", EditorStyles.boldLabel);

        inputScrollPosition = GUILayout.BeginScrollView(inputScrollPosition, GUILayout.Height(150));
        tabSeparatedText = EditorGUILayout.TextArea(tabSeparatedText, GUILayout.ExpandHeight(true));
        GUILayout.EndScrollView();

        GUILayout.Space(5);

        GUILayout.Label("Save Path", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        jsonSavePath = EditorGUILayout.TextField(jsonSavePath);
        if (GUILayout.Button("Select Folder", GUILayout.Width(100)))
        {
            string selectedPath = EditorUtility.OpenFolderPanel("Select Folder", Application.dataPath + "/Resources", "");
            if (!string.IsNullOrEmpty(selectedPath))
            {
                jsonSavePath = selectedPath.Replace("\\", "/");
            }
        }
        if (GUILayout.Button("Select File", GUILayout.Width(100)))
        {
            string selectedFile = EditorUtility.OpenFilePanel("Select File", Application.dataPath + "/Resources", "json");
            if (!string.IsNullOrEmpty(selectedFile))
            {
                jsonSavePath = Path.GetDirectoryName(selectedFile).Replace("\\", "/");
                jsonFileName = Path.GetFileName(selectedFile);
            }
        }
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(5);

        GUILayout.Label("JSON File Name", EditorStyles.boldLabel);
        jsonFileName = EditorGUILayout.TextField(jsonFileName);

        GUILayout.Space(5);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("업데이트 미리보기", GUILayout.Height(40)))
        {
            UpdateJsonPreview();
        }
        if (GUILayout.Button("Convert to JSON and Save", GUILayout.Height(40)))
        {
            ConvertAndSaveJson();
        }
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(10);
        GUILayout.Label("결과 미리보기", EditorStyles.boldLabel);

        // 하단 영역: 좌우 분할 영역 (왼쪽: JSON 트리, 오른쪽: 폴더 트리)
        EditorGUILayout.BeginHorizontal();

        // 왼쪽 패널: JSON 트리뷰
        EditorGUILayout.BeginVertical(GUILayout.Width(position.width * 0.5f - 15));
        GUILayout.Label("JSON 트리 미리보기", EditorStyles.boldLabel);
        jsonTreeScrollPosition = GUILayout.BeginScrollView(jsonTreeScrollPosition);
        if (_jsonToken != null)
        {
            DrawJsonTree(_jsonToken, "root", 0);
        }
        else
        {
            GUILayout.Label("JSON 미리보기가 없습니다.");
        }
        GUILayout.EndScrollView();
        EditorGUILayout.EndVertical();

        // 좌우 구분선
        GUILayout.Box("", GUILayout.Width(2), GUILayout.ExpandHeight(true));

        // 오른쪽 패널: Assets/Resources 폴더 트리뷰
        EditorGUILayout.BeginVertical(GUILayout.Width(position.width * 0.5f - 15));
        GUILayout.Label("Assets/Resources 폴더 구조", EditorStyles.boldLabel);
        folderTreeScrollPosition = GUILayout.BeginScrollView(folderTreeScrollPosition);
        string resourcesPath = Application.dataPath + "/Resources";
        DrawFolderTree(resourcesPath, 0);
        GUILayout.EndScrollView();
        EditorGUILayout.EndVertical();

        EditorGUILayout.EndHorizontal();
    }

    /// <summary>
    /// 탭 구분 텍스트를 JSON 문자열로 변환하여 반환
    /// </summary>
    private string ConvertTabSeparatedToJsonString()
    {
        if (string.IsNullOrEmpty(tabSeparatedText))
        {
            Debug.LogError("입력된 텍스트가 없습니다.");
            return null;
        }

        // 줄 단위로 분리
        string[] lines = tabSeparatedText.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length < 2)
        {
            Debug.LogError("데이터가 충분하지 않습니다.");
            return null;
        }

        // 첫 줄은 필드명
        string[] fieldNames = lines[0].Split('\t');
        List<Dictionary<string, string>> dataList = new List<Dictionary<string, string>>();

        // 각 줄에 대해 데이터 파싱
        for (int i = 1; i < lines.Length; i++)
        {
            string[] fields = lines[i].Split('\t');
            if (fields.Length != fieldNames.Length)
            {
                Debug.LogError("라인 " + (i + 1) + "의 필드 개수가 일치하지 않습니다.");
                continue;
            }

            Dictionary<string, string> dataDict = new Dictionary<string, string>();
            for (int j = 0; j < fieldNames.Length; j++)
            {
                dataDict[fieldNames[j]] = fields[j];
            }
            dataList.Add(dataDict);
        }

        // 최종 JSON 데이터 구성
        var finalJson = new Dictionary<string, object>()
        {
            { "data", dataList }
        };

        string json = JsonConvert.SerializeObject(finalJson, Formatting.Indented);
        return json;
    }

    /// <summary>
    /// JSON 미리보기 업데이트 (파일 저장 없이 트리뷰 갱신)
    /// </summary>
    private void UpdateJsonPreview()
    {
        string json = ConvertTabSeparatedToJsonString();
        if (json != null)
        {
            try
            {
                _jsonToken = JToken.Parse(json);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("JSON 파싱 오류: " + ex.Message);
            }
        }
    }

    /// <summary>
    /// 탭 구분 텍스트를 JSON으로 변환하고 파일로 저장하며 미리보기도 업데이트
    /// </summary>
    private void ConvertAndSaveJson()
    {
        string json = ConvertTabSeparatedToJsonString();
        if (json == null)
            return;

        // JSON 미리보기 업데이트
        try
        {
            _jsonToken = JToken.Parse(json);
        }
        catch (System.Exception ex)
        {
            Debug.LogError("JSON 파싱 오류: " + ex.Message);
            return;
        }

        if (string.IsNullOrEmpty(jsonSavePath))
        {
            Debug.LogError("저장 경로가 선택되지 않았습니다.");
            return;
        }

        if (string.IsNullOrEmpty(jsonFileName))
        {
            Debug.LogError("파일명이 입력되지 않았습니다.");
            return;
        }

        string filePath = Path.Combine(jsonSavePath, jsonFileName).Replace("\\", "/");
        EditorCoroutineUtility.StartCoroutine(WriteFileCoroutine(filePath, json), this);
    }

    /// <summary>
    /// 파일 저장을 청크 단위로 진행하는 코루틴 (에디터 프레임 단위)
    /// </summary>
    IEnumerator WriteFileCoroutine(string path, string content)
    {
        EditorUtility.DisplayProgressBar("저장 중", "파일을 저장하는 중입니다...", 0f);

        int chunkSize = 1024; // 청크 크기
        int totalLength = content.Length;
        int written = 0;

        using (StreamWriter writer = new StreamWriter(path))
        {
            while (written < totalLength)
            {
                int length = Mathf.Min(chunkSize, totalLength - written);
                writer.Write(content.Substring(written, length));
                written += length;

                float progress = (float)written / totalLength;
                EditorUtility.DisplayProgressBar("저장 중", "파일을 저장하는 중입니다...", progress);

                yield return null; // 다음 에디터 프레임까지 대기
            }
        }

        EditorUtility.ClearProgressBar();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("완료", "파일 저장이 완료되었습니다.", "확인");
    }

    /// <summary>
    /// 재귀적으로 JSON 트리를 그리는 함수
    /// 이름 전체를 클릭하면 접고 펼치도록 구현 (▼/▶ 표시)
    /// level 매개변수를 통해 단계별 들여쓰기를 적용합니다.
    /// </summary>
    private void DrawJsonTree(JToken token, string path, int level)
    {
        if (token is JObject obj)
        {
            foreach (var property in obj.Properties())
            {
                string propPath = path + "/" + property.Name;
                if (!_jsonFoldouts.ContainsKey(propPath))
                    _jsonFoldouts[propPath] = false;

                GUILayout.BeginHorizontal();
                GUILayout.Space(level * 15);
                string indicator = _jsonFoldouts[propPath] ? "▼ " : "▶ ";
                if (GUILayout.Button(indicator + property.Name, EditorStyles.label))
                {
                    _jsonFoldouts[propPath] = !_jsonFoldouts[propPath];
                }
                GUILayout.EndHorizontal();

                if (_jsonFoldouts[propPath])
                {
                    DrawJsonTree(property.Value, propPath, level + 1);
                }
            }
        }
        else if (token is JArray array)
        {
            for (int i = 0; i < array.Count; i++)
            {
                string elemPath = path + "/" + i;
                if (!_jsonFoldouts.ContainsKey(elemPath))
                    _jsonFoldouts[elemPath] = false;

                GUILayout.BeginHorizontal();
                GUILayout.Space(level * 15);
                string indicator = _jsonFoldouts[elemPath] ? "▼ " : "▶ ";
                if (GUILayout.Button(indicator + "Element " + i, EditorStyles.label))
                {
                    _jsonFoldouts[elemPath] = !_jsonFoldouts[elemPath];
                }
                GUILayout.EndHorizontal();

                if (_jsonFoldouts[elemPath])
                {
                    DrawJsonTree(array[i], elemPath, level + 1);
                }
            }
        }
        else
        {
            GUILayout.BeginHorizontal();
            GUILayout.Space(level * 15);
            EditorGUILayout.LabelField(token.ToString());
            GUILayout.EndHorizontal();
        }
    }

    /// <summary>
    /// 재귀적으로 폴더 트리 구조를 그리는 함수
    /// 폴더와 확장자가 .json 인 파일만 표시하며,
    /// 폴더 내부의 파일은 들여쓰기로 표현합니다.
    /// JSON 파일을 더블 클릭하면 선택 기능(Select File)처럼 동작합니다.
    /// </summary>
    private void DrawFolderTree(string path, int level)
    {
        if (!Directory.Exists(path))
        {
            GUILayout.Label("폴더가 존재하지 않습니다: " + path);
            return;
        }

        // 하위 디렉토리 출력
        string[] directories = Directory.GetDirectories(path);
        foreach (string dir in directories)
        {
            string dirName = Path.GetFileName(dir);
            if (!_folderFoldouts.ContainsKey(dir))
                _folderFoldouts[dir] = false;

            GUILayout.BeginHorizontal();
            GUILayout.Space(level * 15);
            _folderFoldouts[dir] = EditorGUILayout.Foldout(_folderFoldouts[dir], dirName);
            GUILayout.EndHorizontal();

            if (_folderFoldouts[dir])
            {
                DrawFolderTree(dir, level + 1);
            }
        }

        // 현재 폴더의 파일 중 확장자가 .json 인 파일만 출력 및 더블 클릭 감지
        string[] files = Directory.GetFiles(path);
        foreach (string file in files)
        {
            if (Path.GetExtension(file).ToLower() != ".json")
                continue;

            GUILayout.BeginHorizontal();
            GUILayout.Space(level * 15);
            Rect rect = GUILayoutUtility.GetRect(new GUIContent(Path.GetFileName(file)), EditorStyles.label);
            GUI.Label(rect, Path.GetFileName(file), EditorStyles.label);
            GUILayout.EndHorizontal();

            // 더블 클릭 이벤트 감지
            if (Event.current.type == EventType.MouseDown && Event.current.clickCount == 2 && rect.Contains(Event.current.mousePosition))
            {
                jsonSavePath = Path.GetDirectoryName(file).Replace("\\", "/");
                jsonFileName = Path.GetFileName(file);
                Repaint();
            }
        }
    }
}
