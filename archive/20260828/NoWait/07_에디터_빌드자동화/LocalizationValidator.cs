using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEditor.Localization;

namespace LocalizationTools
{
    public class LocalizationValidator : EditorWindow
    {
        private Vector2 scrollPosition;
        private List<ValidationResult> validationResults = new List<ValidationResult>();
        private StringTableCollection selectedCollection;
        
        // 필터링 옵션
        private bool showErrors = true;
        private bool showWarnings = true;
        private bool showInfo = true;
        private bool showFilterOptions = false;
        
        // 컬렉션별 그룹핑 옵션
        private bool groupByCollection = false;
        private Dictionary<string, bool> collectionFoldouts = new Dictionary<string, bool>();
        
        [System.Serializable]
        public class ValidationResult
        {
            public string message;
            public ValidationLevel level;
            public string key;
            public string locale;
            public string collectionName;
        }
        
        public enum ValidationLevel
        {
            Info,
            Warning,
            Error
        }

        [MenuItem("FinalFlow/Utils/Localization/Localization Validator")]
        public static void ShowWindow()
        {
            GetWindow<LocalizationValidator>("Localization Validator");
        }

        private void OnGUI()
        {
            GUILayout.Label("🔍 Localization Validator", EditorStyles.boldLabel);
            GUILayout.Space(10);

            // 컬렉션 선택
            EditorGUILayout.LabelField("검증할 String Table Collection 선택:", EditorStyles.boldLabel);
            selectedCollection = EditorGUILayout.ObjectField("Table Collection", selectedCollection, typeof(StringTableCollection), false) as StringTableCollection;

            GUILayout.Space(10);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("🔍 검증 실행", GUILayout.Height(30)))
            {
                ValidateCollection();
            }
            
            if (GUILayout.Button("📋 모든 컬렉션 검증", GUILayout.Height(30)))
            {
                ValidateAllCollections();
            }
            EditorGUILayout.EndHorizontal();

            if (validationResults.Count > 0)
            {
                GUILayout.Space(10);
                
                // 필터링 및 표시 옵션
                showFilterOptions = EditorGUILayout.Foldout(showFilterOptions, "🔧 표시 옵션");
                if (showFilterOptions)
                {
                    EditorGUILayout.BeginVertical("box");
                    EditorGUI.indentLevel++;
                    
                    // 레벨별 필터링
                    EditorGUILayout.LabelField("표시할 항목:", EditorStyles.boldLabel);
                    showErrors = EditorGUILayout.Toggle("Error 오류", showErrors);
                    showWarnings = EditorGUILayout.Toggle("Warning 경고", showWarnings);
                    showInfo = EditorGUILayout.Toggle("Info 정보", showInfo);
                    
                    GUILayout.Space(5);
                    
                    // 그룹핑 옵션 (모든 컬렉션 검증 시에만 표시)
                    bool hasMultipleCollections = validationResults.Select(r => r.collectionName).Distinct().Count() > 1;
                    if (hasMultipleCollections)
                    {
                        EditorGUILayout.LabelField("그룹핑:", EditorStyles.boldLabel);
                        groupByCollection = EditorGUILayout.Toggle("컬렉션별 그룹핑", groupByCollection);
                    }
                    
                    EditorGUI.indentLevel--;
                    EditorGUILayout.EndVertical();
                }
                
                GUILayout.Space(5);
                
                var filteredResults = GetFilteredResults();
                EditorGUILayout.LabelField($"📊 검증 결과 ({filteredResults.Count}/{validationResults.Count}개 표시)", EditorStyles.boldLabel);
                
                DrawValidationResults();
            }
        }

        private void ValidateCollection()
        {
            if (selectedCollection == null)
            {
                EditorUtility.DisplayDialog("오류", "검증할 컬렉션을 선택해주세요.", "확인");
                return;
            }

            validationResults.Clear();
            ValidateStringTableCollection(selectedCollection);
            
            Debug.Log($"'{selectedCollection.name}' 컬렉션 검증 완료: {validationResults.Count}개 결과");
        }

        private void ValidateAllCollections()
        {
            validationResults.Clear();
            collectionFoldouts.Clear(); // 컬렉션 foldout 상태 초기화
            
            var collections = LocalizationEditorSettings.GetStringTableCollections();
            foreach (var collection in collections)
            {
                ValidateStringTableCollection(collection);
            }
            
            Debug.Log($"모든 컬렉션 검증 완료: {validationResults.Count}개 결과");
        }

