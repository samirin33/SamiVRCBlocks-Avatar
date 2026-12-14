using System;
using System.Collections.Generic;
using UnityEngine;
using Samirin33.NDMF.Base;

namespace Samirin33.NDMF.Components
{
    /// <summary>
    /// ContactReceiver（SenderLocalPosition）で任意の ContactSender の位置を読み取り、
    /// このオブジェクトをその位置へ VRC Position Constraint で追従させる。
    /// ビルド時（Generating, MA の前）に ContactTracker プレハブの機構を付与し、
    /// 同一アバター上の複数インスタンスはパラメーターを分けたうえで 1 つの Direct BlendTree にまとめる。
    /// Constraint 有効・スムージングを操作するアニメーションは、ビルド時に生成先へパスを書き換える。
    /// VRCFury 等が後から追加したアニメーションも拾うため、Optimizing（MA の前）でもう一度書き換えてから自身を削除する。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("SamiVRCBlocks-Avatar/SB ContactTracker")]
    public class ContactTracker : SamirinMABaseSingle
    {
        public const string ConstraintActiveProperty = nameof(constraintActive);
        public const string SmoothingFactorProperty = nameof(smoothingFactor);
        public const string ParameterRoot = "SB/ContactTracker";

        /// <summary>VRChat Contact のワールド空間での最大寸法（Box 各辺・Capsule 高さ）。</summary>
        public const float MaxContactWorldSize = 6f;

        /// <summary>VRChat Contact のワールド空間での最大半径（Sphere / Capsule）。直径 6m に相当。</summary>
        public const float MaxContactWorldRadius = 3f;

        /// <summary>
        /// ContactReceiver で使う形状。値は ContactBase.ShapeType に合わせる（Plane=2 は未対応のため欠番）。
        /// </summary>
        public enum ShapeType
        {
            Sphere = 0,
            Capsule = 1,
            Box = 3,
        }

        /// <summary>
        /// VRChat 組み込み Collision Tag プリセット。
        /// 実際のタグ文字列は <see cref="GetPresetTag"/>（パス末尾の空白除去）と一致する。
        /// </summary>
        public enum CollisionTagPreset
        {
            [InspectorName("Custom")]
            Custom = 0,
            [InspectorName("Body Parts/Head")]
            Head,
            [InspectorName("Body Parts/Torso")]
            Torso,
            [InspectorName("Body Parts/Hand")]
            Hand,
            [InspectorName("Body Parts/Hand L")]
            HandL,
            [InspectorName("Body Parts/Hand R")]
            HandR,
            [InspectorName("Body Parts/Foot")]
            Foot,
            [InspectorName("Body Parts/Foot L")]
            FootL,
            [InspectorName("Body Parts/Foot R")]
            FootR,
            [InspectorName("Body Parts/Finger")]
            Finger,
            [InspectorName("Body Parts/Finger L")]
            FingerL,
            [InspectorName("Body Parts/Finger R")]
            FingerR,
            [InspectorName("Body Parts/Finger Index")]
            FingerIndex,
            [InspectorName("Body Parts/Finger Middle")]
            FingerMiddle,
            [InspectorName("Body Parts/Finger Ring")]
            FingerRing,
            [InspectorName("Body Parts/Finger Little")]
            FingerLittle,
            [InspectorName("Body Parts/Finger Index L")]
            FingerIndexL,
            [InspectorName("Body Parts/Finger Middle L")]
            FingerMiddleL,
            [InspectorName("Body Parts/Finger Ring L")]
            FingerRingL,
            [InspectorName("Body Parts/Finger Little L")]
            FingerLittleL,
            [InspectorName("Body Parts/Finger Index R")]
            FingerIndexR,
            [InspectorName("Body Parts/Finger Middle R")]
            FingerMiddleR,
            [InspectorName("Body Parts/Finger Ring R")]
            FingerRingR,
            [InspectorName("Body Parts/Finger Little R")]
            FingerLittleR,
            [InspectorName("Object Traits/Elements/Hot")]
            Hot,
            [InspectorName("Object Traits/Elements/Cold")]
            Cold,
            [InspectorName("Object Traits/Elements/Fire")]
            Fire,
            [InspectorName("Object Traits/Elements/Freezer")]
            Freezer,
            [InspectorName("Object Traits/Elements/Wet")]
            Wet,
            [InspectorName("Object Traits/Elements/Water")]
            Water,
            [InspectorName("Object Traits/Elements/Wind")]
            Wind,
            [InspectorName("Object Traits/Combat/Weapon")]
            Weapon,
            [InspectorName("Object Traits/Combat/Shield")]
            Shield,
            [InspectorName("Object Traits/Combat/Damage")]
            Damage,
            [InspectorName("Object Traits/Combat/Damage Blunt")]
            DamageBlunt,
            [InspectorName("Object Traits/Combat/Damage Sharp")]
            DamageSharp,
            [InspectorName("Object Traits/Combat/Ammunition")]
            Ammunition,
            [InspectorName("Object Traits/Combat/Projectile")]
            Projectile,
            [InspectorName("Object Traits/Interaction/Consumable")]
            Consumable,
            [InspectorName("Object Traits/Interaction/Consumable Food")]
            ConsumableFood,
            [InspectorName("Object Traits/Interaction/Consumable Drink")]
            ConsumableDrink,
            [InspectorName("Object Traits/Interaction/Brush")]
            Brush,
            [InspectorName("Object Traits/Interaction/Dye")]
            Dye,
        }

