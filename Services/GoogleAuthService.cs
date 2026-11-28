using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using TvClock.Models;

namespace TvClock.Services;

public sealed class AccountRevokedException(string message) : Exception(message);

public sealed class GoogleAuthService(HttpClient http, TokenStore tokenStore)
{
    public const string RedirectUri = "http://127.0.0.1";
    private const string AuthEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
    private const string TokenEndpoint = "https://oauth2.googleapis.com/token";
    private const string UserInfoEndpoint = "https://openidconnect.googleapis.com/v1/userinfo";
    private const string Scopes = "openid email https://www.googleapis.com/auth/calendar.readonly";

    private readonly ConcurrentDictionary<string, (string Verifier, DateTimeOffset Expires)> pending = new();
    private readonly ConcurrentDictionary<string, (string Token, DateTimeOffset Expires)> accessTokens = new();

    public async Task<string> CreateAuthorizationUrlAsync()
    {
        var (clientId, _) = await tokenStore.GetClientAsync();
        if (string.IsNullOrEmpty(clientId))
        {
            throw new InvalidOperationException("Google client ID is not configured.");
        }

        foreach (var expired in pending.Where(p => p.Value.Expires < DateTimeOffset.UtcNow).Select(p => p.Key).ToList())
        {
            pending.TryRemove(expired, out _);
        }

        var verifier = Base64Url(RandomNumberGenerator.GetBytes(32));
        var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var state = Base64Url(RandomNumberGenerator.GetBytes(16));
        pending[state] = (verifier, DateTimeOffset.UtcNow.AddMinutes(15));

        var query = new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["redirect_uri"] = RedirectUri,
            ["response_type"] = "code",
            ["scope"] = Scopes,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256",
            ["state"] = state,
            ["access_type"] = "offline",
            ["prompt"] = "consent select_account",
        };
        return AuthEndpoint + "?" + string.Join("&", query.Select(kv => $"{kv.Key}={Uri.EscapeDataString(kv.Value)}"));
    }

    public async Task<LinkedAccount> CompleteAuthorizationAsync(string pastedUrl)
    {
        var query = ParseQuery(pastedUrl);
        if (query.TryGetValue("error", out var error))
        {
            throw new InvalidOperationException($"Google returned an error: {error}");
        }
        if (!query.TryGetValue("code", out var code) || !query.TryGetValue("state", out var state))
        {
            throw new InvalidOperationException("The pasted address does not contain 'code' and 'state'. Copy the full address from the browser.");
        }
        if (!pending.TryRemove(state, out var entry) || entry.Expires < DateTimeOffset.UtcNow)
        {
            throw new InvalidOperationException("This sign-in link has expired or was already used. Start again with 'Add Google account'.");
        }

        var (clientId, clientSecret) = await tokenStore.GetClientAsync();
        var token = await PostTokenAsync(new Dictionary<string, string>
        {
            ["code"] = code,
            ["client_id"] = clientId ?? "",
            ["client_secret"] = clientSecret ?? "",
            ["redirect_uri"] = RedirectUri,
            ["grant_type"] = "authorization_code",
            ["code_verifier"] = entry.Verifier,
        });
        if (string.IsNullOrEmpty(token.RefreshToken))
        {
            throw new InvalidOperationException("Google did not return a refresh token. Remove TvClock access at myaccount.google.com/permissions and try again.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, UserInfoEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        using var response = await http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var userInfo = await response.Content.ReadFromJsonAsync<UserInfo>();

        var account = await tokenStore.AddOrReplaceAccountAsync(userInfo?.Email ?? "unknown", token.RefreshToken);
        accessTokens[account.Id] = (token.AccessToken, DateTimeOffset.UtcNow.AddSeconds(token.ExpiresIn - 60));
        return account;
    }

    public async Task<string> GetAccessTokenAsync(string accountId)
    {
        if (accessTokens.TryGetValue(accountId, out var cached) && cached.Expires > DateTimeOffset.UtcNow)
        {
            return cached.Token;
        }

        var refreshToken = await tokenStore.GetRefreshTokenAsync(accountId)
                           ?? throw new AccountRevokedException("No refresh token stored.");
        var (clientId, clientSecret) = await tokenStore.GetClientAsync();
        var token = await PostTokenAsync(new Dictionary<string, string>
        {
            ["refresh_token"] = refreshToken,
            ["client_id"] = clientId ?? "",
            ["client_secret"] = clientSecret ?? "",
            ["grant_type"] = "refresh_token",
        });
        accessTokens[accountId] = (token.AccessToken, DateTimeOffset.UtcNow.AddSeconds(token.ExpiresIn - 60));
        return token.AccessToken;
    }

    public void Forget(string accountId) => accessTokens.TryRemove(accountId, out _);

    private async Task<TokenResponse> PostTokenAsync(Dictionary<string, string> form)
    {
        using var response = await http.PostAsync(TokenEndpoint, new FormUrlEncodedContent(form));
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            if (body.Contains("invalid_grant", StringComparison.Ordinal))
            {
                throw new AccountRevokedException("Google rejected the stored sign-in (invalid_grant). Re-link the account.");
            }
            throw new HttpRequestException($"Token request failed ({(int)response.StatusCode}): {body}");
        }
        return await response.Content.ReadFromJsonAsync<TokenResponse>()
               ?? throw new HttpRequestException("Empty token response.");
    }

    private static Dictionary<string, string> ParseQuery(string url)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var queryStart = url.IndexOf('?');
        if (queryStart < 0)
        {
            return result;
        }
        var query = url[(queryStart + 1)..];
        var hash = query.IndexOf('#');
        if (hash >= 0)
        {
            query = query[..hash];
        }
        foreach (var part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = part.IndexOf('=');
            var key = Uri.UnescapeDataString(eq < 0 ? part : part[..eq]);
            var value = eq < 0 ? "" : Uri.UnescapeDataString(part[(eq + 1)..].Replace('+', ' '));
            result[key] = value;
        }
        return result;
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")] public string AccessToken { get; set; } = "";
        [JsonPropertyName("refresh_token")] public string? RefreshToken { get; set; }
        [JsonPropertyName("expires_in")] public int ExpiresIn { get; set; } = 3600;
    }

    private sealed class UserInfo
    {
        [JsonPropertyName("email")] public string? Email { get; set; }
    }
}
