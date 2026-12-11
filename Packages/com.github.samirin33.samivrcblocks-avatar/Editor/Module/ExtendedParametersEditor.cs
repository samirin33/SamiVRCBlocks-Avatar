using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Samirin33.Editor;
using Samirin33.NDMF.Base.Editor;
using Samirin33.NDMF.Module;

namespace Samirin33.NDMF.Module.Editor
{
    // target を直接参照する処理があるため、複数選択編集には対応しない
    [CustomEditor(typeof(ExtendedParameters))]
    public class ExtendedParametersEditor : SamirinMABaseEditor
    {
        private const string ParameterPrefabsFolderGUID = "c657f4c093306024f8e25fa39b21baf0";

        private string _folderPath;
        private List<GameObject> _availablePrefabs;
        private readonly Dictionary<GameObject, ExtendedParamInfo[]> _paramInfoCache = new Dictionary<GameObject, ExtendedParamInfo[]>();

        private void OnEnable()
        {
            InvalidateCache();
            EditorApplication.projectChanged += InvalidateCache;
        }

        private void OnDisable()
        {
            EditorApplication.projectChanged -= InvalidateCache;
        }

        private void InvalidateCache()
        {
            _folderPath = null;
            _availablePrefabs = null;
            _paramInfoCache.Clear();
            Repaint();
        }

        private ExtendedParamInfo[] GetParamInfos(GameObject prefab)
        {
            if (!_paramInfoCache.TryGetValue(prefab, out var infos))
            {
                infos = prefab.GetComponentsInChildren<ExtendedParamInfo>(true);
                _paramInfoCache[prefab] = infos;
            }

            return infos;
        }

        public override void OnInspectorGUI()
        {
            DrawWithBlueBackground(() =>
            {
                serializedObject.Update();

                DrawHelpBoxWithDefaultFont(
                    "Animatorで新しく取得できるパラメーターを追加することができます！",
                    MessageType.Info);

                // parameterPrefabs以外をデフォルト表示
                DrawPropertiesExcluding(serializedObject, "parameterPrefabs", "m_Script");

                // プレファブ選択UI（モジュール用フォルダから選択）
                DrawParameterPrefabsSelector();

                serializedObject.ApplyModifiedProperties();

                var extendedParameters = (ExtendedParameters)target;

                if (extendedParameters.parameterPrefabs != null && extendedParameters.parameterPrefabs.Length > 0)
                {
                    EditorGUILayout.Space(10);
                    EditorGUILayout.LabelField("取得できるパラメーター");

                    foreach (var prefab in extendedParameters.parameterPrefabs)
                    {
                        if (prefab == null) continue;

                        var paramInfos = GetParamInfos(prefab);
                        if (paramInfos.Length == 0) continue;

                        EditorGUILayout.Space(5);
                        BeginSection();

                        EditorGUILayout.LabelField(prefab.name, EditorStyles.boldLabel);

                        foreach (var paramInfo in paramInfos)
                        {
                            if (paramInfo == null) continue;

                            if (paramInfo.paramInfos == null || paramInfo.paramInfos.Length == 0)
                            {
                                DrawHelpBoxWithDefaultFont("パラメータ情報がありません", MessageType.Info);
                                continue;
                            }

                            var removeIndex = -1;
                            for (var paramIndex = 0; paramIndex < paramInfo.paramInfos.Length; paramIndex++)
                            {
                                if (DrawParamInfo(paramInfo.paramInfos[paramIndex]))
                                    removeIndex = paramIndex;
                            }

                            if (removeIndex >= 0)
                                RemoveParamInfo(paramInfo, removeIndex);
                        }

                        EditorGUILayout.EndVertical();
                    }
                }

                EditorGUILayout.Space(10);
                EditorGUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                if (SamirinUi.IconButton(SamirinUi.Icons.AnimatorController, "Animatorにパラメーターを追加", 28f, "▶"))
                {
                    AddMissingParametersToAnimator(extendedParameters);
                }
                EditorGUILayout.EndHorizontal();
            });
        }