        /// <summary>
        /// ContactReceiver.AdvancedParameter と同じビット（SDK 3.10.6+）。
        /// 追従には SenderLocalPosition が必須。
        /// </summary>
        [Flags]
        public enum AdvancedParameters
        {
            None = 0,
            SenderType = 1,
            SenderLocalPosition = 2,
            SenderLossyScale = 4,
            SenderVelocity = 8,
            PointSeparation = 16,
            ProximitySpeed = 32,
            CollisionTags = unchecked((int)0x80000000),
            All = -1,
        }

        [Tooltip("組み込み Collision Tag。Custom のときは追加タグのみを使う")]
        public CollisionTagPreset collisionTagPreset = CollisionTagPreset.Head;

        [Tooltip("追加の Collision Tag（Custom 時は必須。プリセット選択時も併用可）")]
        public List<string> additionalCollisionTags = new List<string>();

        [Tooltip("Contact Receiver の形状")]
        public ShapeType shapeType = ShapeType.Sphere;

        [Tooltip("Sphere / Capsule の半径")]
        [Min(0f)]
        public float radius = 0.5f;

        [Tooltip("Capsule の高さ")]
        [Min(0f)]
        public float height = 2f;

        [Tooltip("Box のサイズ")]
        public Vector3 size = Vector3.one;

        [Tooltip("自身の Sender も検出する")]
        public bool allowSelf = true;

        [Tooltip("他プレイヤーの Sender も検出する")]
        public bool allowOthers = true;

        [Tooltip("Contact をローカルでのみ動かす。パフォーマンスランクに影響しなくなる代わりに、他のプレイヤーからは追従しない")]
        public bool localOnly;

        [Tooltip("有効化する Advanced Parameters。追従には SenderLocalPosition が常に含まれます")]
        public AdvancedParameters advancedParameters = AdvancedParameters.SenderLocalPosition;

        [Tooltip("Material Contacts（Write to Shaders）。指定 Renderer のマテリアルへ接触情報を書く")]
        public bool writeToMaterials;

        [Tooltip("Material Contacts に Collision Tag 情報も含める")]
        public bool writeToMaterialsContactTags;

        [Tooltip("シェーダー用パラメーター名の上書き。空なら Animator 用パラメーター名と同じ")]
        public string separateShaderParameter;

        [Tooltip("Material Contacts の書き込み先 Renderer（最大 4）")]
        public Renderer[] shaderTargetRenderers = Array.Empty<Renderer>();

        [Tooltip("SB/ContactTracker/ の後ろの名前。必須。アバター内で重複させないでください")]
        public string parameterId;

