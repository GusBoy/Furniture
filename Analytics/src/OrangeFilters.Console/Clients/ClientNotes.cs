using Npgsql;
using OrangeFilters.ConsoleApp.Accounts;

namespace OrangeFilters.ConsoleApp.Clients;

/// <summary>
/// Gus's notes and tags on a client (task 5.6). Each change and its line in analytics.audit_log are one statement, so there is never
/// one without the other. The log keeps the note's ID and the tag, not the note's text.
/// </summary>
public sealed class ClientNotes(ConsoleDataSource db, TimeProvider time)
{
    public const int MaxNote = 2000;

    public const int MaxTag = 40;

    public static readonly IReadOnlyList<string> SuggestedTags = ["VIP", "нужна помощь", "будущий заказчик услуг"];

    /// <summary>The note as it is kept (trimmed), or null if it is empty or longer than <see cref="MaxNote"/>.</summary>
    public static string? Note(string? text) => text?.Trim() is { Length: > 0 and <= MaxNote } t ? t : null;

    /// <summary>The tag as it is kept (trimmed, inner spaces collapsed), or null if it is empty or longer than <see cref="MaxTag"/>.</summary>
    public static string? Tag(string? tag) =>
        string.Join(' ', (tag ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) is { Length: > 0 and <= MaxTag } t
            ? t : null;

    /// <summary>Adds a note; false if the store is unknown or the note is not valid.</summary>
    public Task<bool> AddNoteAsync(int storeId, string actor, string? text, CancellationToken ct) =>
        Note(text) is not { } note ? Task.FromResult(false) : RunAsync("""
            WITH s AS (SELECT store_id FROM analytics.store WHERE store_id = @store),
                 n AS (INSERT INTO analytics.client_note (store_id, at, author, text) SELECT store_id, @at, @actor, @value FROM s RETURNING id, store_id)
            INSERT INTO analytics.audit_log (actor, action, store_id, details)
            SELECT @actor, 'client_note_added', n.store_id, jsonb_build_object('note', n.id) FROM n
            """, storeId, actor, note, ct);

    /// <summary>Adds a tag (a tag the client has already is left as it is); false if the store is unknown or the tag is not valid.</summary>
    public Task<bool> AddTagAsync(int storeId, string actor, string? tag, CancellationToken ct) =>
        Tag(tag) is not { } value ? Task.FromResult(false) : RunAsync("""
            WITH s AS (SELECT store_id FROM analytics.store WHERE store_id = @store),
                 t AS (INSERT INTO analytics.client_tag (store_id, tag, at, author) SELECT store_id, @value, @at, @actor FROM s
                       ON CONFLICT (store_id, tag) DO NOTHING RETURNING store_id, tag)
            INSERT INTO analytics.audit_log (actor, action, store_id, details)
            SELECT @actor, 'client_tag_added', t.store_id, jsonb_build_object('tag', t.tag) FROM t
            """, storeId, actor, value, ct);

    /// <summary>Removes a tag; false if the client did not have it.</summary>
    public Task<bool> RemoveTagAsync(int storeId, string actor, string? tag, CancellationToken ct) =>
        Tag(tag) is not { } value ? Task.FromResult(false) : RunAsync("""
            WITH t AS (DELETE FROM analytics.client_tag WHERE store_id = @store AND tag = @value RETURNING store_id, tag)
            INSERT INTO analytics.audit_log (actor, action, store_id, details)
            SELECT @actor, 'client_tag_removed', t.store_id, jsonb_build_object('tag', t.tag) FROM t
            """, storeId, actor, value, ct);

    private async Task<bool> RunAsync(string sql, int storeId, string actor, string value, CancellationToken ct)
    {
        await using var cmd = db.Source.CreateCommand(sql);
        cmd.Parameters.AddWithValue("store", storeId);
        cmd.Parameters.AddWithValue("actor", actor);
        cmd.Parameters.AddWithValue("value", value);
        cmd.Parameters.AddWithValue("at", time.GetUtcNow());
        return await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false) > 0;
    }
}
