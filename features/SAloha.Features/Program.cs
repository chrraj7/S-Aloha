using SAloha.Features.Host;

// "features" container of the optional features (docs/reference/optional-features.md).
var builder = WebApplication.CreateBuilder(args);
ContainerHost.Configure(builder);
var app = builder.Build();
ContainerHost.Map(app);
app.Run();

/// <summary>Entry point, visible to the tests (WebApplicationFactory).</summary>
public partial class Program;
