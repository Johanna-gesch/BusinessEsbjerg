using API;
using API.BackgroundTasks;
using Infra;
using LinqToDB;
using LinqToDB.AspNet;

var builder = WebApplication.CreateBuilder(args);

// Register the database context with dependency injection.
builder.Services.AddLinqToDBContext<MyDatabaseConnection>((provider, options) =>
        options.UsePostgreSQL(
            builder.Configuration["DB"]
            ?? throw new InvalidOperationException("Missing DB configuration")
        )
        //.UseInterceptor(new QueryInterceptor())
);

builder.Services.ConfigureDomainServices(
    builder.Configuration["JwtSecret"]
    ?? throw new InvalidOperationException("JwtSecret is missing"));


builder.Services.AddScoped<MySeeder>();
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();

builder.Services.AddHostedService<EarningsBackgroundService>();
builder.Services.AddHostedService<ReservedTransactionBackgroundService>();

builder.Services.AddControllers();

builder.Services.AddProblemDetails();

var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseCors(config => config.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin().SetIsOriginAllowed(_ => true));
app.UseAuthentication();
app.UseAuthorization();
app.UseOpenApi();
app.UseSwaggerUi();



if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();

    var seeder = scope.ServiceProvider.GetRequiredService<MySeeder>();
    seeder.Seed();
}
else
{
    using var scope = app.Services.CreateScope();

    var seeder = scope.ServiceProvider.GetRequiredService<MySeeder>();
    seeder.SeedForTests();
}

app.MapControllers();

app.Run();


public partial class Program { }