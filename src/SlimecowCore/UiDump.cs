using System.IO;
using System.Text;
using InControl;
using SRML.SR;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlimecowCore
{
    // [CHANGED] Debug tool: writes every UI hierarchy (all loaded scenes + DontDestroyOnLoad) to a text file on a
    // key press, so UI work uses real object / sprite names instead of guesses. Active only with debug logging on.
    // [SOURCE] Unity scene API (GetRootGameObjects); DontDestroyOnLoad roots found via our own DDOL object's scene.
    // [PERFORMANCE] While enabled: one key check per frame. The dump itself runs only on the key press.

    /// <summary>
    /// Dumps all UI (roots containing a Canvas) to SRML/slimecow_uidump.txt. Key "Slimecow: Dump UI (debug)",
    /// unbound by default; works in menus too.
    /// </summary>
    internal sealed class UiDump : FeatureBase, IPreLoadFeature
    {
        private const string BindingId = "key.slimecow_uidump";
        private const string BindingLabelKey = "key." + BindingId;
        private const string BindingLabel = "Slimecow: Dump UI (debug)";
        private const string FileName = "slimecow_uidump.txt";

        private static PlayerAction _key;
        private static int _dumpCount; // per game launch
        private GameObject _listener;

        private static string DumpPath => Path.Combine(Path.Combine(Application.persistentDataPath, "SRML"), FileName);

        public override string Name => "UiDump";
        public override bool ConfigEnabled => ModSettings.DebugLogging.Value;

        public void PreLoad()
        {
            _key = BindingRegistry.RegisterBindedAction(BindingId); // no default binding
            TranslationPatcher.AddUITranslation(BindingLabelKey, BindingLabel);
            SceneManager.sceneLoaded += DumpOnSceneLoad; // [TEMPORARY] scene dump (see below)
        }

        // ==== [TEMPORARY] BEGIN scene dump: research for the loading cover + static menu background (Mistress,
        // 2026-11-22). On every scene load, appends ALL roots (not only UI) to slimecow_uidump.txt: non-UI roots two
        // levels deep, with cameras / canvases detailed. Runs regardless of debug logging. Delete this block, its
        // sceneLoaded line in PreLoad and the `full` parameter of DumpScene once done.
        // [PERFORMANCE] One hierarchy walk + file write per scene load while it exists.
        private const int FullDumpDepth = 2;

        private static void DumpOnSceneLoad(Scene scene, LoadSceneMode mode)
        {
            try
            {
                var sb = new StringBuilder(64 * 1024);
                _seenSprites.Clear();
                for (int i = 0; i < SceneManager.sceneCount; i++) DumpScene(sb, SceneManager.GetSceneAt(i), true);
                var probe = new GameObject("Slimecow scene probe");
                Object.DontDestroyOnLoad(probe);
                DumpScene(sb, probe.scene, true);
                Object.Destroy(probe);
                AppendSpriteData(sb);
                WriteSection($"scene loaded: {scene.name}", sb);
            }
            catch (System.Exception e) { Main.Log.Error("UiDump: scene dump failed: " + e); }
        }
        // ==== [TEMPORARY] END scene dump

        protected override void OnEnable()
        {
            _listener = new GameObject("Slimecow UiDump");
            Object.DontDestroyOnLoad(_listener);
            var listener = _listener.AddComponent<UiDumpListener>();
            listener.Key = new MenuKey(_key);
            listener.Dump = Dump;
        }

        protected override void OnDisable()
        {
            if (_listener != null) Object.Destroy(_listener);
            _listener = null;
        }

        private void Dump()
        {
            var sb = new StringBuilder(64 * 1024);
            _seenSprites.Clear();
            for (int i = 0; i < SceneManager.sceneCount; i++) DumpScene(sb, SceneManager.GetSceneAt(i));
            if (_listener != null) DumpScene(sb, _listener.scene); // the DontDestroyOnLoad scene
            AppendSpriteData(sb);
            WriteSection("key press", sb); // [CHANGED] shared with the scene dump
        }

        // Each dump appends a numbered section; the file starts fresh once per game launch.
        private static void WriteSection(string reason, StringBuilder sb)
        {
            _dumpCount++;
            string header = $"########## Dump {_dumpCount}, {reason} (game time {Time.realtimeSinceStartup:0}s) ##########\n";
            if (_dumpCount == 1) File.WriteAllText(DumpPath, header + sb);
            else File.AppendAllText(DumpPath, "\n" + header + sb);
            Main.Log.Info($"UI dump {_dumpCount} written to {DumpPath}");
        }

        // full ([TEMPORARY]): every root; non-UI roots only FullDumpDepth levels deep.
        private static void DumpScene(StringBuilder sb, Scene scene, bool full = false)
        {
            if (!scene.IsValid()) return;
            sb.Append("===== Scene: ").Append(scene.name).AppendLine(" =====");
            foreach (var root in scene.GetRootGameObjects())
            {
                bool ui = root.GetComponentInChildren<Canvas>(true) != null;
                if (ui) DumpObject(sb, root.transform, 0, int.MaxValue);
                else if (full) DumpObject(sb, root.transform, 0, FullDumpDepth);
            }
        }

        private static void DumpObject(StringBuilder sb, Transform t, int depth, int maxDepth)
        {
            sb.Append(' ', depth * 2).Append(t.name);
            if (!t.gameObject.activeSelf) sb.Append(" [inactive]");
            if (t is RectTransform rt) sb.Append($" ({rt.rect.width:0}x{rt.rect.height:0})");
            AppendComponents(sb, t);
            sb.AppendLine();
            if (depth >= maxDepth) { if (t.childCount > 0) sb.Append(' ', depth * 2 + 2).AppendLine($"… {t.childCount} children"); return; }
            for (int i = 0; i < t.childCount; i++) DumpObject(sb, t.GetChild(i), depth + 1, maxDepth);
        }

        private static void AppendComponents(StringBuilder sb, Transform t)
        {
            foreach (var c in t.GetComponents<Component>())
            {
                if (c == null || c is Transform) continue;
                sb.Append(" | ").Append(c.GetType().Name);
                switch (c)
                {
                    case Image img:
                        if (img.sprite != null) _seenSprites.Add(img.sprite);
                        sb.Append($"(sprite={(img.sprite != null ? img.sprite.name : "none")}, color=#{ColorUtility.ToHtmlStringRGBA(img.color)}, type={img.type})");
                        break;
                    case TMP_Text tmp:
                        sb.Append($"(\"{Shorten(tmp.text)}\", font={(tmp.font != null ? tmp.font.name : "none")}, size={tmp.fontSize:0})");
                        break;
                    case RawImage raw: // [CHANGED] e.g. full-screen backgrounds
                        sb.Append($"(texture={(raw.texture != null ? raw.texture.name : "none")})");
                        break;
                    case Camera cam: // [CHANGED] for the static menu background
                        sb.Append($"(depth={cam.depth}, clear={cam.clearFlags}, mask=0x{cam.cullingMask:X}, enabled={cam.enabled})");
                        break;
                    case Canvas canvas: // [CHANGED] draw order of overlays
                        sb.Append($"(mode={canvas.renderMode}, sorting={canvas.sortingOrder}, enabled={canvas.enabled})");
                        break;
                    case Text txt:
                        sb.Append($"(\"{Shorten(txt.text)}\")");
                        break;
                    case XlateText xlate: // [CHANGED] translation key (for reusing the game's labels)
                        sb.Append($"(key={xlate.key}, bundle={xlate.bundle})");
                        break;
                }
            }
        }

        // [CHANGED] Sprite data needed to rebuild bundled copies exactly (9-slice borders, pixels per unit, size).
        private static readonly System.Collections.Generic.HashSet<Sprite> _seenSprites =
            new System.Collections.Generic.HashSet<Sprite>();

        private static void AppendSpriteData(StringBuilder sb)
        {
            sb.AppendLine("===== Sprites used by the dumped UI =====");
            sb.AppendLine("name | size (rect w x h) | border (L,B,R,T) | pixelsPerUnit | texture");
            var sorted = new System.Collections.Generic.List<Sprite>(_seenSprites);
            sorted.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (var s in sorted) AppendSprite(sb, s);

            sb.AppendLine("===== All loaded sprites with 9-slice borders (UI catalogue) =====");
            var all = new System.Collections.Generic.List<Sprite>();
            foreach (var s in Resources.FindObjectsOfTypeAll<Sprite>())
                if (s.border != Vector4.zero) all.Add(s);
            all.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (var s in all) AppendSprite(sb, s);
        }

        private static void AppendSprite(StringBuilder sb, Sprite s)
        {
            var b = s.border;
            sb.Append(s.name)
              .Append($" | {s.rect.width:0}x{s.rect.height:0}")
              .Append($" | {b.x:0},{b.y:0},{b.z:0},{b.w:0}")
              .Append($" | {s.pixelsPerUnit:0.##}")
              .Append(" | ").Append(s.texture != null ? s.texture.name : "none")
              .AppendLine();
        }

        private static string Shorten(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\n", "\\n");
            return s.Length > 40 ? s.Substring(0, 40) + "…" : s;
        }

        /// <summary>Polls the dump key each frame while the feature is enabled.</summary>
        private sealed class UiDumpListener : MonoBehaviour
        {
            public MenuKey Key;
            public System.Action Dump;

            private void Update()
            {
                if (Key == null || !Key.WasPressed()) return;
                try { Dump?.Invoke(); }
                catch (System.Exception e) { Main.Log.Error("UI dump failed: " + e); }
            }
        }
    }
}
