using System.IO;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

public class JsonTreeViewWindow : EditorWindow
{
    private TextAsset jsonFile;
    private TreeViewState treeViewState;
    private JsonTreeView jsonTreeView;

    // JSON 파일 목록을 위한 변수들
    private Vector2 scrollPosition;
    private List<TextAsset> jsonFiles;
    private int selectedFileIndex = -1;

    [MenuItem("Tools/Json Tree Viewer")]
    public static void ShowWindow()
    {
        GetWindow<JsonTreeViewWindow>("Json Tree Viewer");
    }

    private void OnEnable()
    {
        if (treeViewState == null)
            treeViewState = new TreeViewState();

        if (jsonTreeView == null)
        {
            jsonTreeView = new JsonTreeView(treeViewState);
        }

        // 처음 파일 목록 로드
        LoadJsonFilesFromResources();

        // 프로젝트 변경 이벤트에 파일 목록 갱신 연결
        EditorApplication.projectChanged += OnProjectChanged;
    }

    private void OnDisable()
    {
        // 프로젝트 변경 이벤트 해제
        EditorApplication.projectChanged -= OnProjectChanged;
    }

    // 프로젝트 변경 시 호출되는 함수
    private void OnProjectChanged()
    {
        LoadJsonFilesFromResources();
        Repaint();  // 화면 갱신
    }

    private void OnGUI()
    {
        // 커스텀 스타일을 설정
        GUIStyle boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.normal.background = MakeTex(2, 2, new Color(0.15f, 0.15f, 0.15f)); // 진한 배경색 설정

        // 테두리가 있는 레이아웃 시작
        EditorGUILayout.BeginVertical(boxStyle);
        EditorGUILayout.LabelField("Select a JSON file to load:", EditorStyles.boldLabel);

        // 스크롤 뷰로 JSON 파일 목록 표시
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(100)); // 스크롤뷰 높이 100 설정
        for (int i = 0; i < jsonFiles.Count; i++)
        {
            if (GUILayout.Button(jsonFiles[i].name, (i == selectedFileIndex) ? EditorStyles.toolbarButton : EditorStyles.label))
            {
                selectedFileIndex = i;
                jsonFile = jsonFiles[selectedFileIndex];
            }
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.EndVertical(); // 테두리가 있는 레이아웃 종료

        // 선택된 파일을 Load하는 버튼
        if (jsonFile != null && GUILayout.Button("Load Selected JSON"))
        {
            LoadJson(jsonFile.text);
        }

        if (jsonTreeView != null)
        {
            jsonTreeView.OnGUI(new Rect(0, 160, position.width, position.height - 160)); // JSON 트리뷰 영역 설정
        }
    }

    // 배경색을 설정하는 Texture 생성 함수
    private Texture2D MakeTex(int width, int height, Color col)
    {
        Color[] pix = new Color[width * height];
        for (int i = 0; i < pix.Length; i++)
        {
            pix[i] = col;
        }
        Texture2D result = new Texture2D(width, height);
        result.SetPixels(pix);
        result.Apply();
        return result;
    }


    // Resources/Table 폴더에서 JSON 파일 로드
    private void LoadJsonFilesFromResources()
    {
        jsonFiles = new List<TextAsset>();

        // 파일 경로 설정
        string path = Path.Combine(Application.dataPath, "Resources/Table");

        // 해당 경로의 모든 .json 파일을 가져옴
        var files = Directory.GetFiles(path, "*.json");

        foreach (var filePath in files)
        {
            // 파일 이름만 추출 (확장자 제외)
            string fileName = Path.GetFileNameWithoutExtension(filePath);

            // Resources.Load를 사용해 실제 파일을 로드
            TextAsset textAsset = Resources.Load<TextAsset>($"Table/{fileName}");

            if (textAsset != null && !jsonFiles.Any(f => f.name == textAsset.name))
            {
                jsonFiles.Add(textAsset);
            }
        }
    }

    // JSON 파일을 트리뷰에 로드
    private void LoadJson(string json)
    {
        try
        {
            // JSON을 JObject로 변환
            JObject jsonData = JObject.Parse(json);
            Dictionary<string, object> dictData = ConvertJTokenToDictionary(jsonData);
            jsonTreeView.SetJsonData(dictData);
        }
        catch (System.Exception ex)
        {
            Debug.LogError("JSON Parsing Error: " + ex.Message);
        }
    }

