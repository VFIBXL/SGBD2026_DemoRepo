using Pubs.API.ExceptionHandling;
using Pubs.Application;
using Pubs.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Gestion d'erreurs globalisée : ProblemDetails + un handler unique.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Chaque couche enregistre ses propres services.
builder.Services.AddApplication();                         // use cases
builder.Services.AddInfrastructure(builder.Configuration); // Dapper + SQL Server

var app = builder.Build();

// Doit être le PREMIER middleware pour intercepter les exceptions de tout le pipeline.
app.UseExceptionHandler();
app.UseStatusCodePages(); // les 404/405 "vides" (route inconnue) deviennent aussi des ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();
