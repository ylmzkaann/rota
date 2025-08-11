using System;
using System.Collections.Generic;
using System.Threading.Tasks;

#region Domain Models
public class Route
{
    public int Id { get; set; }
    public string VehicleName { get; set; } = "";
    public List<string> Waypoints { get; set; } = new();   // duraklar
    public DateTime StartedAt { get; set; }
    public DateTime FinishedAt { get; set; }               // demo için dolu gelecek
}

public class RouteSummary
{
    public int RouteId { get; set; }
    public string VehicleName { get; set; } = "";
    public int StopCount { get; set; }
    public double TotalKm { get; set; }
    public TimeSpan Duration { get; set; }                 // FinishedAt - StartedAt
}
#endregion

#region Notification (Interface + Implementations)
public interface INotifier
{
    Task NotifyAsync(string to, string message);
}

public class EmailNotifier : INotifier
{
    public Task NotifyAsync(string to, string message)
    {
        Console.WriteLine($"[EMAIL] to: {to}\n{message}\n");
        return Task.CompletedTask;
    }
}

public class SmsNotifier : INotifier
{
    public Task NotifyAsync(string to, string message)
    {
        Console.WriteLine($"[SMS] to: {to}\n{message}\n");
        return Task.CompletedTask;
    }
}
#endregion

#region Pipeline (Abstract Template)
public abstract class RouteSummaryPipelineBase
{
    // Şablon adımı 1: doğrulama – override edilebilir (virtual)
    protected virtual void Validate(Route route)
    {
        if (route is null) throw new ArgumentNullException(nameof(route));
        if (route.Waypoints is null || route.Waypoints.Count == 0)
            throw new ArgumentException("En az bir waypoint olmalı.");
        if (route.FinishedAt < route.StartedAt)
            throw new ArgumentException("FinishedAt, StartedAt'ten önce olamaz.");
    }

    // Şablon adımı 2: özeti hesapla – zorunlu olarak doldurulacak (abstract)
    protected abstract RouteSummary CalculateSummary(Route route);

    // Şablon adımı 3: mesaj formatı – istenirse özelleştirilebilir (virtual)
    protected virtual string FormatMessage(RouteSummary s)
    {
        return
            $"Rota Özeti\n" +
            $"-----------\n" +
            $"RouteId     : {s.RouteId}\n" +
            $"Araç        : {s.VehicleName}\n" +
            $"Durak Sayısı: {s.StopCount}\n" +
            $"Toplam KM   : {s.TotalKm:F1} km\n" +
            $"Süre        : {s.Duration.TotalMinutes:F0} dk";
    }

    // Tek giriş noktası: Validate → CalculateSummary → FormatMessage → Notify
    public async Task RunAsync(Route route, INotifier notifier, string to)
    {
        Validate(route);
        var summary = CalculateSummary(route);
        var message = FormatMessage(summary);
        await notifier.NotifyAsync(to, message);
    }
}
#endregion

#region Concrete Pipeline
public class BasicRouteSummaryPipeline : RouteSummaryPipelineBase
{
    // İster: km = waypoint sayısı × 1.2
    protected override RouteSummary CalculateSummary(Route route)
    {
        int stops = route.Waypoints.Count;
        double km = stops * 1.2; // sahte hesap
        var duration = route.FinishedAt - route.StartedAt;

        return new RouteSummary
        {
            RouteId = route.Id,
            VehicleName = route.VehicleName,
            StopCount = stops,
            TotalKm = km,
            Duration = duration
        };
    }
}
#endregion

#region Orchestrator / Service
public class RouteCompletionService
{
    private readonly RouteSummaryPipelineBase _pipeline;

    // Soyuta bağımlılık (somut sınıfa değil)
    public RouteCompletionService(RouteSummaryPipelineBase pipeline)
    {
        _pipeline = pipeline;
    }

    public Task CompleteAsync(Route route, INotifier notifier, string to)
        => _pipeline.RunAsync(route, notifier, to);
}
#endregion

#region Demo
public class Program
{
    public static async Task Main()
    {
        // Örnek rota
        var route = new Route
        {
            Id = 101,
            VehicleName = "TT-34",
            Waypoints = new List<string> { "Depo", "Müşteri-1", "Müşteri-2", "Depo" },
            StartedAt = DateTime.Now.AddMinutes(-47),
            FinishedAt = DateTime.Now
        };

        // Pipeline (abstract'ın somutu)
        RouteSummaryPipelineBase pipeline = new BasicRouteSummaryPipeline();

        // Service (soyuta bağımlı)
        var service = new RouteCompletionService(pipeline);

        // Bildirim kanalları (interface)
        INotifier email = new EmailNotifier();
        INotifier sms = new SmsNotifier();

        // Demo: önce e-posta, sonra SMS
        await service.CompleteAsync(route, email, "lojistik@firma.com");
        await service.CompleteAsync(route, sms, "+90-555-000-00-00");
    }
}
#endregion