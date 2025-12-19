using DotNetEnv;
using FindThatBook.Api.Constants;
using FindThatBook.Api.Models;
using FindThatBook.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Load .env file if it exists (supports comments, quoted values, etc.)
var envPath = Path.Combine(Directory.GetCurrentDirectory(), "..", "..", ".env");
if (File.Exists(envPath))
{
    Env.Load(envPath);
}

// Configure options
builder.Services.Configure<LocalLLMOptions>(builder.Configuration.GetSection("LocalLLM"));

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Find That Book API", Version = "v1" });
});

// Register HttpClient for Open Library
builder.Services.AddHttpClient<IOpenLibraryService, OpenLibraryService>(client =>
{
    client.BaseAddress = new Uri(OpenLibraryConstants.BaseUrl);
    client.DefaultRequestHeaders.Add("User-Agent", "FindThatBook/1.0");
});

// Register services
// Use local LLM instead of Gemini (no rate limits!)
builder.Services.AddHttpClient<IQueryExtractionService, LocalLLMService>(client =>
{
    // URL is set from config in LocalLLMService constructor
    client.Timeout = TimeSpan.FromSeconds(60);
});
builder.Services.AddScoped<IBookMatchingService, BookMatchingService>();

// Add CORS for frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowFrontend");
app.MapControllers();

app.Run();
