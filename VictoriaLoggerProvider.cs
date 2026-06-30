using Microsoft.Extensions.Logging;
using System.Net.Http;

namespace Dimaser.VictoriaLogs.NetFramework
{
    public class VictoriaLoggerProvider : ILoggerProvider
    {
        private readonly VictoriaLogsOptions _options;
        private readonly HttpClient _httpClient;

        public VictoriaLoggerProvider(VictoriaLogsOptions options)
        {
            _options = options;
            _httpClient = new HttpClient();
        }

        public ILogger CreateLogger(string categoryName)
        {
            return new VictoriaLogger(categoryName, _options, _httpClient);
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}