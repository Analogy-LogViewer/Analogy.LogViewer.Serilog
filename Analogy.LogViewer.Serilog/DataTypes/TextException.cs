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

using System;

namespace Analogy.LogViewer.Serilog.DataTypes
{
    internal class TextException : Exception
    {
        private readonly string? text;

        public TextException()
        {
        }

        public TextException(string message)
            : base(message)
        {
            text = message;
        }

        public TextException(string message, Exception innerException)
            : base(message, innerException)
        {
            text = message;
        }

        public override string ToString()
        {
            return text ?? base.ToString();
        }
    }
}