using System.Collections.Generic;
using System.IO;
using System.Linq;
using BetterGenshinImpact.Helpers;
using BetterGenshinImpact.Service.I18n;
using Serilog.Events;
using Serilog.Parsing;

namespace BetterGenshinImpact.UnitTest.HelperTests;

/// <summary>验证悬浮日志按消息模板翻译：译文模板沿用原占位符，未翻译或简体中文时保持原事件。</summary>
[Collection("I18nServiceGlobalState")]
public sealed class BoundedRichTextBoxSinkLocalizeTests
{
    /// <summary>测试用插件来源标识。</summary>
    private const string SourceId = "unit-test-log-i18n";

    /// <summary>测试用语言代码，避免与内置语言冲突。</summary>
    private const string LanguageCode = "xx-log-test";

    /// <summary>有译文时替换模板文本，属性值、级别和时间保持不变。</summary>
    [Fact]
    public void Localize_TranslatedTemplate_KeepsPropertiesAndRendersEnglish()
    {
        const string template = "游戏大小{Width}x{Height}";
        WithLanguage(new Dictionary<string, string> { [template] = "Game size {Width}x{Height}" }, () =>
        {
            var original = CreateEvent(template, ("Width", 1920), ("Height", 1080));

            var localized = BoundedRichTextBoxSink.Localize(original);

            Assert.Equal("Game size {Width}x{Height}", localized.MessageTemplate.Text);
            Assert.Equal("Game size 1920x1080", localized.RenderMessage());
            Assert.Equal(original.Level, localized.Level);
            Assert.Equal(original.Timestamp, localized.Timestamp);
        });
    }

    /// <summary>没有译文时返回同一个事件实例，不产生额外分配。</summary>
    [Fact]
    public void Localize_NoTranslation_ReturnsSameEvent()
    {
        WithLanguage(new Dictionary<string, string>(), () =>
        {
            var original = CreateEvent("未登记的日志{Value}", ("Value", 1));

            Assert.Same(original, BoundedRichTextBoxSink.Localize(original));
        });
    }

    /// <summary>临时登记并切换到测试语言，结束后恢复简体中文，避免影响其他测试。</summary>
    private static void WithLanguage(IReadOnlyDictionary<string, string> translations, Action action)
    {
        var i18n = I18nService.Instance;
        i18n.AddPluginLanguages(SourceId, [new UiLanguagePack(LanguageCode, "Log Test", translations)]);
        i18n.ChangeLanguage(LanguageCode);
        try
        {
            action();
        }
        finally
        {
            i18n.ChangeLanguage(I18nService.DefaultLanguage);
            i18n.RemovePluginLanguages(SourceId);
        }
    }

    /// <summary>按 Serilog 解析规则构造日志事件。</summary>
    private static LogEvent CreateEvent(string template, params (string Name, object Value)[] properties)
    {
        return new LogEvent(DateTimeOffset.Now, LogEventLevel.Information, null,
            new MessageTemplateParser().Parse(template),
            properties.Select(p => new LogEventProperty(p.Name, new ScalarValue(p.Value))));
    }
}
