using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace BetterGenshinImpact.I18nSync;

internal sealed record I18nScanResult(IReadOnlyList<string> Keys, int XamlFileCount, int CodeFileCount);

internal static partial class I18nScanner
{
    [GeneratedRegex(@"\{i18n:T\s+(?<key>[^{}]+?)\}", RegexOptions.CultureInvariant)]
    private static partial Regex I18nKeyRegex();

    [GeneratedRegex(@"I18nService\.Instance\.Translate\(\s*""(?<key>[^""]+)""\s*\)", RegexOptions.CultureInvariant)]
    private static partial Regex CodeTranslationKeyRegex();

    [GeneratedRegex(@"new\s+(?:HotKeySettingModel|StatusItem)\(\s*""(?<key>[^""]+)""", RegexOptions.CultureInvariant)]
    private static partial Regex CodeModelKeyRegex();

    // 悬浮日志在显示时按消息模板翻译（BoundedRichTextBoxSink），只收录会显示的 Information 及以上级别。
    // 只收整段字面量：插值字符串和拼接字符串无法作为 Key。
    [GeneratedRegex(@"\.Log(?:Information|Warning|Error|Critical)\(\s*(?:[\w.]+\s*,\s*)?(?<![$@])""(?<key>(?:[^""\\\r\n]|\\.)+)""(?=\s*[,)])", RegexOptions.CultureInvariant)]
    private static partial Regex LogTemplateKeyRegex();

    // ThemedMessageBox 在 Show 中翻译消息和标题：第一个或第二个参数为整段字面量时收录。
    [GeneratedRegex(@"ThemedMessageBox\.\w+\(\s*(?:(?<![$@])""(?<key>(?:[^""\\\r\n]|\\.)+)""(?=\s*[,)])|[^;""]*?,\s*(?<![$@])""(?<key>(?:[^""\\\r\n]|\\.)+)""(?=\s*[,)]))", RegexOptions.CultureInvariant)]
    private static partial Regex MessageBoxKeyRegex();

    // ThemedMessageBox 各方法的默认标题，例如 string title = "错误"。
    [GeneratedRegex(@"\bstring\s+title\s*=\s*""(?<key>[^""\\\r\n]+)""", RegexOptions.CultureInvariant)]
    private static partial Regex DefaultTitleKeyRegex();

    [GeneratedRegex(@"\p{IsCJKUnifiedIdeographs}", RegexOptions.CultureInvariant)]
    private static partial Regex ChineseRegex();

    public static I18nScanResult Scan(string projectDirectory)
    {
        var keys = new List<string>();
        var knownKeys = new HashSet<string>(StringComparer.Ordinal);
        var xamlFileCount = 0;
        var codeFileCount = 0;

        foreach (var filePath in Directory
                     .EnumerateFiles(projectDirectory, "*.xaml", SearchOption.AllDirectories)
                     .Where(path => !IsBuildOutput(projectDirectory, path))
                     .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            xamlFileCount++;
            XDocument document;
            try
            {
                document = XDocument.Load(filePath, LoadOptions.PreserveWhitespace | LoadOptions.SetLineInfo);
            }
            catch (Exception exception)
            {
                throw new InvalidDataException($"解析 XAML 失败：{filePath}", exception);
            }

            foreach (var attribute in document.Descendants().Attributes())
            {
                AddMatches(I18nKeyRegex().Matches(attribute.Value), keys, knownKeys, unquoteMarkupArgument: true);
            }
        }

        foreach (var filePath in Directory
                     .EnumerateFiles(projectDirectory, "*.cs", SearchOption.AllDirectories)
                     .Where(path => !IsBuildOutput(projectDirectory, path))
                     .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            codeFileCount++;
            var source = RemoveComments(File.ReadAllText(filePath));
            AddMatches(CodeTranslationKeyRegex().Matches(source), keys, knownKeys, normalizeCSharpEscapes: true);
            AddMatches(CodeModelKeyRegex().Matches(source), keys, knownKeys, normalizeCSharpEscapes: true);
            AddMatches(LogTemplateKeyRegex().Matches(source), keys, knownKeys, normalizeCSharpEscapes: true, chineseOnly: true);
            AddMatches(MessageBoxKeyRegex().Matches(source), keys, knownKeys, normalizeCSharpEscapes: true, chineseOnly: true);
            AddMatches(DefaultTitleKeyRegex().Matches(source), keys, knownKeys, chineseOnly: true);
        }

        return new I18nScanResult(keys, xamlFileCount, codeFileCount);
    }

    private static void AddMatches(
        MatchCollection matches,
        ICollection<string> keys,
        ISet<string> knownKeys,
        bool normalizeCSharpEscapes = false,
        bool chineseOnly = false,
        bool unquoteMarkupArgument = false)
    {
        foreach (Match match in matches)
        {
            var key = match.Groups["key"].Value.Trim();
            if (normalizeCSharpEscapes)
            {
                key = NormalizeCSharpEscapes(key);
            }

            if (unquoteMarkupArgument)
            {
                key = UnquoteMarkupArgument(key);
            }

            if (chineseOnly && !ChineseRegex().IsMatch(key))
            {
                continue;
            }

            if (key.Length > 0 && knownKeys.Add(key))
            {
                keys.Add(key);
            }
        }
    }

    /// <summary>
    /// 与 WPF 标记扩展解析一致：'...' 包裹的参数去掉引号，并把 \x 还原为 x。
    /// 含英文逗号、等号或花括号的原文必须用引号包裹，否则运行时 Key 与扫描结果不一致。
    /// </summary>
    internal static string UnquoteMarkupArgument(string key)
    {
        if (key.Length < 2 || key[0] != '\'' || key[^1] != '\'')
        {
            return key;
        }

        return Regex.Replace(key[1..^1], @"\\(.)", "$1", RegexOptions.CultureInvariant);
    }

    private static string NormalizeCSharpEscapes(string key)
    {
        key = Regex.Replace(
            key,
            @"\\u(?<code>[0-9a-fA-F]{4})",
            unicodeMatch => ((char)Convert.ToInt32(unicodeMatch.Groups["code"].Value, 16)).ToString(),
            RegexOptions.CultureInvariant);

        return key
            .Replace("\\n", "\n", StringComparison.Ordinal)
            .Replace("\\r", "\r", StringComparison.Ordinal)
            .Replace("\\t", "\t", StringComparison.Ordinal)
            .Replace("\\\"", "\"", StringComparison.Ordinal)
            .Replace("\\\\", "\\", StringComparison.Ordinal);
    }

    private static string RemoveComments(string source)
    {
        return Regex.Replace(
            source,
            @"//.*?$|/\*.*?\*/",
            string.Empty,
            RegexOptions.Multiline | RegexOptions.Singleline | RegexOptions.CultureInvariant);
    }

    private static bool IsBuildOutput(string projectDirectory, string filePath)
    {
        var relativePath = Path.GetRelativePath(projectDirectory, filePath);
        return relativePath
            .Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries)
            .Any(segment => segment.Equals("bin", StringComparison.OrdinalIgnoreCase)
                            || segment.Equals("obj", StringComparison.OrdinalIgnoreCase));
    }
}
