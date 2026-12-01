using System.Text.Json;
using System.Text.Json.Serialization;

namespace Analogy.LogViewer.Serilog
{
    [JsonSerializable(typeof(SerilogSettings))]
    internal sealed partial class SerilogSettingsJsonSerializerContext : JsonSerializerContext
    {
    }
}