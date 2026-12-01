using Analogy.Interfaces;
using Analogy.Interfaces.DataTypes;
using Analogy.LogViewer.Serilog.Managers;
using Analogy.LogViewer.Template.Managers;
using Microsoft.Extensions.Logging;
using Serilog.Events;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Analogy.LogViewer.Serilog
{
    public static class CommonParser
    {
        private const string DatePropertyName = "Date";
        private const string DatePropertyAlias = "Date (property)";

        public static AnalogyLogMessage ParseLogEventProperties(LogEvent evt)
        {
            AnalogyLogMessage message = new AnalogyLogMessage();

            switch (evt.Level)
            {
                case LogEventLevel.Verbose:
                    message.Level = AnalogyLogLevel.Verbose;
                    break;
                case LogEventLevel.Debug:
                    message.Level = AnalogyLogLevel.Debug;
                    break;
                case LogEventLevel.Information:
                    message.Level = AnalogyLogLevel.Information;
                    break;
                case LogEventLevel.Warning:
                    message.Level = AnalogyLogLevel.Warning;
                    break;
                case LogEventLevel.Error:
                    message.Level = AnalogyLogLevel.Error;
                    break;
                case LogEventLevel.Fatal:
                    message.Level = AnalogyLogLevel.Critical;
                    break;
                default:
                    LogManager.Instance.LogWarning("invalid log level:" + evt.Level);
                    message.Level = AnalogyLogLevel.Unknown;
                    break;
            }

            message.Date = evt.Timestamp;
            message.Text = AnalogySink.Output;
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
                message.ThreadId = threadScalarValue.Value switch
                {
                    int intValue => intValue,
                    long longValue and <= int.MaxValue => (int)longValue,
                    _ => message.ThreadId,
                };
            }

            if (evt.Properties.TryGetValue(Constants.ProcessId, out var processId)
                && processId is ScalarValue processScalarValue)
            {
                message.ProcessId = processScalarValue.Value switch
                {
                    int intValue => intValue,
                    long longValue and <= int.MaxValue => (int)longValue,
                    _ => message.ProcessId,
                };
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

            HashSet<string> ignoredAttributes = new HashSet<string>(UserSettingsManager.UserSettings.Settings.IgnoredAttributes, StringComparer.Ordinal);
            foreach (KeyValuePair<string, LogEventPropertyValue> property in evt.Properties)
            {
                if (excludedProperties.Contains(property.Key) || ignoredAttributes.Contains(property.Key))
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
    }
}