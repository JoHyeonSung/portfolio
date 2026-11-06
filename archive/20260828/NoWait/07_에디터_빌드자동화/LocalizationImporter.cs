using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEditor.Localization;
using System.IO;

namespace LocalizationTools
{
    public class LocalizationImporter : EditorWindow
    {
        private string tsvData = "";
        private string folderName = "NewLocalizationTable";
        private string savePath = "Assets/Localization";
        private Vector2 scrollPosition;
        private bool showPreview = false;
        private List<LocalizationEntry> previewEntries = new List<LocalizationEntry>();
        private List<Locale> selectedLocales = new List<Locale>();
        private bool showSettings = false;
        private string keyPrefix = "";
        private StringTableCollection selectedExistingCollection;
        private bool replaceAllKeys = false;
        private ImportMode importMode = ImportMode.CreateNew;
        private bool enableSmartString = false;

        public enum ImportMode
        {
            CreateNew,
            UpdateExisting
        }

        [Serializable]
        public class LocalizationEntry
        {
            public string key;
            public Dictionary<string, string> translations = new Dictionary<string, string>();
        }

        [MenuItem("FinalFlow/Utils/Localization/Localization Importer")]
        public static void ShowWindow()
        {
            GetWindow<LocalizationImporter>("Localization Importer");
        }

