using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEditor.Localization;

namespace LocalizationTools
{
    public class LocalizationExporter : EditorWindow
    {
        private StringTableCollection selectedCollection;
        private List<Locale> selectedLocales = new List<Locale>();
        private string exportPath = "Assets/Localization/Export";
        private ExportFormat exportFormat = ExportFormat.TSV;
        private bool includeEmptyEntries = false;
        private Vector2 scrollPosition;

        public enum ExportFormat
        {
            TSV,
            CSV,
            JSON
        }

        [MenuItem("FinalFlow/Utils/Localization/Localization Exporter")]
        public static void ShowWindow()
        {
            GetWindow<LocalizationExporter>("Localization Exporter");
        }

        private void OnEnable()
        {
            RefreshLocales();
        }

        private void RefreshLocales()
        {
            selectedLocales.Clear();
            var availableLocales = LocalizationEditorSettings.GetLocales();
            if (availableLocales != null)
            {
                selectedLocales.AddRange(availableLocales);
            }
        }

        private void OnGUI()
        {
            GUILayout.Label("📤 Localization Exporter", EditorStyles.boldLabel);
            GUILayout.Space(10);

            // 컬렉션 선택
            EditorGUILayout.LabelField("내보낼 String Table Collection:", EditorStyles.boldLabel);
            selectedCollection = EditorGUILayout.ObjectField("Table Collection", selectedCollection, typeof(StringTableCollection), false) as StringTableCollection;

            if (selectedCollection != null)
            {
                GUILayout.Space(10);

                // 내보내기 설정
                EditorGUILayout.LabelField("내보내기 설정:", EditorStyles.boldLabel);
                
                exportFormat = (ExportFormat)EditorGUILayout.EnumPopup("파일 형식", exportFormat);
                includeEmptyEntries = EditorGUILayout.Toggle("빈 항목 포함", includeEmptyEntries);
                
                EditorGUILayout.BeginHorizontal();
                exportPath = EditorGUILayout.TextField("내보내기 경로", exportPath);
                if (GUILayout.Button("찾기", GUILayout.Width(50)))
                {
                    string path = EditorUtility.SaveFolderPanel("내보내기 폴더 선택", exportPath, "");
                    if (!string.IsNullOrEmpty(path))
                    {
                        // Unity 프로젝트 상대 경로로 변환
                        if (path.StartsWith(Application.dataPath))
                        {
                            exportPath = "Assets" + path.Substring(Application.dataPath.Length);
                        }
                        else
                        {
                            exportPath = path;
                        }
                    }
                }
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(10);

                // 언어 선택
                EditorGUILayout.LabelField("내보낼 언어 선택:", EditorStyles.boldLabel);
                DrawLocaleSelection();

                GUILayout.Space(10);

                // 내보내기 버튼
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("📤 내보내기", GUILayout.Height(30)))
                {
                    ExportCollection();
                }

                if (GUILayout.Button("📋 클립보드로 복사 (TSV)", GUILayout.Height(30)))
                {
                    CopyToClipboard();
                }
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(10);

                // 미리보기
                DrawPreview();
            }
            else
            {
                EditorGUILayout.HelpBox("내보낼 String Table Collection을 선택해주세요.", MessageType.Info);
            }
        }

