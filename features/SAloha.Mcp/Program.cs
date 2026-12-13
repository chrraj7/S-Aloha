namespace SAloha.Mcp;

/// <summary>
/// "mcp" container: the S-Aloha MCP server (docs/reference/mcp-server.md, ADR-0024). Without top-level
/// statements: the class has its namespace, next to the <c>Program</c> of the "features" container in the tests.
/// </summary>
public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        McpHost.Configure(builder);
        var app = builder.Build();
        McpHost.Map(app);
        app.Run();
    }
}
