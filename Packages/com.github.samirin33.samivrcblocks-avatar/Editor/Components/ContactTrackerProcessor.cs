using System;
using System.Collections.Generic;
using System.Linq;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf.animator;
using nadena.dev.ndmf.runtime;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;
using VRC.Dynamics;
using VRC.SDK3.Dynamics.Constraint.Components;
using VRC.SDK3.Dynamics.Contact.Components;
using Samirin33.NDMF.Animation;
using Samirin33.NDMF.Base;
using Samirin33.NDMF.Base.Plugin;
using Samirin33.NDMF.Constraints;

#if SAMIVRCBLOCKS_VRCSDK_CONTACT_ADVANCED_PARAMS
using AdvancedParameter = VRC.Dynamics.ContactReceiver.AdvancedParameter;
#endif

namespace Samirin33.NDMF.Components.Editor
{
    /// <summary>
    /// ContactTracker のビルド時処理。
    /// 同一アバター上の全インスタンスを 1 つの Direct BlendTree にまとめ、
    /// パラメーター接頭辞だけを分けて競合を避ける。
    /// </summary>
    [InitializeOnLoad]
    internal static class ContactTrackerProcessor
    {
        /// <summary>Packages/.../Runtime/Components/ContactTracker/Prefab/ContactTracker.prefab</summary>
        private const string PrefabGuid = "2c5a589e06134234eaf895fd2d3f1fa8";

        private const string TemplateParameterPrefix = "SB/ContactTracker/00";
        private const string ModuleObjectName = "ContactTracker_Module";
        private const string InstanceObjectName = "ContactTracker";
        private const string ControllerName = "ContactTracker_Merged";
        private const string LayerName = "ContactTrackerDBT";
        private const string ConstOneParameter = SamirinGeneratedParameters.ConstOne;
        private static string GeneratedFolder => "Assets/Generated/SamiVRCBlocks/ContactTracker";

        private const string IsActiveProperty = "IsActive";
        private const string SmoothingFactorAnimProperty = "SmoothingFactor";

        private static readonly string[] PositionSuffixes =
        {
            ContactTracker.SuffixSenderLocalPositionX,
            ContactTracker.SuffixSenderLocalPositionY,
            ContactTracker.SuffixSenderLocalPositionZ,
        };

        private sealed class InstancePlan
        {
            public ContactTracker Component;
            public string ParameterPrefix;
            public string InstancePath;
            public GameObject Instance;
            public VRCContactReceiver Receiver;
            public VRCPositionConstraint Constraint;
        }

        static ContactTrackerProcessor()
        {
            SamirinMABaseSingleBuildRegistry.Register<ContactTracker>(Build);
            SamirinMABaseSingleBuildRegistry.RegisterReplace<ContactTracker>(RemapAll);
        }

        #region Build