        private void OnEnable()
        {
            // 사용 가능한 모든 로케일을 기본으로 선택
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
            GUILayout.Label("🌍 Localization Importer", EditorStyles.boldLabel);
            GUILayout.Space(10);

            // TSV 데이터 입력 영역
            EditorGUILayout.LabelField("📋 TSV 데이터 입력", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("구글 스프레드시트에서 복사한 TSV 데이터를 붙여넣으세요.\n첫 번째 열은 키, 나머지 열들은 각 언어별 번역입니다.", MessageType.Info);

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(200));
            tsvData = EditorGUILayout.TextArea(tsvData, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();

            GUILayout.Space(10);

            GUILayout.Space(10);

            // 임포트 모드 선택
            EditorGUILayout.LabelField("📦 임포트 모드", EditorStyles.boldLabel);
            importMode = (ImportMode)EditorGUILayout.EnumPopup("모드", importMode);

            if (importMode == ImportMode.CreateNew)
            {
                // 새 컬렉션 생성 설정
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField("🆕 새 컬렉션 생성", EditorStyles.boldLabel);

                folderName = EditorGUILayout.TextField("컬렉션 이름", folderName);

                EditorGUILayout.BeginHorizontal();
                savePath = EditorGUILayout.TextField("저장 경로", savePath);
                if (GUILayout.Button("찾기", GUILayout.Width(50)))
                {
                    string selectedPath = EditorUtility.SaveFolderPanel("저장 폴더 선택", savePath, "");
                    if (!string.IsNullOrEmpty(selectedPath))
                    {
                        if (selectedPath.StartsWith(Application.dataPath))
                        {
                            savePath = "Assets" + selectedPath.Substring(Application.dataPath.Length);
                        }
                        else
                        {
                            savePath = selectedPath;
                        }
                    }
                }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
            }
            else
            {
                // 기존 컬렉션 업데이트 설정
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField("🔄 기존 컬렉션 업데이트", EditorStyles.boldLabel);

                selectedExistingCollection = EditorGUILayout.ObjectField("기존 컬렉션", selectedExistingCollection, typeof(StringTableCollection), false) as StringTableCollection;

                if (selectedExistingCollection != null)
                {
                    EditorGUILayout.HelpBox($"선택된 컬렉션: {selectedExistingCollection.name}", MessageType.Info);

                    replaceAllKeys = EditorGUILayout.Toggle("모든 기존 키 삭제 후 교체", replaceAllKeys);
                    if (replaceAllKeys)
                    {
                        EditorGUILayout.HelpBox("⚠️ 주의: 기존의 모든 키가 삭제되고 새로운 키들로 완전히 교체됩니다.", MessageType.Warning);
                    }
                    else
                    {
                        EditorGUILayout.HelpBox("기존 키는 유지되고, 새로운 키가 추가되거나 기존 키의 값이 업데이트됩니다.", MessageType.Info);
                    }
                }

                EditorGUILayout.EndVertical();
            }

            // 설정 영역
            showSettings = EditorGUILayout.Foldout(showSettings, "⚙️ 고급 설정");
            if (showSettings)
            {
                EditorGUI.indentLevel++;

                // 키 접두사
                keyPrefix = EditorGUILayout.TextField("키 접두사 (선택사항)", keyPrefix);

                // Smart String 옵션
                enableSmartString = EditorGUILayout.Toggle("Smart String 활성화", enableSmartString);
                if (enableSmartString)
                {
                    EditorGUILayout.HelpBox("Smart String을 활성화하면 런타임에 동적으로 포맷팅할 수 있습니다. (예: {0}, {1})", MessageType.Info);
                }

                // 로케일 선택
                EditorGUILayout.LabelField("대상 언어 선택:");
                DrawLocaleSelection();

                EditorGUI.indentLevel--;
            }

            GUILayout.Space(10);

            // 버튼들
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("🔍 미리보기", GUILayout.Height(30)))
            {
                PreviewData();
            }

            bool canGenerate = !string.IsNullOrEmpty(tsvData) &&
                              ((importMode == ImportMode.CreateNew && !string.IsNullOrEmpty(folderName)) ||
                               (importMode == ImportMode.UpdateExisting && selectedExistingCollection != null));

            GUI.enabled = canGenerate;
            if (GUILayout.Button("🚀 " + (importMode == ImportMode.CreateNew ? "생성" : "업데이트"), GUILayout.Height(30)))
            {
                GenerateLocalizationTables();
            }
            GUI.enabled = true;

            EditorGUILayout.EndHorizontal();

            // 미리보기 영역
            if (showPreview && previewEntries.Count > 0)
            {
                GUILayout.Space(10);
                EditorGUILayout.LabelField("👀 미리보기", EditorStyles.boldLabel);
                DrawPreview();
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
        }

        private void PreviewData()
        {
            try
            {
                previewEntries = ParseTSVData(tsvData);
                showPreview = true;

                if (previewEntries.Count == 0)
                {
                    EditorUtility.DisplayDialog("오류", "유효한 데이터를 찾을 수 없습니다.", "확인");
                    return;
                }

                Debug.Log($"미리보기: {previewEntries.Count}개 항목 파싱됨");
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog("파싱 오류", $"TSV 데이터 파싱 중 오류가 발생했습니다:\n{e.Message}", "확인");
            }
        }

        private void DrawPreview()
        {
            EditorGUILayout.BeginVertical("box");

            EditorGUILayout.LabelField($"총 {previewEntries.Count}개 항목", EditorStyles.boldLabel);

            // 언어 헤더 표시
            var languages = previewEntries.FirstOrDefault()?.translations.Keys.ToList() ?? new List<string>();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("키", GUILayout.Width(150));
            foreach (var lang in languages)
            {
                EditorGUILayout.LabelField(lang, GUILayout.Width(100));
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(5);

            // 처음 5개 항목만 미리보기
            int previewCount = Mathf.Min(5, previewEntries.Count);
            for (int i = 0; i < previewCount; i++)
            {
                var entry = previewEntries[i];
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(entry.key, GUILayout.Width(150));

                foreach (var lang in languages)
                {
                    string value = entry.translations.ContainsKey(lang) ? entry.translations[lang] : "";
                    EditorGUILayout.LabelField(value.Length > 15 ? value.Substring(0, 12) + "..." : value, GUILayout.Width(100));
                }
                EditorGUILayout.EndHorizontal();
            }

            if (previewEntries.Count > 5)
            {
                EditorGUILayout.LabelField($"... 그리고 {previewEntries.Count - 5}개 더");
            }

            EditorGUILayout.EndVertical();
        }

        private List<LocalizationEntry> ParseTSVData(string data)
        {
            var entries = new List<LocalizationEntry>();
            var lines = data.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

            if (lines.Length < 2) return entries;

            // 첫 번째 줄은 헤더 (키, 언어1, 언어2, ...)
            var headers = lines[0].Split('\t');
            if (headers.Length < 2) return entries;

            var languages = headers.Skip(1).ToArray();
            int expectedColumnCount = headers.Length; // 예상 컬럼 수

            // 데이터 줄들 파싱
            int currentLine = 1;
            while (currentLine < lines.Length)
            {
                // 현재 줄부터 시작해서 충분한 탭이 나올 때까지 합치기
                string fullLine = lines[currentLine];
                int tabCount = fullLine.Count(c => c == '\t');

                // 탭 개수가 부족하면 다음 줄과 합치기 (개행이 포함된 경우)
                while (tabCount < expectedColumnCount - 1 && currentLine + 1 < lines.Length)
                {
                    currentLine++;
                    fullLine += "\n" + lines[currentLine];
                    tabCount = fullLine.Count(c => c == '\t');
                }

                var columns = fullLine.Split('\t');

                if (columns.Length < 2 || string.IsNullOrEmpty(columns[0]))
                {
                    currentLine++;
                    continue;
                }

                var entry = new LocalizationEntry();
                entry.key = string.IsNullOrEmpty(keyPrefix) ? columns[0] : keyPrefix + columns[0];

                for (int j = 1; j < columns.Length && j - 1 < languages.Length; j++)
                {
                    entry.translations[languages[j - 1]] = columns[j];
                }

                entries.Add(entry);
                currentLine++;
            }

            return entries;
        }

        private void GenerateLocalizationTables()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Localization 처리 중", "데이터 파싱 중...", 0.1f);

                var entries = ParseTSVData(tsvData);
                if (entries.Count == 0)
                {
                    EditorUtility.DisplayDialog("오류", "유효한 데이터를 찾을 수 없습니다.", "확인");
                    EditorUtility.ClearProgressBar();
                    return;
                }

                EditorUtility.DisplayProgressBar("Localization 처리 중", "테이블 컬렉션 준비 중...", 0.3f);

                // StringTableCollection 가져오기
                StringTableCollection collection;
                if (importMode == ImportMode.CreateNew)
                {
                    collection = GetOrCreateStringTableCollection(folderName);
                }
                else
                {
                    collection = selectedExistingCollection;

                    // 기존 키 전체 삭제 옵션
                    if (replaceAllKeys)
                    {
                        EditorUtility.DisplayProgressBar("Localization 처리 중", "기존 키 삭제 중...", 0.4f);
                        ClearAllKeysFromCollection(collection);
                    }
                }

                EditorUtility.DisplayProgressBar("Localization 생성 중", "데이터 추가 중...", 0.5f);

                // TSV 데이터의 모든 키 수집
                var tsvKeys = new HashSet<string>(entries.Select(e => e.key));

                // 각 항목을 테이블에 추가
                foreach (var entry in entries)
                {
                    // 기존 키가 있는지 확인 후 처리
                    var sharedEntry = collection.SharedData.GetEntry(entry.key);
                    if (sharedEntry == null)
                    {
                        sharedEntry = collection.SharedData.AddKey(entry.key);
                    }

                    foreach (var locale in selectedLocales)
                    {
                        var table = collection.GetTable(locale.Identifier) as StringTable;
                        if (table == null)
                        {
                            // 테이블이 없다면 생성 시도
                            try
                            {
                                collection.AddNewTable(locale.Identifier);
                                table = collection.GetTable(locale.Identifier) as StringTable;
                            }
                            catch (System.Exception e)
                            {
                                Debug.LogWarning($"로케일 '{locale.LocaleName}' 테이블 생성 실패: {e.Message}");
                                continue;
                            }
                        }

                        if (table != null)
                        {
                            // 언어별 번역 데이터 찾기
                            string translation = FindTranslationForLocale(entry, locale);
                            if (!string.IsNullOrEmpty(translation))
                            {
                                // 기존 엔트리가 있다면 업데이트, 없다면 추가
                                var existingEntry = table.GetEntry(entry.key);
                                if (existingEntry != null)
                                {
                                    existingEntry.Value = translation;
                                    // Smart String 설정
                                    if (enableSmartString)
                                    {
                                        existingEntry.IsSmart = true;
                                    }
                                }
                                else
                                {
                                    var newEntry = table.AddEntry(sharedEntry.Key, translation);
                                    // Smart String 설정
                                    if (enableSmartString && newEntry != null)
                                    {
                                        newEntry.IsSmart = true;
                                    }
                                }
                            }
                        }
                    }
                }

                // replaceAllKeys가 false일 때는 TSV 데이터에 없는 기존 키들을 삭제
                if (importMode == ImportMode.UpdateExisting && !replaceAllKeys)
                {
                    EditorUtility.DisplayProgressBar("Localization 생성 중", "불필요한 기존 키 삭제 중...", 0.7f);
                    RemoveKeysNotInTSV(collection, tsvKeys);
                }

                EditorUtility.DisplayProgressBar("Localization 생성 중", "저장 중...", 0.9f);

                // 변경사항 저장
                EditorUtility.SetDirty(collection);
                EditorUtility.SetDirty(collection.SharedData);

                foreach (var locale in selectedLocales)
                {
                    var table = collection.GetTable(locale.Identifier);
                    if (table != null)
                        EditorUtility.SetDirty(table);
                }

                AssetDatabase.SaveAssets();

                EditorUtility.ClearProgressBar();

                string collectionName = importMode == ImportMode.CreateNew ? folderName : collection.name;
                string actionText = importMode == ImportMode.CreateNew ? "생성" : "업데이트";

                EditorUtility.DisplayDialog("완료",
                    $"'{collectionName}' Localization Table이 성공적으로 {actionText}되었습니다!\n" +
                    $"• {entries.Count}개 키 처리됨\n" +
                    $"• {selectedLocales.Count}개 언어 지원" +
                    (replaceAllKeys && importMode == ImportMode.UpdateExisting ? "\n• 기존 키 전체 교체됨" : ""), "확인");

                Debug.Log($"Localization Table '{collectionName}' {actionText} 완료: {entries.Count}개 항목, {selectedLocales.Count}개 언어");
            }
            catch (Exception e)
            {
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog("오류", $"Localization Table 생성 중 오류가 발생했습니다:\n{e.Message}", "확인");
                Debug.LogError($"Localization 생성 오류: {e}");
            }
        }

