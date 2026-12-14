using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;

namespace SluggersLeague.Accounts;

/// <summary>
/// <c>dotnet run -- add-editor &lt;email&gt; [--admin] [--name "Name"]</c>
///
/// Lets someone edit the site. If the email already has a platform account (e.g. from the
/// workout app) it's reused, password and all. Otherwise a new common.users row is made and
/// the command asks for a password (typed hidden at the prompt, or one line on stdin when
/// input is piped). There is deliberately no sign-up page.
/// </summary>
public static class AddEditorCommand
{
    public static async Task<int> RunAsync(IServiceProvider services, string[] args)
    {
        var email = args.FirstOrDefault(a => !a.StartsWith("--"));
        if (email is null || !email.Contains('@'))
        {
            Console.Error.WriteLine("Usage: dotnet run -- add-editor <email> [--admin] [--name \"Name\"]");
            return 2;
        }
        var role = args.Contains("--admin") ? EditorRole.Admin : EditorRole.Editor;
        var nameAt = Array.IndexOf(args, "--name");
        var name = nameAt >= 0 && nameAt + 1 < args.Length ? args[nameAt + 1] : null;

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SluggersDbContext>();
        var accounts = scope.ServiceProvider.GetRequiredService<EditorAccounts>();

        var user = await accounts.FindUserAsync(email);
        string userId;
        if (user is not null)
        {
            userId = user.Id;
            Console.WriteLine($"Found the existing account for {user.Email} ({user.Name}); its password stays the same.");
        }
        else
        {
            name ??= email.Split('@')[0];
            Console.WriteLine($"No account for {email} yet. Creating one named \"{name}\".");
            var password = ReadPassword("Password (8+ characters): ");
            if (password.Length < 8)
            {
                Console.Error.WriteLine("The password must be at least 8 characters. Nothing was changed.");
                return 1;
            }
            if (!Console.IsInputRedirected && ReadPassword("Same password again: ") != password)
            {
                Console.Error.WriteLine("The passwords didn't match. Nothing was changed.");
                return 1;
            }
            userId = await accounts.CreateUserAsync(name, email, password);
        }

        var editor = await db.Editors.FirstOrDefaultAsync(e => e.UserId == userId);
        if (editor is null) db.Editors.Add(new Editor { UserId = userId, Role = role });
        else editor.Role = role;
        await db.SaveChangesAsync();
        Console.WriteLine($"{email} can now sign in and edit, as {role}.");
        return 0;
    }

    /// <summary>Reads a password without echoing it; reads a plain line when input is piped.</summary>
    private static string ReadPassword(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected) return Console.ReadLine() ?? "";

        var chars = new List<char>();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace) { if (chars.Count > 0) chars.RemoveAt(chars.Count - 1); }
            else if (!char.IsControl(key.KeyChar)) chars.Add(key.KeyChar);
        }
        Console.WriteLine();
        return new string(chars.ToArray());
    }
}
