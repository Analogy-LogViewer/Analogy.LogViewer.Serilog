using System;
using System.Linq;

namespace Analogy.LogViewer.Serilog.DataTypes
{
    public class ECSFormatMessageFields : IMessageFields
    {
        public ECSFormatMessageFields()
        {
            Timestamp = "@timestamp";
            MessageTemplate = "MessageTemplate";
            Level = "log.level";
            Exception = "Exception";
            Renderings = "RenderedMessage";
            EventId = "@i";
            Message = "message";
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

        public string[] All { get; }

        public string[] Required { get; }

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