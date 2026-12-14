using System.Collections.Generic;
using System.Linq;
using nadena.dev.ndmf.runtime;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using Samirin33.Editor;
using Samirin33.NDMF.Base.Editor;

namespace Samirin33.NDMF.Components.Editor
{
    [CustomEditor(typeof(ContactTracker))]
    [CanEditMultipleObjects]
    public class ContactTrackerEditor : SamirinMABaseEditor
    {
        private SerializedProperty _collisionTagPreset;
        private SerializedProperty _additionalCollisionTags;
        private SerializedProperty _shapeType;
        private SerializedProperty _radius;
        private SerializedProperty _height;
        private SerializedProperty _size;
        private SerializedProperty _allowSelf;
        private SerializedProperty _allowOthers;
        private SerializedProperty _localOnly;
        private SerializedProperty _advancedParameters;
        private SerializedProperty _writeToMaterials;
        private SerializedProperty _writeToMaterialsContactTags;
        private SerializedProperty _separateShaderParameter;
        private SerializedProperty _shaderTargetRenderers;
        private SerializedProperty _parameterId;
        private SerializedProperty _constraintActive;
        private SerializedProperty _smoothingFactor;

        private void OnEnable()
        {
            _collisionTagPreset = serializedObject.FindProperty("collisionTagPreset");
            _additionalCollisionTags = serializedObject.FindProperty("additionalCollisionTags");
            _shapeType = serializedObject.FindProperty("shapeType");
            _radius = serializedObject.FindProperty("radius");
            _height = serializedObject.FindProperty("height");
            _size = serializedObject.FindProperty("size");
            _allowSelf = serializedObject.FindProperty("allowSelf");
            _allowOthers = serializedObject.FindProperty("allowOthers");
            _localOnly = serializedObject.FindProperty("localOnly");
            _advancedParameters = serializedObject.FindProperty("advancedParameters");
            _writeToMaterials = serializedObject.FindProperty("writeToMaterials");
            _writeToMaterialsContactTags = serializedObject.FindProperty("writeToMaterialsContactTags");
            _separateShaderParameter = serializedObject.FindProperty("separateShaderParameter");
            _shaderTargetRenderers = serializedObject.FindProperty("shaderTargetRenderers");
            _parameterId = serializedObject.FindProperty("parameterId");
            _constraintActive = serializedObject.FindProperty("constraintActive");
            _smoothingFactor = serializedObject.FindProperty("smoothingFactor");
        }

