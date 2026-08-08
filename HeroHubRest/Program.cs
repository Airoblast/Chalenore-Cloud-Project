using HeroHubRest.Classes;
using HeroHubRest.Hubs;
using HeroHubRest.Interfaces;
using HeroHubRest.Interfaces.Amplifin;
using HeroHubRest.Interfaces.Application;
using HeroHubRest.Interfaces.Dealer;
using HeroHubRest.Interfaces.DocumentService;
using HeroHubRest.Interfaces.Experian;
using HeroHubRest.Interfaces.Gemini;
using HeroHubRest.Interfaces.InstallmentBehavior;
using HeroHubRest.Interfaces.Notifications;
using HeroHubRest.Interfaces.OCR;
using HeroHubRest.Interfaces.Refferals;
using HeroHubRest.Interfaces.Rules;
using HeroHubRest.Interfaces.Users;
using HeroHubRest.Interfaces.RepTargets;

using HeroHubRest.Services;
using HeroHubRest.Services.Amplifin;
using HeroHubRest.Services.Application;
using HeroHubRest.Services.Dealer;
using HeroHubRest.Services.Documents;
using HeroHubRest.Services.Experian;
using HeroHubRest.Services.Gemini;
using HeroHubRest.Services.InstallmentBehavior;
using HeroHubRest.Services.Notifications;
using HeroHubRest.Services.OCR;
using HeroHubRest.Services.Refferals;
using HeroHubRest.Services.Rules;
using HeroHubRest.Services.Users;
using HeroHubRest.Services.RepTargets;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SharedModels.Model;
using System.Text;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddCors();
builder.Services.AddControllers().AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = null);
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 1073741824; // 1 GB
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddScoped<ILoginInterface, LoginService>();
builder.Services.AddScoped<IApplicationsInterface, ApplicationsService>();
builder.Services.AddScoped<ICustomersInterface, CustomersService>();
builder.Services.AddScoped<IUsersInterface, UsersService>();
builder.Services.AddScoped<IRepTargetsInterface, RepTargetsService>();
builder.Services.AddScoped<ITutorialService, TutorialService>();
builder.Services.AddScoped<IReportInterface, ReportService>();
builder.Services.AddScoped<IReportDataService, ReportDataService>();
builder.Services.AddScoped<IRbacInterface, RbacService>();
builder.Services.AddScoped<ICommissionInterface, CommissionService>();
builder.Services.AddScoped<IGoodsCategoryInterface, GoodsCategoryService>();
builder.Services.AddScoped<HeroHubRest.Classes.cls_Reports>();


builder.Services.AddScoped<IExperianService, ExerianService>();
builder.Services.AddScoped<IRulesDataService, SqlRulesDataService>();
builder.Services.AddScoped<IBankStatementOCRService, BankStatementOCRService>();
builder.Services.AddScoped<RulesEngineProcessor>();
    builder.Services.AddScoped<IGeminiExtractor, GeminiExtractor>();
builder.Services.AddScoped<IGeminiPromptService, GeminiPromptService>();
builder.Services.AddScoped<IDealerService, DelaerService>();
builder.Services.AddScoped<IDealerFormSubmissionsService, DealerFormSubmissionsService>();
builder.Services.AddScoped<IAmplifinService, AmplifinService>();
builder.Services.AddScoped<IReferralInterface, ReferralService>();
builder.Services.AddScoped<IWixFormWebhookService, WixFormWebhookService>();
builder.Services.AddScoped<HeroHubRest.Interfaces.Partners.IPartnersService, HeroHubRest.Services.Partners.PartnersService>();
// FIX: Register the WCF Client Service
builder.Services.AddScoped<CSSS_WCFService.CreditSnapShotServiceClient>();
builder.Services.AddScoped<NS_WCFService.NormalSearchServiceClient>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IOutboundMessagingService, OutboundMessagingService>();
builder.Services.AddScoped<ITokenRepository, TokenRepository>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<ICreditCalculationInterface, CreditCalculationService>();
builder.Services.AddSignalR();
builder.Services.AddMemoryCache();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Please Insert Jwt with Bearer in field",
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme // This is the key (the security scheme)
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer" // Corrected typo here
                }
            },
            new List<string>() // This is the value (a list of scopes, empty in this case)
        }
    });
});
builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("ConnectionStrings"));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<HeroHubRest.Classes.clsDatabase>();

var secret = builder.Configuration.GetValue<string>("Jwt:secret");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = "HeroHubAPI",
        ValidAudience = "HeroHubUsers",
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
Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense("Ngo9BigBOggjHTQxAR8/V1JFaF5cXGRCf1FpRmJGdld5fUVHYVZUTXxaS00DNHVRdkdmWH9ecXRTR2lcWEF0W0JWYEg=");
QuestPDF.Settings.License = LicenseType.Community;
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
   // app.MapOpenApi();
}

app.UseWhen(context => !context.Request.Path.StartsWithSegments("/GetExportCsv"), builder =>
{
    builder.UseHttpsRedirection();
});
app.UseWhen(context => !context.Request.Path.StartsWithSegments("/GetExportCsvLegacy"), builder =>
{
    builder.UseHttpsRedirection();
});

app.UseCors(options =>
{
    options.AllowAnyOrigin()
           .AllowAnyMethod()
           .AllowAnyHeader();
});

app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");
app.Run();
