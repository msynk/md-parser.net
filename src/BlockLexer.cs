using System.Text.RegularExpressions;

namespace Marked.Net;

/// <summary>
/// Block-level tokeniser.  Converts a markdown string into a flat list of
/// block tokens (and collects link/image reference definitions).
/// Mirrors the <c>Lexer</c> class in marked.js.
/// </summary>
public sealed class BlockLexer
{
    private readonly MarkedOptions _options;

    // Collected link/image reference definitions: id (lowercased) → LinkDef
    private readonly Dictionary<string, LinkDef> _links = new(StringComparer.OrdinalIgnoreCase);

    private BlockLexer(MarkedOptions options)
    {
        _options = options;
    }

    // ── Public entry ─────────────────────────────────────────────────────────

    /// <summary>Tokenise <paramref name="src"/> and return the token list.</summary>
    public static List<Token> Lex(string src, MarkedOptions? options = null)
    {
        options ??= MarkedOptions.Default;
        var lexer = new BlockLexer(options);
        return lexer.LexInternal(src);
    }

    // ── Internal helpers ──────────────────────────────────────────────────────

    private List<Token> LexInternal(string src)
    {
        src = NormaliseNewlines(src);
        var tokens = new List<Token>();
        LexBlock(src, tokens, top: true);

        // Attach the collected link definitions to the first token (or a synthetic one).
        if (_links.Count > 0)
        {
            if (tokens.Count == 0)
                tokens.Add(new Token { Type = TokenType.Space });
            tokens[0].Links = new Dictionary<string, LinkDef>(_links, StringComparer.OrdinalIgnoreCase);
        }

        return tokens;
    }

    private static string NormaliseNewlines(string src)
    {
        // Normalise line endings; expand tabs to 4 spaces where needed.
        src = src.Replace("\r\n", "\n").Replace("\r", "\n");
        // Replace tabs (CommonMark tab-stops are every 4 columns; approximate with 4 spaces).
        src = Regex.Replace(src, @"\t", "    ");
        return src;
    }

    /// <summary>
    /// Core block-level loop.  Mutates <paramref name="tokens"/> in-place.
    /// <paramref name="top"/> is false when we are inside a blockquote body.
    /// </summary>
    private void LexBlock(string src, List<Token> tokens, bool top)
    {
        while (src.Length > 0)
        {
            Match m;

            // 1. Blank lines
            m = BlockRules.Newline.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                if (m.Length > 1)
                    tokens.Add(new Token { Type = TokenType.Space });
                continue;
            }

            // 2. Fenced code block
            m = BlockRules.Fences.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                var lang = m.Groups[2].Value.Trim().Split(' ')[0]; // first word of info string
                tokens.Add(new Token
                {
                    Type = TokenType.Code,
                    Text = m.Groups[3].Value,
                    Lang = lang == "" ? null : lang,
                });
                continue;
            }

