namespace Marked.Net;

/// <summary>
/// Main entry point for the Marked.Net markdown parser.
///
/// <para>
/// Usage:
/// <code>
/// string html = Marked.Parse("# Hello **world**");
/// </code>
/// </para>
///
/// With custom options:
/// <code>
/// var opts = new MarkedOptions { Gfm = true, Tables = true, HeaderIds = false };
/// string html = Marked.Parse(src, opts);
/// </code>
///
/// With a custom renderer:
/// <code>
/// var renderer = new HtmlRenderer(opts) { Xhtml = true };
/// opts.Renderer = renderer;
/// string html = Marked.Parse(src, opts);
/// </code>
/// </summary>
public static class Marked
{
    // ── Primary API ───────────────────────────────────────────────────────────

    /// <summary>
    /// Parse a markdown string and return the rendered HTML.
    /// </summary>
    /// <param name="src">Markdown source text.</param>
    /// <param name="options">
    ///   Parser options.  Pass <c>null</c> or omit to use <see cref="MarkedOptions.Default"/>.
    /// </param>
    /// <returns>HTML string.</returns>
    public static string Parse(string src, MarkedOptions? options = null)
    {
        if (src is null) throw new ArgumentNullException(nameof(src));
        options ??= MarkedOptions.Default;

        var tokens = BlockLexer.Lex(src, options);
        return Parser.Parse(tokens, options);
    }

    /// <summary>
    /// Tokenise a markdown string into block-level tokens without rendering.
    /// Useful for building an AST or feeding a custom renderer pipeline.
    /// </summary>
    /// <param name="src">Markdown source text.</param>
    /// <param name="options">Parser options.</param>
    /// <returns>List of block-level <see cref="Token"/> objects.</returns>
    public static List<Token> Lex(string src, MarkedOptions? options = null)
    {
        if (src is null) throw new ArgumentNullException(nameof(src));
        return BlockLexer.Lex(src, options);
    }

    // ── Convenience overloads ─────────────────────────────────────────────────

    /// <summary>
    /// Parse inline-only markdown (no block wrapping).  Useful for rendering
    /// snippet text where you do not want surrounding &lt;p&gt; tags.
    /// </summary>
    public static string ParseInline(
        string src,
        IRenderer? renderer = null,
        MarkedOptions? options = null)
    {
        if (src is null) throw new ArgumentNullException(nameof(src));
        options  ??= MarkedOptions.Default;
        renderer ??= options.Renderer ?? new HtmlRenderer(options);
        return InlineLexer.Output(src, [], renderer, options);
    }
}
