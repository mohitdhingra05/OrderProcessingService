using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace OrderProcessingService.Infrastructure.Messaging;

public sealed class RabbitMqSettings
{
    public const string SectionName = "RabbitMQ";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string Username { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string ExchangeName { get; set; } = "orders.exchange";
    public string RoutingKey { get; set; } = "orders.created";
}

public interface IMessagePublisher
{
    Task PublishAsync<T>(T message, CancellationToken ct = default) where T : class;
}

public sealed class RabbitMqPublisher : IMessagePublisher, IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<RabbitMqPublisher> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public RabbitMqPublisher(RabbitMqSettings settings, ILogger<RabbitMqPublisher> logger)
    {
        _settings = settings;
        _logger = logger;

        var factory = new ConnectionFactory
        {
            HostName = settings.Host,
            Port = settings.Port,
            UserName = settings.Username,
            Password = settings.Password,
            DispatchConsumersAsync = true
        };

        _connection = factory.CreateConnection("order-processing-service");
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare(
            exchange: settings.ExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            arguments: null);
    }

    public Task PublishAsync<T>(T message, CancellationToken ct = default) where T : class
    {
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message, JsonOptions));
        var props = _channel.CreateBasicProperties();

        props.ContentType = "application/json";
        props.DeliveryMode = 2;
        props.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        props.Type = typeof(T).Name;
        props.MessageId = Guid.NewGuid().ToString();

        _channel.BasicPublish(
            exchange: _settings.ExchangeName,
            routingKey: _settings.RoutingKey,
            mandatory: false,
            basicProperties: props,
            body: body);

        _logger.LogInformation(
            "Published {EventType} → exchange={Exchange} routingKey={RoutingKey}",
            typeof(T).Name, _settings.ExchangeName, _settings.RoutingKey);

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        if (_channel.IsOpen) _channel.Close();
        if (_connection.IsOpen) _connection.Close();
    }
}