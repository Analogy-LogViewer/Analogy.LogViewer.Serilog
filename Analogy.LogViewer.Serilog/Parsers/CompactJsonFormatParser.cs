using Analogy.Interfaces;
using Analogy.Interfaces.DataTypes;
using Analogy.LogViewer.Serilog.DataTypes;
using Serilog;
using Serilog.Events;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Analogy.LogViewer.Serilog
{
    public class CompactJsonFormatParser
    {
        private static readonly IMessageFields MessageFields = new CompactJsonFormatMessageFields();

        public async Task<IEnumerable<IAnalogyLogMessage>> Process(string fileName, CancellationToken token, ILogMessageCreatedHandler messagesHandler)
        {
            var messages = await Task<IEnumerable<IAnalogyLogMessage>>.Factory.StartNew(() =>
            {
                List<IAnalogyLogMessage> parsedMessages = new List<IAnalogyLogMessage>();
                try
                {
                    using (var analogy = new LoggerConfiguration()
                        .MinimumLevel.Verbose()
                        .WriteTo.Analogy()
                        .CreateLogger())
                    {
                        using (var fileStream = new FileStream(fileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        {
                            if (fileName.EndsWith(".gz", StringComparison.InvariantCultureIgnoreCase))
                            {
                                using (var gzStream = new GZipStream(fileStream, CompressionMode.Decompress))
                                {
                                    using (var streamReader = new StreamReader(gzStream, encoding: Encoding.UTF8))
                                    {
                                        long count = 0;
                                        using var reader = new LogEventReader(streamReader, MessageFields);
                                        while (reader.TryRead(out var result) && !token.IsCancellationRequested)
                                        {
                                            if (result.Evt is not LogEvent evt)
                                            {
                                                continue;
                                            }

                                            analogy.Write(evt);
                                            AnalogyLogMessage message = CommonParser.ParseLogEventProperties(evt);
                                            message.RawText = result.Line;
                                            message.RawTextType = AnalogyRowTextType.JSON;
                                            parsedMessages.Add(message);
                                            count++;
                                            messagesHandler.ReportFileReadProgress(new AnalogyFileReadProgress(AnalogyFileReadProgressType.Incremental, 1, count, count));
                                        }

                                        messagesHandler.AppendMessages(parsedMessages, fileName);
                                        return parsedMessages;
                                    }
                                }
                            }

                            using (var streamReader = new StreamReader(fileStream, encoding: Encoding.UTF8))
                            {
                                using var reader = new LogEventReader(streamReader, MessageFields);
                                long count = 0;
                                while (reader.TryRead(out var result))
                                {
                                    if (result.Evt is not LogEvent evt)
                                    {
                                        continue;
                                    }

                                    analogy.Write(evt);
                                    AnalogyLogMessage message = CommonParser.ParseLogEventProperties(evt);
                                    message.RawText = result.Line;
                                    message.RawTextType = AnalogyRowTextType.JSON;
                                    parsedMessages.Add(message);
                                    count++;
                                    messagesHandler.ReportFileReadProgress(new AnalogyFileReadProgress(AnalogyFileReadProgressType.Incremental, 1, count, count));
                                }

                                messagesHandler.AppendMessages(parsedMessages, fileName);
                                return parsedMessages;
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    AnalogyLogMessage empty = new AnalogyLogMessage($"Error reading file {fileName}: Error: {e.Message}",
                        AnalogyLogLevel.Error, AnalogyLogClass.General, "Analogy", "None");
                    empty.Source = nameof(CompactJsonFormatParser);
                    empty.Module = "Analogy.LogViewer.Serilog";
                    parsedMessages.Add(empty);
                    messagesHandler.AppendMessages(parsedMessages, fileName);
                    return parsedMessages;
                }
            });
            return messages;
        }
    }
}