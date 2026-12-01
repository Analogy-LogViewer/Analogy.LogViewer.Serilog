using Serilog.Events;
using Serilog.Parsing;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Analogy.LogViewer.Serilog.DataTypes
{
    /// <summary>
    /// Reads files produced by <em>Serilog.Formatting.Compact.CompactJsonFormatter</em>. Events
    /// are expected to be encoded as newline-separated JSON documents.
    /// </summary>
    public class LogEventReader : IDisposable
    {
        private static readonly MessageTemplateParser Parser = new MessageTemplateParser();
        private readonly TextReader _text;
        private readonly JsonDocumentOptions _documentOptions;
        private readonly IMessageFields _messageFields;
        private int _lineNumber;

        /// <summary>
        /// Construct a <see cref="LogEventReader"/>.
        /// </summary>
        /// <param name="text">Text to read from.</param>
        /// <param name="messageFields"></param>
        /// <param name="documentOptions">If specified, JSON document options used when converting event documents.</param>
        public LogEventReader(TextReader text, IMessageFields messageFields, JsonDocumentOptions? documentOptions = null)
        {
            _messageFields = messageFields ?? throw new ArgumentNullException(nameof(messageFields));
            _text = text ?? throw new ArgumentNullException(nameof(text));
            _documentOptions = documentOptions ?? CreateDocumentOptions();
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _text.Dispose();
        }

        /// <summary>
        /// Read a line from the input. Blank lines are skipped.
        /// </summary>
        /// <param name="result"></param>
        /// <returns>True if an event could be read; false if the end-of-file was encountered.</returns>
        /// <exception cref="InvalidDataException">The data format is invalid.</exception>
        public bool TryRead(out ParsingResult result)
        {
            var line = _text.ReadLine();
            _lineNumber++;
            while (string.IsNullOrWhiteSpace(line))
            {
                if (line == null)
                {
                    result = new ParsingResult(null, string.Empty);
                    return false;
                }
                line = _text.ReadLine();
                _lineNumber++;
            }

            using JsonDocument document = JsonDocument.Parse(line, _documentOptions);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException($"The data on line {_lineNumber} is not a complete JSON object.");
            }

            result = new ParsingResult(ReadFromJsonElement(_lineNumber, document.RootElement, _messageFields), line);
            return true;
        }

        /// <summary>
        /// Read a single log event from a JSON-encoded document.
        /// </summary>
        /// <param name="document">The event in compact-JSON.</param>
        /// <param name="documentOptions">If specified, JSON document options used when converting event documents.</param>
        /// <returns>The log event.</returns>
        public LogEvent ReadFromString(string document, JsonDocumentOptions? documentOptions = null)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            using JsonDocument jsonDocument = JsonDocument.Parse(document, documentOptions ?? CreateDocumentOptions());
            return ReadFromJsonElement(jsonDocument.RootElement, _messageFields);
        }

        /// <summary>
        /// Read a single log event from a JSON-encoded document.
        /// </summary>
        /// <param name="row">The event in compact-JSON.</param>
        /// <param name="messageFields"></param>
        /// <param name="documentOptions">If specified, JSON document options used when converting event documents.</param>
        /// <returns>The log event.</returns>
        public static LogEvent ReadFromString(string row, IMessageFields messageFields, JsonDocumentOptions? documentOptions = null)
        {
            if (row == null)
            {
                throw new ArgumentNullException(nameof(row));
            }

            using JsonDocument jsonDocument = JsonDocument.Parse(row, documentOptions ?? CreateDocumentOptions());
            return ReadFromJsonElement(jsonDocument.RootElement, messageFields);
        }

        /// <summary>
        /// Read a single log event from an already-deserialized JSON object.
        /// </summary>
        /// <param name="jsonElement">The deserialized compact-JSON event.</param>
        /// <returns>The log event.</returns>
        public static LogEvent ReadFromJsonElement(JsonElement jsonElement, IMessageFields messageFields)
        {
            if (messageFields == null)
            {
                throw new ArgumentNullException(nameof(messageFields));
            }

            if (jsonElement.ValueKind == JsonValueKind.Null || jsonElement.ValueKind == JsonValueKind.Undefined)
            {
                throw new ArgumentNullException(nameof(jsonElement));
            }

            if (jsonElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("The data is not a complete JSON object.");
            }

            return ReadFromJsonElement(1, jsonElement, messageFields);
        }

        private static LogEvent ReadFromJsonElement(int lineNumber, JsonElement jsonElement, IMessageFields messageFields)
        {
            var timestamp = GetRequiredTimestampField(lineNumber, jsonElement, messageFields.Timestamp);

            string? messageTemplate;
            if (TryGetOptionalField(lineNumber, jsonElement, messageFields.MessageTemplate, out var mt))
            {
                messageTemplate = mt;
            }
            else if (TryGetOptionalField(lineNumber, jsonElement, messageFields.Message, out var m))
            {
                messageTemplate = MessageTemplateSyntax.Escape(m);
            }
            else
            {
                messageTemplate = null;
            }

            var level = LogEventLevel.Information;
            if (TryGetOptionalField(lineNumber, jsonElement, messageFields.Level, out string l))
            {
                level = (LogEventLevel)Enum.Parse(typeof(LogEventLevel), l);
            }

            Exception? exception = null;
            if (TryGetOptionalField(lineNumber, jsonElement, messageFields.Exception, out string ex))
            {
                exception = TryPopulateException(ex, jsonElement);
            }

            var parsedTemplate = messageTemplate == null
                ? new MessageTemplate(Enumerable.Empty<MessageTemplateToken>())
                : Parser.Parse(messageTemplate);

            var renderings = Enumerable.Empty<Rendering>();

            if (jsonElement.TryGetProperty(messageFields.Renderings, out JsonElement renderingsElement))
            {
                if (renderingsElement.ValueKind != JsonValueKind.Array)
                {
                    throw new InvalidDataException(
                        $"The `{messageFields.Renderings}` value on line {lineNumber} is not an array as expected.");
                }

                renderings = parsedTemplate.Tokens
                    .OfType<PropertyToken>()
                    .Where(t => t.Format != null)
                    .Zip(renderingsElement.EnumerateArray(), (t, rd) => new Rendering(t.PropertyName, t.Format!, rd.ToString()))
                    .ToArray();
            }

            List<LogEventProperty> properties;
            if (jsonElement.TryGetProperty("Properties", out JsonElement propertiesElement) && propertiesElement.ValueKind == JsonValueKind.Object)
            {
                properties = propertiesElement.EnumerateObject()
                    .Where(f => !messageFields.All.Contains(f.Name))
                    .Select(f =>
                    {
                        var name = messageFields.Unescape(f.Name);
                        var renderingsByFormat = renderings.Where(rd => rd.Name == name).ToList();
                        return PropertyFactory.CreateProperty(name, f.Value, renderingsByFormat);
                    })
                    .ToList();
            }
            else
            {
                properties = jsonElement
                        .EnumerateObject()
                        .Where(f => !messageFields.All.Contains(f.Name))
                        .Select(f =>
                        {
                            var name = messageFields.Unescape(f.Name);
                            var renderingsByFormat = renderings.Where(rd => rd.Name == name).ToList();
                            return PropertyFactory.CreateProperty(name, f.Value, renderingsByFormat);
                        })
                        .ToList();
            }
            if (TryGetOptionalField(lineNumber, jsonElement, messageFields.EventId, out var eventId)) // TODO; should support numeric ids.
            {
                properties.Add(new LogEventProperty("@i", new ScalarValue(eventId)));
            }
            properties.Add(new LogEventProperty("Raw Data", new ScalarValue(JsonSerializer.Serialize(jsonElement))));
            return new LogEvent(timestamp, level, exception, parsedTemplate, properties);
        }

        private static Exception TryPopulateException(string header, JsonElement data)
        {
            if (data.TryGetProperty("ExceptionDetail", out JsonElement info) && info.ValueKind == JsonValueKind.Object)
            {
                var ex = new ExternalException(
                    string.Join(" ", header, GetOptionalString(info, "Message"), string.Empty),
                    info.TryGetProperty("HResult", out JsonElement hResultElement) && hResultElement.TryGetInt32(out int hResult) ? hResult : -1)
                {
                    Source = GetOptionalString(info, "Source"),
                };
                return ex;
            }
            return new TextException(header);
        }

        private static bool TryGetOptionalField(int lineNumber, JsonElement data, string field, out string value)
        {
            if (!data.TryGetProperty(field, out JsonElement token) || token.ValueKind == JsonValueKind.Null)
            {
                value = null!;
                return false;
            }

            if (token.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException($"The value of `{field}` on line {lineNumber} is not in a supported format.");
            }

            value = token.GetString() ?? string.Empty;
            return true;
        }

        private static DateTimeOffset GetRequiredTimestampField(int lineNumber, JsonElement data, string field)
        {
            if (!data.TryGetProperty(field, out JsonElement token) || token.ValueKind == JsonValueKind.Null)
            {
                throw new InvalidDataException($"The data on line {lineNumber} does not include the required `{field}` field.");
            }

            if (token.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException($"The value of `{field}` on line {lineNumber} is not in a supported format.");
            }

            if (token.TryGetDateTimeOffset(out DateTimeOffset offset))
            {
                return offset;
            }

            if (token.TryGetDateTime(out DateTime time))
            {
#pragma warning disable MA0132
                return time;
#pragma warning restore MA0132
            }

            var text = token.GetString() ?? string.Empty;
            return DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);
        }

        private static string? GetOptionalString(JsonElement data, string propertyName)
        {
            return data.TryGetProperty(propertyName, out JsonElement value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }

        private static JsonDocumentOptions CreateDocumentOptions()
        {
            return new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip,
            };
        }
    }
}