        private void ValidateStringTableCollection(StringTableCollection collection)
        {
            if (collection == null) return;

            var availableLocales = LocalizationEditorSettings.GetLocales();
            
            // 1. 빈 테이블 검사
            foreach (var locale in availableLocales)
            {
                var table = collection.GetTable(locale.Identifier) as StringTable;
                if (table == null)
                {
                    validationResults.Add(new ValidationResult
                    {
                        message = $"'{locale.LocaleName}' 언어에 대한 테이블이 없습니다.",
                        level = ValidationLevel.Warning,
                        locale = locale.Identifier.Code,
                        collectionName = collection.name
                    });
                    continue;
                }

                if (table.Count == 0)
                {
                    validationResults.Add(new ValidationResult
                    {
                        message = $"'{locale.LocaleName}' 테이블이 비어있습니다.",
                        level = ValidationLevel.Warning,
                        locale = locale.Identifier.Code,
                        collectionName = collection.name
                    });
                }
            }

            // 2. 누락된 번역 검사
            var allKeys = collection.SharedData.Entries.Select(e => e.Key).ToList();
            
            foreach (var key in allKeys)
            {
                var missingLocales = new List<string>();
                var emptyLocales = new List<string>();
                
                foreach (var locale in availableLocales)
                {
                    var table = collection.GetTable(locale.Identifier) as StringTable;
                    if (table == null)
                    {
                        missingLocales.Add(locale.LocaleName);
                        continue;
                    }

                    var entry = table.GetEntry(key);
                    if (entry == null)
                    {
                        missingLocales.Add(locale.LocaleName);
                    }
                    else if (string.IsNullOrEmpty(entry.Value))
                    {
                        emptyLocales.Add(locale.LocaleName);
                    }
                }

                if (missingLocales.Count > 0)
                {
                    validationResults.Add(new ValidationResult
                    {
                        message = $"[{collection.name}] 키 '{key}'가 다음 언어에서 누락됨: {string.Join(", ", missingLocales)}",
                        level = ValidationLevel.Error,
                        key = key,
                        collectionName = collection.name
                    });
                }

                if (emptyLocales.Count > 0)
                {
                    validationResults.Add(new ValidationResult
                    {
                        message = $"[{collection.name}] 키 '{key}'가 다음 언어에서 비어있음: {string.Join(", ", emptyLocales)}",
                        level = ValidationLevel.Warning,
                        key = key,
                        collectionName = collection.name
                    });
                }
            }

            // 3. 중복 키 검사 및 Unity가 자동 생성한 키 감지
            var keyGroups = collection.SharedData.Entries.GroupBy(e => e.Key).Where(g => g.Count() > 1);
            foreach (var group in keyGroups)
            {
                validationResults.Add(new ValidationResult
                {
                    message = $"[{collection.name}] 중복 키 발견: '{group.Key}' ({group.Count()}개)",
                    level = ValidationLevel.Error,
                    key = group.Key,
                    collectionName = collection.name
                });
            }
            
            // 4. Unity가 자동 생성한 중복 키 감지 (키 이름 끝에 숫자가 있는 경우)
            var suspiciousDuplicates = collection.SharedData.Entries
                .Where(e => System.Text.RegularExpressions.Regex.IsMatch(e.Key, @".+ \d+$"))
                .ToList();
            
            foreach (var entry in suspiciousDuplicates)
            {
                validationResults.Add(new ValidationResult
                {
                    message = $"[{collection.name}] 의심스러운 중복 키: '{entry.Key}' (Unity가 자동 생성한 것으로 보임)",
                    level = ValidationLevel.Warning,
                    key = entry.Key,
                    collectionName = collection.name
                });
            }

            // 5. 긴 텍스트 경고 (UI 오버플로우 방지)
            foreach (var locale in availableLocales)
            {
                var table = collection.GetTable(locale.Identifier) as StringTable;
                if (table == null) continue;

                foreach (var entry in table.Values)
                {
                    if (!string.IsNullOrEmpty(entry.Value) && entry.Value.Length > 100)
                    {
                        validationResults.Add(new ValidationResult
                        {
                            message = $"긴 텍스트 ({entry.Value.Length}자): '{entry.Key}' in {locale.LocaleName}",
                            level = ValidationLevel.Info,
                            key = entry.Key,
                            locale = locale.Identifier.Code,
                            collectionName = collection.name
                        });
                    }
                }
            }
        }

        private List<ValidationResult> GetFilteredResults()
        {
            return validationResults.Where(r =>
                (r.level == ValidationLevel.Error && showErrors) ||
                (r.level == ValidationLevel.Warning && showWarnings) ||
                (r.level == ValidationLevel.Info && showInfo)
            ).ToList();
        }