        public override void OnInspectorGUI()
        {
            DrawWithBlueBackground(() =>
            {
                serializedObject.Update();

                DrawHelpBoxWithDefaultFont(
                    "ContactReceiver で任意の ContactSender の位置を読み取り、このオブジェクトをその位置へ追従させます。" +
                    "同一アバター上の複数 ContactTracker は 1 つの Direct BlendTree にまとまり、パラメーターだけが分かれます。" +
                    "Constraint 有効・スムージングはアニメーションで操作でき、ビルド時に生成先へ書き換えます。",
                    MessageType.Info);

                EditorGUILayout.LabelField("Contact");
                BeginSection();
                EditorGUILayout.PropertyField(_collisionTagPreset, new GUIContent("Collision Tag プリセット", _collisionTagPreset.tooltip));
                EditorGUILayout.PropertyField(
                    _additionalCollisionTags,
                    new GUIContent("追加 Collision Tags", _additionalCollisionTags.tooltip),
                    true);

                if (!_collisionTagPreset.hasMultipleDifferentValues
                    && !_additionalCollisionTags.hasMultipleDifferentValues)
                {
                    var component = target as ContactTracker;
                    if (component != null && component.ResolveCollisionTags().Count == 0)
                    {
                        DrawHelpBoxWithDefaultFont(
                            "Collision Tag を指定してください。未指定のままビルドするとスキップされます。",
                            MessageType.Warning);
                    }
                    else if (component != null)
                    {
                        EditorGUILayout.LabelField("使用タグ", string.Join(", ", component.ResolveCollisionTags()));
                    }
                }

                // 旧 Plane(=2) は未対応のため Sphere へ寄せる
                if (!_shapeType.hasMultipleDifferentValues
                    && !System.Enum.IsDefined(typeof(ContactTracker.ShapeType), _shapeType.intValue))
                    _shapeType.intValue = (int)ContactTracker.ShapeType.Sphere;

                EditorGUILayout.PropertyField(_shapeType, new GUIContent("形状", _shapeType.tooltip));

                var shape = (ContactTracker.ShapeType)_shapeType.intValue;
                if (shape == ContactTracker.ShapeType.Sphere || shape == ContactTracker.ShapeType.Capsule)
                    EditorGUILayout.PropertyField(_radius, new GUIContent("半径", _radius.tooltip));
                if (shape == ContactTracker.ShapeType.Capsule)
                    EditorGUILayout.PropertyField(_height, new GUIContent("高さ", _height.tooltip));
                if (shape == ContactTracker.ShapeType.Box)
                    EditorGUILayout.PropertyField(_size, new GUIContent("サイズ", _size.tooltip));

                EditorGUILayout.PropertyField(_allowSelf, new GUIContent("Allow Self", _allowSelf.tooltip));
                EditorGUILayout.PropertyField(_allowOthers, new GUIContent("Allow Others", _allowOthers.tooltip));
                EditorGUILayout.PropertyField(_localOnly, new GUIContent("Local Only", _localOnly.tooltip));
                if (!_localOnly.hasMultipleDifferentValues && _localOnly.boolValue)
                {
                    DrawHelpBoxWithDefaultFont(
                        "Local Only のとき、他のプレイヤーの環境では Contact が動かないため追従しません。",
                        MessageType.None);
                }
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(5);

                EditorGUILayout.LabelField("パラメーター");
                BeginSection();
                EditorGUILayout.PropertyField(_parameterId, new GUIContent("パラメーター ID", _parameterId.tooltip));
                if (!_parameterId.hasMultipleDifferentValues)
                {
                    if (string.IsNullOrWhiteSpace(_parameterId.stringValue))
                    {
                        DrawHelpBoxWithDefaultFont(
                            "パラメーター ID は必須です。未設定のままビルドするとスキップされます。",
                            MessageType.Warning);
                    }
                    else
                    {
                        EditorGUILayout.LabelField("接頭辞", ContactTracker.ParameterRoot + "/" + _parameterId.stringValue.Trim());
                    }
                }

                EditorGUI.BeginChangeCheck();
                var advanced = (ContactTracker.AdvancedParameters)_advancedParameters.intValue;
                advanced = (ContactTracker.AdvancedParameters)EditorGUILayout.EnumFlagsField(
                    new GUIContent("Advanced Parameters", _advancedParameters.tooltip),
                    advanced);
                if (EditorGUI.EndChangeCheck())
                    _advancedParameters.intValue = (int)(advanced | ContactTracker.AdvancedParameters.SenderLocalPosition);

                if (!_advancedParameters.hasMultipleDifferentValues
                    && (_advancedParameters.intValue & (int)ContactTracker.AdvancedParameters.SenderLocalPosition) == 0)
                {
                    DrawHelpBoxWithDefaultFont(
                        "追従には SenderLocalPosition が必要なため、ビルド時に自動でオンになります。",
                        MessageType.Info);
                }

                DrawReservedParameterCopies();
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(5);

                EditorGUILayout.LabelField("Material Contacts");
                BeginSection();
                EditorGUILayout.PropertyField(_writeToMaterials, new GUIContent("Write to Shaders", _writeToMaterials.tooltip));
                using (new EditorGUI.DisabledScope(!_writeToMaterials.boolValue && !_writeToMaterials.hasMultipleDifferentValues))
                {
                    EditorGUILayout.PropertyField(
                        _writeToMaterialsContactTags,
                        new GUIContent("Write Collision Tags", _writeToMaterialsContactTags.tooltip));
                    EditorGUILayout.PropertyField(
                        _separateShaderParameter,
                        new GUIContent("Shader Parameter Override", _separateShaderParameter.tooltip));
                    EditorGUILayout.PropertyField(
                        _shaderTargetRenderers,
                        new GUIContent("Target Renderers", _shaderTargetRenderers.tooltip),
                        true);
                    if (!_shaderTargetRenderers.hasMultipleDifferentValues && _shaderTargetRenderers.arraySize > 4)
                    {
                        DrawHelpBoxWithDefaultFont(
                            "Material Contacts の Target Renderers は最大 4 つまでです。ビルド時に先頭 4 つだけ使います。",
                            MessageType.Info);
                    }

                    DrawReservedShaderParameterCopies();
                }
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(5);

                EditorGUILayout.LabelField("Position Constraint");
                BeginSection();
                EditorGUILayout.PropertyField(_constraintActive, new GUIContent("Constraint 有効", _constraintActive.tooltip));
                DrawSmoothWeightField(_smoothingFactor, new GUIContent("スムージング", _smoothingFactor.tooltip));
                EditorGUILayout.EndVertical();

                EditorGUILayout.Space(8);
                if (DrawManualGenerateSection())
                {
                    serializedObject.ApplyModifiedProperties();
                    ManualGenerateAnimator();
                }

                serializedObject.ApplyModifiedProperties();
            });
        }

        private void ManualGenerateAnimator()
        {
            ManualGenerateAnimatorsPerAvatar<ContactTracker>(
                targets,
                "ContactTracker",
                "Manual Generate ContactTracker Animator",
                (avatarRoot, all) => ContactTrackerProcessor.BuildManual(avatarRoot, all));
        }

