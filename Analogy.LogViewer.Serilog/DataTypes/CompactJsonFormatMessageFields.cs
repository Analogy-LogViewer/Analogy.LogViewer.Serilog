using System;
using System.Linq;

namespace Analogy.LogViewer.Serilog.DataTypes
{
    public class CompactJsonFormatMessageFields : IMessageFields
    {
        public CompactJsonFormatMessageFields()
        {
            Timestamp = "@t";
            MessageTemplate = "@mt";
            Level = "@l";
            Exception = "@x";
            Renderings = "@r";
            EventId = "@i";
            Message = "@m";
            All = [Timestamp, MessageTemplate, Level, Exception, Renderings, EventId, Message];
            Required = [Timestamp, MessageTemplate, Level, Exception, Renderings];
        }

        public string Timestamp { get; }

        public string MessageTemplate { get; }

        public string Level { get; }

        public string Exception { get; }

        public string Renderings { get; }

        public string EventId { get; }

        public string Message { get; }

        public string[] Required { get; }

        public string[] All { get; }

        public string Unescape(string name)
        {
            return name.StartsWith("@@", StringComparison.Ordinal) ? name[1..] : name;
        }

        public bool IsUnrecognized(string name)
        {
            return !name.StartsWith("@@", StringComparison.Ordinal)
                && name.StartsWith("@", StringComparison.Ordinal)
                && !All.Contains(name, StringComparer.Ordinal);
        }
    }
}