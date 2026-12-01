using Analogy.Interfaces;
using Analogy.Interfaces.DataTypes;
using Serilog.Events;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;

namespace Analogy.LogViewer.Serilog.Sinks
{
    public partial class AnalogyLogServerSink
    {
        private const string DatePropertyName = "Date";
        private const string DatePropertyAlias = "Date (property)";

        public static AnalogyLogMessage ParseLogEventProperties(LogEvent evt, IFormatProvider? formatProvider)
        {
            AnalogyLogMessage message = new AnalogyLogMessage
            {
                Level = evt.Level switch
                {
                    LogEventLevel.Verbose => AnalogyLogLevel.Verbose,
                    LogEventLevel.Debug => AnalogyLogLevel.Debug,
                    LogEventLevel.Information => AnalogyLogLevel.Information,
                    LogEventLevel.Warning => AnalogyLogLevel.Warning,
                    LogEventLevel.Error => AnalogyLogLevel.Error,
                    LogEventLevel.Fatal => AnalogyLogLevel.Critical,
                    _ => AnalogyLogLevel.Unknown,
                },
                Date = evt.Timestamp,
                Text = evt.RenderMessage(formatProvider),
            };

            if (evt.Properties.TryGetValue(Constants.ProcessName, out var processName)
                && processName is ScalarValue { Value: string processNameString })
            {
                message.Module = processNameString;
            }

            if (evt.Properties.TryGetValue(Constants.Source, out var sourceContext))
            {
                message.Source = sourceContext is ScalarValue { Value: string sourceContextString }
                    ? sourceContextString
                    : sourceContext.ToString(null, CultureInfo.InvariantCulture);
            }

            if (evt.Properties.TryGetValue(Constants.ThreadId, out var threadId)
                && threadId is ScalarValue threadScalarValue)
            {
                if (threadScalarValue.Value is int intValue)
                {
                    message.ThreadId = intValue;
                }
                else if (threadScalarValue.Value is long longValue && longValue <= int.MaxValue)
                {
                    message.ThreadId = (int)longValue;
                }
            }

            if (evt.Properties.TryGetValue(Constants.ProcessId, out var processId)
                && processId is ScalarValue processScalarValue)
            {
                if (processScalarValue.Value is int intValue)
                {
                    message.ProcessId = intValue;
                }
                else if (processScalarValue.Value is long longValue && longValue <= int.MaxValue)
                {
                    message.ProcessId = (int)longValue;
                }
            }

            if (evt.Properties.TryGetValue(Constants.MachineName, out var machineName)
                && machineName is ScalarValue { Value: string machineNameString })
            {
                message.MachineName = machineNameString;
            }

            if (evt.Properties.TryGetValue(Constants.EnvironmentUserName, out var environmentUserName)
                && environmentUserName is ScalarValue { Value: string environmentUserNameString })
            {
                message.User = environmentUserNameString;
            }

            if (evt.Properties.TryGetValue(Constants.User, out var environmentUser))
            {
                message.User = environmentUser switch
                {
                    ScalarValue { Value: string environmentUserString } => environmentUserString,
                    StructureValue structure => structure.ToString(null, CultureInfo.InvariantCulture),
                    _ => message.User,
                };
            }

            HashSet<string> excludedProperties = new HashSet<string>(StringComparer.Ordinal)
            {
                Constants.EnvironmentUserName,
                Constants.Source,
                Constants.ThreadId,
                Constants.ProcessName,
                Constants.MachineName,
                Constants.User,
                Constants.ProcessId,
            };

            foreach (KeyValuePair<string, LogEventPropertyValue> property in evt.Properties)
            {
                if (excludedProperties.Contains(property.Key))
                {
                    continue;
                }

                var key = string.Equals(property.Key, DatePropertyName, StringComparison.OrdinalIgnoreCase)
                    ? DatePropertyAlias
                    : property.Key;
#pragma warning disable MA0002
                message.AddOrReplaceAdditionalProperty(key, property.Value.ToString(null, CultureInfo.InvariantCulture));
#pragma warning restore MA0002
            }

            return message;
        }

        public static void SafeFireAndForget(Task task)
        {
            _ = task.ContinueWith(
                continuationTask => continuationTask.Exception?.Handle(_ => true),
                TaskContinuationOptions.OnlyOnFaulted);
        }
    }
}