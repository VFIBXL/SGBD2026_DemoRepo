using PubsCourse.Application;
using PubsCourse.Application.Authors;
using PubsCourse.Infrastructure.Authors;
using PubsCourse.Infrastructure.Shared;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Section "Database" de appsettings.json → DatabaseOptions, injectable via IOptions<DatabaseOptions>.
// ValidateOnStart : l'API refuse de démarrer si la configuration est invalide (plutôt qu'à la 1re requête).
builder.Services.AddOptions<DatabaseOptions>()
    .BindConfiguration(DatabaseOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();

// Port (Application) → Use case (Application)
builder.Services.AddApplication();

// Port (Application) → Adaptateur (Infrastructure)
builder.Services.AddScoped<IAuthorRepository, DapperAuthorRepository>();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
