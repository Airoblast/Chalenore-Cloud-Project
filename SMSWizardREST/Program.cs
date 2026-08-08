using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.IdentityModel.Tokens;
using SMSWizardREST.Classes;
using SMSWizardREST.Interfaces;
using SMSWizardREST.Interfaces.Employers;
using SMSWizardREST.Interfaces.Experian;
using SMSWizardREST.Interfaces.Gemini;
using SMSWizardREST.Interfaces.InstallmentBehavior;
using SMSWizardREST.Interfaces.InstallmentCalculation;
using SMSWizardREST.Interfaces.Refferals;
using SMSWizardREST.Interfaces.Verification;
using SMSWizardREST.Model;
using SMSWizardREST.Services;
using SMSWizardREST.Services.Employers;
using SMSWizardREST.Services.Gemini;
using SMSWizardREST.Services.InstallmentBehavior;
using SMSWizardREST.Services.InstallmentCalculation;
using SMSWizardREST.Services.Refferals;
using SMSWizardREST.Services.Verification;
using SMSWizardREST.Services.Experian;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers().AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = null);
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSignalR();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IReportInterface, ReportService>();
builder.Services.AddScoped<IReportDataService, ReportDataService>();
builder.Services.AddScoped<IGeminiPromptService, GeminiPromptService>();
builder.Services.AddScoped<IGeminiDashboardService, GeminiDashboardService>();
builder.Services.AddScoped<IApplicationsInterface, ApplicationsService>();
builder.Services.AddScoped<ICustomersInterface, CustomersService>();
builder.Services.AddScoped<IShortUrlInterface, ShortUrlService>();
builder.Services.AddScoped<IEmployerInterface, EmployerService>();
builder.Services.AddScoped<ILookupInterface, LookupService>();
builder.Services.AddScoped<ICreditCalculationInterface, CreditCalculationService>();
builder.Services.AddScoped<IIdentityVerificationService, IdentityVerificationService>();
builder.Services.AddScoped<IReferralInterface, ReferralService>();
builder.Services.AddScoped<IExperianService, ExperianService>();
builder.Services.AddScoped<IDealerImportInterface, DealerImportService>();
// FIX: Register the WCF Client Service
builder.Services.AddHostedService<ServerTimeNotifier>();
builder.Services.AddSingleton<WhatsAppMsgesService>();
builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("RESTConfiguration"));
var secret = builder.Configuration.GetValue<string>("Jwt:secret");


builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = "ChallenoreWizardAPI",
        ValidAudience = "ChallenoreWizardUsers",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret))
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            ctx.Request.Cookies.TryGetValue("accessToken", out var accessToken);
            if (!string.IsNullOrEmpty(accessToken))
                ctx.Token = accessToken;

            return Task.CompletedTask;
        }
    };
});
builder.Services.AddAuthorization();


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

//using (var scope = app.Services.CreateScope())
//{
//    var whatsAppService = scope.ServiceProvider.GetRequiredService<WhatsAppMsgesService>();
//}

Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense("Ngo9BigBOggjHTQxAR8/V1JFaF5cXGRCf1FpRmJGdld5fUVHYVZUTXxaS00DNHVRdkdmWH9ecXRTR2lcWEF0W0JWYEg=");
app.UseHttpsRedirection();
app.MapHub<NotificationsHub>("Notifications");

app.UseAuthentication();
app.UseAuthorization();
app.UseAuditUser();

app.MapControllers();

app.Run();
