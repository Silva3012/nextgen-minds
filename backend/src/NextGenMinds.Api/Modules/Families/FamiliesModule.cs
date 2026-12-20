using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Families.Auth;
using NextGenMinds.Api.Modules.Families.Authorization;
using NextGenMinds.Api.Modules.Families.Children;
using NextGenMinds.Api.Modules.Families.ChildSessions;
using NextGenMinds.Api.Modules.Families.KidMode;
using NextGenMinds.Api.Modules.Families.Model;
using NextGenMinds.Api.Modules.Families.Persistence;
using NextGenMinds.Api.Modules.Families.Privacy;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Privacy;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Families;

public static class FamiliesModule
{
    public const string ApplicationName = "NextGenMinds";
    private const string _cookieName = "ngm.adult";

    public static IServiceCollection AddFamiliesModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ICurrentUser, HttpCurrentUser>();

        // A save that would create rows for a deleted family is refused with 401 (D-032 window); see FamilyMustExistInterceptor.
        services.AddSingleton<FamilyMustExistInterceptor>();
        services.AddExceptionHandler<FamilyNoLongerExistsHandler>();

        // Cookie keys live in PostgreSQL so sign-ins survive restarts and scale-to-zero (D-020).
        services.AddDataProtection()
            .SetApplicationName(ApplicationName)
            .PersistKeysToDbContext<AppDbContext>();

        services.AddIdentityCore<Adult>(options =>
            {
                // UserName is the email, which SignUpValidator already checks; Identity's default
                // character list would reject valid addresses such as o'brien@example.com.
                options.User.AllowedUserNameCharacters = string.Empty;
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = PasswordPolicy.MinLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddClaimsPrincipalFactory<AdultClaimsPrincipalFactory>();

        // AddIdentityCore does not register the stamp validator; the cookie below needs it so that
        // a cookie copied before sign-out stops working once the stamp changes.
        services.TryAddScoped<ISecurityStampValidator, SecurityStampValidator<Adult>>();

        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddCookie(IdentityConstants.ApplicationScheme, options =>
            {
                options.Cookie.Name = _cookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromDays(14);
                options.SlidingExpiration = true;
                options.Events.OnValidatePrincipal = SecurityStampValidator.ValidatePrincipalAsync;

                // An API never redirects to a login page: the client reads the status code.
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            })
            // SecurityStampValidator signs this scheme out on rejection, so it must exist (2FA is not used).
            .AddCookie(IdentityConstants.TwoFactorRememberMeScheme)
            // The child cookie: 60 minutes, sliding, only meaningful next to an adult cookie of the same family.
            .AddCookie(ChildSessionAuth.Scheme, options =>
            {
                options.Cookie.Name = ChildSessionAuth.CookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = ChildSessionAuth.Lifetime;
                options.SlidingExpiration = true;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            })
            // The kid-mode marker: persistent and non-sliding with a lifetime far beyond the adult cookie, so a child
            // cannot end it by waiting. It carries a FamilyId claim, so do NOT add this scheme to any policy's
            // AuthenticationSchemes: it would then satisfy policies on its own. KidModeCheck authenticates it explicitly.
            .AddCookie(KidModeAuth.Scheme, options =>
            {
                options.Cookie.Name = KidModeAuth.CookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = KidModeAuth.Lifetime;
                options.SlidingExpiration = false;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });

        services.AddOptions<AuthOptions>()
            .Bind(configuration.GetSection(AuthOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // How often a copied adult cookie is rechecked against the database (D-032); Identity's default is 30 minutes.
        services.AddOptions<SecurityStampValidatorOptions>()
            .Configure<IOptions<AuthOptions>>((options, auth) =>
                options.ValidationInterval = auth.Value.SecurityStampValidationInterval);

        // Secure everywhere except local development over http.
        services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
            .Configure<IWebHostEnvironment>((options, environment) =>
                options.Cookie.SecurePolicy = environment.IsDevelopment()
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always);

        services.AddOptions<CookieAuthenticationOptions>(ChildSessionAuth.Scheme)
            .Configure<IWebHostEnvironment>((options, environment) =>
                options.Cookie.SecurePolicy = environment.IsDevelopment()
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always);

        services.AddOptions<CookieAuthenticationOptions>(KidModeAuth.Scheme)
            .Configure<IWebHostEnvironment>((options, environment) =>
                options.Cookie.SecurePolicy = environment.IsDevelopment()
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always);

        // HttpContext.User only holds the principals of the schemes a policy lists, so each policy names its own.
        // The default policy is the Adult one, so a bare RequireAuthorization() can never admit a child session.
        services.AddAuthorizationBuilder()
            .SetDefaultPolicy(new AuthorizationPolicyBuilder()
                .AddAuthenticationSchemes(IdentityConstants.ApplicationScheme)
                .RequireAuthenticatedUser()
                .RequireClaim(AppClaimTypes.FamilyId)
                .AddRequirements(new NoKidModeRequirement())
                .Build())
            .AddPolicy(AuthPolicies.AdultCookie, policy => policy
                .AddAuthenticationSchemes(IdentityConstants.ApplicationScheme)
                .RequireAuthenticatedUser()
                .RequireClaim(AppClaimTypes.FamilyId))
            .AddPolicy(AuthPolicies.Adult, policy => policy
                .AddAuthenticationSchemes(IdentityConstants.ApplicationScheme)
                .RequireAuthenticatedUser()
                .RequireClaim(AppClaimTypes.FamilyId)
                .AddRequirements(new NoKidModeRequirement()))
            .AddPolicy(AuthPolicies.Child, policy => policy
                .AddAuthenticationSchemes(IdentityConstants.ApplicationScheme, ChildSessionAuth.Scheme)
                .RequireAuthenticatedUser()
                .AddRequirements(new ChildSessionRequirement()));
        services.AddSingleton<IAuthorizationHandler, NoKidModeHandler>();
        services.AddSingleton<IAuthorizationHandler, ChildSessionHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ChildAwareAuthorizationResultHandler>();
        services.AddScoped<ChildSessionCookie>();
        services.AddScoped<KidModeCookie>();
        services.AddScoped<KidModeService>();
        services.AddScoped<ChildSessionService>();
        services.AddSingleton<IPasswordHasher<Child>, PasswordHasher<Child>>();
        services.AddScoped<ChildrenService>();
        services.AddScoped<IFamilyChildren, FamilyChildren>();
        services.AddScoped<ILibraryOwner, LibraryOwner>();
        services.AddScoped<SignUpService>();
        services.AddScoped<AuthService>();
        services.AddScoped<FamiliesDataContributor>();
        services.AddScoped<IFamilyDataExporter>(sp => sp.GetRequiredService<FamiliesDataContributor>());
        services.AddScoped<IFamilyDataEraser>(sp => sp.GetRequiredService<FamiliesDataContributor>());
        services.AddScoped<FamilyPrivacyService>();
        return services;
    }
}
