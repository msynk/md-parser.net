using System.Text;
using System.Text.RegularExpressions;

namespace Marked.Net;

/// <summary>
/// Inline-level tokeniser / renderer.
/// Processes raw inline markdown text and calls the provided <see cref="IRenderer"/>
/// methods to build the output string — mirrors the <c>InlineLexer</c> class in marked.js.
/// </summary>
public sealed class InlineLexer
{
    private readonly MarkedOptions _options;
    private readonly IRenderer _renderer;
    private readonly Dictionary<string, LinkDef> _links;
    private bool _inLink;
    private bool _inRawBlock;

    private InlineLexer(
        IRenderer renderer,
        Dictionary<string, LinkDef> links,
        MarkedOptions options)
    {
        _renderer = renderer;
        _links    = links;
        _options  = options;
    }

    // ── Public entry ─────────────────────────────────────────────────────────

    /// <summary>
    /// Process inline markdown in <paramref name="src"/> and return the rendered output.
    /// </summary>
    public static string Output(
        string src,
        Dictionary<string, LinkDef> links,
        IRenderer renderer,
        MarkedOptions? options = null)
    {
        options ??= MarkedOptions.Default;
        var lexer = new InlineLexer(renderer, links, options);
        return lexer.ProcessInline(src);
    }

    // ── Core loop ─────────────────────────────────────────────────────────────

    private string ProcessInline(string src)
    {
        var sb = new StringBuilder();
        Match m;

        while (src.Length > 0)
        {
            // 1. Backslash escape
            m = InlineRules.Escape.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                sb.Append(_renderer.Text(TextHelpers.EscapeHtml(m.Groups[1].Value)));
                continue;
            }

            // 2. Autolink <url> / <email>  ← checked BEFORE Tag to prevent <https://...> hijack
            m = InlineRules.Autolink.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                sb.Append(ProcessAutolink(m.Groups[1].Value));
                continue;
            }