        private void DrawValidationResults()
        {
            var filteredResults = GetFilteredResults();
            
            var errorCount = filteredResults.Count(r => r.level == ValidationLevel.Error);
            var warningCount = filteredResults.Count(r => r.level == ValidationLevel.Warning);
            var infoCount = filteredResults.Count(r => r.level == ValidationLevel.Info);

            EditorGUILayout.BeginHorizontal();
            if (errorCount > 0 && showErrors)
                EditorGUILayout.LabelField($"Error: {errorCount}", GUILayout.Width(80));
            if (warningCount > 0 && showWarnings)
                EditorGUILayout.LabelField($"Warning: {warningCount}", GUILayout.Width(80));
            if (infoCount > 0 && showInfo)
                EditorGUILayout.LabelField($"Info: {infoCount}", GUILayout.Width(80));
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(5);

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            
            if (groupByCollection && filteredResults.Select(r => r.collectionName).Distinct().Count() > 1)
            {
                DrawGroupedResults(filteredResults);
            }
            else
            {
                DrawFlatResults(filteredResults);
            }
            
            EditorGUILayout.EndScrollView();
        }

        private void DrawGroupedResults(List<ValidationResult> results)
        {
            var groupedResults = results.GroupBy(r => r.collectionName ?? "Unknown").OrderBy(g => g.Key);
            
            foreach (var group in groupedResults)
            {
                string collectionName = group.Key;
                
                // 컬렉션별 foldout 상태 초기화
                if (!collectionFoldouts.ContainsKey(collectionName))
                    collectionFoldouts[collectionName] = true;
                
                var collectionResults = group.ToList();
                var collectionErrorCount = collectionResults.Count(r => r.level == ValidationLevel.Error);
                var collectionWarningCount = collectionResults.Count(r => r.level == ValidationLevel.Warning);
                var collectionInfoCount = collectionResults.Count(r => r.level == ValidationLevel.Info);
                
                string headerText = $"{collectionName} ({collectionResults.Count}개)";
                if (collectionErrorCount > 0) headerText += $" Error:{collectionErrorCount}";
                if (collectionWarningCount > 0) headerText += $" Warning:{collectionWarningCount}";
                if (collectionInfoCount > 0) headerText += $" Info:{collectionInfoCount}";
                
                collectionFoldouts[collectionName] = EditorGUILayout.Foldout(collectionFoldouts[collectionName], headerText, true);
                
                if (collectionFoldouts[collectionName])
                {
                    EditorGUI.indentLevel++;
                    foreach (var result in collectionResults.OrderBy(r => r.level))
                    {
                        DrawValidationResult(result);
                    }
                    EditorGUI.indentLevel--;
                }
                
                GUILayout.Space(5);
            }
        }

        private void DrawFlatResults(List<ValidationResult> results)
        {
            foreach (var result in results.OrderBy(r => r.level))
            {
                DrawValidationResult(result);
            }
        }

        private void DrawValidationResult(ValidationResult result)
        {
            var style = new GUIStyle(EditorStyles.helpBox);
            Color backgroundColor = Color.white;
            
            switch (result.level)
            {
                case ValidationLevel.Error:
                    backgroundColor = new Color(1f, 0.8f, 0.8f);
                    break;
                case ValidationLevel.Warning:
                    backgroundColor = new Color(1f, 1f, 0.8f);
                    break;
                case ValidationLevel.Info:
                    backgroundColor = new Color(0.8f, 0.9f, 1f);
                    break;
            }
            
            var originalColor = GUI.backgroundColor;
            GUI.backgroundColor = backgroundColor;
            
            EditorGUILayout.BeginVertical(style);
            
            string icon = result.level == ValidationLevel.Error ? "[ERROR]" : 
                         result.level == ValidationLevel.Warning ? "[WARNING]" : "[INFO]";
            
            EditorGUILayout.LabelField($"{icon} {result.message}", EditorStyles.wordWrappedLabel);
            
            if (!string.IsNullOrEmpty(result.key) || !string.IsNullOrEmpty(result.locale))
            {
                EditorGUILayout.BeginHorizontal();
                if (!string.IsNullOrEmpty(result.key))
                    EditorGUILayout.LabelField($"키: {result.key}", EditorStyles.miniLabel);
                if (!string.IsNullOrEmpty(result.locale))
                    EditorGUILayout.LabelField($"언어: {result.locale}", EditorStyles.miniLabel);
                EditorGUILayout.EndHorizontal();
            }
            
            EditorGUILayout.EndVertical();
            GUI.backgroundColor = originalColor;
        }
    }
}
