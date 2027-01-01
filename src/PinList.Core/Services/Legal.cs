using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace PinList;

/// <summary>What Settings shows under Help: the privacy policy on the website and the licenses built into PinList.</summary>
public static class Legal
{
    public const string PrivacyPolicyPage = "https://filipraic.github.io/pin-list/privacy";

    /// <summary>
    /// The licenses of everything inside the apps (THIRD-PARTY-NOTICES.txt, made by scripts/third-party-notices.ps1),
    /// one entry per paragraph. The text is long, so a list only draws the paragraphs on the screen.
    /// </summary>
    public static IReadOnlyList<string> Licenses() => Paragraphs(Bundled()).Select(Reflow).ToList();

    /// <summary>The paragraphs of a text, split at its empty lines.</summary>
    internal static IReadOnlyList<string> Paragraphs(string text) =>
        text.Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Trim('\n')).Where(p => p.Length > 0).ToList();

    /// <summary>
    /// The license texts are broken into lines of about 75 letters, which leaves ragged lines on a narrow screen. Lines
    /// that belong together become one here, so they wrap to the width there is. Headings, the entries of a list and
    /// copyright lines stay on lines of their own.
    /// </summary>
    internal static string Reflow(string paragraph)
    {
        var lines = paragraph.Split('\n');
        int indent = lines.Min(l => l.Length - l.TrimStart().Length);
        var result = new StringBuilder(lines[0][indent..]);
        for (int i = 1; i < lines.Length; i++)
        {
            if (lines[i - 1].Length - indent >= FullLine && lines[i - 1].Any(char.IsLetter) && !StartsNew.IsMatch(lines[i]))
                result.Append(' ').Append(lines[i].TrimStart());
            else
                result.Append('\n').Append(lines[i][indent..]);
        }
        return result.ToString();
    }

    /// <summary>A shorter line ended where its author wanted it to.</summary>
    const int FullLine = 55;

    /// <summary>A copyright line, the next entry of a list ("2.", "(b)", "*"), a comment or a line drawn with = or -.</summary>
    static readonly Regex StartsNew = new(@"^\s*(Copyright|\(?\w{1,3}[.)]\s|[^\w\s""'(<])");

    static string Bundled()
    {
        using var stream = typeof(Legal).Assembly.GetManifestResourceStream("PinList.THIRD-PARTY-NOTICES.txt")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