        public static void Build(GameObject avatarRootObject, ContactTracker[] components)
        {
            if (avatarRootObject == null || components == null || components.Length == 0)
                return;

#if !SAMIVRCBLOCKS_VRCSDK_CONTACT_ADVANCED_PARAMS
            foreach (var component in components)
            {
                if (component == null) continue;
                SamirinBuildContext.ReportError(
                    "[ContactTracker] SenderLocalPosition（Contact Advanced Parameters）には VRChat SDK 3.10.6 以上が必要です。",
                    component);
            }
            return;
#else
            var context = SamirinBuildContext.Current;
            if (context == null)
            {
                SamirinBuildContext.ReportError(
                    "[ContactTracker] NDMF のビルド外では機構の付与とアニメーションの書き換えを行えません。",
                    avatarRootObject);
                return;
            }

            var prefab = LoadPrefab();
            if (prefab == null)
            {
                SamirinBuildContext.ReportError(
                    "[ContactTracker] ContactTracker.prefab が見つかりません。Packages/com.github.samirin33.samivrcblocks-avatar/Runtime/Components/ContactTracker/Prefab/ContactTracker.prefab を確認してください。",
                    avatarRootObject);
                return;
            }

            var sourceController = LoadTemplateController(prefab);
            if (sourceController == null)
            {
                SamirinBuildContext.ReportError(
                    "[ContactTracker] プレハブの Animator Controller を取得できませんでした。",
                    avatarRootObject);
                return;
            }

            var ids = AssignParameterIds(components);
            var plans = new List<InstancePlan>();

            foreach (var component in components)
            {
                if (component == null || !ids.TryGetValue(component, out var id))
                    continue;
                if (!Validate(component, avatarRootObject))
                    continue;

                var plan = InstantiateMechanism(component, prefab, ContactTracker.ParameterRoot + "/" + id);
                if (plan == null)
                    continue;

                plan.InstancePath = RuntimeUtil.RelativePath(avatarRootObject.transform, plan.Instance.transform);
                plans.Add(plan);
            }

            if (plans.Count == 0)
                return;

            var controller = BuildMergedController(sourceController, plans, null);
            if (controller == null)
            {
                foreach (var plan in plans)
                {
                    if (plan.Instance != null)
                        Object.DestroyImmediate(plan.Instance);
                }
                return;
            }

            var module = ModularAvatarMergeAnimatorUtility.RegisterMergeAnimatorModule(
                avatarRootObject, ModuleObjectName, controller, layerPriority: 0, matchAvatarWriteDefaults: true);
            if (module == null)
            {
                SamirinBuildContext.ReportError("[ContactTracker] MA Merge Animator の登録に失敗しました。", avatarRootObject);
                return;
            }

            SetMergeAnimatorAbsolute(module);

            using (var animators = new SamirinAnimatorServicesScope(context))
            {
                foreach (var plan in plans)
                    ExpandAnimations(plan.Component, animators.Services);
            }
#endif
        }

        /// <summary>
        /// インスペクターからのマニュアル生成。プレハブ機構は展開せず、
        /// 想定パス（{Component}/ContactTracker）で Absolute な Animator を書き出し MA Merge Animator を付ける。
        /// </summary>
        public static AnimatorController[] BuildManual(GameObject avatarRootObject, params ContactTracker[] components)
        {
#if !SAMIVRCBLOCKS_VRCSDK_CONTACT_ADVANCED_PARAMS
            if (components != null)
            {
                foreach (var component in components)
                {
                    if (component == null) continue;
                    SamirinBuildContext.ReportError(
                        "[ContactTracker] SenderLocalPosition（Contact Advanced Parameters）には VRChat SDK 3.10.6 以上が必要です。",
                        component);
                }
            }
            return Array.Empty<AnimatorController>();
#else
            if (avatarRootObject == null || components == null || components.Length == 0)
                return Array.Empty<AnimatorController>();

            var prefab = LoadPrefab();
            if (prefab == null)
            {
                SamirinBuildContext.ReportError(
                    "[ContactTracker] ContactTracker.prefab が見つかりません。Packages/com.github.samirin33.samivrcblocks-avatar/Runtime/Components/ContactTracker/Prefab/ContactTracker.prefab を確認してください。",
                    avatarRootObject);
                return Array.Empty<AnimatorController>();
            }

            var sourceController = LoadTemplateController(prefab);
            if (sourceController == null)
            {
                SamirinBuildContext.ReportError(
                    "[ContactTracker] プレハブの Animator Controller を取得できませんでした。",
                    avatarRootObject);
                return Array.Empty<AnimatorController>();
            }

            var ids = AssignParameterIds(components);
            var plans = new List<InstancePlan>();

            foreach (var component in components)
            {
                if (component == null || !ids.TryGetValue(component, out var id))
                    continue;
                if (!Validate(component, avatarRootObject))
                    continue;

                plans.Add(new InstancePlan
                {
                    Component = component,
                    ParameterPrefix = ContactTracker.ParameterRoot + "/" + id,
                    InstancePath = GetExpectedInstancePath(avatarRootObject, component),
                });
            }

            if (plans.Count == 0)
                return Array.Empty<AnimatorController>();

            var manualPath = GeneratedFolder + "/" + ControllerName + ".controller";
            var controller = BuildMergedController(sourceController, plans, manualPath);
            if (controller == null)
                return Array.Empty<AnimatorController>();

            var module = ModularAvatarMergeAnimatorUtility.RegisterMergeAnimatorModule(
                avatarRootObject, ModuleObjectName, controller, layerPriority: 0, matchAvatarWriteDefaults: true);
            if (module == null)
            {
                SamirinBuildContext.ReportError("[ContactTracker] MA Merge Animator の登録に失敗しました。", avatarRootObject);
                return Array.Empty<AnimatorController>();
            }

            SetMergeAnimatorAbsolute(module);
            return new[] { controller };
#endif
        }

