using Analogy.Interfaces;
using Analogy.Interfaces.DataTypes;
using Analogy.LogViewer.Serilog.DataTypes;
using Serilog;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Analogy.LogViewer.Serilog
{
    public class JsonFileParser
    {
        private IMessageFields messageFields;

        public JsonFileParser(IMessageFields messageFields)
        {
            this.messageFields = messageFields;
        }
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
                            string jsonData;
                            if (fileName.EndsWith(".gz", StringComparison.InvariantCultureIgnoreCase))
                            {
                                using (var gzStream = new GZipStream(fileStream, CompressionMode.Decompress))
                                {
                                    using (var streamReader = new StreamReader(gzStream, encoding: Encoding.UTF8))
                                    {
                                        jsonData = streamReader.ReadToEnd();
                                    }
                                }
                            }
                            else
                            {
                                using (var streamReader = new StreamReader(fileStream, Encoding.UTF8))
                                {
                                    jsonData = streamReader.ReadToEnd();
                                }
                            }

                            using JsonDocument document = JsonDocument.Parse(jsonData);
                            if (document.RootElement.ValueKind == JsonValueKind.Object)
                            {
                                var jsonObject = document.RootElement;
                                var evt = LogEventReader.ReadFromJsonElement(jsonObject, messageFields);
                                analogy.Write(evt);
                                AnalogyLogMessage m = CommonParser.ParseLogEventProperties(evt);
                                m.RawText = JsonSerializer.Serialize(jsonObject);
                                m.RawTextType = AnalogyRowTextType.JSON;
                                parsedMessages.Add(m);
                                messagesHandler.ReportFileReadProgress(new AnalogyFileReadProgress(AnalogyFileReadProgressType.Percentage, 1, 1, 1));
                            }
                            else if (document.RootElement.ValueKind == JsonValueKind.Array)
                            {
                                var array = document.RootElement;
                                var count = array.GetArrayLength();
                                var index = 0;
                                foreach (JsonElement obj in array.EnumerateArray())
                                {
                                    if (obj.ValueKind == JsonValueKind.Object)
                                    {
                                        var evt = LogEventReader.ReadFromJsonElement(obj, messageFields);
                                        analogy.Write(evt);
                                        AnalogyLogMessage m = CommonParser.ParseLogEventProperties(evt);
                                        m.RawText = JsonSerializer.Serialize(obj);
                                        m.RawTextType = AnalogyRowTextType.JSON;
                                        parsedMessages.Add(m);
                                        messagesHandler.ReportFileReadProgress(new AnalogyFileReadProgress(AnalogyFileReadProgressType.Percentage, 1, index, count));
                                    }

                                    index++;
                                }
                            }
                        }
                    }

                    messagesHandler.AppendMessages(parsedMessages, fileName);
                    return parsedMessages;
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