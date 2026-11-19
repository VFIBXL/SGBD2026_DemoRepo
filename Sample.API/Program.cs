using Sample.API.ExceptionHandling;
using Sample.Application;
using Sample.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.Configure<DatabaseOptions>(builder.Configuration.GetSection("Database"));


builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Register the ProductService and ProductRepository
builder.Services.AddScoped<IProductRepository, AdoNetProductRepository>();
//builder.Services.AddScoped<IProductRepository, FakeProductRepository>();
//builder.Services.AddKeyedScoped<IProductRepository, AdoNetProductRepository>("adonet");
//builder.Services.AddKeyedScoped<IProductRepository, FakeProductRepository>("fake");

builder.Services.AddScoped<IProductService, ProductService>();

var app = builder.Build();

// Doit être le premier middleware pour intercepter les exceptions de tout le pipeline.
app.UseExceptionHandler();
app.UseStatusCodePages(); // 404/405 "vides" → ProblemDetails aussi

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
