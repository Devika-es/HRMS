using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Ocelot.Cache.CacheManager;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Ocelot.Provider.Polly;
using Serilog;
using System.Security.Cryptography;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://localhost:5053");

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

// Use Docker-specific ocelot config when running inside a container
var ocelotFile = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true"
    ? "ocelot.docker.json"
    : "ocelot.json";
builder.Configuration.AddJsonFile(ocelotFile, optional: false, reloadOnChange: true);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer("Bearer", options =>
{
    var rsa = RSA.Create();
    var xmlKey = builder.Configuration["Jwt:RSAPublicKeyXml"];
    if (!string.IsNullOrEmpty(xmlKey)) rsa.FromXmlString(xmlKey);
    else rsa.KeySize = 2048;

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new RsaSecurityKey(rsa)
    };
});

builder.Services.AddCors();
builder.Services.AddHostedService<HRMS.Gateway.ServicesLauncher>();
builder.Services.AddOcelot(builder.Configuration)
    .AddCacheManager(x => x.WithDictionaryHandle())
    .AddPolly();

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseStaticFiles();

app.Lifetime.ApplicationStarted.Register(() =>
    Log.Information("HRMS Gateway ready → http://localhost:5053/swagger"));

// Redirect root to swagger
app.MapGet("/", () => Results.Redirect("/swagger"));

// Swagger UI must be mapped BEFORE UseOcelot, otherwise Ocelot swallows all requests
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/identity/swagger/v1/swagger.json",  "🔐 Identity Service");
    c.SwaggerEndpoint("/employee/swagger/v1/swagger.json",  "👤 Employee Service");
    c.SwaggerEndpoint("/workforce/swagger/v1/swagger.json", "🕐 Workforce Service");
    c.SwaggerEndpoint("/payroll/swagger/v1/swagger.json",   "💰 Payroll Service");
    c.SwaggerEndpoint("/talent/swagger/v1/swagger.json",    "🎯 Talent Service");
    c.RoutePrefix = "swagger";
    c.DocumentTitle = "HRMS API Gateway";
    c.DefaultModelsExpandDepth(-1);
    c.DisplayRequestDuration();
    c.EnableFilter();
    c.InjectStylesheet("/swagger-ui/custom.css");
});

app.UseCors(x => x.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
app.UseAuthentication();
app.UseAuthorization();

await app.UseOcelot();
app.Run();