        [Tooltip("オフのとき Position Constraint を止めます。アニメーションで変更できます")]
        public bool constraintActive = true;

        [Tooltip("Position Constraint のスムージング。大きいほどゆっくり追従します。アニメーションで変更できます")]
        [Min(0f)]
        public float smoothingFactor = 0.01f;

        /// <summary>ContactReceiver.PARAM_* と同じ接尾辞。</summary>
        public const string SuffixSenderType = "_SenderType";
        public const string SuffixSenderLocalPositionX = "_SenderLocalPositionX";
        public const string SuffixSenderLocalPositionY = "_SenderLocalPositionY";
        public const string SuffixSenderLocalPositionZ = "_SenderLocalPositionZ";
        public const string SuffixSenderLossyScaleX = "_SenderLossyScaleX";
        public const string SuffixSenderLossyScaleY = "_SenderLossyScaleY";
        public const string SuffixSenderLossyScaleZ = "_SenderLossyScaleZ";
        public const string SuffixSenderVelocityX = "_SenderVelocityX";
        public const string SuffixSenderVelocityY = "_SenderVelocityY";
        public const string SuffixSenderVelocityZ = "_SenderVelocityZ";
        public const string SuffixSenderVelocityMagnitude = "_SenderVelocityMagnitude";
        public const string SuffixPointSeparation = "_PointSeparation";
        public const string SuffixProximitySpeed = "_ProximitySpeed";
        public const string SuffixCollisionTagPrefix = "_CollisionTag_";
        public const string ShaderTransformsPrefix = "_VRChatContact_Transforms_";
        public const string ShaderDataPrefix = "_VRChatContact_Data_";

        /// <summary>ビルドで付与した Position Constraint。</summary>
        [NonSerialized]
        public Behaviour BuiltConstraint;

        /// <summary>ビルドで付与した Contact Receiver。</summary>
        [NonSerialized]
        public Behaviour BuiltReceiver;

        /// <summary>ビルドで展開した機構ルート（プレハブインスタンス）。</summary>
        [NonSerialized]
        public Transform BuiltRoot;

        /// <summary>解決済みパラメーター接頭辞（SB/ContactTracker/xx）。</summary>
        [NonSerialized]
        public string BuiltParameterPrefix;

        public ContactTracker()
        {
            // MA Merge Animator 統合前に機構を置く。
            priority = 100;
        }

        /// <summary>プリセットに対応する Collision Tag 文字列。</summary>
        public static string GetPresetTag(CollisionTagPreset preset)
        {
            return preset == CollisionTagPreset.Custom ? null : preset.ToString();
        }

        /// <summary>未対応の形状値（旧 Plane など）は Sphere に落とす。</summary>
        public ShapeType ResolveShapeType()
        {
            return System.Enum.IsDefined(typeof(ShapeType), shapeType) ? shapeType : ShapeType.Sphere;
        }

        /// <summary>トリム済みパラメーター ID。未設定なら null。</summary>
        public string ResolvedParameterId
        {
            get
            {
                var id = parameterId?.Trim();
                return string.IsNullOrEmpty(id) ? null : id;
            }
        }

        /// <summary>SB/ContactTracker/{ID}。ID 未設定なら false。</summary>
        public bool TryGetParameterPrefix(out string prefix)
        {
            var id = ResolvedParameterId;
            if (id == null)
            {
                prefix = null;
                return false;
            }

            prefix = ParameterRoot + "/" + id;
            return true;
        }

        /// <summary>ビルド／表示用に解決した Collision Tags。</summary>
        public List<string> ResolveCollisionTags()
        {
            var result = new List<string>();
            var seen = new HashSet<string>();

            var presetTag = GetPresetTag(collisionTagPreset);
            if (!string.IsNullOrEmpty(presetTag) && seen.Add(presetTag))
                result.Add(presetTag);

            if (additionalCollisionTags != null)
            {
                foreach (var raw in additionalCollisionTags)
                {
                    if (string.IsNullOrWhiteSpace(raw))
                        continue;
                    var tag = raw.Trim();
                    if (seen.Add(tag))
                        result.Add(tag);
                }
            }

            return result;
        }

