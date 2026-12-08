using System;
using System.Globalization;
using System.Windows.Data;
using BetterGenshinImpact.Service.I18n;

namespace BetterGenshinImpact.View.Converters;

/// <summary>
/// 把绑定得到的简体中文文案按当前界面语言翻译，用于选项值、状态文字等运行时才确定的展示文本。
/// 只做单向展示；找不到翻译时原样返回。
/// </summary>
[ValueConversion(typeof(string), typeof(string))]
public sealed class I18nTextConverter : IValueConverter
{
    /// <summary>翻译字符串值，非字符串原样返回</summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is string text && text.Length > 0 ? I18nService.Instance.Translate(text) : value;
    }

    /// <summary>仅用于单向展示，不支持回写</summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
