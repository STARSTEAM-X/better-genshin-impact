using System.Collections.Generic;
using System.Linq;
using BetterGenshinImpact.Service.I18n;

namespace BetterGenshinImpact.Pulonia.Models;

/// <summary>旧数据导入的独立预览，确认前不写入新存储。</summary>
public sealed class PuloniaTaskImportResult
{
    /// <summary>待导入的计划，所有 ID 均重新分配。</summary>
    public List<PuloniaTaskPlan> Plans { get; } = [];
    /// <summary>无法完全表示或需用户核对的差异，带源文件和节点位置。</summary>
    public List<string> Differences { get; } = [];
    /// <summary>读取过的源文件与内容指纹，不覆盖或删除原文件。</summary>
    public List<string> Sources { get; } = [];
    /// <summary>可复制、可保存的中文导入报告。</summary>
    public string Report => string.Format(I18nService.Instance.Translate("导入预览：{0} 个计划\n\n"), Plans.Count)
        + string.Join("\n", Plans.Select(p => string.Format(I18nService.Instance.Translate("计划：{0}（{1} 个顶层步骤）"), p.Name, p.RootTask.Children.Count)))
        + "\n\n兼容差异：\n" + (Differences.Count == 0 ? "无已知参数转换差异。" : string.Join("\n", Differences.Select(d => "• " + d)))
        + I18nService.Instance.Translate("\n\n来源（原文件保留）：\n") + string.Join("\n", Sources)
        + I18nService.Instance.Translate("\n\n旧执行记录、CD、排队请求和断点不会导入。缺失资源及无法映射的节点保留为禁用步骤，需修改后再启用。");
}