            // 3. ATX heading
            m = BlockRules.Heading.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                tokens.Add(new Token
                {
                    Type  = TokenType.Heading,
                    Depth = m.Groups[1].Length,
                    Text  = m.Groups[2].Value.Trim(),
                });
                continue;
            }

            // 4. Setext heading (only at top level / after paragraph)
            m = BlockRules.LHeading.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                var underline = m.Groups[2].Value;
                tokens.Add(new Token
                {
                    Type  = TokenType.Heading,
                    Depth = (underline.Length > 0 && underline[0] == '=') ? 1 : 2,
                    Text  = m.Groups[1].Value.Trim(),
                });
                continue;
            }

            // 5. Horizontal rule
            m = BlockRules.Hr.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                tokens.Add(new Token { Type = TokenType.Hr });
                continue;
            }

            // 6. Block quote
            m = Regex.Match(src, @"^( {0,3}>[\s\S]+?)(?=\n{2,}(?![ \f\r\t\v])(?!\n {0,3}>)|$)");
            if (m.Success)
            {
                src = src[m.Length..];
                // Strip leading '>' from each line
                var body = BlockRules.BlockquoteCapture.Replace(m.Value, "$1");
                body = Regex.Replace(body, @"^ *> ?", "", RegexOptions.Multiline);
                tokens.Add(new Token { Type = TokenType.BlockquoteStart });
                LexBlock(body, tokens, top: true);
                tokens.Add(new Token { Type = TokenType.BlockquoteEnd });
                continue;
            }

            // 7. List
            m = BlockRules.List.Match(src);
            if (m.Success)
            {
                src = LexList(src, tokens, m);
                continue;
            }

            // 8. Raw HTML block
            m = BlockRules.HtmlBlock.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                bool isPre = Regex.IsMatch(m.Value, @"^<(pre|script|style|textarea)", RegexOptions.IgnoreCase);
                tokens.Add(new Token
                {
                    Type = TokenType.Html,
                    Pre  = isPre,
                    Text = m.Value,
                });
                continue;
            }

            // 9. Link definition (consumed but not emitted as a visible token)
            m = BlockRules.Def.Match(src);
            if (top && m.Success)
            {
                src = src[m.Length..];
                var id    = m.Groups[1].Value.ToLowerInvariant();
                var href  = m.Groups[2].Value.Trim().Trim('<', '>');
                var title = m.Groups[3].Success ? m.Groups[3].Value
                          : m.Groups[4].Success ? m.Groups[4].Value
                          : m.Groups[5].Success ? m.Groups[5].Value
                          : null;
                if (!_links.ContainsKey(id))
                    _links[id] = new LinkDef { Href = href, Title = title };
                continue;
            }

            // 10. GFM table (only at top level)
            if (_options.Gfm && _options.Tables && top)
            {
                m = BlockRules.Table.Match(src);
                if (m.Success)
                {
                    src = src[m.Length..];
                    tokens.Add(ParseTable(m.Value));
                    continue;
                }
            }

            // 11. Indented code block
            m = BlockRules.IndentedCode.Match(src);
            if (m.Success)
            {
                src = src[m.Length..];
                // Strip 4-space indent from every line
                var code = Regex.Replace(m.Value, @"^ {4}", "", RegexOptions.Multiline);
                code = Regex.Replace(code, @"\n+$", "");
                tokens.Add(new Token { Type = TokenType.Code, Text = code });
                continue;
            }

            // 12. Paragraph (top-level) or plain text (inside list item)
            if (top)
            {
                var pat = _options.Pedantic ? BlockRules.ParagraphPedantic : BlockRules.Paragraph;
                m = pat.Match(src);
                if (m.Success)
                {
                    src = src[m.Length..];
                    tokens.Add(new Token
                    {
                        Type = TokenType.Paragraph,
                        Text = m.Groups[1].Value.EndsWith('\n')
                               ? m.Groups[1].Value[..^1]
                               : m.Groups[1].Value,
                    });
                    continue;
                }
            }
            else
            {
                m = BlockRules.Text.Match(src);
                if (m.Success)
                {
                    src = src[m.Length..];
                    tokens.Add(new Token { Type = TokenType.Text, Text = m.Value });
                    continue;
                }
            }

            // Nothing matched — consume one character to avoid infinite loop
            if (src.Length > 0)
            {
                tokens.Add(new Token { Type = TokenType.Text, Text = src[..1] });
                src = src[1..];
            }
        }
    }

    // ── List tokenisation ─────────────────────────────────────────────────────

    private string LexList(string src, List<Token> tokens, Match firstMatch)
    {
        // Determine bullet style and ordered status from the first match.
        string bullet    = firstMatch.Groups[2].Value;
        bool   ordered   = Regex.IsMatch(bullet, @"^\d");
        int    listStart = ordered ? int.Parse(Regex.Match(bullet, @"\d+").Value) : 1;
        bool   loose     = false;

        tokens.Add(new Token
        {
            Type    = TokenType.ListStart,
            Ordered = ordered,
            Start   = listStart,
        });

        // Collect all items until the list ends.
        // We build each item's body, then recurse to lex nested blocks.
        var itemBodies = new List<(string body, bool task, bool @checked, bool looseItem)>();

        // The indent of this list (number of leading spaces).
        int indent = firstMatch.Groups[1].Length;
        string indentStr = new(' ', indent + firstMatch.Groups[2].Length + firstMatch.Groups[3].Length);

        // Reparse from the start of the list.
        var listRegex = new Regex(
            $@"^( {{0,3}})({(ordered ? @"\d{1,9}[.)]" : @"[*+\-]")})( {{1,4}}(?!$)|[ \t]+)(.*(?:\n|$))",
            RegexOptions.Compiled);

        // Collect raw source lines for each item.
        var rawItems = new List<string>();
        while (src.Length > 0)
        {
            var m = listRegex.Match(src);
            if (!m.Success) break;

            // Check if this is still part of our list (same indent level).
            if (m.Groups[1].Length > indent + 1) break;
            if (m.Groups[1].Length < indent)     break;

            src = src[m.Length..];

            // Gather continuation lines for this item.
            var itemSb = new System.Text.StringBuilder();
            itemSb.Append(m.Groups[4].Value);
            if (!itemSb.ToString().EndsWith('\n'))
                itemSb.Append('\n');

            // Continuation: lines indented by the item's indent + bullet width + space.
            int skipLen = m.Groups[1].Length + m.Groups[2].Length + m.Groups[3].Length;
            string contPrefix = new(' ', skipLen);
            var contRegex = new Regex($@"^( {{{Math.Max(1, skipLen - indent)}}})(.*(?:\n|$))");

            while (src.Length > 0)
            {
                var cm = contRegex.Match(src);
                if (!cm.Success) break;
                // A blank line is still a continuation as long as the next non-blank is indented.
                src = src[cm.Length..];
                string line = cm.Groups[2].Value;
                itemSb.Append(line);
                if (!line.EndsWith('\n'))
                    itemSb.Append('\n');
            }

            // Also grab trailing blank lines that are part of this item.
            while (src.StartsWith('\n'))
            {
                itemSb.Append('\n');
                src = src[1..];
            }

            rawItems.Add(itemSb.ToString());
        }

        // Determine looseness: if any item contains a blank line, the whole list is loose.
        for (int i = 0; i < rawItems.Count; i++)
        {
            if (Regex.IsMatch(rawItems[i], @"\n\n(?!\s*$)") ||
                (i < rawItems.Count - 1 && Regex.IsMatch(rawItems[i], @"\n\n")))
                loose = true;
        }

        foreach (var itemBody in rawItems)
        {
            bool isTask    = false;
            bool isChecked = false;
            string body    = itemBody;

            // Task list detection
            if (_options.Gfm && _options.TaskLists)
            {
                var taskMatch = Regex.Match(body, @"^\[( |x)\] ");
                if (taskMatch.Success)
                {
                    isTask    = true;
                    isChecked = taskMatch.Groups[1].Value == "x";
                    body      = body[taskMatch.Length..];
                }
            }

            // Strip common leading spaces
            body = Regex.Replace(body, @"^ {1,4}", "", RegexOptions.Multiline);

            var itemType = loose ? TokenType.LooseItemStart : TokenType.ListItemStart;
            tokens.Add(new Token
            {
                Type    = itemType,
                Task    = isTask,
                Checked = isChecked,
            });

            if (loose)
            {
                LexBlock(body, tokens, top: false);
            }
            else
            {
                // Non-loose: only text children.
                LexBlock(body, tokens, top: false);
            }

            tokens.Add(new Token
            {
                Type = loose ? TokenType.LooseItemEnd : TokenType.ListItemEnd,
            });
        }

        tokens.Add(new Token { Type = TokenType.ListEnd });
        return src;
    }

    // ── Table parsing ─────────────────────────────────────────────────────────

    private static Token ParseTable(string raw)
    {
        var lines = raw.TrimEnd('\n').Split('\n');
        if (lines.Length < 2)
            return new Token { Type = TokenType.Paragraph, Text = raw };

        // Header
        var header = SplitCells(lines[0].Trim().Trim('|'));

        // Alignment row
        var alignLine = lines[1].Trim().Trim('|');
        var alignCells = alignLine.Split('|');
        var align = new string?[alignCells.Length];
        for (int i = 0; i < alignCells.Length; i++)
        {
            var cell = alignCells[i].Trim();
            align[i] = cell switch
            {
                _ when cell.StartsWith(':') && cell.EndsWith(':') => "center",
                _ when cell.EndsWith(':')                         => "right",
                _ when cell.StartsWith(':')                       => "left",
                _                                                 => null,
            };
        }

        // Data rows
        var cells = new List<string[]>();
        for (int r = 2; r < lines.Length; r++)
        {
            var row = lines[r].Trim().Trim('|');
            if (row.Length > 0)
                cells.Add(SplitCells(row, header.Length));
        }

        return new Token
        {
            Type   = TokenType.Table,
            Header = header,
            Align  = align,
            Cells  = cells.ToArray(),
        };
    }

    private static string[] SplitCells(string row, int? count = null)
    {
        // Split on unescaped pipes
        var cells = Regex.Split(row, @"(?<!\\)\|");
        // Trim each cell and unescape \|
        var result = cells.Select(c => c.Trim().Replace(@"\|", "|")).ToArray();
        if (count.HasValue && result.Length < count.Value)
            result = [.. result, .. Enumerable.Repeat("", count.Value - result.Length)];
        return result;
    }
}
