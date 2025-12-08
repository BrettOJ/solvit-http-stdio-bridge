using System.Diagnostics;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

var mcpCommand = builder.Configuration["McpServer:Command"]
    ?? throw new InvalidOperationException("McpServer:Command is not configured.");

var mcpArgs = builder.Configuration.GetSection("McpServer:Args").Get<string[]>();

// Start the MCP server process
var mcpProcess = new Process
{
    StartInfo = new ProcessStartInfo
    {
        FileName = mcpCommand,
        Arguments = string.Join(" ", mcpArgs ?? Array.Empty<string>()),
        RedirectStandardInput = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true
    }
};

// Set Azure auth env vars (if present)
mcpProcess.StartInfo.EnvironmentVariables["AZURE_TENANT_ID"] =
    builder.Configuration["AZURE_TENANT_ID"] ?? "";
mcpProcess.StartInfo.EnvironmentVariables["AZURE_CLIENT_ID"] =
    builder.Configuration["AZURE_CLIENT_ID"] ?? "";
mcpProcess.StartInfo.EnvironmentVariables["AZURE_CLIENT_SECRET"] =
    builder.Configuration["AZURE_CLIENT_SECRET"] ?? "";
mcpProcess.StartInfo.EnvironmentVariables["AZURE_SUBSCRIPTION_ID"] =
    builder.Configuration["AZURE_SUBSCRIPTION_ID"] ?? "";

mcpProcess.Start();

Console.WriteLine("[MCP] Process started");
Console.WriteLine($"[MCP] HasExited immediately after start: {mcpProcess.HasExited}");
if (mcpProcess.HasExited)
{
    Console.WriteLine($"[MCP] Exit code: {mcpProcess.ExitCode}");
}

// Pipe MCP stderr → container logs
_ = Task.Run(async () =>
{
    while (!mcpProcess.StandardError.EndOfStream)
    {
        var line = await mcpProcess.StandardError.ReadLineAsync();
        Console.WriteLine($"[MCP STDERR] {line}");
    }
});

// Single-flight guard for stdio
var mcpSemaphore = new SemaphoreSlim(1, 1);

var app = builder.Build();

app.Lifetime.ApplicationStopping.Register(() =>
{
    Console.WriteLine("[MCP] Application stopping, killing MCP process");
    try
    {
        mcpProcess?.Kill(entireProcessTree: true);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[MCP] Error killing process: {ex}");
    }
    finally
    {
        mcpProcess?.Dispose();
    }
});

// Helper: write a framed MCP request
static async Task WriteMcpRequestAsync(Process proc, string json)
{
    var bytes = Encoding.UTF8.GetBytes(json);
    var header = $"Content-Length: {bytes.Length}\r\n\r\n";

    await proc.StandardInput.WriteAsync(header);
    await proc.StandardInput.FlushAsync();
    await proc.StandardInput.BaseStream.WriteAsync(bytes, 0, bytes.Length);
    await proc.StandardInput.FlushAsync();
}

// Helper: read a framed MCP response
static async Task<string?> ReadMcpResponseAsync(Process proc, TimeSpan timeout)
{
    using var cts = new CancellationTokenSource(timeout);

    // 1. Read headers
    int contentLength = -1;
    string? line;

    while (true)
    {
        line = await proc.StandardOutput.ReadLineAsync().WaitAsync(cts.Token);
        // Empty line => end of headers
        if (string.IsNullOrEmpty(line))
        {
            break;
        }

        if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
        {
            var value = line.Split(':', 2)[1].Trim();
            if (!int.TryParse(value, out contentLength))
            {
                throw new InvalidOperationException(
                    $"Invalid Content-Length from MCP: '{value}'");
            }
        }
    }

    if (contentLength < 0)
    {
        throw new InvalidOperationException("Missing Content-Length in MCP response.");
    }

    // 2. Read body
    var buffer = new char[contentLength];
    var read = 0;

    while (read < contentLength)
    {
        var n = await proc.StandardOutput.ReadAsync(buffer, read, contentLength - read)
                                         .WaitAsync(cts.Token);
        if (n == 0)
        {
            throw new EndOfStreamException(
                $"Unexpected EOF reading MCP response. Read={read}, Expected={contentLength}");
        }

        read += n;
    }

    return new string(buffer, 0, read);
}

app.MapPost("/mcp", async (HttpContext context) =>
{
    string? responseText = null;

    await mcpSemaphore.WaitAsync();
    try
    {
        using var reader = new StreamReader(context.Request.Body);
        var requestBody = await reader.ReadToEndAsync();

        Console.WriteLine($"[Bridge] Received HTTP MCP request at {DateTime.UtcNow:O}");
        Console.WriteLine($"[Bridge] Request body (truncated to 2000 chars): " +
                          $"{(requestBody.Length > 2000 ? requestBody[..2000] + "...(truncated)" : requestBody)}");

        if (mcpProcess.HasExited)
        {
            Console.WriteLine($"[Bridge] MCP process has already exited. Code={mcpProcess.ExitCode}");
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsync("""{"error":"mcp_process_exited"}""");
            return;
        }

        Console.WriteLine("[Bridge] Writing framed MCP request to STDIN");
        await WriteMcpRequestAsync(mcpProcess, requestBody);
        Console.WriteLine("[Bridge] MCP request written, waiting for response...");

        // Give each call a reasonable timeout, adjust as needed
        responseText = await ReadMcpResponseAsync(mcpProcess, TimeSpan.FromSeconds(30));

        Console.WriteLine("[Bridge] MCP response received");
        Console.WriteLine($"[Bridge] Response (truncated to 2000 chars): " +
                          $"{(responseText.Length > 2000 ? responseText[..2000] + "...(truncated)" : responseText)}");
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("[Bridge] Timeout waiting for MCP response.");
        context.Response.StatusCode = StatusCodes.Status504GatewayTimeout;
        await context.Response.WriteAsync("""{"error":"mcp_timeout"}""");
        return;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Bridge] Error handling MCP request: {ex}");
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsync("""{"error":"mcp_bridge_error"}""");
        return;
    }
    finally
    {
        mcpSemaphore.Release();
    }

    context.Response.ContentType = "application/json";
    await context.Response.WriteAsync(responseText ?? "{}");
});

app.Run();