        private void DrawLocaleSelection()
        {
            var availableLocales = LocalizationEditorSettings.GetLocales();
            if (availableLocales == null)
            {
                EditorGUILayout.HelpBox("Localization Settings를 찾을 수 없습니다.", MessageType.Warning);
                return;
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("모두 선택"))
            {
                selectedLocales.Clear();
                selectedLocales.AddRange(availableLocales);
            }
            if (GUILayout.Button("모두 해제"))
            {
                selectedLocales.Clear();
            }
            EditorGUILayout.EndHorizontal();

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(150));
            foreach (var locale in availableLocales)
            {
                bool isSelected = selectedLocales.Contains(locale);
                bool newSelected = EditorGUILayout.Toggle($"  {locale.LocaleName} ({locale.Identifier})", isSelected);

                if (newSelected != isSelected)
                {
                    if (newSelected)
                        selectedLocales.Add(locale);
                    else
                        selectedLocales.Remove(locale);
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawPreview()
        {
            if (selectedCollection == null || selectedLocales.Count == 0) return;

            EditorGUILayout.LabelField("미리보기:", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical("box");

            var data = GenerateExportData();
            var previewLines = data.Split('\n').Take(6).ToArray();

            foreach (var line in previewLines)
            {
                if (line.Length > 100)
                    EditorGUILayout.LabelField(line.Substring(0, 97) + "...", EditorStyles.miniLabel);
                else
                    EditorGUILayout.LabelField(line, EditorStyles.miniLabel);
            }

            if (data.Split('\n').Length > 6)
            {
                EditorGUILayout.LabelField("...", EditorStyles.miniLabel);
            }

            EditorGUILayout.EndVertical();
        }

        private void ExportCollection()
        {
            if (selectedCollection == null || selectedLocales.Count == 0)
            {
                EditorUtility.DisplayDialog("오류", "컬렉션과 언어를 선택해주세요.", "확인");
                return;
            }

            try
            {
                var data = GenerateExportData();
                var fileName = $"{selectedCollection.name}_{System.DateTime.Now:yyyyMMdd_HHmmss}";
                var extension = exportFormat.ToString().ToLower();
                var fullPath = Path.Combine(exportPath, $"{fileName}.{extension}");

                // 디렉토리 생성
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

                // 파일 쓰기
                File.WriteAllText(fullPath, data, Encoding.UTF8);

                // Unity에서 인식하도록 새로고침
                AssetDatabase.Refresh();

                EditorUtility.DisplayDialog("완료", 
                    $"파일이 성공적으로 내보내졌습니다:\n{fullPath}", "확인");

                Debug.Log($"Localization 내보내기 완료: {fullPath}");
            }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("오류", 
                    $"내보내기 중 오류가 발생했습니다:\n{e.Message}", "확인");
            }
        }

        private void CopyToClipboard()
        {
            if (selectedCollection == null || selectedLocales.Count == 0)
            {
                EditorUtility.DisplayDialog("오류", "컬렉션과 언어를 선택해주세요.", "확인");
                return;
            }

            var data = GenerateExportData();
            EditorGUIUtility.systemCopyBuffer = data;
            
            EditorUtility.DisplayDialog("완료", 
                "TSV 데이터가 클립보드에 복사되었습니다.\n구글 스프레드시트에 붙여넣을 수 있습니다.", "확인");
        }

        private string GenerateExportData()
        {
            var sb = new StringBuilder();
            var separator = exportFormat == ExportFormat.CSV ? "," : "\t";

            // 헤더 생성
            sb.Append("Key");
            foreach (var locale in selectedLocales.OrderBy(l => l.LocaleName))
            {
                sb.Append(separator);
                sb.Append(QuoteIfNeeded(locale.Identifier.Code, separator));
            }
            sb.AppendLine();

            // 데이터 생성
            var allKeys = selectedCollection.SharedData.Entries.Select(e => e.Key).OrderBy(k => k);

            foreach (var key in allKeys)
            {
                bool hasAnyValue = false;
                var rowData = new List<string> { QuoteIfNeeded(key, separator) };

                foreach (var locale in selectedLocales.OrderBy(l => l.LocaleName))
                {
                    var table = selectedCollection.GetTable(locale.Identifier) as StringTable;
                    var entry = table?.GetEntry(key);
                    var value = entry?.Value ?? "";

                    if (!string.IsNullOrEmpty(value))
                        hasAnyValue = true;

                    rowData.Add(QuoteIfNeeded(value, separator));
                }

                // 빈 항목 포함 설정에 따라 출력 결정
                if (includeEmptyEntries || hasAnyValue)
                {
                    sb.AppendLine(string.Join(separator, rowData));
                }
            }

            return sb.ToString();
        }

        private string QuoteIfNeeded(string value, string separator)
        {
            if (exportFormat == ExportFormat.CSV && (value.Contains(",") || value.Contains("\"") || value.Contains("\n")))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }
            return value;
        }
    }
}
