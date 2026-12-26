using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Piccino.Data;
using Piccino.Services;
using Scalar.AspNetCore;

if (Directory.Exists(Path.Combine(AppContext.BaseDirectory, "wwwroot")))
{
    Directory.SetCurrentDirectory(AppContext.BaseDirectory);
}

var builder = WebApplication.CreateBuilder(args);

var databasePath = builder.Configuration["DatabasePath"] ?? Path.Combine(
    Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "Piccino", "piccino.db");
var connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString();

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false)));
builder.Services.AddOpenApi();
builder.Services.AddDbContext<PiccinoDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<LinkService>();
builder.Services.AddScoped<TagService>();
builder.Services.AddScoped<GroupService>();
builder.Services.AddScoped<BackupService>();
builder.Services.AddSingleton<Shortcuts>();
builder.Services.AddSingleton<Browser>();

var app = builder.Build();

Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath))!);
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<PiccinoDbContext>().Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options
        .DisableDefaultFonts()
        .DisableTelemetry()
        .DisableAgent());
}

app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache"
});
app.MapControllers();

var openBrowser = app.Configuration.GetValue<bool>("OpenBrowser");
var url = app.Configuration["Urls"]!;
var browser = app.Services.GetRequiredService<Browser>();

try
{
    app.Start();
}
catch (IOException) when (openBrowser)
{
    browser.OpenWindow(url);
    return;
}

if (openBrowser)
{
    Console.WriteLine("Piccino is running. Close this window to stop it.");
    browser.OpenWindow(url);
}

app.WaitForShutdown();
