using AssetManagerQuotesApi.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddMemoryCache();
builder.Services.AddHealthChecks();

builder.Services.AddHttpClient<IQuoteProvider, YahooFinanceQuoteProvider>(client =>
{
    client.BaseAddress = new Uri("https://query1.finance.yahoo.com/");
    client.Timeout = TimeSpan.FromSeconds(5);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; AssetManagerQuotesApi/1.0)");
});

builder.Services.AddScoped<IQuoteService, QuoteService>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.Title = "AssetManager Quotes API";
    });
}

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();