        private static string GetExpectedInstancePath(GameObject avatarRootObject, ContactTracker component)
        {
            var componentPath = RuntimeUtil.RelativePath(avatarRootObject.transform, component.transform);
            return string.IsNullOrEmpty(componentPath)
                ? InstanceObjectName
                : componentPath + "/" + InstanceObjectName;
        }

        private static Dictionary<ContactTracker, string> AssignParameterIds(ContactTracker[] components)
        {
            var result = new Dictionary<ContactTracker, string>();
            var used = new HashSet<string>(StringComparer.Ordinal);

            foreach (var component in components)
            {
                if (component == null)
                    continue;

                var requested = component.ResolvedParameterId;
                if (string.IsNullOrEmpty(requested))
                {
                    SamirinBuildContext.ReportWarning(
                        "[ContactTracker] パラメーター ID が未設定のためスキップします。",
                        component);
                    continue;
                }

                if (!used.Add(requested))
                {
                    SamirinBuildContext.ReportWarning(
                        $"[ContactTracker] パラメーター ID「{requested}」が重複しているためスキップします。",
                        component);
                    continue;
                }

                result[component] = requested;
            }

            return result;
        }

        private static bool Validate(ContactTracker component, GameObject avatarRootObject)
        {
            var avatarRoot = avatarRootObject.transform;
            if (component.transform == avatarRoot)
            {
                SamirinBuildContext.ReportWarning(
                    "[ContactTracker] アバタールート自身には付けられません。追従させたい子オブジェクトに付けてください。",
                    component);
                return false;
            }

            if (!component.transform.IsChildOf(avatarRoot))
            {
                SamirinBuildContext.ReportWarning(
                    "[ContactTracker] アバター配下のオブジェクトに付けてください。",
                    component);
                return false;
            }

            if (string.IsNullOrEmpty(component.ResolvedParameterId))
            {
                SamirinBuildContext.ReportWarning(
                    "[ContactTracker] パラメーター ID が未設定のためスキップします。",
                    component);
                return false;
            }

            if (component.ResolveCollisionTags().Count == 0)
            {
                SamirinBuildContext.ReportWarning(
                    "[ContactTracker] Collision Tag が空のためスキップします。プリセットか追加タグを指定してください。",
                    component);
                return false;
            }

            return true;
        }

