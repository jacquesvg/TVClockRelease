using System.Text.Json;
using TvClock.Models;

namespace TvClock.Services;

public sealed class TokenStore
{
    private const string AccountsKey = "linked_accounts";
    private const string ClientIdKey = "google_client_id";
    private const string ClientSecretKey = "google_client_secret";
    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task<(string? ClientId, string? ClientSecret)> GetClientAsync() =>
        (await SecureStorage.Default.GetAsync(ClientIdKey), await SecureStorage.Default.GetAsync(ClientSecretKey));

    public async Task SetClientAsync(string clientId, string clientSecret)
    {
        await SecureStorage.Default.SetAsync(ClientIdKey, clientId.Trim());
        await SecureStorage.Default.SetAsync(ClientSecretKey, clientSecret.Trim());
    }

    public Task<string?> GetRefreshTokenAsync(string accountId) =>
        SecureStorage.Default.GetAsync(TokenKey(accountId));

    public IReadOnlyList<LinkedAccount> GetAccounts()
    {
        try
        {
            var json = Preferences.Default.Get(AccountsKey, "");
            return string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<List<LinkedAccount>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public async Task<LinkedAccount> AddOrReplaceAccountAsync(string email, string refreshToken)
    {
        await gate.WaitAsync();
        try
        {
            var accounts = GetAccounts().ToList();
            var account = accounts.FirstOrDefault(a => string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase))
                          ?? new LinkedAccount { Email = email };
            account.NeedsRelink = false;
            account.LastError = null;
            if (!accounts.Contains(account))
            {
                accounts.Add(account);
            }
            await SecureStorage.Default.SetAsync(TokenKey(account.Id), refreshToken);
            SaveAccounts(accounts);
            return account;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task UpdateAccountAsync(string accountId, Action<LinkedAccount> change)
    {
        await gate.WaitAsync();
        try
        {
            var accounts = GetAccounts().ToList();
            var account = accounts.FirstOrDefault(a => a.Id == accountId);
            if (account is null)
            {
                return;
            }
            change(account);
            SaveAccounts(accounts);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task RemoveAccountAsync(string accountId)
    {
        await gate.WaitAsync();
        try
        {
            SaveAccounts(GetAccounts().Where(a => a.Id != accountId).ToList());
            SecureStorage.Default.Remove(TokenKey(accountId));
        }
        finally
        {
            gate.Release();
        }
    }

    private static void SaveAccounts(List<LinkedAccount> accounts) =>
        Preferences.Default.Set(AccountsKey, JsonSerializer.Serialize(accounts));

    private static string TokenKey(string accountId) => $"refresh_token_{accountId}";
}
