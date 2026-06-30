using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace Dimaser.VictoriaLogs.NetFramework
{
    public class VictoriaLogger : ILogger
    {
        private readonly string _category;
        private readonly VictoriaLogsOptions _options;
        private readonly HttpClient _httpClient;

        public VictoriaLogger(string category, VictoriaLogsOptions options, HttpClient httpClient)
        {
            _category = category;
            _options = options;
            _httpClient = httpClient;
            _httpClient.DefaultRequestHeaders.Add("VL-Stream-Fields", "hostname,app_name");
        }

        public IDisposable BeginScope<TState>(TState state) => null;
        
        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel >= _options.MinimumLogLevel;
        }


        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {
            
            if (!IsEnabled(logLevel) || String.IsNullOrWhiteSpace(_options.Endpoint))
            {
                return;
            }
            var context = HttpContext.Current;
            var request = context?.Request;

            // ✅ Capture all values HERE (on request thread)
            var url = request != null
                ? $"{request.Url.Scheme}://{request.Url.Authority}{request.RawUrl}"
                : null;

            var method = request?.HttpMethod;
            var remoteIp = request?.UserHostAddress;
            var userAgent = request?.UserAgent;
            var userId = context?.User?.Identity?.IsAuthenticated == true
                ? context.User.Identity.Name
                : null;

            // ✅ pass captured values to async method
            _ = SendAsync(
                logLevel,
                formatter(state, exception),
                exception,
                url,
                method,
                remoteIp,
                userAgent,
                userId
            );

        }

        private Task SendAsync(
            LogLevel logLevel,
            string message,
            Exception exception,
            string url,
            string method,
            string remoteIp,
            string userAgent,
            string userId)
        {
            return Task.Run(async () =>
            {
                try
                {
                    var logEntry = new
                    {
                        _time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        _msg = exception != null ? exception.Message : message,
                        level = logLevel.ToString().ToLower(),
                        category = _category,
                        hostname = Environment.MachineName,
                        app_name = _options.AppName,

                        url = url,
                        method = method,
                        remote_ip = remoteIp,
                        user_id = userId,
                        user_agent = userAgent,

                        ex = exception == null ? null : new
                        {
                            type = exception.GetType().FullName,
                            stacktrace = exception.ToString()
                        }
                    };

                    var json = JsonConvert.SerializeObject(logEntry);
                    var content = new StringContent(json + "\n", Encoding.UTF8, "application/x-ndjson");

                    await _httpClient.PostAsync(_options.Endpoint, content);
                }
                catch { }
            });
        }
    }
}