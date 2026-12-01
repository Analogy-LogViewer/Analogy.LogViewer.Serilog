using Serilog.Events;
using System;
using System.IO;
using System.Text.Json;

namespace Analogy.LogViewer.Serilog.DataTypes
{
    /// <summary>
    /// Reads files produced by <em>Serilog.Formatting.Compact.CompactJsonFormatter</em>. Events
    /// are expected to be encoded as newline-separated JSON documents.
    /// </summary>
    public partial class LogEventReader : IDisposable
    {
        private readonly TextReader textReader;
        private readonly JsonDocumentOptions documentOptions;
        private readonly IMessageFields messageFields;
        private int lineNumber;

        /// <summary>
        /// Construct a <see cref="LogEventReader"/>.
        /// </summary>
        /// <param name="text">Text to read from.</param>
        /// <param name="messageFields"></param>
        /// <param name="documentOptions">If specified, JSON document options used when converting event documents.</param>
        public LogEventReader(TextReader text, IMessageFields messageFields, JsonDocumentOptions? documentOptions = null)
        {
            this.messageFields = messageFields ?? throw new ArgumentNullException(nameof(messageFields));
            textReader = text ?? throw new ArgumentNullException(nameof(text));
            this.documentOptions = documentOptions ?? CreateDocumentOptions();
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            textReader.Dispose();
        }

        /// <summary>
        /// Read a line from the input. Blank lines are skipped.
        /// </summary>
        /// <param name="result"></param>
        /// <returns>True if an event could be read; false if the end-of-file was encountered.</returns>
        /// <exception cref="InvalidDataException">The data format is invalid.</exception>
        public bool TryRead(out ParsingResult result)
        {
            var line = textReader.ReadLine();
            lineNumber++;
            while (string.IsNullOrWhiteSpace(line))
            {
                if (line == null)
                {
                    result = new ParsingResult(null, string.Empty);
                    return false;
                }

                line = textReader.ReadLine();
                lineNumber++;
            }

            using JsonDocument document = JsonDocument.Parse(line, documentOptions);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException($"The data on line {lineNumber} is not a complete JSON object.");
            }

            result = new ParsingResult(ReadFromJsonElement(lineNumber, document.RootElement, messageFields), line);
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
            return ReadFromJsonElement(jsonDocument.RootElement, messageFields);
        }
    }
}