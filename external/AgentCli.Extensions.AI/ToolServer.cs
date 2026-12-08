using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.AI;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace AgentCli.Extensions.AI;

// ASP.NET 없이 HttpListener 위에 공식 SDK의 Streamable HTTP 전송을 얹어, CLI가 앱 프로세스 안의 도구를 부르게 한다.
internal sealed class ToolServer : IAsyncDisposable
{
    private static readonly TimeSpan ShutdownGracePeriod = TimeSpan.FromSeconds(2);

    private readonly HttpListener listener;
    private readonly StreamableHttpServerTransport transport;
    private readonly McpServer server;
    private readonly CancellationTokenSource stopping = new();
    private readonly Task running;
    private readonly Task accepting;

    private ToolServer(HttpListener listener, StreamableHttpServerTransport transport, McpServer server, Uri url, string token)
    {
        this.listener = listener;
        this.transport = transport;
        this.server = server;
        Url = url;
        Token = token;
        running = server.RunAsync(stopping.Token);
        accepting = AcceptRequestsAsync();
    }

    public Uri Url { get; }

    public string Token { get; }

    public static Task<ToolServer> StartAsync(IReadOnlyList<AIFunction> tools, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = new McpServerOptions { ToolCollection = [] };
        foreach (var tool in tools)
        {
            options.ToolCollection.Add(McpServerTool.Create(tool));
        }

        var portFinder = new TcpListener(IPAddress.Loopback, 0);
        portFinder.Start();
        var port = ((IPEndPoint)portFinder.LocalEndpoint).Port;
        portFinder.Stop();

        // localhost 접두어는 Windows에서 관리자 권한(URL ACL) 없이 열 수 있다.
        var url = new Uri($"http://localhost:{port}/");
        var listener = new HttpListener();
        listener.Prefixes.Add(url.ToString());
        listener.Start();

        var transport = new StreamableHttpServerTransport(null) { Stateless = true };
        var server = McpServer.Create(transport, options);
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        return Task.FromResult(new ToolServer(listener, transport, server, url, token));
    }

    public async ValueTask DisposeAsync()
    {
        stopping.Cancel();
        listener.Close();
        await accepting;
        // 취소 토큰을 무시하는 도구가 실행 중이면 서버 정리가 그 도구를 기다리므로, 요청 취소가 묶이지 않게 오래 기다리지 않는다.
        var shuttingDown = ShutDownServerAsync();
        await Task.WhenAny(shuttingDown, Task.Delay(ShutdownGracePeriod));
    }

    private async Task ShutDownServerAsync()
    {
        await server.DisposeAsync();
        await transport.DisposeAsync();
        try
        {
            await running;
        }
        catch (OperationCanceledException)
        {
            // stopping 토큰으로 멈춘 것이라 정상 종료다.
        }
        stopping.Dispose();
    }

    private bool IsAuthorized(string? authorization)
    {
        var expected = System.Text.Encoding.UTF8.GetBytes("Bearer " + Token);
        var received = System.Text.Encoding.UTF8.GetBytes(authorization ?? "");
        return CryptographicOperations.FixedTimeEquals(expected, received);
    }

    private async Task AcceptRequestsAsync()
    {
        while (!stopping.IsCancellationRequested)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException)
            {
                return;
            }
            _ = HandleRequestAsync(context);
        }
    }

    private async Task HandleRequestAsync(HttpListenerContext context)
    {
        var response = context.Response;
        try
        {
            // Windows의 HttpListener는 localhost 접두어여도 모든 주소에서 받으므로 같은 PC에서 온 요청만 받는다.
            if (!context.Request.IsLocal || !IsAuthorized(context.Request.Headers["Authorization"]))
            {
                response.StatusCode = (int)HttpStatusCode.Unauthorized;
                return;
            }
            if (context.Request.HttpMethod != "POST")
            {
                response.StatusCode = (int)HttpStatusCode.MethodNotAllowed;
                return;
            }
            var message = await JsonSerializer.DeserializeAsync<JsonRpcMessage>(context.Request.InputStream, McpJsonUtilities.DefaultOptions, stopping.Token);
            if (message == null)
            {
                response.StatusCode = (int)HttpStatusCode.BadRequest;
                return;
            }
            response.ContentType = "text/event-stream";
            var wroteResponse = await transport.HandlePostRequestAsync(message, response.OutputStream, stopping.Token);
            if (!wroteResponse)
            {
                response.StatusCode = (int)HttpStatusCode.Accepted;
            }
        }
        catch (Exception exception) when (exception is JsonException or HttpListenerException or OperationCanceledException or ObjectDisposedException)
        {
            if (exception is JsonException)
            {
                response.StatusCode = (int)HttpStatusCode.BadRequest;
            }
        }
        finally
        {
            try
            {
                response.Close();
            }
            catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException)
            {
            }
        }
    }
}
