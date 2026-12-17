using EnglishBridge.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEnglishBridge(builder.Configuration);

var app = builder.Build();
app.UseEnglishBridge();
await app.InitializeDatabaseAsync();
await app.RunAsync();
