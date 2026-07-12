using System.Net;
using Application.DTOs.Notifications;

namespace Infrastructure.Services.Notifications
{
    /// <summary>
    /// Renders a notification's content into a simple, self-contained HTML email. The per-type
    /// specifics (campaign name, event detail, deep link) live in the <see cref="NotificationContent"/>
    /// each caller builds — this is the shared shell that wraps them consistently.
    /// </summary>
    internal static class EmailTemplates
    {
        public static string Render(NotificationContent content, string baseUrl, bool isAdmin = false)
        {
            var title = WebUtility.HtmlEncode(content.Title);
            var message = WebUtility.HtmlEncode(content.Message).Replace("\n", "<br/>");
            var ctaLabel = isAdmin ? "Mở trang quản trị" : "Xem chi tiết";
            var cta = string.IsNullOrEmpty(content.Link)
                ? ""
                : $"""
                  <p style="margin:24px 0 8px">
                    <a href="{baseUrl}{content.Link}"
                       style="display:inline-block;background:#047857;color:#fff;text-decoration:none;
                              padding:10px 18px;border-radius:10px;font-weight:600">{ctaLabel}</a>
                  </p>
                  """;

            var footer = isAdmin
                ? "Bạn nhận được email này với vai trò quản trị viên trên Cairn. Đây là email tự động — hãy đăng nhập trang quản trị để xử lý."
                : "Bạn nhận được email này vì có tham gia một chiến dịch trên Cairn. Đây là email tự động.";

            return $"""
                <div style="font-family:ui-sans-serif,system-ui,sans-serif;max-width:560px;margin:0 auto;
                            color:#18181b;line-height:1.55">
                  <p style="font-size:13px;letter-spacing:.04em;text-transform:uppercase;color:#059669;
                            font-weight:600;margin:0 0 4px">Cairn</p>
                  <h2 style="margin:0 0 12px;font-size:20px">{title}</h2>
                  <p style="margin:0;color:#3f3f46">{message}</p>
                  {cta}
                  <hr style="border:none;border-top:1px solid #e4e4e7;margin:28px 0 12px"/>
                  <p style="font-size:12px;color:#a1a1aa;margin:0">
                    {footer}
                  </p>
                </div>
                """;
        }
    }
}
