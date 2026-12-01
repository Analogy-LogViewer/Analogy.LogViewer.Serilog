namespace Analogy.LogViewer.Serilog.DataTypes
{
    internal sealed class Rendering
    {
        public Rendering(string name, string format, string rendered)
        {
            Name = name;
            Format = format;
            Rendered = rendered;
        }

        public string Name { get; }

        public string Format { get; }

        public string Rendered { get; }
    }
}