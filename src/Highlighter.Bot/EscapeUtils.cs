using System.Text.RegularExpressions;

namespace Highlighter.Bot;

public static class EscapeUtils
{
    public static string Mentions(string text)
    {
        return Regex.Replace(input: text,
            pattern: "@(everyone|here|[!&]?[0-9]{17,20})",
            replacement: "@\u200b\\1");
    }
    public static string Markdown(string text)
    {
        return text
            .Replace("\\", "\\\\")
            .Replace("*", "\\*")
            .Replace("_", "\\_")
            .Replace("~", "\\~")
            .Replace("`", "\\`")
            .Replace("|", "\\|")
            .Replace(">", "\\>");
    }
}
