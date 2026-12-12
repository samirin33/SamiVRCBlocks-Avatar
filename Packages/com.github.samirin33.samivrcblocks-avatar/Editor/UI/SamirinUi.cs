using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Samirin33.Editor
{
    /// <summary>
    /// SamiVRCBlocks 共通の IMGUI 部品。Animator State Controller の UI 方針に揃える。
    /// ・箱（HelpBox / box スタイル）やカードで囲まない。区切りは上端の細線だけ（<see cref="BeginSection"/>）。
    /// ・操作ボタンは SamiBlocks アイコン＋ツールチップで表す（<see cref="IconButton(string,string,float,string)"/>）。
    /// ・通知は枠なしのアイコン付きテキスト（<see cref="Message"/>）。
    /// 新しい Inspector / EditorWindow もこの部品を使い、同じ見た目に揃えること。
    /// </summary>
    public static class SamirinUi
    {
        /// <summary>
        /// よく使うアイコンキー。<c>SBIcon_*</c> は
        /// <c>Packages/.../samivrcblocks-avatar/Editor/Image/Icons</c> から読み、無ければ Unity 組み込みへフォールバックする。
        /// </summary>
        public static class Icons
        {
            public const string Add = "SBIcon_Add";
            public const string Remove = "SBIcon_Remove";
            public const string Delete = "SBIcon_Delete";
            public const string Copy = "SBIcon_Copy";
            public const string TextCopy = "SBIcon_TextCopy";
            public const string LinkCopy = "SBIcon_LinkCopy";
            public const string Paste = "SBIcon_Paste";
            public const string Open = "SBIcon_Open";
            /// <summary>フォルダ参照など「開く」操作。<see cref="Open"/> と同じ。</summary>
            public const string Folder = Open;
            public const string Refresh = "SBIcon_Refresh";
            public const string Save = "SBIcon_Save";
            public const string Linked = "SBIcon_Linked";
            public const string Unlinked = "SBIcon_Unlinked";

            public const string Search = "SBIcon_Search";
            public const string BlendTree = "SBIcon_BlendTree";
            /// <summary>フォールドアウトをすべて展開する。</summary>
            public const string FallOpen = "SBIcon_FallOpen";
            /// <summary>フォールドアウトをすべて折りたたむ。</summary>
            public const string FallClose = "SBIcon_FallClose";
            public const string Apply = "d_preAudioPlayOn";
            public const string Menu = "d__Menu";
            public const string Settings = "d_Settings";
            public const string Import = "d_Import";
            public const string Zoom = "d_ViewToolZoom";
            public const string Dropdown = "d_icon dropdown";
            public const string Info = "console.infoicon.sml";
            public const string Warning = "console.warnicon.sml";
            public const string Error = "console.erroricon.sml";
            public const string AnimatorController = "AnimatorController Icon";
            public const string Prefab = "d_Prefab Icon";
            public const string Custom = "d_CustomTool";
            public const string Record = "d_Record Off";
            public const string Color = "d_eyeDropper.Large";
            public const string Move = "d_MoveTool";
            public const string First = "d_Animation.FirstKey";
            public const string Rotate = "d_RotateTool";
            public const string Visible = "d_scenevis_visible_hover";
            public const string Hidden = "d_scenevis_hidden";
            public const string Favorite = "d_Favorite";
            public const string Filter = "d_FilterByLabel";
        }

        private const string CustomIconsDir =
            "Packages/com.github.samirin33.samivrcblocks-avatar/Editor/Image/Icons";

        private static readonly Dictionary<string, string> CustomIconFallbacks =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [Icons.Add] = "Toolbar Plus",
                [Icons.Remove] = "Toolbar Minus",
                [Icons.Delete] = "TreeEditor.Trash",
                [Icons.Copy] = "TreeEditor.Duplicate",
                [Icons.TextCopy] = "TreeEditor.Duplicate",
                [Icons.LinkCopy] = "Linked",
                [Icons.Paste] = "Clipboard",
                [Icons.Open] = "d_FolderOpened Icon",
                [Icons.Refresh] = "d_Refresh",
                [Icons.Save] = "d_SaveAs",
                [Icons.Linked] = "Linked",
                [Icons.Unlinked] = "Unlinked",
                [Icons.Search] = "d_Search Icon",
                [Icons.BlendTree] = "BlendTree Icon",
                [Icons.FallOpen] = "d_IN_foldout_act_on",
                [Icons.FallClose] = "d_IN_foldout_act",
            };

        private const float IconButtonHeight = 18f;

        private static readonly Dictionary<(string, string, string), GUIContent> IconCache =
            new Dictionary<(string, string, string), GUIContent>();

        private static GUIStyle _iconButton;
        private static GUIStyle _section;
        private static GUIStyle _messageLabel;
        private static GUIStyle _messageIcon;

        public static GUIStyle IconButtonStyle => _iconButton ??= new GUIStyle(EditorStyles.miniButton)
        {
            padding = new RectOffset(2, 2, 1, 1),
            fixedHeight = IconButtonHeight,
        };

        /// <summary>
        /// アイコン付き GUIContent。<c>SBIcon_*</c> はパッケージ内 PNG、それ以外は
        /// FindTexture / Load。どちらでも見つからなければ <paramref name="fallbackText"/>（無ければアイコン名）を文字で出す。
        /// </summary>
        public static GUIContent Icon(string iconName, string tooltip, string fallbackText = null)
        {
            var key = (iconName, tooltip, fallbackText);
            if (IconCache.TryGetValue(key, out var cached) && (cached.image != null || !string.IsNullOrEmpty(cached.text)))
                return cached;

            var tex = LoadIconTexture(iconName);
            var content = tex != null
                ? new GUIContent(tex, tooltip)
                : new GUIContent(fallbackText ?? iconName, tooltip);
            IconCache[key] = content;
            return content;
        }

        public static bool IconButton(string iconName, string tooltip, float width = 24f, string fallbackText = null) =>
            GUILayout.Button(Icon(iconName, tooltip, fallbackText), IconButtonStyle,
                GUILayout.Width(width), GUILayout.Height(IconButtonHeight));

        public static bool IconButton(Rect rect, string iconName, string tooltip, string fallbackText = null) =>
            GUI.Button(rect, Icon(iconName, tooltip, fallbackText), IconButtonStyle);

        public static bool IconToggle(bool value, string onIcon, string offIcon, string tooltip, float width = 24f) =>
            GUILayout.Toggle(value, Icon(value ? onIcon : offIcon, tooltip), IconButtonStyle,
                GUILayout.Width(width), GUILayout.Height(IconButtonHeight));

        /// <summary>アイコンとラベルが並ぶボタン。アイコンだけでは意味が伝わらない主要操作にだけ使う。</summary>
        public static bool IconLabelButton(string iconName, string label, string tooltip, params GUILayoutOption[] options)
        {
            var content = new GUIContent(label, Icon(iconName, tooltip).image, tooltip);
            return GUILayout.Button(content, EditorStyles.miniButton, options);
        }

        /// <summary>
        /// 枠を描かずに上端の細線だけで区切るセクション。<see cref="EditorGUILayout.EndVertical"/> で閉じる
        /// （HelpBox / box スタイルの代わり）。
        /// </summary>
        public static void BeginSection()
        {
            _section ??= new GUIStyle { padding = new RectOffset(2, 2, 2, 4) };
            EditorGUILayout.BeginVertical(_section, GUILayout.ExpandWidth(true));
            var line = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
                EditorGUI.DrawRect(line, EditorGUIUtility.isProSkin
                    ? new Color(1f, 1f, 1f, 0.08f)
                    : new Color(0f, 0f, 0f, 0.12f));
            GUILayout.Space(2f);
        }

        /// <summary><see cref="BeginSection"/> を閉じる。</summary>
        public static void EndSection() => EditorGUILayout.EndVertical();

        /// <summary><c>using</c> で <see cref="BeginSection"/> / <see cref="EndSection"/> を対にするスコープ。</summary>
        /// <remarks>
        /// struct だと <c>new SectionScope()</c> が既定初期化になりコンストラクタ（BeginSection）が呼ばれず、
        /// Dispose の EndVertical だけが走ってレイアウトが壊れるため class にしている（C# 9 では struct に引数なしコンストラクタを定義できない）。
        /// </remarks>
        public sealed class SectionScope : System.IDisposable
        {
            public SectionScope() => BeginSection();

            public void Dispose() => EndSection();
        }

        /// <summary>
        /// 枠なしの通知。Info / Warning / Error はアイコン付き、None はアイコン無しの控えめな文字。
        /// <see cref="EditorGUILayout.HelpBox(string,MessageType)"/> の代わりに使う。
        /// </summary>
        public static void Message(string message, MessageType type = MessageType.Info)
        {
            if (string.IsNullOrEmpty(message))
                return;

            EnsureMessageStyles();
            var iconName = MessageIconName(type);

            EditorGUILayout.BeginHorizontal();
            if (iconName != null)
                GUILayout.Label(Icon(iconName, null), _messageIcon, GUILayout.Width(18f), GUILayout.Height(16f));
            else
                GUILayout.Space(4f);
            GUILayout.Label(message, _messageLabel, GUILayout.ExpandWidth(true));
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// 矩形指定版の <see cref="Message(string,MessageType)"/>。
        /// <see cref="EditorGUI.HelpBox(Rect,string,MessageType)"/> の代わりに使う。
        /// </summary>
        public static void Message(Rect rect, string message, MessageType type = MessageType.Info)
        {
            if (string.IsNullOrEmpty(message))
                return;

            EnsureMessageStyles();
            var iconName = MessageIconName(type);
            var labelRect = rect;
            if (iconName != null)
            {
                GUI.Label(new Rect(rect.x, rect.y, 18f, 16f), Icon(iconName, null), _messageIcon);
                labelRect.x += 20f;
                labelRect.width -= 20f;
            }

            GUI.Label(labelRect, message, _messageLabel);
        }

        /// <summary>右寄せの「＋」アイコンボタンだけの行。リスト末尾へ項目を足すときに使う。</summary>
        /// <returns>押されたとき true。</returns>
        public static bool AddRow(string tooltip = "追加", bool enabled = true)
        {
            var pressed = false;
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(!enabled))
                pressed = IconButton(Icons.Add, tooltip, 28f);
            EditorGUILayout.EndHorizontal();
            return pressed;
        }

        private static Texture2D LoadIconTexture(string iconName)
        {
            if (string.IsNullOrEmpty(iconName))
                return null;

            if (iconName.StartsWith("SBIcon_", StringComparison.Ordinal))
            {
                var custom = AssetDatabase.LoadAssetAtPath<Texture2D>($"{CustomIconsDir}/{iconName}.png");
                if (custom != null)
                    return custom;

                if (!CustomIconFallbacks.TryGetValue(iconName, out iconName))
                    return null;
            }

            var tex = EditorGUIUtility.FindTexture(iconName);
            if (tex != null)
                return tex;
            return EditorGUIUtility.Load(iconName) as Texture2D;
        }

        private static string MessageIconName(MessageType type) => type switch
        {
            MessageType.Info => Icons.Info,
            MessageType.Warning => Icons.Warning,
            MessageType.Error => Icons.Error,
            _ => null,
        };

        private static void EnsureMessageStyles()
        {
            _messageLabel ??= new GUIStyle(EditorStyles.wordWrappedMiniLabel)
            {
                richText = true,
                padding = new RectOffset(0, 0, 1, 1),
            };
            _messageIcon ??= new GUIStyle(GUIStyle.none)
            {
                alignment = TextAnchor.UpperCenter,
                padding = new RectOffset(0, 0, 1, 0),
            };
        }
    }
}
