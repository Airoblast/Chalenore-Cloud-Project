using HeroHubBlazor.Components;
using HeroHubBlazor.Components.Authentication;
using HeroHubBlazor.Components.Scripts;
using HeroHubBlazor.Services;
using Microsoft.AspNetCore.Components.Authorization;
using MudBlazor.Services;
using RestSharp;
using Syncfusion.Blazor;
using HeroHubBlazor.Components.Data;
using DevExpress.Blazor;
using System.Net;


var builder = WebApplication.CreateBuilder(args);

// Add MudBlazor services
builder.Services.AddMudServices();
// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.Configure<Microsoft.AspNetCore.SignalR.HubOptions>(options =>
{
    options.MaximumReceiveMessageSize = 1073741824; // 1 GB
});

builder.Services.AddAuthorization();
// This is crucial for Blazor Server to get the HttpContext/ClaimsPrincipal
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICookie, HeroHubBlazor.Components.Scripts.Cookie>();
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();

// 1. Register the services for the silent token refresh mechanism
builder.Services.AddScoped<TokenManager>();
builder.Services.AddTransient<AuthHeaderHandler>();

builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<ReportingService>();
builder.Services.AddScoped<RbacService>();
builder.Services.AddScoped<DxThemesService>();

builder.Services.AddDevExpressBlazor(options => {
    options.BootstrapVersion = BootstrapVersion.v5;
});
builder.Services.AddDevExpressServerSideBlazorReportViewer();

builder.Services.AddMvc();
builder.Services.AddSyncfusionBlazor();


// 2. Configure a typed HttpClient for the TokenManager.
// This client calls the refresh endpoint and MUST NOT have the AuthHeaderHandler, to prevent an infinite loop.
builder.Services.AddHttpClient<TokenManager>(client =>
{
    var restConnectionUrl = builder.Configuration["SiteConfiguration:RESTConnection"];
    client.BaseAddress = new Uri(restConnectionUrl);
});

// 3. Configure the primary HttpClient used by the application (and RestSharp).
// This client WILL have the AuthHeaderHandler to automatically manage tokens.
builder.Services.AddHttpClient("WebAPI", client =>
{
    var restConnectionUrl = builder.Configuration["SiteConfiguration:RESTConnection"];
    client.BaseAddress = new Uri(restConnectionUrl);
})
.AddHttpMessageHandler<AuthHeaderHandler>(); // The interceptor is added here.

// 4. Register RestClient as Scoped and configure it to use the HttpClient from the factory.
// This ensures RestSharp requests are intercepted by AuthHeaderHandler.
builder.Services.AddScoped<RestClient>(sp =>
{
    var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient("WebAPI");
    var client = new RestClient(httpClient);

    return client;
});
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense("Ngo9BigBOggjHTQxAR8/V1JFaF5cXGRCf1FpRmJGdld5fUVHYVZUTXxaS00DNHVRdkdmWH9ecXRTR2lcWEF0W0JWYEg=");

//Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense("Ngo9BigBOggjHTQxAR8/V1NNaF5cXmBCf1FpRmJGdld5fUVHYVZUTXxaS00DNHVRdkdmWXledHVWQ2FdUEV1WEVWYUA=");
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
