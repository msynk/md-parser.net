using Marked.Net;
using MarkedParser = Marked.Net.Marked;

// -----------------------------------------------------------------------------
//  Marked.Net � Demo console app
// -----------------------------------------------------------------------------

const string Separator = "------------------------------------------------------------";

static void Section(string title, string markdown, MarkedOptions? opts = null)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"\n{Separator}");
    Console.WriteLine($"  {title}");
    Console.WriteLine(Separator);
    Console.ResetColor();

    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine("-- Markdown input --");
    Console.WriteLine(markdown);
    Console.ResetColor();

    var html = MarkedParser.Parse(markdown, opts);

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("-- HTML output --");
    Console.ResetColor();
    Console.WriteLine(html);
}

// -- 1. Headings ---------------------------------------------------------------
Section("Headings (ATX + Setext)", "# Heading 1\n## Heading 2\n### Heading 3\n\nSetext H1\n=========\n\nSetext H2\n---------\n");

// -- 2. Paragraphs & emphasis --------------------------------------------------
Section("Paragraphs & Emphasis", "This is a **bold** word, this is *italic*, and this is ***bold italic***.\n\nYou can also use __underscores__ for __bold__ and _italics_.\n\nBackslash escapes: \\*not italic\\*.\n");

// -- 3. Inline code & fenced code blocks --------------------------------------
Section("Code (inline + fenced)", "Use `printf()` to print output.\n\n```csharp\npublic static void Main(string[] args)\n{\n    Console.WriteLine(\"Hello, Marked.Net!\");\n}\n```\n\n```json\n{ \"name\": \"marked.net\", \"version\": \"1.0.0\" }\n```\n");

// -- 4. Links & images --------------------------------------------------------
Section("Links & Images", "[GitHub](https://github.com) � inline link.\n\n[GitHub with title](https://github.com \"Visit GitHub\")\n\n![Logo](https://example.com/logo.png \"Logo\")\n\nReference-style: [OpenAI][oa]\n\n[oa]: https://openai.com \"OpenAI\"\n");

// -- 5. Blockquotes ------------------------------------------------------------
Section("Blockquotes", "> Dorothy followed her through many beautiful rooms.\n>\n> The Witch bade her clean the pots and kettles.\n");

// -- 6. Lists -----------------------------------------------------------------
Section("Unordered & Ordered Lists", "- Item one\n- Item two\n  - Nested alpha\n  - Nested beta\n- Item three\n\n1. First\n2. Second\n3. Third\n");

// -- 7. Task lists ------------------------------------------------------------
Section("Task lists (GFM)", "- [x] Buy milk\n- [x] Fix bug #42\n- [ ] Ship it\n- [ ] Write docs\n");

// -- 8. Tables ----------------------------------------------------------------
Section("GFM Tables", "| Name       | Language | Stars |\n|------------|:--------:|------:|\n| marked     | JS       | 30k   |\n| marked.net | C#       | inf   |\n| pandoc     | Haskell  | 20k   |\n");

// -- 9. Strikethrough ---------------------------------------------------------
Section("Strikethrough (GFM)", "The price was ~~$100~~ now **$75**.\n\n~~This entire sentence is struck through.~~\n");

// -- 10. Autolinks ------------------------------------------------------------
Section("Autolinks", "Visit <https://marked.js.org> for the JS version.\n\nContact us at <support@example.com>.\n\nGFM bare URL: https://github.com/markedjs/marked\n");

// -- 11. Horizontal rule -------------------------------------------------------
Section("Horizontal Rule", "---\n\n***\n\n___\n");

// -- 12. Smartypants typography ------------------------------------------------
Section("Smartypants typography", "She said... \"hello\" -- it's a great day --- the best ever.\n",
    new MarkedOptions { Smartypants = true });

// -- 13. ParseInline helper ----------------------------------------------------
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine($"\n{Separator}");
Console.WriteLine("  ParseInline � no block wrapper");
Console.WriteLine(Separator);
Console.ResetColor();
var inlineResult = MarkedParser.ParseInline("**Bold** and *italic* with `code`");
Console.WriteLine(inlineResult);

// -- 14. Lexer / token dump ----------------------------------------------------
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine($"\n{Separator}");
Console.WriteLine("  Token dump (AST view)");
Console.WriteLine(Separator);
Console.ResetColor();

var tokens = MarkedParser.Lex("# Title\nParagraph with **bold**.\n\n- a\n- b\n");
foreach (var tok in tokens)
{
    var detail = tok.Type switch
    {
        TokenType.Heading   => $" depth={tok.Depth} text=\"{tok.Text}\"",
        TokenType.Paragraph => $" text=\"{tok.Text}\"",
        TokenType.Code      => $" lang={tok.Lang ?? "(none)"} text=\"{tok.Text?.Replace("\n", "?")}\"",
        TokenType.ListStart => $" ordered={tok.Ordered} start={tok.Start}",
        TokenType.Text      => $" \"{tok.Text}\"",
        _ => ""
    };
    Console.WriteLine($"  [{tok.Type}]{detail}");
}

Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine($"\n{Separator}");
Console.WriteLine("  Done � Marked.Net demo complete");
Console.WriteLine(Separator);
Console.ResetColor();