        private static GameObject LoadPrefab()
        {
            var path = AssetDatabase.GUIDToAssetPath(PrefabGuid);
            if (string.IsNullOrEmpty(path))
                return null;
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static AnimatorController LoadTemplateController(GameObject prefab)
        {
            var merge = prefab.GetComponent<ModularAvatarMergeAnimator>();
            if (merge != null && merge.animator is AnimatorController fromMerge)
                return fromMerge;

            var animator = prefab.GetComponent<Animator>();
            return animator != null ? animator.runtimeAnimatorController as AnimatorController : null;
        }

        private static InstancePlan InstantiateMechanism(ContactTracker component, GameObject prefab, string parameterPrefix)
        {
            var instance = Object.Instantiate(prefab, component.transform, false);
            instance.name = UniqueChildName(component.transform, InstanceObjectName);

            // 共有モジュール側で Animator を載せるため、インスタンス側の Merge / Animator / WorldFix は外す。
            StripBuildOnlyComponents(instance);
            ApplyWorldScaleFix(component.gameObject);

            var receiver = instance.GetComponentInChildren<VRCContactReceiver>(true);
            var constraint = instance.GetComponentInChildren<VRCPositionConstraint>(true);
            if (receiver == null || constraint == null)
            {
                SamirinBuildContext.ReportError(
                    "[ContactTracker] プレハブに ContactReceiver または VRC Position Constraint がありません。",
                    component, instance);
                Object.DestroyImmediate(instance);
                return null;
            }

            ConfigureReceiver(receiver, component, parameterPrefix);
            ConfigureConstraint(constraint, component);

            component.BuiltRoot = instance.transform;
            component.BuiltReceiver = receiver;
            component.BuiltConstraint = constraint;
            component.BuiltParameterPrefix = parameterPrefix;

            return new InstancePlan
            {
                Component = component,
                ParameterPrefix = parameterPrefix,
                Instance = instance,
                Receiver = receiver,
                Constraint = constraint,
            };
        }

        private static void StripBuildOnlyComponents(GameObject instance)
        {
            foreach (var merge in instance.GetComponentsInChildren<ModularAvatarMergeAnimator>(true))
                Object.DestroyImmediate(merge);
            foreach (var animator in instance.GetComponentsInChildren<Animator>(true))
                Object.DestroyImmediate(animator);
            foreach (var worldFix in instance.GetComponentsInChildren<WorldFix>(true))
                Object.DestroyImmediate(worldFix);
        }

        private static void ApplyWorldScaleFix(GameObject target)
        {
            var worldOrigin = WorldFix.GetWorldOriginTransform();
            if (worldOrigin == null)
            {
                SamirinBuildContext.ReportWarning(
                    "[ContactTracker] World プレハブが見つからないためスケール固定をスキップします。",
                    target);
                return;
            }

            if (target.GetComponent<VRCScaleConstraint>() != null)
                return;

            var raw = target.AddComponent<VRCScaleConstraint>();
            raw.AffectsScaleX = true;
            raw.AffectsScaleY = true;
            raw.AffectsScaleZ = true;
            raw.ScaleAtRest = Vector3.one;
            raw.ScaleOffset = Vector3.one;

            var wrapper = (VRCScaleConstraintWrapper)AllConstraint.FromComponent(raw);
            wrapper.TargetTransform = null;
            wrapper.SolveInLocalSpace = false;
            wrapper.AddSource(worldOrigin, 1f);
            wrapper.Weight = 1f;
            wrapper.IsActive = true;
            wrapper.Locked = true;
        }

        private static void ConfigureReceiver(VRCContactReceiver receiver, ContactTracker component, string parameterPrefix)
        {
            receiver.shapeType = (ContactBase.ShapeType)(int)component.ResolveShapeType();
            receiver.radius = component.radius;
            receiver.height = component.height;
            receiver.size = component.size;
            receiver.localOnly = component.localOnly;
            receiver.allowSelf = component.allowSelf;
            receiver.allowOthers = component.allowOthers;
            receiver.collisionTags = component.ResolveCollisionTags();
            receiver.receiverType = ContactReceiver.ReceiverType.Proximity;
            receiver.parameter = parameterPrefix;
#if SAMIVRCBLOCKS_VRCSDK_CONTACT_ADVANCED_PARAMS
            receiver.advancedParameters = (AdvancedParameter)(int)component.ResolveAdvancedParameters();
#endif
            receiver.writeToMaterials = component.writeToMaterials;
            receiver.writeToMaterialsContactTags = component.writeToMaterialsContactTags;
            receiver.separateShaderParameter = component.separateShaderParameter ?? string.Empty;
            receiver.shaderTargetRenderers = ClampRenderers(component.shaderTargetRenderers);
            receiver.enabled = true;
        }

        private static Renderer[] ClampRenderers(Renderer[] renderers)
        {
            var result = new List<Renderer>();
            if (renderers == null)
                return Array.Empty<Renderer>();

            foreach (var renderer in renderers)
            {
                if (renderer == null || result.Contains(renderer))
                    continue;
                result.Add(renderer);
                if (result.Count >= 4)
                    break;
            }

            return result.ToArray();
        }

        private static void ConfigureConstraint(VRCPositionConstraint constraint, ContactTracker component)
        {
            constraint.TargetTransform = component.transform;
            constraint.SmoothingFactor = Mathf.Max(0f, component.smoothingFactor);
            constraint.enabled = true;

            var wrapper = (VRCPositionConstraintWrapper)AllConstraint.FromComponent(constraint);
            wrapper.IsActive = component.constraintActive;
            wrapper.Locked = true;
        }

        private static void SetMergeAnimatorAbsolute(GameObject module)
        {
            var merge = module != null ? module.GetComponent<ModularAvatarMergeAnimator>() : null;
            if (merge == null)
                return;

            var so = new SerializedObject(merge);
            var pathMode = so.FindProperty("pathMode");
            if (pathMode != null)
                pathMode.intValue = (int)MergeAnimatorPathMode.Absolute;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string UniqueChildName(Transform parent, string baseName)
        {
            var names = new HashSet<string>();
            foreach (Transform child in parent)
                names.Add(child.name);

            if (!names.Contains(baseName))
                return baseName;

            for (var i = 1; ; i++)
            {
                var candidate = baseName + " (" + i + ")";
                if (!names.Contains(candidate))
                    return candidate;
            }
        }

        #endregion

        #region Merged Animator

        private static AnimatorController BuildMergedController(
            AnimatorController source,
            List<InstancePlan> plans,
            string manualAssetPath)
        {
            var controller = ModularAvatarMergeAnimatorUtility.CreateGeneratedController(ControllerName, manualAssetPath);
            if (controller == null)
                return null;

            EnsureFloatParameter(controller, ConstOneParameter, 1f);
            EnsureFloatParameter(controller, "Blend", 0f);

            var templateRoot = FindTemplateTrackerTree(source);
            if (templateRoot == null)
            {
                SamirinBuildContext.ReportError(
                    "[ContactTracker] テンプレート Controller から Tracker BlendTree を取得できませんでした。",
                    source);
                return null;
            }

            var children = new List<ChildMotion>();
            foreach (var plan in plans)
            {
                EnsureTrackerParameters(controller, plan.ParameterPrefix);

                var tree = CloneBlendTreeDeep(templateRoot);
                tree.name = "Tracker_" + plan.ParameterPrefix.Replace('/', '_');
                RemapTreeParameters(tree, TemplateParameterPrefix, plan.ParameterPrefix);
                RemapTreeClipPaths(tree, plan.InstancePath);
                RegisterTreeAssets(tree, controller);

                children.Add(new ChildMotion
                {
                    motion = tree,
                    directBlendParameter = ConstOneParameter,
                    timeScale = 1f,
                });
            }

            var rootDbt = new BlendTree
            {
                name = "DBT",
                blendType = BlendTreeType.Direct,
                useAutomaticThresholds = false,
            };
            AnimatorControllerAssetUtility.EnsureSubAsset(rootDbt, controller);
            rootDbt.children = children.ToArray();

            if (controller.layers.Length > 0)
                controller.RemoveLayer(0);

            var stateMachine = new AnimatorStateMachine { name = LayerName };
            var state = stateMachine.AddState("DBT", new Vector3(300f, 120f, 0f));
            state.writeDefaultValues = true;
            state.motion = rootDbt;
            stateMachine.defaultState = state;

            controller.AddLayer(new AnimatorControllerLayer
            {
                name = LayerName,
                defaultWeight = 1f,
                stateMachine = stateMachine,
            });

            AnimatorControllerAssetUtility.RegisterControllerHierarchy(controller);
            return ModularAvatarMergeAnimatorUtility.FinalizeGeneratedController(controller);
        }

        private static BlendTree FindTemplateTrackerTree(AnimatorController source)
        {
            if (source == null || source.layers.Length == 0)
                return null;

            var layer = source.layers[0];
            var state = layer.stateMachine != null ? layer.stateMachine.defaultState : null;
            if (!(state?.motion is BlendTree rootDbt) || rootDbt.children == null || rootDbt.children.Length == 0)
                return null;

            // DBT → Tracker_00（Direct）をテンプレートにする。
            return rootDbt.children[0].motion as BlendTree;
        }

        private static void EnsureTrackerParameters(AnimatorController controller, string parameterPrefix)
        {
            EnsureFloatParameter(controller, parameterPrefix, 0f);
            foreach (var suffix in PositionSuffixes)
                EnsureFloatParameter(controller, parameterPrefix + suffix, 0f);
        }

        private static void EnsureFloatParameter(AnimatorController controller, string name, float defaultValue)
        {
            if (controller.parameters.Any(p => p.name == name))
                return;

            controller.AddParameter(new AnimatorControllerParameter
            {
                name = name,
                type = AnimatorControllerParameterType.Float,
                defaultFloat = defaultValue,
            });
        }

        private static BlendTree CloneBlendTreeDeep(BlendTree source)
        {
            var clone = new BlendTree();
            EditorUtility.CopySerialized(source, clone);
            clone.name = source.name;

            if (source.children == null || source.children.Length == 0)
                return clone;

            var children = new ChildMotion[source.children.Length];
            for (var i = 0; i < source.children.Length; i++)
            {
                var child = source.children[i];
                children[i] = child;
                if (child.motion is BlendTree childTree)
                    children[i].motion = CloneBlendTreeDeep(childTree);
                else if (child.motion is AnimationClip clip)
                    children[i].motion = Object.Instantiate(clip);
            }

            clone.children = children;
            return clone;
        }

        private static void RemapTreeParameters(BlendTree tree, string fromPrefix, string toPrefix)
        {
            if (tree == null)
                return;

            tree.blendParameter = ReplacePrefix(tree.blendParameter, fromPrefix, toPrefix);
            tree.blendParameterY = ReplacePrefix(tree.blendParameterY, fromPrefix, toPrefix);

            if (tree.children == null)
                return;

            var children = tree.children;
            for (var i = 0; i < children.Length; i++)
            {
                var child = children[i];
                child.directBlendParameter = ReplacePrefix(child.directBlendParameter, fromPrefix, toPrefix);
                children[i] = child;
                if (child.motion is BlendTree childTree)
                    RemapTreeParameters(childTree, fromPrefix, toPrefix);
            }

            tree.children = children;
        }

        private static string ReplacePrefix(string value, string fromPrefix, string toPrefix)
        {
            if (string.IsNullOrEmpty(value) || string.IsNullOrEmpty(fromPrefix))
                return value;
            if (value == fromPrefix)
                return toPrefix;
            if (value.StartsWith(fromPrefix, StringComparison.Ordinal))
                return toPrefix + value.Substring(fromPrefix.Length);
            return value;
        }

        private static void RemapTreeClipPaths(BlendTree tree, string instancePath)
        {
            if (tree == null)
                return;

            if (tree.children == null)
                return;

            foreach (var child in tree.children)
            {
                if (child.motion is BlendTree childTree)
                    RemapTreeClipPaths(childTree, instancePath);
                else if (child.motion is AnimationClip clip)
                    RemapClipPaths(clip, instancePath);
            }
        }

        private static void RemapClipPaths(AnimationClip clip, string instancePath)
        {
            if (clip == null)
                return;

            var bindings = AnimationUtility.GetCurveBindings(clip);
            foreach (var binding in bindings)
            {
                var local = binding.path ?? string.Empty;
                // テンプレートは ContactTracker ルート基準の "X" / "X/Y" / "X/Y/Z"。
                var absolute = string.IsNullOrEmpty(instancePath)
                    ? local
                    : string.IsNullOrEmpty(local) ? instancePath : instancePath + "/" + local;

                if (absolute == local)
                    continue;

                var curve = AnimationUtility.GetEditorCurve(clip, binding);
                AnimationUtility.SetEditorCurve(clip, binding, null);

                var newBinding = binding;
                newBinding.path = absolute;
                AnimationUtility.SetEditorCurve(clip, newBinding, curve);
            }
        }

        private static void RegisterTreeAssets(BlendTree tree, AnimatorController controller)
        {
            if (tree == null)
                return;

            AnimatorControllerAssetUtility.EnsureSubAsset(tree, controller);
            if (tree.children == null)
                return;

            foreach (var child in tree.children)
            {
                if (child.motion is BlendTree childTree)
                    RegisterTreeAssets(childTree, controller);
                else if (child.motion != null)
                    AnimatorControllerAssetUtility.EnsureSubAsset(child.motion, controller);
            }
        }

        #endregion

        #region Animation Remap

        public static void RemapAll(GameObject avatarRootObject, ContactTracker[] components)
        {
            if (avatarRootObject == null || components == null)
                return;

            var context = SamirinBuildContext.Current;
            if (context == null)
                return;

            using (var animators = new SamirinAnimatorServicesScope(context))
            {
                foreach (var component in components)
                {
                    if (component == null || component.BuiltConstraint == null)
                        continue;
                    ExpandAnimations(component, animators.Services);
                }
            }
        }

        private static void ExpandAnimations(ContactTracker component, AnimatorServicesContext services)
        {
            var remapper = services.ObjectPathRemapper;
            var componentPath = remapper.GetVirtualPathForObject(component.transform);

            var constraint = component.BuiltConstraint;
            var constraintPath = constraint != null
                ? remapper.GetVirtualPathForObject(constraint.transform)
                : null;
            var constraintType = constraint != null ? constraint.GetType() : typeof(VRCPositionConstraint);

            var clips = new List<VirtualClip>(services.AnimationIndex.GetClipsForObjectPath(componentPath));
            foreach (var clip in clips)
            {
                if (clip == null || clip.IsMarkerClip)
                    continue;

                var bindings = new List<EditorCurveBinding>(clip.GetFloatCurveBindings());
                foreach (var binding in bindings)
                {
                    if (binding.type != typeof(ContactTracker))
                        continue;
                    if ((binding.path ?? string.Empty) != componentPath)
                        continue;

                    var curve = clip.GetFloatCurve(binding);
                    clip.SetFloatCurve(binding, null);
                    if (curve == null || string.IsNullOrEmpty(constraintPath))
                        continue;

                    switch (binding.propertyName)
                    {
                        case ContactTracker.ConstraintActiveProperty:
                            clip.SetFloatCurve(
                                EditorCurveBinding.FloatCurve(constraintPath, constraintType, IsActiveProperty),
                                CloneCurve(curve));
                            break;
                        case ContactTracker.SmoothingFactorProperty:
                            clip.SetFloatCurve(
                                EditorCurveBinding.FloatCurve(constraintPath, constraintType, SmoothingFactorAnimProperty),
                                CloneCurve(curve));
                            break;
                    }
                }
            }
        }

        private static AnimationCurve CloneCurve(AnimationCurve curve)
        {
            return new AnimationCurve(curve.keys)
            {
                preWrapMode = curve.preWrapMode,
                postWrapMode = curve.postWrapMode,
            };
        }

        #endregion
    }
}
