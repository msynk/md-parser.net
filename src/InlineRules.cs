using System.Text.RegularExpressions;

namespace Marked.Net;

/// <summary>
/// Compiled regex rules for inline-level tokenisation.
/// Mirrors the <c>inline</c> grammar object in marked.js.
/// </summary>
internal static class InlineRules
{
    private const RegexOptions Opts = RegexOptions.Compiled;

    // ── Backslash escape ──────────────────────────────────────────────────────
    public static readonly Regex Escape = new(
        @"^\\([\\`*{}\[\]()+\-.!_>~|#])",
        Opts);

    // ── Inline HTML tag ───────────────────────────────────────────────────────
    public static readonly Regex Tag = new(
        @"^<!--[\s\S]*?-->|^<\/?\w+(?:""[^""]*""|'[^']*'|[^'"">])*?>",
        Opts);

    // ── Inline link / image ───────────────────────────────────────────────────
    // !?[text](href optionalTitle)
    public static readonly Regex Link = new(
        @"^!?\[(" +
        // Allow nested brackets inside the label (up to 2 levels)
        @"(?:\[[^\[\]]*\]|\\.|`[^`]*`|[^\[\]\\])*" +
        @")\]\((https?:\/\/[^\s""'<>)]+|[^\s""'<>)]+)?(?:\s+(?:""([^""]*)""|'([^']*)'))?[ \t]*\)",
        Opts);

    // ── Reference-style link / image ──────────────────────────────────────────
    // !?[text][ref] or !?[text][] or !?[text]
    public static readonly Regex RefLink = new(
        @"^!?\[(" +
        @"(?:\[[^\[\]]*\]|\\.|`[^`]*`|[^\[\]\\])*" +
        @")\]\[([^\[\]]*)\]",
        Opts);

    public static readonly Regex NoLink = new(
        @"^!?\[((?:[^\[\]\\]|\\.)*)\](?:\[\])?",
        Opts);

    // ── Autolink <url> or <email> ─────────────────────────────────────────────
    public static readonly Regex Autolink = new(
        @"^<([a-zA-Z][a-zA-Z0-9+.\-]{1,31}:[^\s<>]*|[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*)>",
        Opts);

    // ── GFM bare url autolink ─────────────────────────────────────────────────
    public static readonly Regex Url = new(
        @"^(https?:\/\/[^\s<>\[\]""']*(?:[^\s<>\[\]""'.,;:!?(){}\[\]]|(?:[.,;:!?(){}\[\]](?!(?:\s|$))))*)",
        Opts);

    // ── Inline code ───────────────────────────────────────────────────────────
    public static readonly Regex Code = new(
        @"^(`+)([^`]|[^`][\s\S]*?[^`])\1(?!`)",
        Opts);

    // ── Bold + italic combined (***text*** / ___text___) ─────────────────────
    // Must be checked BEFORE strong and em to avoid partial matches.
    public static readonly Regex StrongEm = new(
        @"^(?:\*{3}(?=\S)((?:\\[\s\S]|(?!\*{3})[^\\*]|\*(?!\*{2}))*?\S)\*{3}|_{3}(?=\S)((?:\\[\s\S]|(?!_{3})[^\\])*?\S)_{3}(?!\w))",
        Opts);

    // ── Strong (bold) ─────────────────────────────────────────────────────────
    // **text** or __text__ (and ***text*** handled via em inside strong)
    public static readonly Regex Strong = new(
        @"^(?:\*\*(?=\S)((?:\\[\s\S]|(?!\*\*)[^\\]|\*(?!\*\*))*?\S)\*\*|__(?=\S)((?:\\[\s\S]|(?!__)[^\\])*?\S)__(?!\w))",
        Opts);

    // ── Emphasis (italic) ─────────────────────────────────────────────────────
    // *text* or _text_
    public static readonly Regex Em = new(
        @"^(?:\*(?=\S)((?:\\[\s\S]|(?!\*)[^\\])*?\S)\*|_(?=\S)((?:\\[\s\S]|(?!_)[^\\])*?\S)_(?!\w))",
        Opts);

    // ── GFM Strikethrough ─────────────────────────────────────────────────────
    // ~~text~~
    public static readonly Regex Del = new(
        @"^~~(?=\S)((?:\\[\s\S]|(?!~~)[^\\])*?\S)~~",
        Opts);

    // ── Hard line-break ───────────────────────────────────────────────────────
    // Two or more trailing spaces before newline, or backslash before newline.
    public static readonly Regex Br = new(
        @"^ {2,}\n(?!\s*$)",
        Opts);

    // GFM break (single \n if Breaks option is on — applied in InlineLexer).
    public static readonly Regex BrGfm = new(
        @"^ *\n(?!\s*$)",
        Opts);

    // ── Plain text ────────────────────────────────────────────────────────────
    public static readonly Regex Text = new(
        @"^[\s\S]+?(?=[\\<!\[`*_~]|https?:\/\/| {2,}\n|$)",
        Opts);

    public static readonly Regex TextNoGfm = new(
        @"^[\s\S]+?(?=[\\<!\[`*_]| {2,}\n|$)",
        Opts);
}
