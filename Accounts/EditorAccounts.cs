using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;

namespace SluggersLeague.Accounts;

/// <summary>A signed-in editor: who they are in common.users and what they may do here.</summary>
public sealed record EditorAccount(string UserId, string Name, string Email, EditorRole Role);

/// <summary>A row of the platform's shared common.users table (only the columns we need).</summary>
public sealed record PlatformUser(string Id, string Name, string Email, string PasswordHash);

/// <summary>
/// Sign-in checks. Passwords live in the platform's shared <c>common.users</c> table (the
/// same account as the workout app), hashed with bcrypt. Being in that table isn't enough
/// to edit here: the user's id must also be in this site's <c>editors</c> table.
/// <c>common</c> is another database on the same server, so it's read with plain SQL
/// through the same connection rather than mapped as an EF entity.
/// </summary>
public class EditorAccounts(SluggersDbContext db)
{
    // Checked when the email is unknown, so a wrong email takes as long as a wrong password
    // and the response time doesn't reveal which emails have accounts.
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("not-a-real-password", 12);

    /// <summary>The editor for this email and password, or null if either is wrong or they aren't an editor.</summary>
    public async Task<EditorAccount?> SignInAsync(string email, string password, CancellationToken ct = default)
    {
        var user = await FindUserAsync(email, ct);
        var ok = BCrypt.Net.BCrypt.Verify(password, user?.PasswordHash ?? DummyHash);
        if (!ok || user is null) return null;

        var editor = await db.Editors.AsNoTracking().FirstOrDefaultAsync(e => e.UserId == user.Id, ct);
        return editor is null ? null : new EditorAccount(user.Id, user.Name, user.Email, editor.Role);
    }

    public async Task<PlatformUser?> FindUserAsync(string email, CancellationToken ct = default)
    {
        await using var command = await CommandAsync(
            "SELECT id, name, email, password_hash FROM common.users WHERE email = @email LIMIT 1", ct);
        Add(command, "@email", email.Trim());
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? new PlatformUser(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3))
            : null;
    }

    /// <summary>Adds a common.users row (bcrypt cost 12, like the workout app) and returns its new id.</summary>
    public async Task<string> CreateUserAsync(string name, string email, string password, CancellationToken ct = default)
    {
        var id = Guid.NewGuid().ToString();
        await using var command = await CommandAsync(
            "INSERT INTO common.users (id, name, email, password_hash) VALUES (@id, @name, @email, @hash)", ct);
        Add(command, "@id", id);
        Add(command, "@name", name.Trim());
        Add(command, "@email", email.Trim());
        Add(command, "@hash", BCrypt.Net.BCrypt.HashPassword(password, 12));
        await command.ExecuteNonQueryAsync(ct);
        return id;
    }

    /// <summary>Names for the given user ids (for "entered by" notes). Unknown ids are left out.</summary>
    public async Task<Dictionary<string, string>> NamesAsync(IEnumerable<string> ids, CancellationToken ct = default)
    {
        var list = ids.Distinct().ToList();
        var names = new Dictionary<string, string>();
        if (list.Count == 0) return names;

        var parameters = list.Select((_, i) => $"@id{i}").ToList();
        await using var command = await CommandAsync(
            $"SELECT id, name FROM common.users WHERE id IN ({string.Join(", ", parameters)})", ct);
        for (var i = 0; i < list.Count; i++) Add(command, parameters[i], list[i]);
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) names[reader.GetString(0)] = reader.GetString(1);
        return names;
    }

    private async Task<DbCommand> CommandAsync(string sql, CancellationToken ct)
    {
        var connection = db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open) await connection.OpenAsync(ct);
        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
        return command;
    }

    private static void Add(DbCommand command, string name, object value)
    {
        var p = command.CreateParameter();
        p.ParameterName = name;
        p.Value = value;
        command.Parameters.Add(p);
    }
}
