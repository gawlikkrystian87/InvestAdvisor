using System.Security.Cryptography;
using InvestAdvisor.Infrastructure.Persistence;
using InvestAdvisor.Infrastructure.Imports;
using InvestAdvisor.Infrastructure.Imports.Brokers.Xtb;
using InvestAdvisor.Application.Imports;
using InvestAdvisor.Server.Imports;
using InvestAdvisor.Server.Auth;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.StaticFiles;

var builder = WebApplication.CreateBuilder(args);

var databaseProvider = builder.Configuration["InvestAdvisor:Database:Provider"];
var connectionString = builder.Configuration.GetConnectionString("Default");
var passwordFile = builder.Configuration["InvestAdvisor:Database:PasswordFile"];
if (!string.IsNullOrWhiteSpace(passwordFile)
    && !string.IsNullOrWhiteSpace(connectionString))
{
    var password = await File.ReadAllTextAsync(passwordFile);
    var passwordBuilder = new Npgsql.NpgsqlConnectionStringBuilder(connectionString)
    {
        Password = password.Trim()
    };
    connectionString = passwordBuilder.ConnectionString;
}

if (!string.Equals(databaseProvider, "InMemory", StringComparison.OrdinalIgnoreCase)
    && string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("ConnectionStrings:Default is required.");
}

