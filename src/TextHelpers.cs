using System.Text.RegularExpressions;

namespace Marked.Net;

/// <summary>
/// Small static helpers shared across the lexer, parser, and renderer.
/// </summary>
internal static class TextHelpers
{
    // ── HTML escaping ─────────────────────────────────────────────────────────

    private static readonly (string from, string to)[] HtmlEscapes =
    [
        ("&",  "&amp;"),
        ("<",  "&lt;"),
        (">",  "&gt;"),
        ("\"", "&quot;"),
        ("'",  "&#39;"),
    ];

    /// <summary>Escape HTML special characters in <paramref name="text"/>.</summary>
    public static string EscapeHtml(string text, bool encode = false)
    {
        if (encode)
        {
            // Replace & only when it does NOT look like an existing entity
            text = Regex.Replace(text, @"&(?!#?\w+;)", "&amp;");
            text = text.Replace("<", "&lt;").Replace(">", "&gt;")
                       .Replace("\"", "&quot;").Replace("'", "&#39;");
            return text;
        }

        foreach (var (from, to) in HtmlEscapes)
            text = text.Replace(from, to);
        return text;
    }

    /// <summary>Unescape HTML entities back to their characters.</summary>
    public static string UnescapeHtml(string text)
        => Regex.Replace(text, @"&(#(?:\d+)|(?:#x[0-9A-Fa-f]+)|(?:\w+));?",
               m =>
               {
                   var n = m.Groups[1].Value.ToLowerInvariant();
                   return n switch
                   {
                       "amp"  => "&",
                       "lt"   => "<",
                       "gt"   => ">",
                       "quot" => "\"",
                       "apos" => "'",
                       _ when n.StartsWith('#') => DecodeCodePoint(n[1..]),
                       _ => m.Value,
                   };
               });

    private static string DecodeCodePoint(string s)
    {
        try
        {
            int code = s.StartsWith('x')
                ? Convert.ToInt32(s[1..], 16)
                : int.Parse(s);
            return char.ConvertFromUtf32(code);
        }
        catch { return ""; }
    }

    // ── URL helpers ───────────────────────────────────────────────────────────

    /// <summary>Clean and encode a URL for use in href/src attributes.</summary>
    public static string CleanUrl(bool sanitize, string? baseUrl, string href)
    {
        if (sanitize)
        {
            try
            {
                var decoded = UnescapeHtml(href);
                // Block javascript: and data: schemes
                if (Regex.IsMatch(decoded, @"^\s*javascript:", RegexOptions.IgnoreCase) ||
                    Regex.IsMatch(decoded, @"^\s*data:", RegexOptions.IgnoreCase) ||
                    Regex.IsMatch(decoded, @"^\s*vbscript:", RegexOptions.IgnoreCase))
                    return "";
            }
            catch { return ""; }
        }

        href = href.Replace("&amp;", "&");
        return href;
    }

    // ── Slug / id generation ──────────────────────────────────────────────────

    private static readonly Regex NonWordRx = new(@"[^\w\s-]", RegexOptions.Compiled);
    private static readonly Regex SpaceRx   = new(@"\s+",       RegexOptions.Compiled);

    /// <summary>Build a heading id slug from its plain-text content.</summary>
    public static string Slugify(string text)
    {
        text = Regex.Replace(text, @"<[^>]+>", "");          // strip HTML tags
        text = NonWordRx.Replace(text.ToLowerInvariant(), "");
        text = SpaceRx.Replace(text.Trim(), "-");
        return text;
    }

    // ── SmartyPants ───────────────────────────────────────────────────────────

    /// <summary>Apply SmartyPants typographic replacements.</summary>
    public static string Smartypants(string text)
        => text
            .Replace("---", "\u2014")         // em-dash
            .Replace("--",  "\u2013")         // en-dash
            .Replace("...", "\u2026")          // ellipsis
            .Replace("``",  "\u201c")          // left double quote
            .Replace("''",  "\u201d")          // right double quote
            // This is simplified; a full implementation would handle context-aware quotes
            ;

    // ── Misc ──────────────────────────────────────────────────────────────────

    /// <summary>Replace the last occurrence of <paramref name="search"/> in <paramref name="source"/>.</summary>
    public static string ReplaceLast(string source, string search, string replacement)
    {
        int pos = source.LastIndexOf(search, StringComparison.Ordinal);
        return pos < 0 ? source : string.Concat(source.AsSpan(0, pos), replacement, source.AsSpan(pos + search.Length));
    }
}
