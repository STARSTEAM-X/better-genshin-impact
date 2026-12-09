using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterGenshinImpact.Service.I18n;

namespace BetterGenshinImpact.Service.Notification.Model.Enum;

public class NotificationEvent(string code, string msg)
{
    private static readonly Lazy<IReadOnlyList<NotificationEvent>> AllEvents = new(() =>
        typeof(NotificationEvent)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(field => field.FieldType == typeof(NotificationEvent))
            .OrderBy(field => field.MetadataToken)
            .Select(field => field.GetValue(null))
            .OfType<NotificationEvent>()
            .GroupBy(notificationEvent => notificationEvent.Code, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToArray());

    public static readonly NotificationEvent Test = new("notify.test", I18nService.Instance.Translate("测试通知"));
    public static readonly NotificationEvent DomainReward = new("domain.reward", I18nService.Instance.Translate("自动秘境奖励"));
    public static readonly NotificationEvent DomainStart = new("domain.start", I18nService.Instance.Translate("自动秘境启动"));
    public static readonly NotificationEvent DomainEnd = new("domain.end", I18nService.Instance.Translate("自动秘境结束"));
    public static readonly NotificationEvent DomainRetry = new("domain.retry", I18nService.Instance.Translate("自动秘境重试"));
    public static readonly NotificationEvent LeyLineStart = new("leyline.start", I18nService.Instance.Translate("自动地脉花启动"));
    public static readonly NotificationEvent LeyLineEnd = new("leyline.end", I18nService.Instance.Translate("自动地脉花结束"));
    public static readonly NotificationEvent LeyLineInfo = new("leyline.info", I18nService.Instance.Translate("自动地脉花详情"));
    public static readonly NotificationEvent TaskCancel = new("task.cancel", I18nService.Instance.Translate("任务启动"));
    public static readonly NotificationEvent TaskError = new("task.error", I18nService.Instance.Translate("任务错误"));
    public static readonly NotificationEvent GroupStart = new("group.start", I18nService.Instance.Translate("配置组启动"));
    public static readonly NotificationEvent GroupEnd = new("group.end", I18nService.Instance.Translate("配置组结束"));
    public static readonly NotificationEvent DragonStart = new("dragon.start", I18nService.Instance.Translate("一条龙启动"));
    public static readonly NotificationEvent DragonEnd = new("dragon.end", I18nService.Instance.Translate("一条龙结束"));
    public static readonly NotificationEvent TcgStart = new("tcg.start", I18nService.Instance.Translate("七圣召唤启动"));
    public static readonly NotificationEvent TcgEnd = new("tcg.end", I18nService.Instance.Translate("七圣召唤结束"));
    public static readonly NotificationEvent AlbumStart = new("album.start", I18nService.Instance.Translate("自动音游专辑启动"));
    public static readonly NotificationEvent AlbumEnd = new("album.end", I18nService.Instance.Translate("自动音游专辑结束"));
    public static readonly NotificationEvent AlbumError = new("album.error", I18nService.Instance.Translate("自动音游专辑错误"));
    public static readonly NotificationEvent DailyReward = new("daily.reward", I18nService.Instance.Translate("检查每日奖励领取状态"));
    public static readonly NotificationEvent JsCustom = new("js.custom", I18nService.Instance.Translate("JS自定义事件"));
    public static readonly NotificationEvent JsError = new("js.error", I18nService.Instance.Translate("JS运行时错误"));
    public static readonly NotificationEvent AutoEatStart = new("autoeat.start", I18nService.Instance.Translate("自动吃药启动"));
    public static readonly NotificationEvent AutoEatEnd = new("autoeat.end", I18nService.Instance.Translate("自动吃药结束"));
    public static readonly NotificationEvent AutoEatInfo = new("autoeat.info", I18nService.Instance.Translate("自动吃药信息"));

    public static IReadOnlyList<NotificationEvent> GetAll()
    {
        return AllEvents.Value;
    }

    public string Code { get; private set; } = code;
    public string Msg { get; private set; } = msg;
}