        /// <returns>削除ボタンが押されたとき true。</returns>
        private bool DrawParamInfo(ExtendedParamInfo.ParamInfo param)
        {
            var removeClicked = false;

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel($"    {param.paramName}");
            GUILayout.FlexibleSpace();
            if (DrawCopyIconButton("パラメーター名をコピー"))
            {
                EditorGUIUtility.systemCopyBuffer = param.paramName ?? "";
            }
            if (DrawDeleteIconButton("パラメーター定義プレファブからこの項目を削除します（プレファブ自体を書き換えます）"))
            {
                removeClicked = true;
            }
            EditorGUILayout.EndHorizontal();

            var explanation = param.paramExplanation ?? "";
            var defaultStr = GetDefaultValueString(param);
            var wordWrappedLabel = EditorStyles.wordWrappedLabel;

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Type: {param.paramType.ToString()}", GUILayout.Width(80));
            EditorGUILayout.LabelField(string.IsNullOrEmpty(defaultStr) ? "" : $"Default: {defaultStr}", GUILayout.Width(120));
            EditorGUILayout.EndHorizontal();
            BeginSection();
            DrawWithDefaultFont(() => EditorGUILayout.LabelField(explanation, wordWrappedLabel));
            EditorGUILayout.EndVertical();

            return removeClicked;
        }

        private void RemoveParamInfo(ExtendedParamInfo paramInfo, int paramIndex)
        {
            if (paramInfo.paramInfos == null || paramIndex < 0 || paramIndex >= paramInfo.paramInfos.Length)
                return;

            var paramName = paramInfo.paramInfos[paramIndex].paramName;
            var assetPath = AssetDatabase.GetAssetPath(paramInfo);
            var message = string.IsNullOrEmpty(assetPath)
                ? $"パラメーター「{paramName}」を削除しますか？"
                : $"パラメーター「{paramName}」をプレファブから削除しますか？\n\n{assetPath}\n\nこのプレファブを使っているすべてのアバターに影響します。";
            if (!EditorUtility.DisplayDialog("パラメーターの削除", message, "削除", "キャンセル"))
                GUIUtility.ExitGUI();

            Undo.RecordObject(paramInfo, "パラメーターを削除");
            var list = paramInfo.paramInfos.ToList();
            list.RemoveAt(paramIndex);
            paramInfo.paramInfos = list.ToArray();
            EditorUtility.SetDirty(paramInfo);
            if (!string.IsNullOrEmpty(assetPath))
                AssetDatabase.SaveAssetIfDirty(paramInfo);

            _paramInfoCache.Clear();
            GUIUtility.ExitGUI();
        }

        private static void AddMissingParametersToAnimator(ExtendedParameters extendedParameters)
        {
            var animator = extendedParameters.GetComponentInParent<Animator>();
            if (animator == null)
            {
                EditorUtility.DisplayDialog("エラー", "自身または親にAnimatorが見つかりません。", "OK");
                return;
            }

            var controller = GetAnimatorController(animator);
            if (controller == null)
            {
                EditorUtility.DisplayDialog("エラー", "AnimatorにAnimatorControllerが設定されていません。\nAnimatorOverrideControllerの場合はベースのAnimatorControllerを編集します。", "OK");
                return;
            }

            var paramsToAdd = CollectParamsFromPrefabs(extendedParameters);
            if (paramsToAdd.Count == 0)
            {
                EditorUtility.DisplayDialog("情報", "追加するパラメーターがありません。", "OK");
                return;
            }

            var existing = new HashSet<string>();
            foreach (var p in controller.parameters)
                existing.Add(p.name);

            var addedNames = new List<string>();
            foreach (var param in paramsToAdd)
            {
                if (string.IsNullOrEmpty(param.paramName) || existing.Contains(param.paramName))
                    continue;

                Undo.RecordObject(controller, "Add parameter: " + param.paramName);
                var animParam = new AnimatorControllerParameter
                {
                    name = param.paramName,
                    type = param.paramType
                };
                switch (param.paramType)
                {
                    case AnimatorControllerParameterType.Float:
                        animParam.defaultFloat = param.defaultFloat;
                        break;
                    case AnimatorControllerParameterType.Int:
                        animParam.defaultInt = param.defaultInt;
                        break;
                    case AnimatorControllerParameterType.Bool:
                        animParam.defaultBool = param.defaultBool;
                        break;
                }
                controller.AddParameter(animParam);
                existing.Add(param.paramName);
                addedNames.Add(param.paramName);
            }

            if (addedNames.Count > 0)
            {
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssetIfDirty(controller);
                Debug.Log($"[ExtendedParameters] {controller.name}: {addedNames.Count} 個のパラメータを追加しました。");
            }
            else
            {
                EditorUtility.DisplayDialog("情報", "不足しているパラメーターはありません。", "OK");
            }
        }

        private static AnimatorController GetAnimatorController(Animator animator)
        {
            var runtimeController = animator.runtimeAnimatorController;
            if (runtimeController == null) return null;

            if (runtimeController is AnimatorOverrideController aoc)
                return aoc.runtimeAnimatorController as AnimatorController;

            return runtimeController as AnimatorController;
        }

