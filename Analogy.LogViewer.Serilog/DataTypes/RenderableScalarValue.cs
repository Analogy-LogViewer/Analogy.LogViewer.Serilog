using Serilog.Events;
using System;
using System.Collections.Generic;
using System.IO;

namespace Analogy.LogViewer.Serilog.DataTypes
{
    internal class RenderableScalarValue : ScalarValue
    {
        private readonly Dictionary<string, string> renderingsByFormat = new(StringComparer.Ordinal);

        public RenderableScalarValue(object? value, List<Rendering> renderings)
            : base(value)
        {
            if (renderings == null)
            {
                throw new ArgumentNullException(nameof(renderings));
            }

            foreach (var rendering in renderings)
            {
                renderingsByFormat[rendering.Format] = rendering.Rendered;
            }
        }

        public override void Render(TextWriter output, string? format = null, IFormatProvider? formatProvider = null)
        {
            if (format != null && renderingsByFormat.TryGetValue(format, out var rendering))
            {
                output.Write(rendering);
                return;
            }

            base.Render(output, format, formatProvider);
        }
    }
}