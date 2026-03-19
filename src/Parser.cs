using System.Text;

namespace Marked.Net;

/// <summary>
/// Walks the flat token list produced by <see cref="BlockLexer"/> and delegates
/// rendering to an <see cref="IRenderer"/>, using <see cref="InlineLexer"/> for
/// inline content.  Mirrors the <c>Parser</c> class in marked.js.
/// </summary>
public sealed class Parser
{
    private readonly MarkedOptions _options;
    private readonly IRenderer _renderer;
    private Dictionary<string, LinkDef> _links = new(StringComparer.OrdinalIgnoreCase);

    private List<Token> _tokens = [];
    private int _pos;

    private Parser(IRenderer renderer, MarkedOptions options)
    {
        _renderer = renderer;
        _options  = options;
    }

    // ── Public entry ─────────────────────────────────────────────────────────

    /// <summary>
    /// Parse the provided <paramref name="tokens"/> list into an HTML string.
    /// </summary>
    public static string Parse(List<Token> tokens, MarkedOptions? options = null)
    {
        options ??= MarkedOptions.Default;
        var renderer = options.Renderer ?? new HtmlRenderer(options);
        var parser   = new Parser(renderer, options);
        return parser.ParseInternal(tokens);
    }

    // ── Internal ──────────────────────────────────────────────────────────────

    private string ParseInternal(List<Token> tokens)
    {
        // Extract link definitions that were stashed on the first token.
        if (tokens.Count > 0 && tokens[0].Links is { } defs)
            _links = defs;

        _tokens = tokens;
        _pos    = 0;

        return ParseBlock();
    }

    private Token? Peek() => _pos < _tokens.Count ? _tokens[_pos] : null;

    private Token Next()
    {
        var t = _tokens[_pos];
        _pos++;
        return t;
    }

    // ── Block parsing ─────────────────────────────────────────────────────────

    private string ParseBlock()
    {
        var sb = new StringBuilder();

        while (_pos < _tokens.Count)
        {
            var token = Peek()!;
            switch (token.Type)
            {
                // Stop signals for recursive calls
                case TokenType.BlockquoteEnd:
                case TokenType.ListEnd:
                case TokenType.ListItemEnd:
                case TokenType.LooseItemEnd:
                    return sb.ToString();

                default:
                    sb.Append(ParseToken());
                    break;
            }
        }

        return sb.ToString();
    }

    private string ParseToken()
    {
        var token = Next();

        switch (token.Type)
        {
            case TokenType.Space:
                return "";

            case TokenType.Code:
                return _renderer.Code(
                    token.Text ?? "",
                    token.Lang,
                    false);

            case TokenType.Heading:
                return _renderer.Heading(
                    Inline(token.Text ?? ""),
                    token.Depth,
                    token.Text ?? "");

            case TokenType.Hr:
                return _renderer.Hr();

            case TokenType.BlockquoteStart:
            {
                var body = ParseBlock();
                // Consume BlockquoteEnd
                if (Peek()?.Type == TokenType.BlockquoteEnd)
                    Next();
                return _renderer.Blockquote(body);
            }

            case TokenType.ListStart:
                return ParseList(token);

            case TokenType.Html:
                return _renderer.Html(token.Text ?? "");

            case TokenType.Paragraph:
                return _renderer.Paragraph(Inline(token.Text ?? ""));

            case TokenType.Text:
            {
                // Merge consecutive text tokens (e.g. inside list items).
                var sb    = new StringBuilder(token.Text ?? "");
                while (Peek()?.Type == TokenType.Text)
                    sb.Append('\n').Append(Next().Text);
                return _renderer.Paragraph(Inline(sb.ToString()));
            }

            case TokenType.Table:
                return ParseTable(token);

            default:
                return "";
        }
    }

    // ── List parsing ──────────────────────────────────────────────────────────

    private string ParseList(Token listToken)
    {
        var sb = new StringBuilder();

        while (_pos < _tokens.Count)
        {
            var next = Peek();
            if (next is null || next.Type == TokenType.ListEnd)
                break;

            if (next.Type is not (TokenType.ListItemStart or TokenType.LooseItemStart))
            {
                Next(); // skip unexpected gap tokens
                continue;
            }

            Next(); // consume ListItemStart / LooseItemStart
            bool isLoose = next.Type == TokenType.LooseItemStart;
            bool isTask  = next.Task;
            bool chk     = next.Checked;

            // Collect ALL content between the item-start and item-end tokens
            // into a single string, handling text, paragraphs, and sub-lists.
            var itemSb = new StringBuilder();

            while (_pos < _tokens.Count)
            {
                var pt = Peek();
                if (pt is null || pt.Type is TokenType.ListItemEnd or TokenType.LooseItemEnd)
                    break;

                if (pt.Type == TokenType.Text)
                {
                    // Merge consecutive Text tokens
                    var textSb = new StringBuilder();
                    while (Peek()?.Type == TokenType.Text)
                    {
                        if (textSb.Length > 0) textSb.Append('\n');
                        textSb.Append(Next().Text);
                    }

                    // For loose items, wrap text in <p>; for tight, render inline.
                    if (isLoose)
                        itemSb.Append(_renderer.Paragraph(Inline(textSb.ToString())));
                    else
                        itemSb.Append(Inline(textSb.ToString()));
                }
                else if (pt.Type == TokenType.Paragraph)
                {
                    Next();
                    itemSb.Append(_renderer.Paragraph(Inline(pt.Text ?? "")));
                }
                else
                {
                    // Nested list, code block, heading, etc.
                    itemSb.Append(ParseToken());
                }
            }

            // Consume ListItemEnd / LooseItemEnd
            if (Peek()?.Type is TokenType.ListItemEnd or TokenType.LooseItemEnd)
                Next();

            sb.Append(_renderer.ListItem(itemSb.ToString(), isTask, chk));
        }

        // Consume ListEnd
        if (Peek()?.Type == TokenType.ListEnd)
            Next();

        return _renderer.List(sb.ToString(), listToken.Ordered, listToken.Start);
    }

    // ── Table parsing ─────────────────────────────────────────────────────────

    private string ParseTable(Token token)
    {
        // Header row
        var headerSb = new StringBuilder();
        if (token.Header != null)
        {
            var rowSb = new StringBuilder();
            for (int i = 0; i < token.Header.Length; i++)
            {
                var align = (token.Align != null && i < token.Align.Length) ? token.Align[i] : null;
                rowSb.Append(_renderer.TableCell(Inline(token.Header[i]), align, isHeader: true));
            }
            headerSb.Append(_renderer.TableRow(rowSb.ToString()));
        }

        // Body rows
        var bodySb = new StringBuilder();
        if (token.Cells != null)
        {
            foreach (var row in token.Cells)
            {
                var rowSb = new StringBuilder();
                for (int i = 0; i < row.Length; i++)
                {
                    var align = (token.Align != null && i < token.Align.Length) ? token.Align[i] : null;
                    rowSb.Append(_renderer.TableCell(Inline(row[i]), align, isHeader: false));
                }
                bodySb.Append(_renderer.TableRow(rowSb.ToString()));
            }
        }

        return _renderer.Table(headerSb.ToString(), bodySb.ToString());
    }

    // ── Inline processing ─────────────────────────────────────────────────────

    private string Inline(string text)
        => InlineLexer.Output(text, _links, _renderer, _options);
}