        private struct ParamToAdd
        {
            public string paramName;
            public AnimatorControllerParameterType paramType;
            public float defaultFloat;
            public int defaultInt;
            public bool defaultBool;
        }

        private static List<ParamToAdd> CollectParamsFromPrefabs(ExtendedParameters extendedParameters)
        {
            var result = new List<ParamToAdd>();
            var seen = new HashSet<string>();

            if (extendedParameters.parameterPrefabs == null) return result;

            foreach (var prefab in extendedParameters.parameterPrefabs)
            {
                if (prefab == null) continue;

                var paramInfos = prefab.GetComponentsInChildren<ExtendedParamInfo>(true);
                foreach (var paramInfo in paramInfos)
                {
                    if (paramInfo.paramInfos == null) continue;

                    foreach (var param in paramInfo.paramInfos)
                    {
                        if (!string.IsNullOrEmpty(param.paramName) && !seen.Contains(param.paramName))
                        {
                            seen.Add(param.paramName);
                            result.Add(new ParamToAdd
                            {
                                paramName = param.paramName,
                                paramType = param.paramType,
                                defaultFloat = param.defaultFloat,
                                defaultInt = param.defaultInt,
                                defaultBool = param.defaultBool
                            });
                        }
                    }
                }
            }

            return result;
        }

        private static string GetDefaultValueString(ExtendedParamInfo.ParamInfo param)
        {
            switch (param.paramType)
            {
                case AnimatorControllerParameterType.Float: return param.defaultFloat.ToString("G3");
                case AnimatorControllerParameterType.Int: return param.defaultInt.ToString();
                case AnimatorControllerParameterType.Bool: return param.defaultBool.ToString();
                default: return "";
            }
        }

        private void DrawParameterPrefabsSelector()
        {
            var prefabsProp = serializedObject.FindProperty("parameterPrefabs");
            if (prefabsProp == null) return;

            if (_folderPath == null)
                _folderPath = AssetDatabase.GUIDToAssetPath(ParameterPrefabsFolderGUID) ?? string.Empty;

            if (string.IsNullOrEmpty(_folderPath))
            {
                DrawHelpBoxWithDefaultFont($"GUID {ParameterPrefabsFolderGUID} のフォルダが見つかりません。", MessageType.Warning);
                EditorGUILayout.PropertyField(prefabsProp, true);
                return;
            }

            if (_availablePrefabs == null)
                _availablePrefabs = GetPrefabsInFolder(_folderPath);

            if (_availablePrefabs.Count == 0)
            {
                DrawHelpBoxWithDefaultFont($"フォルダ \"{_folderPath}\" にプレファブがありません。", MessageType.Info);
            }
            else
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                if (DrawAddIconButton("パラメーター追加プレファブを追加"))
                {
                    ShowPrefabSelectionMenu(_availablePrefabs);
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(3);
            DrawWithDefaultFont(() => EditorGUILayout.PropertyField(prefabsProp, new GUIContent("選択中のプレファブ"), true));
        }

        private static List<GameObject> GetPrefabsInFolder(string folderPath)
        {
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });
            var result = new List<GameObject>();
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                    result.Add(prefab);
            }
            return result.OrderBy(p => p.name).ToList();
        }

        private void ShowPrefabSelectionMenu(List<GameObject> availablePrefabs)
        {
            var menu = new GenericMenu();
            var extendedParameters = (ExtendedParameters)target;
            var currentPrefabs = new HashSet<GameObject>();
            if (extendedParameters.parameterPrefabs != null)
            {
                foreach (var p in extendedParameters.parameterPrefabs)
                    if (p != null) currentPrefabs.Add(p);
            }

            foreach (var prefab in availablePrefabs)
            {
                var p = prefab;
                var isSelected = currentPrefabs.Contains(p);
                var content = new GUIContent(p.name + (isSelected ? " ✓" : ""));
                menu.AddItem(content, isSelected, () =>
                {
                    var s = target as ExtendedParameters;
                    if (s == null) return;

                    Undo.RecordObject(s, "Parameter Prefabs Toggle");
                    var list = new List<GameObject>();
                    if (s.parameterPrefabs != null)
                    {
                        foreach (var existing in s.parameterPrefabs)
                            if (existing != null) list.Add(existing);
                    }

                    if (list.Contains(p))
                        list.Remove(p);
                    else
                        list.Add(p);

                    s.parameterPrefabs = list.ToArray();
                    EditorUtility.SetDirty(s);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(s);
                });
            }

            menu.ShowAsContext();
        }
    }
}
