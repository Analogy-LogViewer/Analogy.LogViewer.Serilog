using Analogy.LogViewer.Serilog.IAnalogy;
using System;
using System.Reflection;
using System.Runtime.Versioning;

namespace Analogy.LogViewer.Serilog.WinForms
{
    public class SerilogDownloadInformationWinforms : Analogy.LogViewer.Template.AnalogyDownloadInformation
    {
        private string? installedVersionNumber;

        protected override string RepositoryURL { get; set; } = "https://api.github.com/repos/Analogy-LogViewer/Analogy.LogViewer.Serilog";

        public override TargetFrameworkAttribute CurrentFrameworkAttribute { get; set; } = Assembly.GetExecutingAssembly().GetCustomAttribute<TargetFrameworkAttribute>() ?? throw new InvalidOperationException("Target framework attribute is missing.");

        public override Guid FactoryId { get; set; } = SerilogPrimaryFactory.Id;

        public override string Name { get; set; } = "Serilog Data Provider";

        public override string InstalledVersionNumber
        {
            get
            {
                if (installedVersionNumber != null)
                {
                    return installedVersionNumber;
                }

                Assembly assembly = Assembly.GetExecutingAssembly();
                installedVersionNumber = assembly.GetName().Version?.ToString();
                return installedVersionNumber ?? string.Empty;
            }
        }
    }
}