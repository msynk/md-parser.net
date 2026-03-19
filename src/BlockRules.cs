using System.Text.RegularExpressions;

namespace Marked.Net;

/// <summary>
/// Compiled regex rules for block-level tokenisation.
/// Mirrors the <c>block</c> grammar object in marked.js.
/// </summary>
internal static class BlockRules
{
    private const RegexOptions Opts = RegexOptions.Compiled | RegexOptions.Multiline;
    private const RegexOptions SingleOpts = RegexOptions.Compiled;

    // ── Blank lines ────────────────────────────────────────────────────────────
    // One or more blank lines (optional spaces + newline).
    public static readonly Regex Newline = new(@"^(?: *(?:\n|$))+", SingleOpts);

    // ── Indented code block ────────────────────────────────────────────────────
    // Each line indented 4+ spaces (CommonMark §4.4).
    public static readonly Regex IndentedCode = new(@"^( {4}[^\n]+(?:\n(?: *(?:\n|$))*)?)+", SingleOpts);

    // ── Fenced code block ──────────────────────────────────────────────────────
    // Opening fence: 0-3 spaces + 3+ backticks or tildes.
    // Info string on the same line as the opening fence.
    // Closing fence: same or more backticks/tildes at start of a line.
    public static readonly Regex Fences = new(
        @"^ {0,3}(`{3,}|~{3,})[ \t]*(\S+)?[ \t]*\n([\s\S]*?)(?:\n {0,3}\1[ \t]*(?:\n|$)|$)",
        SingleOpts);

    // ── ATX heading ────────────────────────────────────────────────────────────
    // # through ###### followed by content, optional trailing #s.
    public static readonly Regex Heading = new(
        @"^ {0,3}(#{1,6})(?:\s+(.*?))?(?:\s+#+)?\s*(?:\n+|$)",
        SingleOpts);

    // ── Setext heading ─────────────────────────────────────────────────────────
    // One or more text lines followed by a === or --- underline.
    // Group 1 = heading text, Group 2 = underline chars.
    public static readonly Regex LHeading = new(
        @"^([^\n]+(?:\n(?![\s]*$)[^\n]+)*)\n {0,3}(=+|-+) *(?:\n+|$)",
        SingleOpts);

    // ── Horizontal rule ────────────────────────────────────────────────────────
    // Three or more *, -, or _ with optional spaces.
    public static readonly Regex Hr = new(
        @"^ {0,3}((?:- *){3,}|(?:_ *){3,}|(?:\* *){3,})(?:\n+|$)",
        SingleOpts);

    // ── Block quote ────────────────────────────────────────────────────────────
    public static readonly Regex Blockquote = new(
        @"^( {0,3}> ?(paragraph|[^\n]*)(?:\n|$))+",
        SingleOpts);

    // The simpler inner-match version used in the actual lexer loop:
    public static readonly Regex BlockquoteCapture = new(
        @"^ {0,3}>[ \t]?(.*)",
        RegexOptions.Compiled | RegexOptions.Multiline);

    // ── List ──────────────────────────────────────────────────────────────────
    // Bullet: -, *, + or number + . or )  followed by the first item text.
    public static readonly Regex List = new(
        @"^( {0,3})((?:[*+-]|\d{1,9}[.)]))( {1,4}(?!$)|[ \t]+)(.*(?:\n|$))",
        SingleOpts);

    // Continuation lines for a list item (blankable indent rule is approximated below).
    public static readonly Regex ListItemContinue = new(
        @"^ {1,4}",
        SingleOpts);

    // Blank line separating two list items (makes the list loose).
    public static readonly Regex BlankLine = new(@"^\s*$", SingleOpts);

