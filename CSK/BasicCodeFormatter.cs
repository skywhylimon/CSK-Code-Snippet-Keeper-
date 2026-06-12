using System;
using System.Text;
using System.Text.RegularExpressions;

namespace CSK
{
    public static class BasicCodeFormatter
    {
        public static string Format(string code, string language)
        {
            if (string.IsNullOrEmpty(code))
                return code;

            try
            {
                code = NormalizeLineEndings(code);
                code = RemoveTrailingWhitespace(code);

                switch (language?.ToLower())
                {
                    case "c#":
                    case "csharp":
                    case "java":
                    case "javascript":
                    case "js":
                    case "typescript":
                    case "ts":
                    case "cpp":
                    case "c++":
                    case "c":
                    case "php":
                    case "dart":
                        code = FormatCurlyBraces(code);
                        break;

                    case "python":
                    case "py":
                        code = FormatPythonIndentation(code);
                        break;

                    case "html":
                    case "xml":
                    case "xaml":
                        code = FormatXml(code);
                        break;

                    case "json":
                        code = FormatJson(code);
                        break;

                    case "css":
                        code = FormatCssBasic(code);
                        break;

                    case "sql":
                        code = FormatSqlBasic(code);
                        break;
                }

                return code;
            }
            catch
            {
                return code;
            }
        }

        private static string NormalizeLineEndings(string code)
        {
            return code.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", Environment.NewLine);
        }
        private static string RemoveTrailingWhitespace(string code)
        {
            return Regex.Replace(code, @"[ \t]+$", "", RegexOptions.Multiline);
        }

        private static string FormatCurlyBraces(string code)
        {
            // Простое форматирование отступов для C-подобных языков
            var lines = code.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
            var result = new StringBuilder();
            int indentLevel = 0;
            string indent = "    "; // 4 пробела

            foreach (string line in lines)
            {
                string trimmedLine = line.Trim();

                // Уменьшаем отступ для закрывающих скобок
                if (trimmedLine.StartsWith("}") || trimmedLine.StartsWith("]") || trimmedLine.StartsWith(")"))
                {
                    indentLevel = Math.Max(0, indentLevel - 1);
                }

                // Добавляем отступ (кроме пустых строк)
                if (string.IsNullOrWhiteSpace(trimmedLine))
                {
                    result.AppendLine();
                }
                else
                {
                    result.AppendLine(new string(' ', indentLevel * 4) + trimmedLine);
                }

                // Увеличиваем отступ для открывающих скобок
                if (trimmedLine.EndsWith("{") || trimmedLine.EndsWith("[") || trimmedLine.EndsWith("("))
                {
                    indentLevel++;
                }
            }

            return result.ToString().TrimEnd();
        }

        private static string FormatPythonIndentation(string code)
        {
            // Для Python оставляем как есть, только нормализуем отступы
            var lines = code.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
            var result = new StringBuilder();

            foreach (string line in lines)
            {
                // Заменяем табы на пробелы
                string formattedLine = line.Replace("\t", "    ");
                result.AppendLine(formattedLine);
            }

            return result.ToString().TrimEnd();
        }

        private static string FormatXml(string code)
        {
            try
            {
                var doc = new System.Xml.XmlDocument();
                doc.LoadXml(code);

                var sb = new StringBuilder();
                var settings = new System.Xml.XmlWriterSettings
                {
                    Indent = true,
                    IndentChars = "    ",
                    NewLineChars = Environment.NewLine,
                    NewLineHandling = System.Xml.NewLineHandling.Replace
                };

                using (var writer = System.Xml.XmlWriter.Create(sb, settings))
                {
                    doc.Save(writer);
                }

                return sb.ToString();
            }
            catch
            {
                // Если это невалидный XML, пробуем форматировать HTML
                return FormatHtmlBasic(code);
            }
        }

        private static string FormatHtmlBasic(string code)
        {
            // Простое форматирование HTML
            var lines = code.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
            var result = new StringBuilder();
            int indentLevel = 0;

            foreach (string line in lines)
            {
                string trimmedLine = line.Trim();

                if (trimmedLine.StartsWith("</"))
                {
                    indentLevel = Math.Max(0, indentLevel - 1);
                }

                if (!string.IsNullOrWhiteSpace(trimmedLine))
                {
                    result.AppendLine(new string(' ', indentLevel * 4) + trimmedLine);
                }

                if (trimmedLine.StartsWith("<") && !trimmedLine.StartsWith("</") &&
                    !trimmedLine.EndsWith("/>") && !trimmedLine.Contains("</"))
                {
                    indentLevel++;
                }
            }

            return result.ToString().TrimEnd();
        }

        private static string FormatJson(string code)
        {
            try
            {
                var obj = System.Text.Json.JsonSerializer.Deserialize<object>(code);
                return System.Text.Json.JsonSerializer.Serialize(obj, new System.Text.Json.JsonSerializerOptions
                {
                    WriteIndented = true
                });
            }
            catch
            {
                return code;
            }
        }
        private static string FormatCssBasic(string code)
        {
            var lines = code.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
            var result = new StringBuilder();
            bool inRules = false;

            foreach (string line in lines)
            {
                string trimmedLine = line.Trim();

                if (string.IsNullOrWhiteSpace(trimmedLine))
                {
                    result.AppendLine();
                    continue;
                }

                if (trimmedLine.EndsWith("{"))
                {
                    result.AppendLine(trimmedLine);
                    inRules = true;
                }
                else if (trimmedLine == "}")
                {
                    result.AppendLine(trimmedLine);
                    inRules = false;
                }
                else if (inRules)
                {
                    result.AppendLine("    " + trimmedLine);
                }
                else
                {
                    result.AppendLine(trimmedLine);
                }
            }

            return result.ToString().TrimEnd();
        }

        private static string FormatSqlBasic(string code)
        {
            // Простое форматирование SQL - делаем заглавными ключевые слова
            string[] keywords = { "SELECT", "FROM", "WHERE", "INSERT", "UPDATE", "DELETE",
                                  "CREATE", "ALTER", "DROP", "TABLE", "INTO", "VALUES",
                                  "SET", "JOIN", "LEFT", "RIGHT", "INNER", "OUTER", "ON",
                                  "AND", "OR", "NOT", "IN", "EXISTS", "BETWEEN", "LIKE",
                                  "ORDER", "BY", "GROUP", "HAVING", "LIMIT", "OFFSET",
                                  "AS", "DISTINCT", "CASE", "WHEN", "THEN", "ELSE", "END" };

            string result = code;
            foreach (string keyword in keywords)
            {
                result = Regex.Replace(result, $@"\b{keyword}\b", keyword, RegexOptions.IgnoreCase);
            }

            return result;
        }
    }
}
