using Serilog;
using Serilog.Core;
using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Analogy.LogViewer.Serilog.Sinks.Tests
{
    public partial class Form1 : Form
    {
        private Logger logger = CreateLogger();

        public Form1()
        {
            InitializeComponent();
        }

        private static Logger CreateLogger()
        {
            return new LoggerConfiguration()
                .Enrich.FromLogContext()
                .Enrich.WithMachineName()
                .Enrich.WithProcessId()
                .Enrich.WithThreadId()
                .Enrich.With<ProcessNameEnricher>()
                .WriteTo.AnalogyLogServerSink()
                .CreateLogger();
        }

        private void Form1Load(object sender, EventArgs e)
        {
        }

        private async void Button1Click(object sender, EventArgs e)
        {
            for (int i = 0; i < 1000; i++)
            {
                logger.Information("test {i}", i);
                await Task.Delay(250);
            }
        }

        private void Button2Click(object sender, EventArgs e)
        {
            logger = new LoggerConfiguration()
                .WriteTo.AnalogyLogServerSink(txtAddress.Text)
                .CreateLogger();
        }
    }
}