    // ── Raw HTML block ─────────────────────────────────────────────────────────
    // Type 1-7 HTML blocks (simplified but covers the common cases).
    public static readonly Regex HtmlBlock = new(
        @"^ {0,3}(?:" +
        // Type 1 — pre/script/style/textarea
        @"<(pre|script|style|textarea)(?:\s|>|$)[\s\S]*?(?:</\1>|$)" +
        @"|" +
        // Type 2 — HTML comment
        @"<!--[\s\S]*?-->" +
        @"|" +
        // Type 3 — PHP-like
        @"<\?[\s\S]*?\?>" +
        @"|" +
        // Type 4 — declaration
        @"<![A-Z][^\n]*>" +
        @"|" +
        // Type 5 — CDATA
        @"<!\[CDATA\[[\s\S]*?\]\]>" +
        @"|" +
        // Type 6 — block-level open/close tag
        @"<\/?(address|article|aside|base|basefont|blockquote|body|caption|center|col|colgroup|dd" +
        @"|details|dialog|dir|div|dl|dt|fieldset|figcaption|figure|footer|form|frame|frameset" +
        @"|h1|h2|h3|h4|h5|h6|head|header|hr|html|iframe|legend|li|link|main|menu|menuitem" +
        @"|meta|nav|noframes|ol|optgroup|option|p|param|section|source|summary|table|tbody" +
        @"|td|tfoot|th|thead|title|tr|track|ul)" +
        @"(?:\s|\/?>|$)(?:[^\n]*\n)*" +
        @"|" +
        // Type 7 — any open/close tag on its own line (not in inline context)
        @"(?:<[A-Za-z][A-Za-z0-9\-]*(?:\s+[A-Za-z_:][A-Za-z0-9_.:\-]*(?:\s*=\s*(?:[^""'=<>`\s]+|'[^']*'|""[^""]*""))?)*\s*\/?>|<\/[A-Za-z][A-Za-z0-9\-]*\s*>)\s*(?:\n|$)" +
        @")",
        SingleOpts | RegexOptions.IgnoreCase);

    // ── Link definition ────────────────────────────────────────────────────────
    // [label]: <href> "optional title"
    public static readonly Regex Def = new(
        @"^ {0,3}\[([^\[\]]+)\]: *\n? *" +
        @"(<[^<>\n]*>|[^\s>]*)" +
        @"(?: +\n? *(?:""([^""]*)""|'([^']*)'|\(([^)]*)\)))?" +
        @" *(?:\n+|$)",
        SingleOpts);

    // ── GFM table ─────────────────────────────────────────────────────────────
    // Header row | Separator row (with :---: alignment) | Data rows
    public static readonly Regex Table = new(
        @"^ *(?:\|.*)\n {0,3}(?:\| *)?(?::?-+:? *(?:\| *:?-+:? *)*)\|? *(?:\n((?:(?:\|[^|]*)+\|? *\n?)*)|$)",
        SingleOpts);

    // Pipe-less table variant (GFM nptables — less common, included for completeness)
    public static readonly Regex NpTable = new(
        @"^ *(\S.*\|.*)\n *([-:]+[-| :]*)\n((?:.*\|.*(?:\n|$))*)\n*",
        SingleOpts);

    // ── Paragraph ─────────────────────────────────────────────────────────────
    // Greedy paragraph — everything up to the next block-level construct.
    public static readonly Regex Paragraph = new(
        @"^([^\n]+(?:\n(?!" +
        @" {0,3}(?:#{1,6}\s|>|`{3,}|~{3,}|[-*_]{3,}\s*$|(?:[*+-]|\d{1,9}[.)])\s)|" +
        @" {4}[^ ]|<\/?(?:address|article|aside|blockquote|body|caption|center|col|colgroup|dd|details|dialog|dir|div|dl|dt|fieldset|figcaption|figure|footer|form|frame|frameset|h[1-6]|head|header|hr|html|iframe|legend|li|link|main|menu|menuitem|meta|nav|noframes|ol|optgroup|option|p|param|section|source|summary|table|tbody|td|tfoot|th|thead|title|tr|track|ul)" +
        @")[^\n]+)*)",
        SingleOpts);

    // Pedantic paragraph — simply stops at a blank line.
    public static readonly Regex ParagraphPedantic = new(@"^([^\n]+(?:\n(?!\s*$)[^\n]+)*)", SingleOpts);

    // ── Loose text (within list items) ────────────────────────────────────────
    public static readonly Regex Text = new(@"^[^\n]+", SingleOpts);
}
