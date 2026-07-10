using DevExpress.Blazor;
using Microsoft.AspNetCore.Components.Authorization;
using MudBlazor.Services;
using SMSWizard_Cloud.Components;
using SMSWizard_Cloud.Components.Authentication;
using SMSWizard_Cloud.Components.Data;
using SMSWizard_Cloud.Components.Scripts;
using Syncfusion.Blazor;
using DevExpress.AspNetCore.Reporting;

var builder = WebApplication.CreateBuilder(args);

// Add MudBlazor services
builder.Services.AddMudServices();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();
builder.Services.AddScoped<cls_Auth>();
builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<CloudService>();
builder.Services.AddSingleton<WordService>();
builder.Services.AddScoped<ReportingService>();
builder.Services.AddHttpClient();
builder.Services.AddDevExpressBlazor();
builder.Services.AddSyncfusionBlazor();
builder.Services.AddDevExpressBlazor(configure => configure.BootstrapVersion = BootstrapVersion.v5);
builder.Services.AddDevExpressServerSideBlazorReportViewer();
builder.Services.AddSingleton<DevExpress.XtraReports.Web.ClientControls.LoggerService, SMSWizard_Cloud.Components.Scripts.ReportingLoggerService>();

builder.Services.AddServerSideBlazor().AddHubOptions(options =>
{
    options.MaximumReceiveMessageSize = 64 * 1024 * 1024; // 32MB (plenty for a PDF)
});
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense("Ngo9BigBOggjHTQxAR8/V1NNaF5cXmBCf1FpRmJGdld5fUVHYVZUTXxaS00DNHVRdkdmWXledHVWQ2FdUEV1WEVWYUA=");
app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();
app.MapControllers();
//app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
