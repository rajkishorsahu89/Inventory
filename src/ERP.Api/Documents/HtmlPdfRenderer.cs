using HtmlAgilityPack;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

/// <summary>
/// Renders HTML produced by the rich-text editor into a QuestPDF ColumnDescriptor.
/// Handles: p, div, br, b/strong, i/em, u, h2/h3/h4, ul/ol/li.
/// </summary>
public static class HtmlPdfRenderer
{
    private const string Dark   = "#111827";
    private const string Muted  = "#374151";
    private const float  Body   = 9.5f;

    public static void Render(ColumnDescriptor col, string html, string surface, string border)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml($"<body>{html}</body>");
        // Strip script/style/iframe/table/img — these can't be rendered by QuestPDF
        // and deeply nested tables cause infinite layout recursion.
        foreach (var tag in new[] { "script", "style", "iframe", "table", "img", "video", "audio" })
        {
            var nodes = doc.DocumentNode.SelectNodes($"//{tag}");
            if (nodes is null) continue;
            foreach (var n in nodes.ToList())
                n.Remove();
        }
        RenderNode(col, doc.DocumentNode.SelectSingleNode("//body"), surface, border);
    }

    private static void RenderNode(ColumnDescriptor col, HtmlNode parent, string surface, string border)
    {
        int olCounter = 1;

        foreach (var node in parent.ChildNodes)
        {
            switch (node.Name.ToLowerInvariant())
            {
                case "h2":
                    RenderParagraph(col, node, 13f, true);
                    break;
                case "h3":
                    RenderParagraph(col, node, 11f, true);
                    break;
                case "h4":
                    RenderParagraph(col, node, 10f, true);
                    break;
                case "p":
                case "div":
                    var text = ExtractText(node).Trim();
                    if (string.IsNullOrEmpty(text))
                        col.Item().Height(5); // blank-line spacer
                    else
                        RenderInlineNode(col, node);
                    break;
                case "br":
                    col.Item().Height(4);
                    break;
                case "ul":
                    foreach (var li in node.SelectNodes(".//li") ?? Enumerable.Empty<HtmlNode>())
                        RenderListItem(col, li, "•");
                    break;
                case "ol":
                    foreach (var li in node.SelectNodes(".//li") ?? Enumerable.Empty<HtmlNode>())
                        RenderListItem(col, li, $"{olCounter++}.");
                    break;
                case "#text":
                    var t = HtmlEntity.DeEntitize(node.InnerText);
                    if (!string.IsNullOrWhiteSpace(t))
                        col.Item().Text(t).FontSize(Body).FontColor(Muted).LineHeight(1.5f);
                    break;
                default:
                    // Any other block-level wrapper — recurse
                    if (node.NodeType == HtmlNodeType.Element)
                        RenderNode(col, node, surface, border);
                    break;
            }
        }
    }

    private static void RenderParagraph(ColumnDescriptor col, HtmlNode node, float size, bool bold)
    {
        var text = HtmlEntity.DeEntitize(ExtractText(node)).Trim();
        if (string.IsNullOrEmpty(text)) return;
        var style = col.Item().PaddingTop(4).Text(text).FontSize(size).FontColor(Dark).LineHeight(1.4f);
        if (bold) style.Bold();
    }

    private static void RenderListItem(ColumnDescriptor col, HtmlNode li, string bullet)
    {
        var text = HtmlEntity.DeEntitize(ExtractText(li)).Trim();
        if (string.IsNullOrEmpty(text)) return;
        col.Item().Row(r =>
        {
            r.ConstantItem(16).PaddingTop(1)
                .Text(bullet).FontSize(Body).FontColor(Muted);
            r.RelativeItem()
                .Text(t => BuildInlineSpans(t, li, Body));
        });
    }

    private static void RenderInlineNode(ColumnDescriptor col, HtmlNode node)
    {
        var hasContent = !string.IsNullOrWhiteSpace(ExtractText(node));
        if (!hasContent) return;
        col.Item().Text(t => BuildInlineSpans(t, node, Body));
    }

    private static void BuildInlineSpans(TextDescriptor t, HtmlNode node, float baseSize)
    {
        t.DefaultTextStyle(x => x.FontSize(baseSize).FontColor(Muted).LineHeight(1.5f));
        WalkInline(t, node);
    }

    private static void WalkInline(TextDescriptor t, HtmlNode node,
        bool bold = false, bool italic = false, bool underline = false,
        string? color = null, string? bgColor = null)
    {
        foreach (var child in node.ChildNodes)
        {
            switch (child.Name.ToLowerInvariant())
            {
                case "b":
                case "strong":
                    WalkInline(t, child, true, italic, underline, color, bgColor);
                    break;
                case "i":
                case "em":
                    WalkInline(t, child, bold, true, underline, color, bgColor);
                    break;
                case "u":
                    WalkInline(t, child, bold, italic, true, color, bgColor);
                    break;
                case "font":
                {
                    // Chrome's execCommand('foreColor') emits <font color="...">
                    var fontColor = child.GetAttributeValue("color", null) ?? color;
                    WalkInline(t, child, bold, italic, underline, fontColor, bgColor);
                    break;
                }
                case "span":
                {
                    var style = child.GetAttributeValue("style", "");
                    // Use word-boundary-safe extraction so "color" doesn't match inside "background-color"
                    var spanColor  = ExtractColorValue(style) ?? color;
                    var spanBg     = ExtractStyleValue(style, "background-color") ?? bgColor;
                    var isBold     = bold      || style.Contains("font-weight:bold")        || style.Contains("font-weight: bold");
                    var isItalic   = italic    || style.Contains("font-style:italic")       || style.Contains("font-style: italic");
                    var isUnderline = underline || style.Contains("text-decoration:underline") || style.Contains("text-decoration: underline");
                    WalkInline(t, child, isBold, isItalic, isUnderline, spanColor, spanBg);
                    break;
                }
                case "br":
                    t.Line(" ");
                    break;
                case "#text":
                    var text = HtmlEntity.DeEntitize(child.InnerText);
                    if (string.IsNullOrEmpty(text)) break;
                    var span = t.Span(text);
                    if (bold)       span.Bold();
                    if (italic)     span.Italic();
                    if (underline)  span.Underline();
                    if (!string.IsNullOrEmpty(color) && color != "transparent")
                        span.FontColor(NormalizeColor(color));
                    break;
                default:
                    WalkInline(t, child, bold, italic, underline, color, bgColor);
                    break;
            }
        }
    }

    // Extracts the value of a CSS property, e.g. "background-color" → "#fff"
    private static string? ExtractStyleValue(string style, string property)
    {
        var key = property + ":";
        var idx = style.IndexOf(key, StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return null;
        var start = idx + key.Length;
        while (start < style.Length && style[start] == ' ') start++;
        var end = style.IndexOf(';', start);
        var value = end < 0 ? style[start..].Trim() : style[start..end].Trim();
        return string.IsNullOrEmpty(value) ? null : value;
    }

    // Extracts "color: ..." but NOT "background-color: ..."
    private static string? ExtractColorValue(string style)
    {
        var m = System.Text.RegularExpressions.Regex.Match(style,
            @"(?<![a-z-])color\s*:\s*([^;]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!m.Success) return null;
        var value = m.Groups[1].Value.Trim();
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private static string NormalizeColor(string color)
    {
        // Pass hex colours through; convert rgb(r,g,b) to hex
        if (color.StartsWith('#')) return color;
        var m = System.Text.RegularExpressions.Regex.Match(color,
            @"rgb\(\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*\)");
        if (m.Success)
        {
            int r = int.Parse(m.Groups[1].Value);
            int g = int.Parse(m.Groups[2].Value);
            int b = int.Parse(m.Groups[3].Value);
            return $"#{r:X2}{g:X2}{b:X2}";
        }
        return color;
    }

    private static string ExtractText(HtmlNode node)
        => System.Text.RegularExpressions.Regex.Replace(node.InnerText, @"\s+", " ");
}
