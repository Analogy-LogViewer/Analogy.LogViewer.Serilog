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
    public partial class LogEventReader
    {
        private static readonly MessageTemplateParser Parser = new MessageTemplateParser();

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
                    .Where(token => token.Format != null)
                    .Zip(renderingsElement.EnumerateArray(), (token, rendering) => new Rendering(token.PropertyName, token.Format!, rendering.ToString()))
                    .ToArray();
            }

            List<LogEventProperty> properties;
            if (jsonElement.TryGetProperty("Properties", out JsonElement propertiesElement) && propertiesElement.ValueKind == JsonValueKind.Object)
            {
                properties = propertiesElement.EnumerateObject()
                    .Where(field => !messageFields.All.Contains(field.Name, StringComparer.Ordinal))
                    .Select(field =>
                    {
                        var name = messageFields.Unescape(field.Name);
                        var renderingsByFormat = renderings.Where(rendering => string.Equals(rendering.Name, name, StringComparison.Ordinal)).ToList();
                        return PropertyFactory.CreateProperty(name, field.Value, renderingsByFormat);
                    })
                    .ToList();
            }
            else
            {
                properties = jsonElement.EnumerateObject()
                    .Where(field => !messageFields.All.Contains(field.Name, StringComparer.Ordinal))
                    .Select(field =>
                    {
                        var name = messageFields.Unescape(field.Name);
                        var renderingsByFormat = renderings.Where(rendering => string.Equals(rendering.Name, name, StringComparison.Ordinal)).ToList();
                        return PropertyFactory.CreateProperty(name, field.Value, renderingsByFormat);
                    })
                    .ToList();
            }

            if (TryGetOptionalField(lineNumber, jsonElement, messageFields.EventId, out var eventId))
            {
                properties.Add(new LogEventProperty("@i", new ScalarValue(eventId)));
            }

            properties.Add(new LogEventProperty("Raw Data", new ScalarValue(jsonElement.GetRawText())));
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