using DocForce.API.Authorization;
using DocForce.API.AuthorizationHandlers;
using DocForce.API.Middlewares;
using DocForce.API.PolicyProviders;
using DocForce.Application.Extensions;
using DocForce.Infrastructure.Context;
using DocForce.Infrastructure.Extensions;
using DocForce.Infrastructure.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Enrichers.Span;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

builder.Services.AddApplication();
builder.Services.AddInfrastructure(configuration);


#region OpenTelemetry DI

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource
        .AddService("docforce-api"))
    .WithTracing(tracing => tracing
        .AddSource("DocForce.Application")
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddOtlpExporter())
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddRuntimeInstrumentation()
        .AddOtlpExporter());
    


#endregion


#region openApi

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme()
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Введите JWT токен"
        };
        return Task.CompletedTask;
    });
});

#endregion

#region asp.net core region

builder.Services.AddHttpContextAccessor();
builder.Services.AddControllers();
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    var jwtOption = configuration.GetSection(JwtOption.Section).Get<JwtOption>()!;

    options.TokenValidationParameters = new TokenValidationParameters()
    {
        ValidIssuer = jwtOption.Issuer,
        ValidateIssuer = true,
        ValidAudience = jwtOption.Audience,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtOption.Key)),
        ClockSkew = TimeSpan.Zero
    };
});
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AuthorizationPolicies.CommunityMember, policy =>
        policy
            .RequireAuthenticatedUser()
            .AddRequirements(new CommunityMemberRequirement(ResourceScope.Community)))
    .AddPolicy(AuthorizationPolicies.DocumentMember, policy =>
        policy
            .RequireAuthenticatedUser()
            .AddRequirements(new CommunityMemberRequirement(ResourceScope.Document)))
    .AddPolicy(AuthorizationPolicies.ProposalMember, policy =>
        policy
            .RequireAuthenticatedUser()
            .AddRequirements(new CommunityMemberRequirement(ResourceScope.Proposal)))
    .AddPolicy(AuthorizationPolicies.CommunityOwner, policy =>
        policy
            .RequireAuthenticatedUser()
            .AddRequirements(new OwnerCommunityRequirement(ResourceScope.Community)))
    .AddPolicy(AuthorizationPolicies.ProposalOwner, policy =>
        policy
            .RequireAuthenticatedUser()
            .AddRequirements(new OwnerCommunityRequirement(ResourceScope.Proposal)))
    .AddPolicy(AuthorizationPolicies.ProposalAuthor, policy =>
        policy
            .RequireAuthenticatedUser()
            .AddRequirements(new ProposalAuthorRequirement()));

#endregion

#region authorization handlers

builder.Services.AddScoped<ICommunityScopeResolver, CommunityScopeResolver>();
builder.Services.AddScoped<IAuthorizationHandler, CommunityMemberHandler>();
builder.Services.AddScoped<IAuthorizationHandler, HasPermissionHandler>();
builder.Services.AddScoped<IAuthorizationHandler, OwnerCommunityHandler>();
builder.Services.AddScoped<IAuthorizationHandler, ProposalAuthorHandler>();

builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();

#endregion

#region CORS

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowNextJsFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

#endregion

#region serilog DI

Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .Enrich.WithSpan()
    .Enrich.WithMachineName()
    .WriteTo.Console()
    .CreateLogger();

builder.Logging.AddSerilog();
builder.Logging.SetMinimumLevel(LogLevel.Information);
builder.Host.UseSerilog();

#endregion

#region healthCheck DI

builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationContext>(
        name: "doc_db",
        failureStatus: HealthStatus.Unhealthy,
        tags: ["ready"],
        customTestQuery: null)
    .AddApplicationLifecycleHealthCheck(tags: ["ready"]);

#endregion


var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationContext>();
    await db.Database.MigrateAsync();
}

app.UseHsts();
app.UseMiddleware<LoggingMiddleware>();
app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options.AddPreferredSecuritySchemes("Bearer");
});

app.UseHttpsRedirection();
app.UseCors("AllowNextJsFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

#region healthCheck endpoint

// readiness
// TODO: Подумать стоит ли добавлять кэширование, может быть overhead
app.MapHealthChecks("/health/ready", new HealthCheckOptions()
{
    Predicate = registration => registration.Tags.Contains("ready"),
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";

        var response = new
        {
            status = report.Status.ToString(),
            totalDurationMs = report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                duration = e.Value.Duration.TotalMilliseconds,
                error = e.Value.Exception?.Message
            })
        };

        await context.Response.WriteAsJsonAsync(response);
    },
    ResultStatusCodes =
    {
        [HealthStatus.Healthy] = StatusCodes.Status200OK,
        [HealthStatus.Degraded] = StatusCodes.Status200OK,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    }
}).ShortCircuit();

app.MapHealthChecks("/health/live", new HealthCheckOptions()
{
    Predicate = _ => false,
    ResultStatusCodes =
    {
        [HealthStatus.Healthy] = StatusCodes.Status200OK,
        [HealthStatus.Degraded] = StatusCodes.Status200OK,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    }
}).ShortCircuit();

#endregion

await app.RunAsync();