        private void ClearAllKeysFromCollection(StringTableCollection collection)
        {
            if (collection == null) return;

            // SharedData에서 모든 키 제거
            var keysToRemove = collection.SharedData.Entries.Select(e => e.Key).ToList();
            foreach (var key in keysToRemove)
            {
                collection.SharedData.RemoveKey(key);
            }

            // 각 테이블에서 모든 엔트리 제거
            foreach (var locale in selectedLocales)
            {
                var table = collection.GetTable(locale.Identifier) as StringTable;
                if (table != null)
                {
                    table.Clear();
                }
            }

            Debug.Log($"컬렉션 '{collection.name}'에서 {keysToRemove.Count}개 키가 삭제되었습니다.");
        }

        private void RemoveKeysNotInTSV(StringTableCollection collection, HashSet<string> tsvKeys)
        {
            if (collection == null || tsvKeys == null) return;

            // SharedData에서 TSV 데이터에 없는 키들을 찾아서 삭제
            var keysToRemove = collection.SharedData.Entries
                .Where(e => !tsvKeys.Contains(e.Key))
                .Select(e => e.Key)
                .ToList();

            if (keysToRemove.Count == 0) return;

            foreach (var key in keysToRemove)
            {
                // SharedData에서 키 제거
                collection.SharedData.RemoveKey(key);

                // 각 테이블에서도 해당 엔트리 제거
                foreach (var locale in selectedLocales)
                {
                    var table = collection.GetTable(locale.Identifier) as StringTable;
                    if (table != null && table.GetEntry(key) != null)
                    {
                        table.RemoveEntry(key);
                    }
                }
            }

            Debug.Log($"컬렉션 '{collection.name}'에서 TSV 데이터에 없는 {keysToRemove.Count}개 키가 삭제되었습니다.");
        }

