using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using PcStore.Localization;
using UnityEngine;

namespace PcStoreVietHoa
{
    [BepInPlugin(Guid, PluginName, Version)]
    public sealed class VietHoaPlugin : BaseUnityPlugin
    {
        public const string Guid = "pcstore.together.viethoa";
        public const string PluginName = "PC Store Simulator Together - Vietnamese";
        public const string Version = "1.1.0";

        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            try
            {
                LocaleInjector.Load();
                var harmony = new Harmony(Guid);
                harmony.PatchAll(typeof(LocaleBootstrapPatch));
                Logger.LogInfo($"Loaded {LocaleInjector.EntryCount} Vietnamese strings. Pick 'Tiếng Việt' in Settings > Language.");
            }
            catch (Exception e)
            {
                Logger.LogError("Failed to initialise the Vietnamese mod: " + e);
            }
        }
    }

    [HarmonyPatch(typeof(LocaleBootstrap), "Awake")]
    internal static class LocaleBootstrapPatch
    {
        private static readonly FieldInfo CatalogField =
            typeof(LocaleBootstrap).GetField("catalog", BindingFlags.Instance | BindingFlags.NonPublic);

        [HarmonyPrefix]
        private static void Prefix(LocaleBootstrap __instance)
        {
            try
            {
                LocaleCatalog catalog = CatalogField != null ? CatalogField.GetValue(__instance) as LocaleCatalog : null;
                if (catalog != null)
                {
                    LocaleInjector.Inject(catalog);
                }
                else
                {
                    VietHoaPlugin.Log.LogWarning("LocaleBootstrap has no LocaleCatalog.");
                }
            }
            catch (Exception e)
            {
                VietHoaPlugin.Log.LogError("Failed to inject the Vietnamese locale: " + e);
            }
        }
    }

    internal static class LocaleInjector
    {
        private static readonly Dictionary<string, string> Values =
            new Dictionary<string, string>(StringComparer.Ordinal);

        private static readonly FieldInfo LocalesField =
            typeof(LocaleCatalog).GetField("locales", BindingFlags.Instance | BindingFlags.NonPublic);

        private static LocaleTable table;
        private static bool loaded;

        internal static int EntryCount => Values.Count;

        internal static void Load()
        {
            if (loaded) return;
            loaded = true;

            Assembly asm = typeof(LocaleInjector).Assembly;
            string external = Path.Combine(Path.GetDirectoryName(asm.Location), "vi.tsv");

            if (File.Exists(external))
            {
                using (var reader = new StreamReader(external, new UTF8Encoding(false), true))
                {
                    ReadEntries(reader);
                }
                VietHoaPlugin.Log.LogInfo("Reading translation from external file: " + external);
                return;
            }

            using (Stream stream = asm.GetManifestResourceStream("PCStoreVietHoa.vi.tsv"))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException("Embedded resource PCStoreVietHoa.vi.tsv not found");
                }
                using (var reader = new StreamReader(stream, new UTF8Encoding(false)))
                {
                    ReadEntries(reader);
                }
            }
        }

        private static void ReadEntries(TextReader reader)
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length == 0) continue;
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                string key = Unescape(line.Substring(0, tab));
                string value = Unescape(line.Substring(tab + 1));
                Values[key] = value;
            }
        }

        internal static void Inject(LocaleCatalog catalog)
        {
            Load();

            if (LocalesField == null)
            {
                throw new MissingFieldException("LocaleCatalog", "locales");
            }

            var locales = LocalesField.GetValue(catalog) as List<LocaleTable>;
            if (locales == null)
            {
                VietHoaPlugin.Log.LogWarning("The game's locale list is empty.");
                return;
            }

            for (int i = 0; i < locales.Count; i++)
            {
                if (locales[i] != null && string.Equals(locales[i].code, "vi", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            if (table == null)
            {
                table = BuildTable(catalog.Fallback);
            }

            int insertAt = 1;
            for (int i = 0; i < locales.Count; i++)
            {
                if (locales[i] != null && locales[i].code == "en")
                {
                    insertAt = i + 1;
                    break;
                }
            }
            if (insertAt > locales.Count) insertAt = locales.Count;
            locales.Insert(insertAt, table);
            VietHoaPlugin.Log.LogInfo($"Added Vietnamese to the locale list (position {insertAt + 1}/{locales.Count}).");
        }

        private static LocaleTable BuildTable(LocaleTable english)
        {
            LocaleTable built = ScriptableObject.CreateInstance<LocaleTable>();
            built.name = "Locale_vi";
            built.hideFlags = HideFlags.DontUnloadUnusedAsset;
            built.code = "vi";
            built.nativeName = "Tiếng Việt";
            built.order = 100;

            var entries = new List<LocaleTable.Entry>(Values.Count);
            int dropped = 0;
            foreach (KeyValuePair<string, string> pair in Values)
            {
                string source;
                if (english != null && english.TryGet(pair.Key, out source) && !PlaceholdersFit(source, pair.Value))
                {
                    // An unknown placeholder would make string.Format throw: drop the line so the game falls back to English.
                    dropped++;
                    VietHoaPlugin.Log.LogWarning($"Skipping '{pair.Key}': placeholders do not match the English source.");
                    continue;
                }
                entries.Add(new LocaleTable.Entry { key = pair.Key, value = pair.Value });
            }
            if (dropped > 0)
            {
                VietHoaPlugin.Log.LogWarning($"Skipped {dropped} lines with bad placeholders; they will show in English.");
            }
            built.entries = entries.ToArray();
            return built;
        }

        // Every {n} in the translation must exist in the source, and braces must be balanced.
        private static bool PlaceholdersFit(string source, string translated)
        {
            if (string.IsNullOrEmpty(translated)) return true;
            HashSet<int> allowed = PlaceholderIndexes(source);
            HashSet<int> used = PlaceholderIndexes(translated);
            if (used == null) return false;
            if (allowed == null) return true;
            return allowed.IsSupersetOf(used);
        }

        // Returns null when the text has malformed braces.
        private static HashSet<int> PlaceholderIndexes(string text)
        {
            var result = new HashSet<int>();
            if (string.IsNullOrEmpty(text)) return result;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '{')
                {
                    if (i + 1 < text.Length && text[i + 1] == '{') { i++; continue; }
                    int close = text.IndexOf('}', i + 1);
                    if (close < 0) return null;
                    string inner = text.Substring(i + 1, close - i - 1);
                    int end = inner.IndexOfAny(new[] { ':', ',' });
                    string number = (end >= 0 ? inner.Substring(0, end) : inner).Trim();
                    int index;
                    if (!int.TryParse(number, NumberStyles.Integer, CultureInfo.InvariantCulture, out index)) return null;
                    result.Add(index);
                    i = close;
                }
                else if (c == '}')
                {
                    if (i + 1 < text.Length && text[i + 1] == '}') { i++; continue; }
                    return null;
                }
            }
            return result;
        }

        private static string Unescape(string text)
        {
            if (text.IndexOf('\\') < 0) return text;
            var sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\\' && i + 1 < text.Length)
                {
                    char n = text[++i];
                    switch (n)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case '\\': sb.Append('\\'); break;
                        default: sb.Append('\\'); sb.Append(n); break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }
    }
}
