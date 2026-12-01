using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Analogy.LogViewer.Serilog.Sinks
{
    public static class Constants
    {
        public static string Source { get; } = global::Serilog.Core.Constants.SourceContextPropertyName;
        public static string ThreadId { get; } = "ThreadId";
        public static string ProcessId { get; } = "ProcessId";
        public static string ProcessName { get; } = "ProcessName";
        public static string MachineName { get; } = "MachineName";
        public static string User { get; } = "User";
        public static string EnvironmentUserName { get; } = "EnvironmentUserName";

        public static IReadOnlyDictionary<string, string?> GetFieldValues()
        {
            return typeof(Constants)
                .GetProperties(BindingFlags.Public | BindingFlags.Static)
                .Where(property => property.PropertyType == typeof(string))
                .ToDictionary(property => property.Name, property => (string?)property.GetValue(null), StringComparer.Ordinal);
        }
    }
}