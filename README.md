# VictoriaLogs .NET Framework Logging Provider
 Allows logging from your .NET Framework web app directly to [VictoriaLogs](https://docs.victoriametrics.com/victorialogs/). Note: the modern .NET 8.0+ version is here: https://github.com/dima-ser/Serilog.Sinks.VictoriaLogs
## Requirements
.NET Framework 4.6.1+
## How to use

### Reference in your project

If adding from nuget.org: 
```
dotnet add package Dimaser.VictoriaLogs.NetFramework
```
If building from source, clone the repo and build the project. Create a [local nuget package source](https://learn.microsoft.com/en-us/nuget/consume-packages/install-use-packages-visual-studio#package-sources), then publish the .nupkg to your local package store. Then add it to your project:
```
dotnet add package Dimaser.VictoriaLogs.NetFramework --source [\your-local\package-source]
```

### Configure
In your `web.config`, add the following entries under `appSettings`:

```xml
<configuration>
  <appSettings>
 
    <add key="VictoriaLogsEndpoint" value="http://localhost:9428/insert/jsonline"/>
    <add key="VictoriaLogsAppName" value="AppName"/>
    <add key="VictoriaLogsMinumumLogLevel" value="Error" />

  </appSettings>
</configuration>
```

| Config parameter | Description |
|----------|--------|
| **VictoriaLogsEndpoint** |  URL to VictoriaLogs [HTTP JSON Stream API](https://docs.victoriametrics.com/victorialogs/data-ingestion/#json-stream-api). If this is not provided or empty, logging will silently fail. |
| **VictoriaLogsAppName** |  Your application name to identify your logs in VictoriaLogs. If not provided or empty, no `app_name` will be passed to VictoriaLogs (not recommended) |
| **VictoriaLogsMinumumLogLevel** |  Minimum log level to log. Must be one of the following: `Trace`, `Debug`, `Information`, `Warning`, `Error`, `Critical`. If not provided or empty, `Error` will be used. |

### Update your Global.asax file
In your `Global.asax`
```c#
using System.Configuration;
using Dimaser.VictoriaLogs.NetFramework;
using Microsoft.Extensions.Logging;

public class Global : HttpApplication
{
    public static ILogger Logger;
    void Application_Start(object sender, EventArgs e)
    {
        var options = new VictoriaLogsOptions
        {
            Endpoint = ConfigurationManager.AppSettings["VictoriaLogsEndpoint"],
            AppName = ConfigurationManager.AppSettings["VictoriaLogsAppName"],
            MinimumLogLevel = (LogLevel)Enum.Parse(typeof(LogLevel),ConfigurationManager.AppSettings["VictoriaLogsMinimumLogLevel"] ?? "Error")

        };
        
        var factory = new LoggerFactory();
        factory.AddProvider(new VictoriaLoggerProvider(options));
        
        Logger = factory.CreateLogger("");

    }
		
    // to log all uncaught exceptions
    protected void Application_Error(object sender, EventArgs e)
    {
        var exception = Server.GetLastError().GetBaseException();
        
        if (exception != null)
        {
            Logger.LogError(exception, exception.Message);
        }
    }
{
```


The application will now log all uncaught exceptions to VictoriaLogs. To log manually from an .aspx page:

```
<%@ Import Namespace="YourAppNamespace" %>
<%@ Import Namespace="Microsoft.Extensions.Logging" %>

```
where `YourAppNamespace` is the namespace where your Global class is in.

Then, in your Page_Load or wherever:
```c#
Global.Logger.LogError("Testing error");
```
where `Global` is your Global class name from `Global.asax`

## Log fields
The library will log the following fields to VictoriaLogs.  

### General fields
These fields will be present in all logs. `_time` and `_msg`  are required by VictoriaLogs.

| Field name  | Description |
| ----------- | ----------- |
| _time       | Log timestamp in UTC. |
| _msg        | Log message. In case of exceptions, this will contain `Exception.Message` |
| _stream     | Combination of `hostname` and `app_name` to uniquely identify application as per [VictoriaLogs docs](https://docs.victoriametrics.com/victorialogs/keyconcepts/#stream-fields). This reduces disk space usage and improves search performance in VictoriaLogs.
| level       | Log level  as defined in https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/overview?tabs=command-line#log-level |
| hostname    | Machine name from `Environment.MachineName` |
| app_name    | `AppName` as specified in configuration |

### Optional fields
These fields may or may not be present in the log depending on the type of log

| Field name  | Description |
| ----------- | ----------- |
| url         | Full URL of the current request, including query string |
| method      | Current request HTTP method |
| remote_ip   | IP address of the current request |
| user_id     | Currently authenticated user  |
| user_agent  | User agent of the current request |
| ex.type     | Exception type |
| ex.stacktrace | Exception stack trace  |
