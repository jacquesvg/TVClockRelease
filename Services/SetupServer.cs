using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace TvClock.Services;

public sealed class SetupServer(
    TokenStore tokenStore,
    GoogleAuthService auth,
    SyncService sync,
    ILogger<SetupServer> logger)
{
    public const int Port = 8080;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private HttpListener? listener;

    public string? Error { get; private set; }

    public string Address => $"http://{GetLocalIPv4() ?? "<tv-ip>"}:{Port}";

    public void Start()
    {
        if (listener is not null)
        {
            return;
        }
        try
        {
            listener = new HttpListener();
            listener.Prefixes.Add($"http://*:{Port}/");
            listener.Start();
            _ = Task.Run(AcceptLoopAsync);
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            logger.LogError(ex, "Setup server failed to start");
            listener = null;
        }
    }

    private async Task AcceptLoopAsync()
    {
        while (listener is { IsListening: true })
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
            {
                return;
            }
            _ = Task.Run(() => HandleAsync(context));
        }
    }

    private async Task HandleAsync(HttpListenerContext context)
    {
        var request = context.Request;
        var response = context.Response;
        try
        {
            var path = request.Url?.AbsolutePath.TrimEnd('/') ?? "";
            var method = request.HttpMethod;

            switch (method, path)
            {
                case ("GET", ""):
                    await WriteAsync(response, 200, "text/html; charset=utf-8", SetupPage.Html);
                    break;

                case ("GET", "/api/status"):
                    var (clientId, _) = await tokenStore.GetClientAsync();
                    await WriteJsonAsync(response, 200, new
                    {
                        clientConfigured = !string.IsNullOrEmpty(clientId),
                        accounts = tokenStore.GetAccounts().Select(a => new { a.Id, a.Email, a.NeedsRelink, a.LastError, a.LastSync }),
                    });
                    break;

                case ("POST", "/api/client"):
                    var client = await ReadJsonAsync<ClientRequest>(request);
                    if (string.IsNullOrWhiteSpace(client?.ClientId) || string.IsNullOrWhiteSpace(client.ClientSecret))
                    {
                        await WriteJsonAsync(response, 400, new { error = "Client ID and secret are required." });
                        break;
                    }
                    await tokenStore.SetClientAsync(client.ClientId, client.ClientSecret);
                    await WriteJsonAsync(response, 200, new { ok = true });
                    break;

                case ("POST", "/api/auth/start"):
                    await WriteJsonAsync(response, 200, new { url = await auth.CreateAuthorizationUrlAsync() });
                    break;

                case ("POST", "/api/auth/complete"):
                    var complete = await ReadJsonAsync<CompleteRequest>(request);
                    var account = await auth.CompleteAuthorizationAsync(complete?.Url ?? "");
                    sync.RequestSync();
                    await WriteJsonAsync(response, 200, new { account.Email });
                    break;

                case ("POST", _) when path.StartsWith("/api/accounts/", StringComparison.Ordinal) && path.EndsWith("/delete", StringComparison.Ordinal):
                    var id = path["/api/accounts/".Length..^"/delete".Length];
                    await tokenStore.RemoveAccountAsync(id);
                    auth.Forget(id);
                    sync.RequestSync();
                    await WriteJsonAsync(response, 200, new { ok = true });
                    break;

                default:
                    await WriteJsonAsync(response, 404, new { error = "Not found" });
                    break;
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Setup request failed");
            try
            {
                await WriteJsonAsync(response, 400, new { error = ex.Message });
            }
            catch
            {
            }
        }
        finally
        {
            response.Close();
        }
    }

    private static async Task<T?> ReadJsonAsync<T>(HttpListenerRequest request) =>
        await JsonSerializer.DeserializeAsync<T>(request.InputStream, Json);

    private static Task WriteJsonAsync(HttpListenerResponse response, int status, object body) =>
        WriteAsync(response, status, "application/json; charset=utf-8", JsonSerializer.Serialize(body, Json));

    private static async Task WriteAsync(HttpListenerResponse response, int status, string contentType, string body)
    {
        var bytes = Encoding.UTF8.GetBytes(body);
        response.StatusCode = status;
        response.ContentType = contentType;
        response.Headers["Cache-Control"] = "no-store";
        response.ContentLength64 = bytes.Length;
        await response.OutputStream.WriteAsync(bytes);
    }

    private static string? GetLocalIPv4()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                .Select(a => a.Address)
                .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a))
                ?.ToString();
        }
        catch (NetworkInformationException)
        {
            return null;
        }
    }

    private sealed record ClientRequest(string? ClientId, string? ClientSecret);

    private sealed record CompleteRequest(string? Url);
}
