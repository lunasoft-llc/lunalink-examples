using LunaLink;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

namespace LunaLink.Examples.Master;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var builder = Host.CreateApplicationBuilder();
        var logs = new UiLogBuffer();
        builder.Logging.AddProvider(new UiLogProvider(logs));
        builder.Services.AddSingleton(logs);
        builder.Services.Configure<LunaLinkOptions>(
            builder.Configuration.GetSection(LunaLinkOptions.Section));
        builder.Services.AddSingleton<MasterEvents>();
        builder.Services.AddSingleton<ILunaLinkServerCallback, MasterCallback>();
        builder.Services.AddSingleton<LunaLinkNodeTracker>();
        builder.Services.AddSingleton<MasterServerController>();
        builder.Services.AddSingleton<MainForm>();

        // LunaLink metrics (meter "LunaLink") pushed over OTLP, by default to the Prometheus started by monitoring/,
        // which also provisions a Grafana dashboard. Empty "Metrics:OtlpEndpoint" turns the export off.
        var otlpEndpoint = builder.Configuration["Metrics:OtlpEndpoint"];
        if (!string.IsNullOrEmpty(otlpEndpoint))
            builder.Services.AddOpenTelemetry()
                .ConfigureResource(resource => resource.AddService("lunalink-example-master"))
                .WithMetrics(metrics => metrics
                    .AddMeter(LunaLinkTelemetry.Name)
                    .AddOtlpExporter((exporter, reader) =>
                    {
                        exporter.Endpoint = new Uri(otlpEndpoint);
                        exporter.Protocol = OtlpExportProtocol.HttpProtobuf;
                        reader.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = 5000;
                    }));

        using var host = builder.Build();
        host.Start();
        Application.Run(host.Services.GetRequiredService<MainForm>());
        host.Services.GetRequiredService<MasterServerController>().StopAsync().GetAwaiter().GetResult();
        host.StopAsync().GetAwaiter().GetResult();
    }
}
