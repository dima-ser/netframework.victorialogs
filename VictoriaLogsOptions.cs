namespace Dimaser.VictoriaLogs.NetFramework
{
    using Microsoft.Extensions.Logging;
    public class VictoriaLogsOptions
    {
        public string Endpoint { get; set; }
        public string AppName { get; set; }
        public LogLevel MinimumLogLevel { get; set; } = LogLevel.Error;
    }
}