        private void DrawReservedParameterCopies()
        {
            if (serializedObject.isEditingMultipleObjects)
            {
                DrawHelpBoxWithDefaultFont("複数選択中は予約パラメーターのコピー・追加はできません。", MessageType.None);
                return;
            }

            var component = target as ContactTracker;
            if (component == null)
                return;

            var entries = component.EnumerateReservedAnimatorParameters();
            if (entries.Count == 0)
                return;

            EditorGUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("予約パラメーター", EditorStyles.miniBoldLabel);
            GUILayout.FlexibleSpace();
            if (SamirinUi.IconLabelButton(
                    SamirinUi.Icons.Add,
                    "すべて Animator に追加",
                    "未登録の予約パラメーターを FX Animator へ追加",
                    GUILayout.Width(160f)))
                AddAllReservedParametersToAnimator(component, entries);
            EditorGUILayout.EndHorizontal();

            var controller = FindFxController(component);
            foreach (var entry in entries)
            {
                var exists = controller != null && HasParameter(controller, entry.Name);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.SelectableLabel(
                    $"{entry.Name}  ({FormatType(entry.Type)})",
                    GUILayout.Height(EditorGUIUtility.singleLineHeight));
                if (DrawCopyIconButton("パラメーター名をコピー"))
                    EditorGUIUtility.systemCopyBuffer = entry.Name;

                using (new EditorGUI.DisabledScope(exists))
                {
                    var tooltip = exists
                        ? "FX Animator に既に存在します"
                        : "FX Animator に追加";
                    if (SamirinUi.IconButton(SamirinUi.Icons.Add, tooltip, 24f))
                        AddParameterToAnimator(component, entry);
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        private void DrawReservedShaderParameterCopies()
        {
            if (serializedObject.isEditingMultipleObjects)
                return;

            var component = target as ContactTracker;
            if (component == null || !component.writeToMaterials)
                return;

            var names = component.EnumerateReservedShaderParameters();
            if (names.Count == 0)
            {
                if (string.IsNullOrEmpty(component.ResolvedParameterId)
                    && string.IsNullOrWhiteSpace(component.separateShaderParameter))
                {
                    DrawHelpBoxWithDefaultFont(
                        "シェーダープロパティ名を決めるには、パラメーター ID か Shader Parameter Override を指定してください。",
                        MessageType.None);
                }
                return;
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("予約シェーダープロパティ", EditorStyles.miniBoldLabel);
            foreach (var name in names)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.SelectableLabel(name, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                if (DrawCopyIconButton("パラメーター名をコピー"))
                    EditorGUIUtility.systemCopyBuffer = name;
                EditorGUILayout.EndHorizontal();
            }
        }

        private static string FormatType(AnimatorControllerParameterType type)
        {
            switch (type)
            {
                case AnimatorControllerParameterType.Float: return "Float";
                case AnimatorControllerParameterType.Int: return "Int";
                case AnimatorControllerParameterType.Bool: return "Bool";
                case AnimatorControllerParameterType.Trigger: return "Trigger";
                default: return type.ToString();
            }
        }

        private static AnimatorController FindFxController(ContactTracker component)
        {
            var avatar = RuntimeUtil.FindAvatarInParents(component.transform);
            if (avatar == null)
                return null;

            return VRCAvatarDescriptorControllerUtility.GetController(
                avatar.gameObject, VRCAvatarDescriptor.AnimLayerType.FX);
        }

        private static bool HasParameter(AnimatorController controller, string name)
        {
            return controller.parameters.Any(p => p.name == name);
        }

        private static void AddAllReservedParametersToAnimator(
            ContactTracker component,
            IReadOnlyList<ContactTracker.ReservedAnimatorParameter> entries)
        {
            var controller = FindFxController(component);
            if (controller == null)
            {
                EditorUtility.DisplayDialog(
                    "ContactTracker",
                    "アバターの FX Animator Controller が見つかりません。Avatar Descriptor で FX レイヤーをカスタム設定してください。",
                    "OK");
                return;
            }

            var added = 0;
            Undo.RecordObject(controller, "Add ContactTracker Parameters");
            foreach (var entry in entries)
            {
                if (HasParameter(controller, entry.Name))
                    continue;
                controller.AddParameter(new AnimatorControllerParameter
                {
                    name = entry.Name,
                    type = entry.Type,
                });
                added++;
            }

            if (added > 0)
            {
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssetIfDirty(controller);
            }

            EditorUtility.DisplayDialog(
                "ContactTracker",
                added > 0
                    ? $"FX Animator に {added} 個のパラメーターを追加しました。"
                    : "追加する未登録パラメーターはありませんでした。",
                "OK");
        }

        private static void AddParameterToAnimator(
            ContactTracker component,
            ContactTracker.ReservedAnimatorParameter entry)
        {
            var controller = FindFxController(component);
            if (controller == null)
            {
                EditorUtility.DisplayDialog(
                    "ContactTracker",
                    "アバターの FX Animator Controller が見つかりません。Avatar Descriptor で FX レイヤーをカスタム設定してください。",
                    "OK");
                return;
            }

            if (HasParameter(controller, entry.Name))
                return;

            Undo.RecordObject(controller, "Add ContactTracker Parameter");
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = entry.Name,
                type = entry.Type,
            });
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
        }
    }
}