        /// <summary>追従に必要な SenderLocalPosition を必ず含む Advanced Parameters。</summary>
        public AdvancedParameters ResolveAdvancedParameters()
        {
            return advancedParameters | AdvancedParameters.SenderLocalPosition;
        }

        /// <summary>Contact が予約する Animator パラメーター（名前と型）。</summary>
        public readonly struct ReservedAnimatorParameter
        {
            public readonly string Name;
            public readonly AnimatorControllerParameterType Type;

            public ReservedAnimatorParameter(string name, AnimatorControllerParameterType type)
            {
                Name = name;
                Type = type;
            }
        }

        /// <summary>
        /// 現在の設定で Contact が予約する Animator パラメーター。
        /// パラメーター ID 未設定のときは空。
        /// </summary>
        public List<ReservedAnimatorParameter> EnumerateReservedAnimatorParameters()
        {
            var result = new List<ReservedAnimatorParameter>();
            if (!TryGetParameterPrefix(out var prefix))
                return result;

            void Add(string name, AnimatorControllerParameterType type) =>
                result.Add(new ReservedAnimatorParameter(name, type));

            // Proximity 本体
            Add(prefix, AnimatorControllerParameterType.Float);

            var advanced = ResolveAdvancedParameters();
            if ((advanced & AdvancedParameters.SenderType) != 0)
                Add(prefix + SuffixSenderType, AnimatorControllerParameterType.Int);
            if ((advanced & AdvancedParameters.SenderLocalPosition) != 0)
            {
                Add(prefix + SuffixSenderLocalPositionX, AnimatorControllerParameterType.Float);
                Add(prefix + SuffixSenderLocalPositionY, AnimatorControllerParameterType.Float);
                Add(prefix + SuffixSenderLocalPositionZ, AnimatorControllerParameterType.Float);
            }
            if ((advanced & AdvancedParameters.SenderLossyScale) != 0)
            {
                Add(prefix + SuffixSenderLossyScaleX, AnimatorControllerParameterType.Float);
                Add(prefix + SuffixSenderLossyScaleY, AnimatorControllerParameterType.Float);
                Add(prefix + SuffixSenderLossyScaleZ, AnimatorControllerParameterType.Float);
            }
            if ((advanced & AdvancedParameters.SenderVelocity) != 0)
            {
                Add(prefix + SuffixSenderVelocityX, AnimatorControllerParameterType.Float);
                Add(prefix + SuffixSenderVelocityY, AnimatorControllerParameterType.Float);
                Add(prefix + SuffixSenderVelocityZ, AnimatorControllerParameterType.Float);
                Add(prefix + SuffixSenderVelocityMagnitude, AnimatorControllerParameterType.Float);
            }
            if ((advanced & AdvancedParameters.PointSeparation) != 0)
                Add(prefix + SuffixPointSeparation, AnimatorControllerParameterType.Float);
            if ((advanced & AdvancedParameters.ProximitySpeed) != 0)
                Add(prefix + SuffixProximitySpeed, AnimatorControllerParameterType.Float);
            if ((advanced & AdvancedParameters.CollisionTags) != 0)
            {
                foreach (var tag in ResolveCollisionTags())
                    Add(prefix + SuffixCollisionTagPrefix + tag, AnimatorControllerParameterType.Bool);
            }

            return result;
        }

        /// <summary>
        /// Material Contacts が使うシェーダープロパティ名の接尾辞部分（{parameter}）。
        /// Write to Shaders がオフ、またはパラメーター ID 未設定のときは null。
        /// </summary>
        public string ResolveShaderParameterName()
        {
            if (!writeToMaterials)
                return null;

            var overrideName = separateShaderParameter?.Trim();
            if (!string.IsNullOrEmpty(overrideName))
                return overrideName;

            return TryGetParameterPrefix(out var prefix) ? prefix : null;
        }

