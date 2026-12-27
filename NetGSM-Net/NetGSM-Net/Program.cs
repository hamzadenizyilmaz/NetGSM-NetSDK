using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using NetGSM.Panel.Configuration;
using NetGSM.Panel.Data;
using NetGSM.Panel.Extensions;
using NetGSM.Panel.Monitoring;
using NetGSM.Panel.Security;

var builder = WebApplication.CreateBuilder(args);

var secOpts = builder.Configuration.GetSection(PanelSecurityOptions.SectionName).Get<PanelSecurityOptions>() ?? new PanelSecurityOptions();
PanelConfigurationValidator.ValidateStartup(builder.Environment, secOpts);

builder.Services.AddPanelCoreServices(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddHealthChecks();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
    {
        var key = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 300,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("PanelCors", policy =>
    {
        if (secOpts.AllowedCorsOrigins.Length > 0)
        {
            policy.WithOrigins(secOpts.AllowedCorsOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

var jwtService = new JwtTokenService(Microsoft.Extensions.Options.Options.Create(secOpts));
builder.Services.AddSingleton(jwtService);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = secOpts.JwtIssuer,
            ValidateAudience = true,
            ValidAudience = secOpts.JwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwtService.SigningKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async ctx =>
            {
                var uid = ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var tv = ctx.Principal?.FindFirstValue("tv");
                if (!Guid.TryParse(uid, out var userId) || !int.TryParse(tv, out var tokenVersion))
                {
                    ctx.Fail("Invalid session claims.");
                    return;
                }

                var db = ctx.HttpContext.RequestServices.GetRequiredService<PanelDatabase>();
                var user = await db.Users.FindAsync(userId, ctx.HttpContext.RequestAborted);
                if (user is null || !user.IsActive || user.TokenVersion != tokenVersion)
                {
                    ctx.Fail("Session has been revoked or user deactivated.");
                }
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<DbInitializer>();
    await initializer.InitializeAsync();
}

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseCors("PanelCors");
app.UseRateLimiter();
app.UseMiddleware<CsrfProtectionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health/live", () => Results.Ok(PanelHealthMonitor.Liveness()));
app.MapGet("/health/ready", async (PanelDatabase db, CancellationToken ct) =>
{
    var (ready, payload) = await PanelHealthMonitor.ReadinessAsync(db, ct);
    return ready ? Results.Ok(payload) : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
});

app.MapControllers();
app.MapFallbackToFile("index.html");

await app.RunAsync();
