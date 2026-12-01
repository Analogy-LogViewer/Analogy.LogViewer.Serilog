// Copyright 2013-2015 Serilog Contributors
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using Serilog.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Analogy.LogViewer.Serilog.DataTypes
{
    internal static class PropertyFactory
    {
        private const string TypeTagPropertyName = "$type";

        public static LogEventProperty CreateProperty(string name, JsonElement value, List<Rendering>? renderings)
        {
            if (string.IsNullOrEmpty(name))
            {
                name = "<empty key>";
            }

            return new LogEventProperty(name, CreatePropertyValue(value, renderings));
        }

        private static LogEventPropertyValue CreatePropertyValue(JsonElement value, List<Rendering>? renderings)
        {
            if (value.ValueKind == JsonValueKind.Null || value.ValueKind == JsonValueKind.Undefined)
            {
                return new ScalarValue(null);
            }

            if (value.ValueKind == JsonValueKind.Object)
            {
                value.TryGetProperty(TypeTagPropertyName, out JsonElement typeTag);
                return new StructureValue(
                    value.EnumerateObject()
                        .Where(property => !string.Equals(property.Name, TypeTagPropertyName, StringComparison.Ordinal))
                        .Select(property => CreateProperty(property.Name, property.Value, null)),
                    typeTag.ValueKind == JsonValueKind.String ? typeTag.GetString() : null);
            }

            if (value.ValueKind == JsonValueKind.Array)
            {
                return new SequenceValue(value.EnumerateArray().Select(element => CreatePropertyValue(element, null)));
            }

            var raw = GetScalarValue(value);
            if (renderings != null && renderings.Any())
            {
                return new RenderableScalarValue(raw, renderings);
            }

            return new ScalarValue(raw);
        }

        private static object? GetScalarValue(JsonElement value)
        {
            return value.ValueKind switch
            {
                JsonValueKind.String when value.TryGetDateTimeOffset(out DateTimeOffset offset) => offset,
                JsonValueKind.String when value.TryGetDateTime(out DateTime time) => time,
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number when value.TryGetInt32(out int intValue) => intValue,
                JsonValueKind.Number when value.TryGetInt64(out long longValue) => longValue,
                JsonValueKind.Number when value.TryGetDecimal(out decimal decimalValue) => decimalValue,
                JsonValueKind.Number when value.TryGetDouble(out double doubleValue) => doubleValue,
                JsonValueKind.Number => value.GetRawText(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => value.ToString(),
            };
        }
    }
}