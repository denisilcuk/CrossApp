using System.Text.Json;
using Api.Endpoints;
using Api.Errors;
using Core.Abstractions;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
// Єдиний формат: JSON у camelCase, усі помилки — ProblemDetails (RFC 9457).
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>(); // DomainException -> 409, ArgumentException -> 400
// Тіло, яке не розбирається (порожнє, "quantity":"abc"), — 400, а не виняток, що став би 500.
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);

// Рядок підключення з конфігурації; відносний шлях — від каталогу застосунку, не від cwd.
var raw = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var csb = new SqliteConnectionStringBuilder(raw);
if (!Path.IsPathRooted(csb.DataSource))
{
    var full = Path.Combine(builder.Environment.ContentRootPath, csb.DataSource);
    Directory.CreateDirectory(Path.GetDirectoryName(full)!);
    csb.DataSource = full;
}

// CORS потрібен браузерним клієнтам з іншим origin (Blazor WebAssembly); InteractiveServer викликає Api з сервера.
var webOrigin = builder.Configuration["Cors:WebOrigin"] ?? "http://localhost:5090";
builder.Services.AddCors(o => o.AddPolicy("web", p => p.WithOrigins(webOrigin).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(csb.ConnectionString));
builder.Services.AddScoped<ICatalogStore, EfCatalogStore>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // У Development схема оновлюється при старті; у Production — командою dotnet ef database update.
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors("web"); // до маршрутів

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                                   // /openapi/v1.json
    app.MapScalarApiReference(o => o.ExpandAllTags());  // /scalar/v1
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapProducts();

app.Run();