if (string.Equals(databaseProvider, "InMemory", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddDbContext<OwnerDbContext>(options =>
        options.UseInMemoryDatabase("OwnerAuthenticationTests"));
}
else
{
    builder.Services.AddDbContext<OwnerDbContext>(options =>
        options.UseNpgsql(connectionString));
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<XtbTransactionImporter>();
builder.Services.AddScoped<IImportWorkflow, ImportWorkflowService>();
builder.Services.AddScoped<ImportJobProcessor>();
if (!string.Equals(databaseProvider, "InMemory", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddHostedService<ImportJobBackgroundService>();

builder.Services
    .AddIdentityCore<OwnerUser>(options =>
    {
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<OwnerDbContext>()
    .AddSignInManager();

builder.Services.AddSingleton<PostgresTicketStore>();
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddCookie(IdentityConstants.ApplicationScheme, options =>
    {
        options.Cookie.Name = "InvestAdvisor.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy =
            builder.Environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            else
                context.Response.Redirect(context.RedirectUri);

            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
            else
                context.Response.Redirect(context.RedirectUri);

            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddAntiforgery();
builder.Services.AddScoped<AntiforgeryEndpointFilter>();
builder.Services
    .AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
    .Configure<PostgresTicketStore>((options, store) => options.SessionStore = store);
builder.Services.Configure<IdentityPasskeyOptions>(options =>
{
    options.ServerDomain = builder.Configuration["InvestAdvisor:Auth:ServerDomain"];
    options.AuthenticatorTimeout = TimeSpan.FromMinutes(3);
    options.ChallengeSize = 64;
    options.UserVerificationRequirement = "required";
    options.ResidentKeyRequirement = "preferred";
    options.ValidateOrigin = context =>
    {
        var allowedOrigin = builder.Configuration["InvestAdvisor:Auth:AllowedOrigin"];
        if (string.IsNullOrWhiteSpace(allowedOrigin))
        {
            return ValueTask.FromResult(true);
        }

        return ValueTask.FromResult(
            string.Equals(context.Origin, allowedOrigin, StringComparison.OrdinalIgnoreCase));
    };
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<OwnerDbContext>();
    await DatabaseInitialization.ApplyMigrationsAsync(
        dbContext,
        CancellationToken.None);
}

app.Use(async (context, next) =>
{
    if (HttpMethods.IsPost(context.Request.Method)
        || HttpMethods.IsPut(context.Request.Method)
        || HttpMethods.IsPatch(context.Request.Method)
        || HttpMethods.IsDelete(context.Request.Method))
    {
        var origin = context.Request.Headers.Origin.ToString();
        if (!string.IsNullOrWhiteSpace(origin)
            && !string.Equals(
                origin,
                $"{context.Request.Scheme}://{context.Request.Host}",
                StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
    }

    await next();
});

app.UseDefaultFiles();
var staticFileTypes = new FileExtensionContentTypeProvider();
staticFileTypes.Mappings[".dat"] = "application/octet-stream";
staticFileTypes.Mappings[".wasm"] = "application/wasm";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = staticFileTypes
});
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapImportEndpoints();

var auth = app.MapGroup("/auth");

auth.MapGet("/owner", async (UserManager<OwnerUser> userManager) =>
{
    var owner = await userManager.Users.SingleOrDefaultAsync();
    return Results.Ok(new { configured = owner is not null });
});

auth.MapGet("/csrf", (HttpContext context, IAntiforgery antiforgery) =>
{
    var tokens = antiforgery.GetAndStoreTokens(context);
    return Results.Ok(new
    {
        headerName = tokens.HeaderName,
        token = tokens.RequestToken
    });
});

auth.MapPost("/bootstrap/options", async (
    BootstrapOptionsRequest request,
    HttpContext context,
    IConfiguration configuration,
    OwnerDbContext dbContext,
    UserManager<OwnerUser> userManager,
    SignInManager<OwnerUser> signInManager,
    IDataProtectionProvider dataProtectionProvider) =>
{
    var bootstrapCode = configuration["InvestAdvisor:Auth:BootstrapCode"];
    var providedCodeHash = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(request.Code ?? string.Empty));
    var configuredCodeHash = SHA256.HashData(
        System.Text.Encoding.UTF8.GetBytes(bootstrapCode ?? string.Empty));
    if (string.IsNullOrWhiteSpace(bootstrapCode)
        || !CryptographicOperations.FixedTimeEquals(providedCodeHash, configuredCodeHash))
    {
        await Task.Delay(Random.Shared.Next(50, 150));
        return Results.Unauthorized();
    }

    if (await userManager.Users.AnyAsync())
    {
        return Results.Conflict();
    }

    var owner = new OwnerUser
    {
        Id = Guid.NewGuid().ToString("N"),
        UserName = "owner",
        NormalizedUserName = "OWNER"
    };

    var createResult = await userManager.CreateAsync(owner);
    if (!createResult.Succeeded)
    {
        return Results.BadRequest("Owner setup failed.");
    }

    var optionsJson = await signInManager.MakePasskeyCreationOptionsAsync(new()
    {
        Id = await userManager.GetUserIdAsync(owner),
        Name = "owner",
        DisplayName = "Owner"
    });

    var protector = dataProtectionProvider
        .CreateProtector("InvestAdvisor.Passkeys.Bootstrap.v1");
    context.Response.Cookies.Append(
        "InvestAdvisor.PasskeyBootstrap",
        protector.Protect(owner.Id),
        new CookieOptions
        {
            HttpOnly = true,
            Secure = !context.Request.IsHttps ? false : true,
            SameSite = SameSiteMode.Strict,
            MaxAge = TimeSpan.FromMinutes(5)
        });

    return TypedResults.Content(optionsJson, "application/json");
}).AddEndpointFilter<AntiforgeryEndpointFilter>();

auth.MapPost("/bootstrap/register", async (
    PasskeyCredentialRequest request,
    HttpContext context,
    UserManager<OwnerUser> userManager,
    SignInManager<OwnerUser> signInManager,
    IDataProtectionProvider dataProtectionProvider) =>
{
    if (!context.Request.Cookies.TryGetValue("InvestAdvisor.PasskeyBootstrap", out var protectedOwnerId))
    {
        return Results.BadRequest("No passkey setup is underway.");
    }

    context.Response.Cookies.Delete("InvestAdvisor.PasskeyBootstrap");

    string ownerId;
    try
    {
        ownerId = dataProtectionProvider
            .CreateProtector("InvestAdvisor.Passkeys.Bootstrap.v1")
            .Unprotect(protectedOwnerId);
    }
    catch (CryptographicException)
    {
        return Results.BadRequest("Passkey setup state is invalid.");
    }

    var owner = await userManager.FindByIdAsync(ownerId);
    if (owner is null)
    {
        return Results.BadRequest("Owner setup state is invalid.");
    }

    var attestationResult =
        await signInManager.PerformPasskeyAttestationAsync(request.CredentialJson);
    if (!attestationResult.Succeeded)
    {
        await userManager.DeleteAsync(owner);
        return Results.BadRequest("Passkey registration failed.");
    }

    if (!string.Equals(attestationResult.UserEntity.Id, ownerId, StringComparison.Ordinal))
    {
        await userManager.DeleteAsync(owner);
        return Results.BadRequest("Passkey is not registered to the owner.");
    }

    var addResult = await userManager.AddOrUpdatePasskeyAsync(owner, attestationResult.Passkey);
    if (!addResult.Succeeded)
    {
        await userManager.DeleteAsync(owner);
        return Results.BadRequest("Passkey registration failed.");
    }

    await signInManager.SignInAsync(owner, isPersistent: false);
    await userManager.ResetAccessFailedCountAsync(owner);
    return Results.Ok();
}).AddEndpointFilter<AntiforgeryEndpointFilter>();

auth.MapPost("/passkey/options", async (
    SignInManager<OwnerUser> signInManager,
    UserManager<OwnerUser> userManager) =>
{
    var owner = await userManager.Users.SingleOrDefaultAsync();
    if (owner is null)
    {
        return Results.NotFound();
    }

    if (await userManager.IsLockedOutAsync(owner))
    {
        return Results.Conflict("Authentication is temporarily locked.");
    }

    var optionsJson = await signInManager.MakePasskeyRequestOptionsAsync(owner);
    return TypedResults.Content(optionsJson, "application/json");
}).AddEndpointFilter<AntiforgeryEndpointFilter>();

auth.MapPost("/passkey/login", async (
    PasskeyCredentialRequest request,
    SignInManager<OwnerUser> signInManager,
    UserManager<OwnerUser> userManager) =>
{
    var owner = await userManager.Users.SingleOrDefaultAsync();
    if (owner is null)
    {
        return Results.Unauthorized();
    }

    if (await userManager.IsLockedOutAsync(owner))
    {
        return Results.Conflict("Authentication is temporarily locked.");
    }

    var result = await signInManager.PasskeySignInAsync(request.CredentialJson);
    if (!result.Succeeded)
    {
        await userManager.AccessFailedAsync(owner);
        return Results.Unauthorized();
    }

    await userManager.ResetAccessFailedCountAsync(owner);
    return Results.Ok();
}).AddEndpointFilter<AntiforgeryEndpointFilter>();

auth.MapPost("/logout", async (SignInManager<OwnerUser> signInManager) =>
{
    await signInManager.SignOutAsync();
    return Results.Ok();
}).RequireAuthorization().AddEndpointFilter<AntiforgeryEndpointFilter>();

auth.MapGet("/me", (HttpContext context) =>
    context.User.Identity?.IsAuthenticated == true
        ? Results.Ok(new { authenticated = true })
        : Results.Ok(new { authenticated = false }))
    .AllowAnonymous();

app.MapFallbackToFile("index.html");

app.Run();

public partial class Program
{
}

public sealed record BootstrapOptionsRequest(string? Code);

public sealed record PasskeyCredentialRequest(string CredentialJson);

public sealed class AntiforgeryEndpointFilter(IAntiforgery antiforgery)
    : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            return Results.BadRequest("Invalid anti-forgery token.");
        }

        return await next(context);
    }
}
