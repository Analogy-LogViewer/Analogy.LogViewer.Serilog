using Analogy.Interfaces;
using Analogy.Interfaces.WinForms;
using Analogy.LogViewer.Serilog.IAnalogy;
using Analogy.LogViewer.Serilog.WinForms.Properties;
using System.Drawing;

namespace Analogy.LogViewer.Serilog.WinForms
{
    public class SerilogOfflineDataProviderWinForms : SerilogOfflineDataProvider, IAnalogyOfflineDataProviderWinForms
    {
        string? IAnalogyDataProvider.OptionalTitle
        {
            get => OptionalTitle ?? string.Empty;
            set => OptionalTitle = value ?? string.Empty;
        }

        public virtual Image? LargeImage { get; set; } = Resources.AnalogySerilog32x32;

        public virtual Image? SmallImage { get; set; } = Resources.AnalogySerilog16x16;

        public virtual Image? GetDataProviderSmallImage() => SmallImage;

        public virtual Image? GetDataProviderLargeImage() => LargeImage;

        public virtual Image? GetDataProviderToolTipSmallImage() => SmallImage;

        public virtual Image? GetDataProviderToolTipLargeImage() => LargeImage;
    }
}