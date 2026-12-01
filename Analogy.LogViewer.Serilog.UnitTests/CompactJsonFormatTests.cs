using Analogy.LogViewer.Serilog.DataTypes;
using Analogy.LogViewer.Serilog.IAnalogy;
using Analogy.LogViewer.Serilog.Managers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Analogy.LogViewer.Serilog.UnitTests
{
    [TestClass]
    public class CompactJsonFormatTests
    {
        private string Folder { get; } = Environment.CurrentDirectory;

        [TestMethod]
        [DataRow("CompactJsonFormat.clef", 4, "2016-10-12T04:46:58.0554314Z")]
        [DataRow("CompactJsonFormatSourceContextTest.clef", 2, "2020-06-18T18:03:19.2248275Z")]
        [DataRow("CompactJsonFormatTestColumns.clef", 4, "2020-06-26T14:21:34.7233612Z")]
        [DataRow("CompactJsonFormat.gz", 4, "2016-10-12T04:46:58.0554314Z")]
        public async Task OfflineProviderParserTimestampTest(string fileName, int numberOfMessages, string datetimeToParse)
        {
            SerilogOfflineDataProvider parser = new SerilogOfflineDataProvider();
            UserSettingsManager.UserSettings.Settings.SupportFormats = new List<string> { "*.Clef", "*.log", "*.gz", "*.zip" };
            CancellationTokenSource cts = new CancellationTokenSource();
            string file = Path.Combine(Folder, "log files", fileName);
            MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
            var messages = (await parser.Process(file, forTesting, cts.Token)).ToList();
            DateTimeOffset dto = DateTimeOffset.Parse(datetimeToParse, System.Globalization.CultureInfo.InvariantCulture);
            Assert.AreEqual(numberOfMessages, messages.Count);
            Assert.AreEqual(dto, messages[0].Date);
        }

        [TestMethod]
        [DataRow("CompactJsonFormat.clef")]
        [DataRow("CompactJsonFormatSourceContextTest.clef")]
        [DataRow("CompactJsonFormatTestColumns.clef")]
        [DataRow("CompactJsonFormat.gz")]
        public void CompactJsonFormatTestAutomaticDetection(string fileName)
        {
            string file = Path.Combine(Folder, "log files", fileName);
            var type = SerilogOfflineDataProvider.TryDetectFormat(file);
            Assert.AreEqual(FileFormat.CompactJsonFormatPerLine, type);
        }

        [TestMethod]

        // [DataRow("rendered1.clef", 2, "test 2")]
        [DataRow("rendered2.clef", 2, "test 2")]
        public async Task OfflineProviderParserAlreadyRenderedTest(string fileName, int numberOfMessages, string text)
        {
            SerilogOfflineDataProvider parser = new SerilogOfflineDataProvider();
            UserSettingsManager.UserSettings.Settings.SupportFormats = new List<string> { "*.Clef", "*.log", "*.gz", "*.zip" };
            CancellationTokenSource cts = new CancellationTokenSource();
            string file = Path.Combine(Folder, "log files", fileName);
            MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
            var messages = (await parser.Process(file, forTesting, cts.Token)).ToList();
            Assert.AreEqual(numberOfMessages, messages.Count);
            Assert.IsTrue(string.Equals(messages[1].Text, text, StringComparison.Ordinal));
        }

        [TestMethod]
        public async Task CompactJsonFormatParserTest()
        {
            CompactJsonFormatParser parser = new CompactJsonFormatParser();
            CancellationTokenSource cts = new CancellationTokenSource();
            string fileName = Path.Combine(Folder, "log files", "CompactJsonFormat.clef");
            MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
            var messages = (await parser.Process(fileName, cts.Token, forTesting)).ToList();
            Assert.AreEqual(4, messages.Count);
            Assert.IsTrue(string.Equals(messages[0].Text, "Hello, { Name: \"nblumhardt\", Id: 101 }", StringComparison.Ordinal));
        }

        // Test reading the (optional) source context
        [TestMethod]
        public async Task CompactJsonFormatSourceContextTest()
        {
            CompactJsonFormatParser parser = new CompactJsonFormatParser();
            CancellationTokenSource cts = new CancellationTokenSource();
            string fileName = Path.Combine(Folder, "log files", "CompactJsonFormatSourceContextTest.clef");
            MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
            var messages = (await parser.Process(fileName, cts.Token, forTesting)).ToList();
            Assert.AreEqual(2, messages.Count);

            // The first event doesn't have a source context
            var firstEvent = messages[0];
            Assert.IsTrue(string.Equals(firstEvent.Text, "Hello, Serilog!", StringComparison.Ordinal));
            Assert.IsTrue(string.Equals(firstEvent.Source, string.Empty, StringComparison.Ordinal));
            Assert.AreEqual(1, firstEvent.ThreadId);
            Assert.IsNotNull(firstEvent.Module);
            Assert.IsNotNull(firstEvent.FileName);
            Assert.IsNotNull(firstEvent.User);
            Assert.IsNotNull(firstEvent.MethodName);

            // The second event should have a source context
            var secondEvent = messages[1];
            Assert.IsTrue(string.Equals(secondEvent.Text, "Contextual Log", StringComparison.Ordinal));
            Assert.IsTrue(string.Equals(secondEvent.Source, "SerilogLogging.Program", StringComparison.Ordinal));
            Assert.AreEqual(1, secondEvent.ThreadId);
            Assert.IsNotNull(secondEvent.Module);
            Assert.IsNotNull(secondEvent.FileName);
            Assert.IsNotNull(secondEvent.User);
            Assert.IsNotNull(secondEvent.MethodName);
        }

        [TestMethod]
        public async Task CompactJsonFormatTestColumns()
        {
            CompactJsonFormatParser parser = new CompactJsonFormatParser();
            CancellationTokenSource cts = new CancellationTokenSource();
            string fileName = Path.Combine(Folder, "log files", "CompactJsonFormatTestColumns.clef");
            MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
            var messages = (await parser.Process(fileName, cts.Token, forTesting)).ToList();
            Assert.AreEqual(4, messages.Count);

            // The first event doesn't have a source context
            Assert.IsTrue(string.Equals(messages[0].MachineName, "Test", StringComparison.Ordinal));
            Assert.IsNotNull(messages[1].AdditionalProperties);
            Assert.IsTrue(messages[1].AdditionalProperties!.TryGetValue("CustomProperty", out var customProperty));
            Assert.IsTrue(string.Equals(customProperty, "\"Custom Value\"", StringComparison.Ordinal));
        }

        [TestMethod]
        public async Task CompactJsonFormatTestGZFile()
        {
            CompactJsonFormatParser parser = new CompactJsonFormatParser();
            CancellationTokenSource cts = new CancellationTokenSource();
            string fileName = Path.Combine(Folder, "log files", "CompactJsonFormat.gz");
            MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
            var messages = (await parser.Process(fileName, cts.Token, forTesting)).ToList();
            Assert.AreEqual(4, messages.Count);

            // The first event doesn't have a source context
            Assert.IsNotNull(messages[2].AdditionalProperties);
            Assert.IsTrue(messages[2].AdditionalProperties!.TryGetValue("Tags", out var tags));
            Assert.IsTrue(string.Equals(tags, "[\"test\", \"orange\"]", StringComparison.Ordinal));
        }

        [TestMethod]
        public async Task CompactJsonFormatDatePropertyShouldBeKeptAsText()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.clef");
            try
            {
                string row = "{\"@t\":\"2026-10-15T18:40:26.5929398Z\",\"@mt\":\"Headers\",\"Date\":[\"Thu, 15 Oct 2026 18:40:27 GMT\"]}";
                await File.WriteAllTextAsync(tempFile, row);

                CompactJsonFormatParser parser = new CompactJsonFormatParser();
                CancellationTokenSource cts = new CancellationTokenSource();
                MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
                var messages = (await parser.Process(tempFile, cts.Token, forTesting)).ToList();
                Assert.AreEqual(1, messages.Count);
                Assert.AreEqual(DateTimeOffset.Parse("2026-10-15T18:40:26.5929398Z", System.Globalization.CultureInfo.InvariantCulture), messages[0].Date);
                Assert.IsNotNull(messages[0].AdditionalProperties);
                var additionalProperties = messages[0].AdditionalProperties!;
                Assert.IsTrue(additionalProperties.ContainsKey("Date (property)"));
                Assert.IsFalse(additionalProperties.ContainsKey("Date"));
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }
    }
}