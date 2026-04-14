using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;


public class MetricData
{
    public string MetricName { get; }
    public double Value { get; }
    public double Threshold { get; }
    public DateTime Timestamp { get; }

    public MetricData(string metricName, double value, double threshold, DateTime timestamp)
    {
        MetricName = metricName ?? throw new ArgumentNullException(nameof(metricName));
        Value = value;
        Threshold = threshold;
        Timestamp = timestamp;
    }

    public override string ToString() => $"{MetricName}: {Value} (порог {Threshold})";
}

public class MetricEventArgs : EventArgs
{
    public string EventType { get; }
    public MetricData Data { get; }

    public MetricEventArgs(string eventType, MetricData data)
    {
        EventType = eventType ?? throw new ArgumentNullException(nameof(eventType));
        Data = data ?? throw new ArgumentNullException(nameof(data));
    }
}


public delegate void MetricEventHandler(MetricEventArgs e);


public interface IFormatStrategy
{
    string Format(string message, DateTime timestamp);
}

public class TextFormatStrategy : IFormatStrategy
{
    public string Format(string message, DateTime timestamp) =>
        $"[{timestamp:yyyy-MM-dd HH:mm:ss}] {message}";
}

public class JsonFormatStrategy : IFormatStrategy
{
    public string Format(string message, DateTime timestamp) =>
        $"{{\"timestamp\":\"{timestamp:O}\",\"message\":\"{message}\"}}";
}

public class HtmlFormatStrategy : IFormatStrategy
{
    public string Format(string message, DateTime timestamp) =>
        $"<div><strong>{timestamp:yyyy-MM-dd HH:mm:ss}</strong> <span style='color:red'>{message}</span></div>";
}


public abstract class EventHandlerBase
{
    protected IFormatStrategy _formatStrategy;

    protected EventHandlerBase(IFormatStrategy strategy)
    {
        _formatStrategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
    }


    public void SetStrategy(IFormatStrategy strategy)
    {
        _formatStrategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
    }


    public void ProcessEvent(MetricEventArgs e)
    {

        string formattedMessage = FormatMessage(e.EventType, e.Data);
        SendMessage(formattedMessage);
        LogResult();
    }


    protected abstract string FormatMessage(string eventType, MetricData data);
    protected abstract void SendMessage(string formattedMessage);

    protected virtual void LogResult()
    {
    }
}


public class ConsoleHandler : EventHandlerBase
{
    public ConsoleHandler(IFormatStrategy strategy) : base(strategy) { }

    protected override string FormatMessage(string eventType, MetricData data)
    {
        string rawMessage = $"[СОБЫТИЕ: {eventType}] {data.MetricName} = {data.Value} (порог {data.Threshold})";
        return _formatStrategy.Format(rawMessage, data.Timestamp);
    }

    protected override void SendMessage(string formattedMessage)
    {
        Console.WriteLine(formattedMessage);
    }

    protected override void LogResult()
    {
        Console.WriteLine("   -> Уведомление отправлено в консоль.");
    }
}

public class FileHandler : EventHandlerBase
{
    private readonly string _filePath;

    public FileHandler(string filePath, IFormatStrategy strategy) : base(strategy)
    {
        _filePath = filePath;
    }

    protected override string FormatMessage(string eventType, MetricData data)
    {
        string rawMessage = $"[EVENT: {eventType}] {data.MetricName} = {data.Value} (threshold {data.Threshold})";
        return _formatStrategy.Format(rawMessage, data.Timestamp);
    }

    protected override void SendMessage(string formattedMessage)
    {
        File.AppendAllText(_filePath, formattedMessage + Environment.NewLine);
    }

    protected override void LogResult()
    {
        Console.WriteLine($"   -> Уведомление записано в файл: {_filePath}");
    }
}

public class EmailHandler : EventHandlerBase
{
    private readonly string _emailAddress;

    public EmailHandler(string emailAddress, IFormatStrategy strategy) : base(strategy)
    {
        _emailAddress = emailAddress;
    }

    protected override string FormatMessage(string eventType, MetricData data)
    {
        string rawMessage = $"[ALERT] {eventType}: {data.MetricName} = {data.Value} (threshold {data.Threshold})";
        return _formatStrategy.Format(rawMessage, data.Timestamp);
    }

    protected override void SendMessage(string formattedMessage)
    {
        Console.WriteLine($"   -> [ИМИТАЦИЯ EMAIL] Отправлено на {_emailAddress}: {formattedMessage}");
    }

    protected override void LogResult()
    {
        Console.WriteLine($"   -> Email уведомление отправлено.");
    }
}


public class EventMonitor
{

    public event MetricEventHandler? OnMetricExceeded;

    public void CheckMetric(string metricName, double value, double threshold)
    {
        Console.WriteLine($"[Monitor] Проверка {metricName}: значение={value}, порог={threshold}");

        if (value > threshold)
        {

            var data = new MetricData(metricName, value, threshold, DateTime.Now);
            var args = new MetricEventArgs($"{metricName}_Exceeded", data);


            OnMetricExceeded?.Invoke(args);
        }
        else
        {
            Console.WriteLine($"[Monitor] Значение в пределах нормы, событие не генерируется.");
        }
    }
}


class Program
{
    static void Main()
    {
        Console.WriteLine("=== Система мониторинга и оповещения ===\n");


        var monitor = new EventMonitor();
        var textStrategy = new TextFormatStrategy();
        var jsonStrategy = new JsonFormatStrategy();
        var htmlStrategy = new HtmlFormatStrategy();

        var consoleTextHandler = new ConsoleHandler(textStrategy);
        var consoleHtmlHandler = new ConsoleHandler(htmlStrategy);
        var fileJsonHandler = new FileHandler("notifications.log", jsonStrategy);
        var emailHandler = new EmailHandler("admin@example.com", textStrategy); 


        monitor.OnMetricExceeded += consoleTextHandler.ProcessEvent;
        monitor.OnMetricExceeded += fileJsonHandler.ProcessEvent;
        monitor.OnMetricExceeded += emailHandler.ProcessEvent;
        monitor.OnMetricExceeded += consoleHtmlHandler.ProcessEvent;

        Console.WriteLine("Подписчики зарегистрированы. Начинаем мониторинг...\n");


        var random = new Random();
        string[] metrics = { "CPU_Load", "Memory_Usage", "Network_Traffic" };
        double[] thresholds = { 80.0, 70.0, 100.0 };

        for (int i = 0; i < 10; i++)
        {
            int idx = random.Next(metrics.Length);
            string metric = metrics[idx];
            double threshold = thresholds[idx];
            double value = random.Next(50, 120); 

            monitor.CheckMetric(metric, value, threshold);
            Console.WriteLine(new string('-', 60));
            Thread.Sleep(1500);
        }


        Console.WriteLine("\n=== Демонстрация смены стратегии у обработчика ===");
        Console.WriteLine("Меняем стратегию consoleTextHandler с Text на JSON...");
        consoleTextHandler.SetStrategy(jsonStrategy);

        monitor.CheckMetric("CPU_Load", 95.0, 80.0);

        Console.WriteLine("\nРабота системы завершена.");
    }
}