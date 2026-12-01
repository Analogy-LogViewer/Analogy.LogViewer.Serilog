using Analogy.LogViewer.Serilog.DataTypes;
using Analogy.LogViewer.Serilog.IAnalogy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Analogy.LogViewer.Serilog.UnitTests
{
    [TestClass]
    public class JsonFormatTests
    {
        private string Folder { get; } = Environment.CurrentDirectory;

        [TestMethod]
        public async Task CompactJsonFormatFullFileTest()
        {
            JsonFileParser parser = new JsonFileParser(new CompactJsonFormatMessageFields());
            CancellationTokenSource cts = new CancellationTokenSource();
            string fileName = Path.Combine(Folder, "log files", "JsonFileCompactFormat.clef");
            MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
            var messages = (await parser.Process(fileName, cts.Token, forTesting)).ToList();
            Assert.AreEqual(2, messages.Count);
            Assert.IsTrue(string.Equals(messages[0].MachineName, "MY-MACHINE", StringComparison.Ordinal));
            Assert.IsTrue((messages[1].Text ?? string.Empty).StartsWith("An unknown error occurred", StringComparison.Ordinal));
            Assert.IsTrue(string.Equals(messages[1].Module, "My process", StringComparison.Ordinal));
        }

        [TestMethod]
        public async Task JsonFilePerLineTest()
        {
            JsonFormatterParser parser = new JsonFormatterParser(new JsonFormatMessageFields());
            CancellationTokenSource cts = new CancellationTokenSource();
            string fileName = Path.Combine(Folder, "log files", "JsonFormatPerLine.clef");
            MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
            var messages = (await parser.Process(fileName, cts.Token, forTesting)).ToList();
            Assert.AreEqual(2, messages.Count);

            //Assert.IsTrue(messages[0].Text == "Hello, { Name: \"nblumhardt\", Tags: [1, 2, 3] }, 0000007b at 06/07/2016 06:44:57","got"+ messages[0].Text);
            Assert.IsTrue(string.Equals(messages[0].User, "{ Name: \"nblumhardt\", Tags: [1, 2, 3] }", StringComparison.Ordinal));
        }

        [TestMethod]
        public async Task JsonFilePerFileTest()
        {
            JsonFileParser parser = new JsonFileParser(new JsonFormatMessageFields());
            CancellationTokenSource cts = new CancellationTokenSource();
            string fileName = Path.Combine(Folder, "log files", "JsonFormatPerFile.clef");
            MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
            var messages = (await parser.Process(fileName, cts.Token, forTesting)).ToList();
            Assert.AreEqual(2, messages.Count);

            //Assert.IsTrue(messages[0].Text == "Hello, { Name: \"nblumhardt\", Tags: [1, 2, 3] }, 0000007b at 06/07/2016 06:44:57","got"+ messages[0].Text);
            Assert.IsTrue(string.Equals(messages[0].User, "{ Name: \"nblumhardt\", Tags: [1, 2, 3] }", StringComparison.Ordinal));
        }

        [TestMethod]
        [DataRow("JsonFileCompactFormat.clef", FileFormat.CompactJsonFormatPerFile)]
        [DataRow("JsonFormatPerLine.clef", FileFormat.JsonFormatPerLine)]
        public void CompactJsonFormatTestAutomaticDetection(string fileName, FileFormat format)
        {
            string file = Path.Combine(Folder, "log files", fileName);
            var type = SerilogOfflineDataProvider.TryDetectFormat(file);
            Assert.AreEqual(format, type);
        }

        [TestMethod]
        public async Task JsonFilePerLineDateTimeWithOffsetTest()
        {
            JsonFormatterParser parser = new JsonFormatterParser(new JsonFormatMessageFields());
            CancellationTokenSource cts = new CancellationTokenSource();
            string fileName = Path.Combine(Folder, "log files", "JsonFormatPerLine.clef");
            MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
            var messages = (await parser.Process(fileName, cts.Token, forTesting)).ToList();
            Assert.AreEqual(2, messages.Count);
        }

        //[TestMethod]
        //public async Task ECSParserTest()
        //{
        //    JsonFormatterParser parser = new JsonFormatterParser(new ECSFormatMessageFields());
        //    CancellationTokenSource cts = new CancellationTokenSource();
        //    string fileName = @"C:\MVD2\Logs\ECS\ILIUM.log";
        //    MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
        //    var messages = (await parser.Process(fileName, cts.Token, forTesting)).ToList();
        //    Assert.IsTrue(messages.Count == 2);
        //    //Assert.IsTrue(messages[0].Text == "Hello, { Name: \"nblumhardt\", Tags: [1, 2, 3] }, 0000007b at 06/07/2016 06:44:57","got"+ messages[0].Text);
        //    Assert.IsTrue(messages[0].User == "{ Name: \"nblumhardt\", Tags: [1, 2, 3] }");
        //}
        [TestMethod]
        public async Task EmptyKeyInPropertyTest()
        {
            JsonFormatterParser parser = new JsonFormatterParser(new CompactJsonFormatMessageFields());
            CancellationTokenSource cts = new CancellationTokenSource();
            string fileName = Path.Combine(Folder, "log files", "empty_dictionary_key.clef");
            MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
            var messages = (await parser.Process(fileName, cts.Token, forTesting)).ToList();
            Assert.AreEqual(1, messages.Count);
            Assert.IsTrue(string.Equals(messages[0].Text, "A dictionary: @{ FirstKey: \"FirstItem\", SecondKey: \"SecondItem\", <empty key>: \"\", FourthKey: \"FourthItem\" }", StringComparison.Ordinal));
        }

        [TestMethod]
        public async Task JsonFileRendered1PerLineTest()
        {
            JsonFormatterParser parser = new JsonFormatterParser(new CompactJsonFormatMessageFields());
            CancellationTokenSource cts = new CancellationTokenSource();
            string fileName = Path.Combine(Folder, "log files", "rendered1.clef");
            MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
            var messages = (await parser.Process(fileName, cts.Token, forTesting)).ToList();
            Assert.AreEqual(2, messages.Count);
            Assert.IsTrue(string.Equals(messages[0].Text, "test", StringComparison.Ordinal));
            Assert.IsTrue(string.Equals(messages[1].Text, "test 2", StringComparison.Ordinal));
        }

        [TestMethod]
        public async Task JsonFileRendered2PerLineTest()
        {
            JsonFormatterParser parser = new JsonFormatterParser(new CompactJsonFormatMessageFields());
            CancellationTokenSource cts = new CancellationTokenSource();
            string fileName = Path.Combine(Folder, "log files", "rendered2.clef");
            MessageHandlerForTesting forTesting = new MessageHandlerForTesting();
            var messages = (await parser.Process(fileName, cts.Token, forTesting)).ToList();
            Assert.AreEqual(2, messages.Count);
            Assert.IsTrue(string.Equals(messages[0].Text, "test", StringComparison.Ordinal));
            Assert.IsTrue(string.Equals(messages[1].Text, "test 2", StringComparison.Ordinal));
        }
    }
}