namespace OrangeFilters.ConsoleApp.Accounts;

/// <summary>
/// <c>OrangeFilters.Console create-admin &lt;name&gt;</c>, run on the server: asks for a password twice (not echoed), prints the key for
/// the authenticator app, asks for the first code, and prints the recovery codes once. The password is never a command-line argument,
/// so it stays out of the shell history and the process list.
/// </summary>
internal sealed class AdminCommand(AdminAccounts accounts, TextReader input, TextWriter output, Func<string, string> readSecret)
{
    public async Task<int> RunAsync(string[] args)
    {
        if (args.Length != 1 || string.IsNullOrWhiteSpace(args[0]))
        {
            await output.WriteLineAsync("Использование: create-admin <имя>").ConfigureAwait(false);
            return 2;
        }
        var name = args[0].Trim();
        var password = readSecret("Пароль (не меньше 12 знаков): ");
        if (!string.Equals(password, readSecret("Ещё раз: "), StringComparison.Ordinal))
        {
            await output.WriteLineAsync("Пароли не совпали.").ConfigureAwait(false);
            return 1;
        }
        NewAdmin created;
        try
        {
            created = await accounts.CreateAsync(name, password).ConfigureAwait(false);
        }
        catch (AccountException e)
        {
            await output.WriteLineAsync(e.Message).ConfigureAwait(false);
            return 1;
        }
        await output.WriteLineAsync($"Добавьте в приложение-аутентификатор ключ {created.AuthenticatorKey}").ConfigureAwait(false);
        await output.WriteLineAsync($"или ссылку (для QR-кода): {created.AuthenticatorUri.AbsoluteUri}").ConfigureAwait(false);
        for (var attempt = 0; attempt < 3; attempt++)
        {
            await output.WriteAsync("Код из приложения: ").ConfigureAwait(false);
            var codes = await accounts.ConfirmTwoFactorAsync(name, (await input.ReadLineAsync().ConfigureAwait(false)) ?? "").ConfigureAwait(false);
            if (codes is null)
            {
                await output.WriteLineAsync("Код не подошёл.").ConfigureAwait(false);
                continue;
            }
            await output.WriteLineAsync("Готово. Коды восстановления, каждый работает один раз; сохраните их, больше они не покажутся:").ConfigureAwait(false);
            foreach (var code in codes) await output.WriteLineAsync("  " + code).ConfigureAwait(false);
            return 0;
        }
        await output.WriteLineAsync("Второй фактор не включён, войти этим пользователем нельзя. Удалите его и запустите команду снова.").ConfigureAwait(false);
        return 1;
    }

    /// <summary>Reads a line from the terminal without echoing it; from a pipe, reads a plain line.</summary>
    public static string ReadSecret(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
        var text = new System.Text.StringBuilder();
        for (var key = Console.ReadKey(intercept: true); key.Key != ConsoleKey.Enter; key = Console.ReadKey(intercept: true))
        {
            if (key.Key == ConsoleKey.Backspace) { if (text.Length > 0) text.Length--; }
            else if (!char.IsControl(key.KeyChar)) text.Append(key.KeyChar);
        }
        Console.WriteLine();
        return text.ToString();
    }
}
