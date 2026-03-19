namespace Marked.Net;

// ─────────────────────────────────────────────────────────────────────────────
//  Token types
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>All token kinds produced by <see cref="BlockLexer"/> and consumed by <see cref="Parser"/>.</summary>
public enum TokenType
{
    // ── Block ─────────────────────────────────────────────────────────────────
    Space,
    Code,
    Heading,
    Hr,
    BlockquoteStart,
    BlockquoteEnd,
    ListStart,
    ListEnd,
    ListItemStart,
    ListItemEnd,
    LooseItemStart,
    LooseItemEnd,
    Html,
    Paragraph,
    Text,
    Table,
    Def,
}

// ─────────────────────────────────────────────────────────────────────────────
//  Token
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// A single token emitted by the lexer.  Only the fields relevant to
/// <see cref="Type"/> are populated — the rest remain at their default values.
/// </summary>
public sealed class Token
{
    // ── All tokens ────────────────────────────────────────────────────────────
    public TokenType Type { get; set; }

    // ── Code block ────────────────────────────────────────────────────────────
    /// <summary>Raw text / body.  Used by Code, Heading, Html, Paragraph, Text.</summary>
    public string? Text { get; set; }

    /// <summary>Info string of a fenced code block (e.g. "csharp").</summary>
    public string? Lang { get; set; }

    // ── Heading ───────────────────────────────────────────────────────────────
    /// <summary>ATX or Setext heading level (1–6).</summary>
    public int Depth { get; set; }

    // ── Html block ────────────────────────────────────────────────────────────
    /// <summary>True when the HTML block is a &lt;pre&gt;/&lt;script&gt;/&lt;style&gt; element.</summary>
    public bool Pre { get; set; }

    // ── List ─────────────────────────────────────────────────────────────────
    /// <summary>True for an ordered list.</summary>
    public bool Ordered { get; set; }

    /// <summary>Starting number for ordered lists.</summary>
    public int Start { get; set; }

    // ── List item ─────────────────────────────────────────────────────────────
    /// <summary>True when list item content contains block-level elements (loose list).</summary>
    public bool Loose { get; set; }

    /// <summary>True when list item is a task-list checkbox item.</summary>
    public bool Task { get; set; }

    /// <summary>Checkbox state for task-list items.</summary>
    public bool Checked { get; set; }

    // ── Table (GFM) ───────────────────────────────────────────────────────────
    /// <summary>Header cell texts.</summary>
    public string[]? Header { get; set; }

    /// <summary>Per-column alignment ("left" | "center" | "right" | null).</summary>
    public string?[]? Align { get; set; }

    /// <summary>Data rows; each row is an array of cell texts.</summary>
    public string[][]? Cells { get; set; }

    // ── Link/image definitions collected by the lexer (block-level pass) ──────
    /// <summary>Map of link-reference id → href+title.  Attached to the first token.</summary>
    public Dictionary<string, LinkDef>? Links { get; set; }
}

// ─────────────────────────────────────────────────────────────────────────────
//  LinkDef
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>A parsed link/image reference definition.</summary>
public sealed class LinkDef
{
    public string Href { get; set; } = "";
    public string? Title { get; set; }
}
