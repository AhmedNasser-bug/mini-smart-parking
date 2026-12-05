using SmartParking.ApiClient;
using SmartParking.Web.Components;

var builder = WebApplication.CreateBuilder(args);

// The Web head renders the shared UI on the server and calls the API over the Docker network.
var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5080/";
builder.Services.AddParkingApiClient(new Uri(apiBaseUrl));

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();

// Lightweight liveness probe for Docker.
app.MapGet("/healthz", () => Results.Text("OK"));

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(SmartParking.UI._Imports).Assembly);

app.Run();
