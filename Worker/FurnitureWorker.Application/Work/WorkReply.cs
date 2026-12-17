namespace FurnitureWorker.Application.Work;

/// <summary>
/// What a Work API call answers: a text or a list, always with HTTP 200 like the legacy API (the callers read the body,
/// not the status). The host writes it as JSON, so a text arrives as a JSON string.
/// </summary>
public sealed record WorkReply(object Body)
{
    public static WorkReply Text(string text) => new(text);
}
