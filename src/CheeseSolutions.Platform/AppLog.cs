using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;
using Serilog.Extensions.Logging;

namespace CheeseSolutions.Platform;

/// <summary>Settings of <see cref="AppLog.Create"/>.</summary>
public sealed record AppLogOptions
{
    /// <summary>The lowest level written. <c>&lt;APPNAME&gt;_LOG_LEVEL</c> (e.g. <c>Debug</c>) overrides it.</summary>
    public LogLevel MinimumLevel { get; init; } = LogLevel.Information;

    /// <summary>Files kept, the current one included.</summary>
    public int RetainedFiles { get; init; } = 10;

    /// <summary>A file stops growing here and the next one starts: a runaway loop must not fill the disk.</summary>
    public long FileSizeLimitBytes { get; init; } = 8 * 1024 * 1024;

    /// <summary>More Serilog sinks or enrichers (Android: logcat). Most apps leave this out.</summary>
    public Action<LoggerConfiguration>? Configure { get; init; }
}

/// <summary>
/// The app's log (ADR 0016, D27): code logs through <see cref="Microsoft.Extensions.Logging.ILogger"/> with
/// <c>[LoggerMessage]</c> methods; Serilog writes the files in <see cref="AppPaths.Logs"/>: <c>&lt;app&gt;-yyyyMMdd.log</c>,
/// a new file per day and per <see cref="AppLogOptions.FileSizeLimitBytes"/>, the newest
/// <see cref="AppLogOptions.RetainedFiles"/> kept. Writing happens on a background thread, so no caller waits on the
/// disk (audio threads included), and two running copies of the app can share the files.
/// </summary>
public static partial class AppLog
{
    /// <summary>
    /// Starts the log. Dispose the factory when the app exits: that flushes what is queued. Also logs unhandled
    /// exceptions (<see cref="AppDomain.UnhandledException"/>, unobserved tasks) under the category <c>Unhandled</c>,
    /// and flushes the files when such an exception ends the process.
    /// </summary>
    public static ILoggerFactory Create(string appName, string logsFolder, AppLogOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appName);
        options ??= new AppLogOptions();
        var level = Environment.GetEnvironmentVariable(appName.ToUpperInvariant() + "_LOG_LEVEL") is { Length: > 0 } name
            && Enum.TryParse<LogLevel>(name, ignoreCase: true, out var parsed) ? parsed : options.MinimumLevel;
        Directory.CreateDirectory(logsFolder);
        var config = new LoggerConfiguration()
            .MinimumLevel.Is(ToSerilog(level))
            .Enrich.FromLogContext()
            .WriteTo.Async(to => to.File(
                Path.Combine(logsFolder, appName.ToLowerInvariant() + "-.log"),
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}",
                rollingInterval: RollingInterval.Day,
                fileSizeLimitBytes: options.FileSizeLimitBytes,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: options.RetainedFiles,
                shared: true));
        options.Configure?.Invoke(config);
        var factory = new SerilogLoggerFactory(config.CreateLogger(), dispose: true);
        WatchUnhandled(factory);
        return factory;
    }

    private static void WatchUnhandled(SerilogLoggerFactory factory)
    {
        var log = factory.CreateLogger("Unhandled");
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex) Log.Crash(log, ex);
            // The process is going down: write what the background queue holds, the crash included.
            if (e.IsTerminating) factory.Dispose();
        };
        TaskScheduler.UnobservedTaskException += (_, e) => Log.Unobserved(log, e.Exception);
    }

    private static LogEventLevel ToSerilog(LogLevel level) => level switch
    {
        LogLevel.Trace => LogEventLevel.Verbose,
        LogLevel.Debug => LogEventLevel.Debug,
        LogLevel.Information => LogEventLevel.Information,
        LogLevel.Warning => LogEventLevel.Warning,
        LogLevel.Error => LogEventLevel.Error,
        _ => LogEventLevel.Fatal,
    };

    private static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Critical, Message = "Unhandled exception")]
        public static partial void Crash(Microsoft.Extensions.Logging.ILogger log, Exception ex);

        [LoggerMessage(Level = LogLevel.Error, Message = "Unobserved task exception")]
        public static partial void Unobserved(Microsoft.Extensions.Logging.ILogger log, Exception ex);
    }
}
