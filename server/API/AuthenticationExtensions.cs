using System.Text;
using Infra.Entities.HolidayTracking.Requests;
using Infra.Repositories;
using Infra.Repositories.HolidayRepos;
using Infra.Repositories.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using NSwag;
using NSwag.Generation.Processors.Security;
using Service;
using Service.HolidayServices;
using Service.HolidayServices.Accounts;
using Service.HolidayServices.Earnings;
using Service.Security;


namespace API;

public static class AuthenticationExtensions
{
    public static IServiceCollection ConfigureDomainServices(
        this IServiceCollection services,
        string jwtSecret)
    {
        services.AddScoped<IPasswordHasher, Argon2PasswordHasher>();
        services.AddScoped<ITokenService, TokenService>();
        
        services.AddScoped<UserService>();
        services.AddScoped<IUserRepo, UserRepo>();

        services.AddScoped<ICalendarDayRepo, CalendarDayRepo>();
        services.AddScoped<CalendarDayService>();
        
        services.AddScoped<IWorkScheduleRepo, WorkScheduleRepo>();
        services.AddScoped<WorkScheduleService>();
        
        services.AddScoped<AccountOverviewService>();
        services.AddScoped<IAccountOverviewRepo, AccountOverviewRepo>();
        
        services.AddScoped<AccountService>();
        services.AddScoped<IAccountRepo, AccountRepo>();
        
        services.AddScoped<EarningService>();
        services.AddScoped<EarningCalculator>();
        services.AddScoped<IEarningRepo, EarningRepo>();

        services.AddScoped<SharedCalendarService>();
        services.AddScoped<ISharedCalendarRepo, SharedCalendarRepo>();
      
        services.AddScoped<TransactionService>();
        services.AddScoped<ITransactionRepo, TransactionRepo>();

        services.AddScoped<RequestService>();
        services.AddScoped<IRequestRepo, RequestRepo>();
        
        services.AddScoped<TransferService>();
        services.AddScoped<ITransferRequestRepo, TransferRequestRepo>();

        services.AddScoped<HolidayBalanceService>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        
        services.AddScoped<IAuthenticationService, AuthenticationService>();

        services.AddScoped<ReservedTransactionService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = "security-api",

                    ValidateAudience = true,
                    ValidAudience = "security-api",

                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtSecret))
                };
                
                
            });

        services.AddOpenApiDocument(settings =>
        {
            settings.SchemaSettings.SchemaProcessors.Add(
                new RequireNotNullableSchemaProcessor());

            settings.AddSecurity("JWT", Enumerable.Empty<string>(), new OpenApiSecurityScheme
            {
                Type = OpenApiSecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Text: Bearer {your JWT-token}"
            });
            settings.OperationProcessors.Add(
                new AspNetCoreOperationSecurityScopeProcessor("JWT"));
        });
        services.AddAuthorization();

        return services;

    }
}