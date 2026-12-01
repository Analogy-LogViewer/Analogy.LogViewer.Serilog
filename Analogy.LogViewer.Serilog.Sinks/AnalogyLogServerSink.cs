using Analogy.Interfaces.DataTypes;
using Analogy.LogServer.Clients;
using Serilog.Core;
using Serilog.Events;
using System;

namespace Analogy.LogViewer.Serilog.Sinks
{
    public partial class AnalogyLogServerSink : ILogEventSink, IDisposable
    {
        private readonly IFormatProvider? formatProvider;
        private readonly AnalogyMessageProducer logServerMessageProducer;

        public AnalogyLogServerSink(IFormatProvider? formatProvider)
        {
            this.formatProvider = formatProvider;
            logServerMessageProducer = new AnalogyMessageProducer("http://localhost:6000");
        }

        /// <summary>
        /// </summary>
        /// <param name="formatProvider"></param>
        /// <param name="address"></param>
        public AnalogyLogServerSink(IFormatProvider? formatProvider, string address)
        {
            this.formatProvider = formatProvider;
            logServerMessageProducer = new AnalogyMessageProducer(address);
        }

        public void Emit(LogEvent logEvent)
        {
            var message = ParseLogEventProperties(logEvent, formatProvider);
            SafeFireAndForget(logServerMessageProducer.Log(
                message.Text ?? string.Empty,
                message.Source ?? string.Empty,
                message.Level,
                string.Empty,
                message.MachineName ?? string.Empty,
                message.User ?? string.Empty,
                message.Module ?? string.Empty,
                message.ProcessId,
                message.ThreadId,
                message.AdditionalProperties,
                message.MethodName ?? string.Empty,
                message.LineNumber,
                message.FileName ?? string.Empty));
        }

        public void Dispose()
        {
            logServerMessageProducer.StopReceiving();
            logServerMessageProducer.Dispose();
        }
    }
}