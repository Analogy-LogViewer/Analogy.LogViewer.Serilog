using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting;
using System;
using System.IO;

namespace Analogy.LogViewer.Serilog
{
    public class AnalogySink : ILogEventSink
    {
        private readonly ITextFormatter textFormatter;

        public AnalogySink(ITextFormatter textFormatter)
        {
            this.textFormatter = textFormatter ?? throw new ArgumentNullException(nameof(textFormatter));
        }

        public static string Output { get; private set; } = string.Empty;

        public void Emit(LogEvent logEvent)
        {
            if (logEvent == null)
            {
                throw new ArgumentNullException(nameof(logEvent));
            }

            using StringWriter stringWriter = new StringWriter();
            textFormatter.Format(logEvent, stringWriter);
            Output = stringWriter.ToString().Trim();
        }
    }
}