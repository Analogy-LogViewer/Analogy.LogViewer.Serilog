using Serilog.Core;
using Serilog.Events;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Analogy.LogViewer.Serilog.Sinks.Tests
{
    public class ProcessNameEnricher : ILogEventEnricher
    {
        private LogEventProperty? cachedProperty;

        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
        {
            logEvent.AddPropertyIfAbsent(GetLogEventProperty(propertyFactory));
        }

        private LogEventProperty GetLogEventProperty(ILogEventPropertyFactory propertyFactory)
        {
            return cachedProperty ??= CreateProperty(propertyFactory);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private LogEventProperty CreateProperty(ILogEventPropertyFactory propertyFactory)
        {
            var value = Process.GetCurrentProcess().ProcessName;
            return propertyFactory.CreateProperty("Process Name", value);
        }
    }
}