            // 3. Inline HTML tag (pass-through)
            m = InlineRules.Tag.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                var tag = m.Value;
                if (!_inRawBlock && Regex.IsMatch(tag, @"^<[a-zA-Z]", RegexOptions.IgnoreCase))
                    _inRawBlock = true;
                else if (_inRawBlock && Regex.IsMatch(tag, @"^<\/[a-zA-Z]", RegexOptions.IgnoreCase))
                    _inRawBlock = false;
                sb.Append(_options.Sanitize ? TextHelpers.EscapeHtml(tag) : tag);
                continue;
            }

            // 3. Link / image
            m = InlineRules.Link.Match(src);
            if (m.Success && !_inLink)
            {
                src = src[m.Length..];
                sb.Append(ProcessLinkOrImage(m, isRef: false));
                continue;
            }

            // 4. Reference-style link/image
            m = InlineRules.RefLink.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                sb.Append(ProcessRefLink(m));
                continue;
            }

            m = InlineRules.NoLink.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                sb.Append(ProcessNoLink(m));
                continue;
            }

            // 5. GFM bare URL autolink
            if (_options.Gfm && _options.Autolinks && !_inLink)
            {
                m = InlineRules.Url.Match(src);
                if (m.Success)
                {
                    src = src[m.Length..];
                    var url = TextHelpers.EscapeHtml(m.Groups[1].Value);
                    sb.Append(_renderer.Link(url, null, url));
                    continue;
                }
            }

            // 7. Bold + italic combined (***text***)
            m = InlineRules.StrongEm.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                var inner = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                sb.Append(_renderer.Strong(_renderer.Em(ProcessInline(inner))));
                continue;
            }

            // 8. Strong (bold)
            m = InlineRules.Strong.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                var inner = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                sb.Append(_renderer.Strong(ProcessInline(inner)));
                continue;
            }

            // 9. Emphasis (italic)
            m = InlineRules.Em.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                var inner = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                sb.Append(_renderer.Em(ProcessInline(inner)));
                continue;
            }

            // 9. GFM Strikethrough
            if (_options.Gfm && _options.Strikethrough)
            {
                m = InlineRules.Del.Match(src);
                if (m.Success)
                {
                    src = src[m.Length..];
                    sb.Append(_renderer.Del(ProcessInline(m.Groups[1].Value)));
                    continue;
                }
            }

            // 10. Inline code
            m = InlineRules.Code.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                // Inner group may begin with a space to allow a leading backtick.
                var code = m.Groups[2].Value.Trim();
                sb.Append(_renderer.Codespan(TextHelpers.EscapeHtml(code)));
                continue;
            }

            // 11. Line break
            var brRule = _options.Breaks ? InlineRules.BrGfm : InlineRules.Br;
            m = brRule.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                sb.Append(_renderer.Br());
                continue;
            }

            // 12. Plain text
            var textRule = (_options.Gfm && _options.Autolinks) ? InlineRules.Text : InlineRules.TextNoGfm;
            m = textRule.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                var text = m.Value;
                if (_options.Smartypants)
                    text = TextHelpers.Smartypants(text);
                sb.Append(_renderer.Text(TextHelpers.EscapeHtml(text)));
                continue;
            }

            // Fallback: consume one character
            if (src.Length > 0)
            {
                sb.Append(_renderer.Text(TextHelpers.EscapeHtml(src[..1])));
                src = src[1..];
            }
        }

        return sb.ToString();
    }

    // ── Link helpers ──────────────────────────────────────────────────────────

    private string ProcessLinkOrImage(Match m, bool isRef)
    {
        bool  isImage = m.Value.StartsWith('!');
        var   text    = m.Groups[1].Value;
        var   href    = m.Groups[2].Value.Trim().Trim('<', '>');
        var   title   = m.Groups[3].Success ? m.Groups[3].Value
                      : m.Groups[4].Success ? m.Groups[4].Value
                      : null;

        href = TextHelpers.CleanUrl(_options.Sanitize, null, href);
        if (href == "" && isImage) return m.Value;

        if (isImage)
            return _renderer.Image(href, title, TextHelpers.EscapeHtml(text));

        _inLink = true;
        var body = ProcessInline(text);
        _inLink = false;
        return _renderer.Link(href, title, body);
    }

    private string ProcessRefLink(Match m)
    {
        bool   isImage = m.Value.StartsWith('!');
        string text    = m.Groups[1].Value;
        var    refKey  = m.Groups[2].Value.Length > 0 ? m.Groups[2].Value : text;
        // Collapse internal whitespace to a single space (CommonMark §6.6)
        var wsMatch = System.Text.RegularExpressions.Regex.Match(refKey, @"\s+");
        string refId   = refKey.ToLowerInvariant().Trim();
        if (wsMatch.Success && wsMatch.Value.Length > 0)
            refId = refId.Replace(wsMatch.Value, " ");

        if (!_links.TryGetValue(refId, out var def))
            return TextHelpers.EscapeHtml(m.Value);

        var href = TextHelpers.CleanUrl(_options.Sanitize, null, def.Href);
        if (isImage)
            return _renderer.Image(href, def.Title, TextHelpers.EscapeHtml(text));

        _inLink = true;
        var body = ProcessInline(text);
        _inLink = false;
        return _renderer.Link(href, def.Title, body);
    }

    private string ProcessNoLink(Match m)
    {
        bool   isImage = m.Value.StartsWith('!');
        string refId   = m.Groups[1].Value.ToLowerInvariant().Trim();

        if (!_links.TryGetValue(refId, out var def))
            return TextHelpers.EscapeHtml(m.Value);

        var href = TextHelpers.CleanUrl(_options.Sanitize, null, def.Href);
        if (isImage)
            return _renderer.Image(href, def.Title, TextHelpers.EscapeHtml(m.Groups[1].Value));

        _inLink = true;
        var body = ProcessInline(m.Groups[1].Value);
        _inLink = false;
        return _renderer.Link(href, def.Title, body);
    }

    private string ProcessAutolink(string target)
    {
        string href, text;
        if (target.Contains('@'))
        {
            // Email — mangle if requested
            href = "mailto:" + target;
            text = TextHelpers.EscapeHtml(target);
        }
        else
        {
            href = target;
            text = TextHelpers.EscapeHtml(target);
        }
        return _renderer.Link(href, null, text);
    }
}
