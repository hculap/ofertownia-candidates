using System.Text.Json;
using System.Text.Json.Serialization;
using Dapper;
using Npgsql;
using Ofertownia.Candidates;
using Ofertownia.Candidates.Api.Endpoints;
using Ofertownia.Candidates.Api.Handlers;
using Ofertownia.Candidates.Api.Http;
using Ofertownia.Candidates.Consents;
using Ofertownia.Candidates.Database;
using Ofertownia.Candidates.Profiles;
using Ofertownia.Candidates.Retention;
using Ofertownia.Candidates.Seeding;

DefaultTypeMap.MatchNamesWithUnderscores = true;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = PolishProblemTitles.Apply);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(sp =>
    NpgsqlDataSource.Create(sp.GetRequiredService<IConfiguration>().GetDatabaseConnectionString()));
builder.Services.AddDatabaseMigrations();

builder.Services.AddSingleton<CandidatesRepository>();
builder.Services.AddSingleton<ConsentsRepository>();
builder.Services.AddSingleton<ProfileValidator>();

builder.Services.Configure<RetentionOptions>(builder.Configuration.GetSection(RetentionOptions.SectionName));
builder.Services.AddScoped<ProfileRetention>();

builder.Services.Configure<SeedOptions>(builder.Configuration.GetSection(SeedOptions.SectionName));
builder.Services.AddSingleton<SeedLoader>();

builder.Services.AddScoped<HealthHandler>();
builder.Services.AddScoped<ProfileHandler>();
builder.Services.AddScoped<ConsentsHandler>();
builder.Services.AddScoped<InternalHandler>();
builder.Services.AddScoped<RetentionHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.Services.MigrateDatabase();
await app.Services.GetRequiredService<SeedLoader>().LoadAsync(app.Lifetime.ApplicationStopping);

app.MapHealthEndpoints();
app.MapProfileEndpoints();
app.MapConsentsEndpoints();
app.MapInternalEndpoints();
app.MapAdminEndpoints();

app.Run();

public partial class Program;
