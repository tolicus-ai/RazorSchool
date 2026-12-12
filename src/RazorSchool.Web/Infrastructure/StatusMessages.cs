using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace RazorSchool.Web.Infrastructure;

public enum StatusKind
{
    Success,
    Info,
    Warning,
    Danger,
}

/// <summary>
/// One-time messages that survive a redirect ("Your message was sent").
/// TempData is stored in a cookie and deleted as soon as it has been read:
/// exactly what the Post/Redirect/Get pattern needs.
/// The layout shows the message through Pages/Shared/_StatusMessage.cshtml.
/// </summary>
public static class StatusMessages
{
    private const string MessageKey = "StatusMessage";
    private const string KindKey = "StatusKind";

    public static void SetStatus(this ITempDataDictionary tempData, string message, StatusKind kind = StatusKind.Success)
    {
        tempData[MessageKey] = message;
        tempData[KindKey] = kind.ToString();
    }

    public static (string Message, StatusKind Kind)? TakeStatus(this ITempDataDictionary tempData)
    {
        if (tempData[MessageKey] is not string message)
        {
            return null;
        }

        var kind = Enum.TryParse<StatusKind>(tempData[KindKey] as string, out var parsed) ? parsed : StatusKind.Info;
        return (message, kind);
    }
}