        /// <summary>Material Contacts の予約シェーダープロパティ名。</summary>
        public List<string> EnumerateReservedShaderParameters()
        {
            var result = new List<string>();
            var name = ResolveShaderParameterName();
            if (string.IsNullOrEmpty(name))
                return result;

            result.Add(ShaderTransformsPrefix + name);
            result.Add(ShaderDataPrefix + name);
            return result;
        }

        public override void OnBuildSingle(
            SamirinBuildPhase buildPhase,
            bool beforeModularAvatar,
            SamirinMABaseSingle[] scripts,
            GameObject avatarRootObject,
            Action<GameObject, SamirinMABaseSingle[]> invokeBuilder,
            Action<GameObject, SamirinMABaseSingle[]> invokeReplaceBuilder)
        {
            if (buildPhase == SamirinBuildPhase.Optimizing && beforeModularAvatar)
            {
                invokeReplaceBuilder(avatarRootObject, scripts);
                if (scripts == null)
                    return;
                foreach (var script in scripts)
                {
                    if (script != null)
                        DestroyImmediate(script);
                }
                return;
            }

            if (buildPhase == SamirinBuildPhase.Generating && beforeModularAvatar)
                invokeBuilder(avatarRootObject, scripts);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.9f);

            var prevMatrix = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);

            switch (ResolveShapeType())
            {
                case ShapeType.Capsule:
                    DrawCroppedWireCapsule();
                    break;
                case ShapeType.Box:
                    Gizmos.DrawWireCube(Vector3.zero, GetCroppedWorldBoxSize());
                    break;
                default:
                    Gizmos.DrawWireSphere(Vector3.zero, GetCroppedWorldRadius());
                    break;
            }

            Gizmos.matrix = prevMatrix;
        }

        /// <summary>ワールド空間での半径（スケール適用後、Contact 上限 3m でクロップ）。</summary>
        public float GetCroppedWorldRadius()
        {
            var scale = MaxAbsScale(transform.lossyScale);
            return Mathf.Min(Mathf.Max(0f, radius) * scale, MaxContactWorldRadius);
        }

        /// <summary>ワールド空間での Capsule 高さ（スケール適用後、上限 6m でクロップ）。</summary>
        public float GetCroppedWorldCapsuleHeight()
        {
            return Mathf.Min(Mathf.Max(0f, height) * Mathf.Abs(transform.lossyScale.y), MaxContactWorldSize);
        }

        /// <summary>ワールド空間での Box サイズ（各軸スケール適用後、各辺上限 6m でクロップ）。</summary>
        public Vector3 GetCroppedWorldBoxSize()
        {
            var s = transform.lossyScale;
            return new Vector3(
                Mathf.Min(Mathf.Abs(size.x * s.x), MaxContactWorldSize),
                Mathf.Min(Mathf.Abs(size.y * s.y), MaxContactWorldSize),
                Mathf.Min(Mathf.Abs(size.z * s.z), MaxContactWorldSize));
        }

        private void DrawCroppedWireCapsule()
        {
            var worldRadius = GetCroppedWorldRadius();
            var worldHeight = GetCroppedWorldCapsuleHeight();
            // Contact Capsule: 高さは両端半球を含む全長。直線部 = height - 2*radius（負なら球に潰す）
            var straight = Mathf.Max(0f, worldHeight - worldRadius * 2f);
            var halfStraight = straight * 0.5f;
            var top = new Vector3(0f, halfStraight, 0f);
            var bottom = new Vector3(0f, -halfStraight, 0f);

            Gizmos.DrawWireSphere(top, worldRadius);
            Gizmos.DrawWireSphere(bottom, worldRadius);

            if (straight > 1e-5f)
            {
                var right = Vector3.right * worldRadius;
                var forward = Vector3.forward * worldRadius;
                Gizmos.DrawLine(top + right, bottom + right);
                Gizmos.DrawLine(top - right, bottom - right);
                Gizmos.DrawLine(top + forward, bottom + forward);
                Gizmos.DrawLine(top - forward, bottom - forward);
            }
        }

        private static float MaxAbsScale(Vector3 scale)
        {
            return Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        }
#endif
    }
}
