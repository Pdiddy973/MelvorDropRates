using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Godot;

namespace DropRate;

/// <summary>
/// The mod's texts in the player's language. A language is a file lang/xx.json next to the mod that maps each English
/// text (the keys of lang/en.json) to its translation. A text the file does not have, or has with a {0} the English
/// does not have, shows in English. The language is the code in language.txt next to the mod when there is one,
/// otherwise the game's own language ("pt_BR" tries pt-BR.json, then pt.json).
/// </summary>
static class Lang
{
    static readonly Regex Place = new(@"\{(\d+)[^{}]*\}", RegexOptions.CultureInvariant);
    static readonly Dictionary<string, string> s_text = Load(out s_code);
    static readonly string s_code;

    /// <summary>The language in use: the name of its file without .json ("en" when no file was found).</summary>
    public static string Code => s_code;

    /// <summary>The text in the language in use, or the English when it has none or a wrong one.</summary>
    public static string T(string en) => s_text.TryGetValue(en, out string? text) && Fits(text, en) ? text : en;

    static Dictionary<string, string> Load(out string code)
    {
        code = "en";
        try
        {
            string dir = Path.GetDirectoryName(typeof(Lang).Assembly.Location) ?? "";
            foreach (string wanted in Wanted(dir))
            {
                string file = Path.Combine(dir, "lang", wanted + ".json");
                if (!File.Exists(file)) continue;
                var text = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(file));
                if (text == null) continue;
                code = wanted;
                return text;
            }
        }
        catch (Exception) { }   // (a broken file: English)
        return new Dictionary<string, string>();
    }

    /// <summary>The language codes to try, the chosen one first.</summary>
    static IEnumerable<string> Wanted(string dir)
    {
        var codes = new List<string>();
        try
        {
            string choice = Path.Combine(dir, "language.txt");
            if (File.Exists(choice)) codes.Add(File.ReadAllText(choice).Trim());
        }
        catch (Exception) { }
        try { codes.Add(TranslationServer.GetLocale()); }
        catch (Exception) { }
        foreach (string c in codes)
        {
            string code = c.Replace('_', '-');
            if (code == "" || code.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || code.Contains("..")) continue;
            yield return code;
            int dash = code.IndexOf('-');
            if (dash > 0) yield return code[..dash];
        }
    }

    /// <summary>A translation fits when every {n} in it is also in the English and its braces pair up.</summary>
    static bool Fits(string text, string en)
    {
        var english = Place.Matches(en).Select(m => m.Groups[1].Value).ToHashSet();
        if (Place.Matches(text).Any(m => !english.Contains(m.Groups[1].Value))) return false;
        string bare = Place.Replace(text, "");
        return bare.IndexOf('{') < 0 && bare.IndexOf('}') < 0;
    }
}
