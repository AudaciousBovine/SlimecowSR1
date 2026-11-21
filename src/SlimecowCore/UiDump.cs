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
        }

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
            for (int i = 0; i < SceneManager.sceneCount; i++) DumpScene(sb, SceneManager.GetSceneAt(i));
            if (_listener != null) DumpScene(sb, _listener.scene); // the DontDestroyOnLoad scene

            // Each press appends a numbered section; the file starts fresh once per game launch.
            _dumpCount++;
            string header = $"########## Dump {_dumpCount} (game time {Time.realtimeSinceStartup:0}s) ##########\n";
            if (_dumpCount == 1) File.WriteAllText(DumpPath, header + sb);
            else File.AppendAllText(DumpPath, "\n" + header + sb);
            Log.Info($"UI dump {_dumpCount} written to {DumpPath}");
        }

        private static void DumpScene(StringBuilder sb, Scene scene)
        {
            if (!scene.IsValid()) return;
            sb.Append("===== Scene: ").Append(scene.name).AppendLine(" =====");
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<Canvas>(true) != null) DumpObject(sb, root.transform, 0);
        }

        private static void DumpObject(StringBuilder sb, Transform t, int depth)
        {
            sb.Append(' ', depth * 2).Append(t.name);
            if (!t.gameObject.activeSelf) sb.Append(" [inactive]");
            if (t is RectTransform rt) sb.Append($" ({rt.rect.width:0}x{rt.rect.height:0})");
            AppendComponents(sb, t);
            sb.AppendLine();
            for (int i = 0; i < t.childCount; i++) DumpObject(sb, t.GetChild(i), depth + 1);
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
                        sb.Append($"(sprite={(img.sprite != null ? img.sprite.name : "none")}, color=#{ColorUtility.ToHtmlStringRGBA(img.color)}, type={img.type})");
                        break;
                    case TMP_Text tmp:
                        sb.Append($"(\"{Shorten(tmp.text)}\", font={(tmp.font != null ? tmp.font.name : "none")}, size={tmp.fontSize:0})");
                        break;
                    case Text txt:
                        sb.Append($"(\"{Shorten(txt.text)}\")");
                        break;
                }
            }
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