        private StringTableCollection GetOrCreateStringTableCollection(string name)
        {

            // 새 컬렉션 생성 (지정된 경로에 폴더 생성)
            var fullSavePath = System.IO.Path.Combine(savePath, name);
            if (!System.IO.Directory.Exists(fullSavePath))
            {
                System.IO.Directory.CreateDirectory(fullSavePath);
                AssetDatabase.Refresh();
            }

            var newCollection = LocalizationEditorSettings.CreateStringTableCollection(name, fullSavePath);

            // 선택된 로케일에 대한 테이블 생성 (중복 체크)
            foreach (var locale in selectedLocales)
            {
                // 이미 해당 로케일의 테이블이 존재하는지 확인
                var existingTable = newCollection.GetTable(locale.Identifier);
                if (existingTable == null)
                {
                    try
                    {
                        newCollection.AddNewTable(locale.Identifier);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning($"로케일 '{locale.LocaleName}' 테이블 추가 실패: {e.Message}");
                    }
                }
            }

            return newCollection;
        }

        private string FindTranslationForLocale(LocalizationEntry entry, Locale locale)
        {
            // 정확한 매치 시도 (locale.Identifier.Code 예: "ko-KR", "en-US")
            if (entry.translations.ContainsKey(locale.Identifier.Code))
                return entry.translations[locale.Identifier.Code];

            // 언어 코드 매핑 테이블
            var languageMapping = GetLanguageMapping(locale);

            // 매핑된 언어 코드들로 매치 시도
            foreach (var code in languageMapping)
            {
                if (entry.translations.ContainsKey(code))
                    return entry.translations[code];
            }

            // 대소문자 무시하고 매치 시도
            foreach (var code in languageMapping)
            {
                var matchingKey = entry.translations.Keys.FirstOrDefault(k =>
                    string.Equals(k, code, StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrEmpty(matchingKey))
                    return entry.translations[matchingKey];
            }

            return "";
        }

        private List<string> GetLanguageMapping(Locale locale)
        {
            var mapping = new List<string>();
            var localeCode = locale.Identifier.Code;
            var languageCode = localeCode.Split('-')[0];
            var localeName = locale.LocaleName;

            // 기본 코드들 추가
            mapping.Add(localeCode); // "ko-KR"
            mapping.Add(languageCode); // "ko"

            // 특정 언어별 매핑 추가
            switch (languageCode.ToLower())
            {
                case "ko": // 한국어
                    mapping.AddRange(new[] { "KR", "kr", "Korean", "한국어" });
                    break;
                case "en": // 영어
                    mapping.AddRange(new[] { "EN", "en", "English", "ENG" });
                    break;
                case "fr": // 프랑스어
                    mapping.AddRange(new[] { "FR", "fr", "French", "FRA" });
                    break;
                case "ja": // 일본어
                    mapping.AddRange(new[] { "JP", "jp", "Japanese", "JPN" });
                    break;
                case "es": // 스페인어
                    mapping.AddRange(new[] { "ES", "es", "Spanish", "ESP" });
                    break;
                case "zh": // 중국어
                    if (localeCode.Contains("Hans") || localeCode.Contains("CN"))
                        mapping.AddRange(new[] { "CN", "cn", "Chinese", "CHN", "zh-CN" });
                    else if (localeCode.Contains("Hant") || localeCode.Contains("TW"))
                        mapping.AddRange(new[] { "CN_OLD", "TW", "tw", "zh-TW", "Traditional" });
                    else
                        mapping.AddRange(new[] { "CN", "cn", "Chinese", "CHN", "CN_OLD" });
                    break;
                case "de": // 독일어
                    mapping.AddRange(new[] { "DE", "de", "German", "DEU" });
                    break;
                case "pt": // 포르투갈어
                    mapping.AddRange(new[] { "PT", "pt", "Portuguese", "POR" });
                    break;
                case "ru": // 러시아어
                    mapping.AddRange(new[] { "RU", "ru", "Russian", "RUS" });
                    break;
                case "tr": // 터키어
                    mapping.AddRange(new[] { "TR", "tr", "Turkish", "TUR" });
                    break;
                case "it": // 이탈리아어
                    mapping.AddRange(new[] { "IT", "it", "Italian", "ITA" });
                    break;
                case "id": // 인도네시아어
                    mapping.AddRange(new[] { "ID", "id", "Indonesian", "IND" });
                    break;
                case "hi": // 힌디어
                    mapping.AddRange(new[] { "HI", "hi", "Hindi", "HIN" });
                    break;
                case "ar": // 아랍어
                    mapping.AddRange(new[] { "AR", "ar", "Arabic", "ARA" });
                    break;
            }

            // 로케일 이름도 추가
            mapping.Add(localeName);

            return mapping.Distinct().ToList();
        }
    }
}
