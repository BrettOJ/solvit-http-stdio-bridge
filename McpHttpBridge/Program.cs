

var builder = WebApplication.CreateBuilder(args);
var mcpCommand = builder.Configuration["McpServer:Command"];
var mcpArgs = builder.Configuration.GetSection("McpServer:Args").Get<string[]>();

// Start the MCP server process
var mcpProcess = new System.Diagnostics.Process
{
    StartInfo = new System.Diagnostics.ProcessStartInfo
    {
        FileName = mcpCommand,
        Arguments = string.Join(" ", mcpArgs ?? Array.Empty<string>()),
        RedirectStandardInput = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true,
        EnvironmentVariables = 
        {
            ["AZURE_TENANT_ID"] = builder.Configuration["AZURE_TENANT_ID"] ?? "",
            ["AZURE_CLIENT_ID"] = builder.Configuration["AZURE_CLIENT_ID"] ?? "",
            ["AZURE_CLIENT_SECRET"] = builder.Configuration["AZURE_CLIENT_SECRET"] ?? "",
            ["AZURE_SUBSCRIPTION_ID"] = builder.Configuration["AZURE_SUBSCRIPTION_ID"] ?? ""
        }
    }
};

mcpProcess.Start();
Console.WriteLine("MCP process started");
Console.WriteLine($"MCP process HasExited: {mcpProcess.HasExited}");
if (mcpProcess.HasExited)
{
    Console.WriteLine($"MCP process exit code: {mcpProcess.ExitCode}");
}

Task.Run(async () =>
{
    while (!mcpProcess.StandardError.EndOfStream)
    {
        var line = await mcpProcess.StandardError.ReadLineAsync();
        Console.WriteLine($"MCP stderr: {line}");
    }
});

var mcpSemaphore = new SemaphoreSlim(1, 1);
var app = builder.Build();

app.Lifetime.ApplicationStopping.Register(() =>
{
    mcpProcess?.Kill();
    mcpProcess?.Dispose();
});

app.MapPost("/mcp", async (HttpContext context) =>
{
    string? responseText;

    await mcpSemaphore.WaitAsync();
    try
    {
        // Read the incoming HTTP request body
        using var reader = new StreamReader(context.Request.Body);
        var requestBody = await reader.ReadToEndAsync();

        Console.WriteLine($"Received request at {DateTime.UtcNow}");
        Console.WriteLine($"Request body: {requestBody}");
        Console.WriteLine("Wrote to MCP stdin");
        
        // Write to MCP process STDIN
        mcpProcess.StandardInput.WriteLine(requestBody);
        mcpProcess.StandardInput.Flush();
        
        // Read response from MCP process STDOUT
        responseText = await mcpProcess.StandardOutput.ReadLineAsync();
    }
    finally
    {
        mcpSemaphore.Release();
    }
    
    // Return the response
    context.Response.ContentType = "application/json";
    await context.Response.WriteAsync(responseText ?? "{}");
});

app.Run();