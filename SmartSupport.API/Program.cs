using SmartSupport.Core.Interfaces;
using SmartSupport.Core.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Smart Support API", Version = "v1" });
});

// CORS для фронтенда
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://127.0.0.1:5500", "http://localhost:5000")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// РЕГИСТРАЦИЯ СЕРВИСОВ - ВСЕ КАК SCOPED
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddScoped<IClassificationService, ClassificationService>();
builder.Services.AddScoped<ITemplateService, TemplateService>();

// ✅ Добавляем HttpClient для PythonAIService с базовым адресом
builder.Services.AddHttpClient<IAISupportService, PythonAIService>(client =>
{
    client.BaseAddress = new Uri("http://ai-service:8000"); // имя контейнера из docker-compose
    client.Timeout = TimeSpan.FromMinutes(3);
});

// Логирование
builder.Services.AddLogging(loggingBuilder =>
{
    loggingBuilder.AddConsole();
    loggingBuilder.AddDebug();
});

// Для Docker
builder.WebHost.UseUrls("http://*:80");

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Smart Support API v1");
    });
}

// Логирование запросов
app.Use(async (context, next) =>
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogInformation($"📥 Incoming request: {context.Request.Method} {context.Request.Path}");
    await next();
    logger.LogInformation($"📤 Response: {context.Response.StatusCode}");
});

app.UseStaticFiles();
app.UseCors("AllowFrontend");
app.UseAuthorization();
app.MapControllers();
app.MapFallbackToFile("index.html");

// Health check endpoint
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", timestamp = DateTime.UtcNow }));

// Глобальная обработка ошибок
app.UseExceptionHandler(exceptionHandlerApp =>
{
    exceptionHandlerApp.Run(async context =>
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        var exception = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;

        logger.LogError(exception, "❌ Global exception handler caught an exception");

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsJsonAsync(new
        {
            Success = false,
            Message = "An internal server error occurred",
            Details = app.Environment.IsDevelopment() ? exception?.Message : null
        });
    });
});

// Health check для AI сервиса
app.MapGet("/health/ai", async (IAISupportService aiService) =>
{
    try
    {
        var testResult = await aiService.ProcessQueryAsync("test");
        return Results.Ok(new { status = "AI Service Healthy", timestamp = DateTime.UtcNow });
    }
    catch (Exception ex)
    {
        return Results.Problem($"AI Service Unhealthy: {ex.Message}");
    }
});

Console.WriteLine("🚀 Starting Smart Support API...");
Console.WriteLine($"🔧 Environment: {app.Environment.EnvironmentName}");
Console.WriteLine($"🌐 URLs: http://*:80");

app.Run();
