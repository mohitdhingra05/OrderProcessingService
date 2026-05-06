using OrderProcessingService.Application.Services;
using OrderProcessingService.Infrastructure.Caching;
using OrderProcessingService.Infrastructure.Messaging;
using OrderProcessingService.Infrastructure.Persistence;
using OrderProcessingService.Infrastructure.Seeding;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// ── Settings binding ─────────────────────────────────────────────────────────
var mongoSettings = builder.Configuration
    .GetSection(MongoDbSettings.SectionName)
    .Get<MongoDbSettings>()
    ?? throw new InvalidOperationException("MongoDB settings are missing.");

var rabbitSettings = builder.Configuration
    .GetSection(RabbitMqSettings.SectionName)
    .Get<RabbitMqSettings>()
    ?? throw new InvalidOperationException("RabbitMQ settings are missing.");

builder.Services.AddSingleton(mongoSettings);
builder.Services.AddSingleton(rabbitSettings);

// ── MongoDB ──────────────────────────────────────────────────────────────────
builder.Services.AddSingleton<MongoDbContext>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();

// ── Redis ─────────────────────────────────────────────────────────────────────
var redisConnection = builder.Configuration.GetConnectionString("Redis")
    ?? throw new InvalidOperationException("Redis connection string is missing.");

builder.Services.AddSingleton<IConnectionMultiplexer>(
    _ => ConnectionMultiplexer.Connect(redisConnection));
builder.Services.AddScoped<ICacheService, RedisCacheService>();

// ── RabbitMQ ─────────────────────────────────────────────────────────────────
builder.Services.AddSingleton<IMessagePublisher, RabbitMqPublisher>();

// ── Application services ─────────────────────────────────────────────────────
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<DatabaseSeeder>();

// ── API infrastructure ────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Order Processing Service", Version = "v1" });
});

var app = builder.Build();

// ── Database seeding ──────────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    await seeder.SeedAsync();
}

// ── Middleware pipeline ───────────────────────────────────────────────────────
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Order Processing Service v1");
    c.RoutePrefix = string.Empty;
});

app.MapControllers();

app.Run();

public partial class Program { }