    private Dictionary<string, object> ConvertJTokenToDictionary(JToken token)
    {
        var dict = new Dictionary<string, object>();

        foreach (JProperty property in token.Children<JProperty>())
        {
            if (property.Value.Type == JTokenType.Object)
            {
                dict[property.Name] = ConvertJTokenToDictionary(property.Value);
            }
            else if (property.Value.Type == JTokenType.Array)
            {
                dict[property.Name] = ConvertJTokenToList(property.Value);
            }
            else
            {
                dict[property.Name] = property.Value.ToObject<object>();
            }
        }

        return dict;
    }

    private List<object> ConvertJTokenToList(JToken token)
    {
        var list = new List<object>();

        foreach (var item in token.Children())
        {
            if (item.Type == JTokenType.Object)
            {
                list.Add(ConvertJTokenToDictionary(item));
            }
            else if (item.Type == JTokenType.Array)
            {
                list.Add(ConvertJTokenToList(item));
            }
            else
            {
                list.Add(item.ToObject<object>());
            }
        }

        return list;
    }
}

// TreeView 구현
public class JsonTreeView : TreeView
{
    private List<TreeViewItem> allItems = new List<TreeViewItem>();
    private int idCounter = 0;

    public JsonTreeView(TreeViewState state) : base(state)
    {
        this.rowHeight = 20f;
        Reload();
    }

    public void SetJsonData(Dictionary<string, object> jsonData)
    {
        allItems.Clear();
        idCounter = 0;
        var root = new TreeViewItem { id = idCounter++, depth = -1, displayName = "Root" };
        AddItems(jsonData, root, 0);
        SetupParentsAndChildrenFromDepths(root, allItems);
        Reload();
    }

    private void AddItems(Dictionary<string, object> data, TreeViewItem parent, int depth)
    {
        foreach (var kvp in data)
        {
            string firstColumnKey = kvp.Key;
            object firstColumnValue = kvp.Value;

            var item = new TreeViewItem { id = idCounter++, displayName = firstColumnKey, depth = depth };

            if (firstColumnValue is Dictionary<string, object> subDict)
            {
                allItems.Add(item);
                AddItems(subDict.Skip(1).ToDictionary(entry => entry.Key, entry => entry.Value), item, depth + 1);
            }
            else if (firstColumnValue is List<object> subList)
            {
                allItems.Add(item);
                AddListItems(subList, item, depth + 1);
            }
            else
            {
                allItems.Add(new TreeViewItem { id = idCounter++, displayName = $"{firstColumnKey}: {firstColumnValue}", depth = depth });
            }
        }
    }

    private void AddListItems(List<object> list, TreeViewItem parent, int depth)
    {
        foreach (var item in list)
        {
            if (item is Dictionary<string, object> subDict)
            {
                var listItem = new TreeViewItem { id = idCounter++, displayName = $"{subDict.Keys.First()} : {subDict[subDict.Keys.First()]}", depth = depth };
                allItems.Add(listItem);
                AddItems(subDict.Skip(1).ToDictionary(entry => entry.Key, entry => entry.Value), listItem, depth + 1);
            }
            else
            {
                allItems.Add(new TreeViewItem { id = idCounter++, displayName = $"List Item: {item}", depth = depth });
            }
        }
    }

    protected override TreeViewItem BuildRoot()
    {
        var root = new TreeViewItem { id = 0, depth = -1, displayName = "Root" };

        if (allItems.Count == 0)
        {
            allItems.Add(new TreeViewItem { id = idCounter++, displayName = "No Data" });
        }

        foreach (var item in allItems)
        {
            if (item.depth == 0)
            {
                root.AddChild(item);
            }
        }

        return root;
    }

    protected override void RowGUI(RowGUIArgs args)
    {
        var item = args.item;
        Rect labelRect = args.rowRect;
        labelRect.xMin += GetContentIndent(item);
        GUI.Label(labelRect, item.displayName);
    }
}
