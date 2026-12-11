using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Samirin33.Editor
{
    /// <summary>
    /// SamiVRCBlocks 共通の IMGUI 部品。Animator State Controller の UI 方針に揃える。
    /// ・箱（HelpBox / box スタイル）やカードで囲まない。区切りは上端の細線だけ（<see cref="BeginSection"/>）。
    /// ・操作ボタンは Unity 標準アイコン＋ツールチップで表す（<see cref="IconButton(string,string,float,string)"/>）。
    /// ・通知は枠なしのアイコン付きテキスト（<see cref="Message"/>）。
    /// 新しい Inspector / EditorWindow もこの部品を使い、同じ見た目に揃えること。
    /// </summary>
    public static class SamirinUi
    {
        /// <summary>よく使うアイコン名。<see cref="EditorGUIUtility.FindTexture(string)"/> / <see cref="EditorGUIUtility.Load(string)"/> で解決する。</summary>
        public static class Icons
        {
            public const string Add = "Toolbar Plus";
            public const string Remove = "Toolbar Minus";
            public const string Delete = "TreeEditor.Trash";
            public const string Copy = "TreeEditor.Duplicate";
            public const string Paste = "Clipboard";
            public const string Refresh = "d_Refresh";
            public const string Search = "d_Search Icon";
            public const string Save = "d_SaveAs";
            public const string Apply = "d_preAudioPlayOn";
            public const string Menu = "d__Menu";
            public const string Settings = "d_Settings";
            public const string Import = "d_Import";
            public const string Zoom = "d_ViewToolZoom";
            public const string Linked = "Linked";
            public const string Unlinked = "Unlinked";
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
            public const string Folder = "d_FolderOpened Icon";
            public const string Filter = "d_FilterByLabel";
        }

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
        /// アイコン付き GUIContent。型アイコン（"BlendTree Icon" など）は FindTexture で見つからないので Load でも探す。
        /// どちらでも見つからなければ <paramref name="fallbackText"/>（無ければアイコン名）を文字で出す。
        /// </summary>
        public static GUIContent Icon(string iconName, string tooltip, string fallbackText = null)
        {
            var key = (iconName, tooltip, fallbackText);
            if (IconCache.TryGetValue(key, out var cached) && (cached.image != null || !string.IsNullOrEmpty(cached.text)))
                return cached;

            Texture2D tex = null;
            if (!string.IsNullOrEmpty(iconName))
            {
                tex = EditorGUIUtility.FindTexture(iconName);
                if (tex == null)
                    tex = EditorGUIUtility.Load(iconName) as Texture2D;
            }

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
