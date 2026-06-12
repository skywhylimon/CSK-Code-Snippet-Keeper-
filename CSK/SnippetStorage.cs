using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace CSK
{
    public static class SnippetStorage
    {
        private static readonly string FilePath = "snippets.json";

        public static List<Snippet> Load()
        {
            if (!File.Exists(FilePath))
            {
                return new List<Snippet>
                {
                    new Snippet
                    {
                        Title = "Пример C#",
                        Code = "Console.WriteLine(\"Hello World\");",
                        Language = "C#"
                    }
                };
            }

            try
            {
                string json = File.ReadAllText(FilePath);
                return JsonSerializer.Deserialize<List<Snippet>>(json) ?? new List<Snippet>();
            }
            catch
            {
                return new List<Snippet>();
            }
        }

        public static void Save(List<Snippet> snippets)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(snippets, options);
            File.WriteAllText(FilePath, json);
        }
    }
}
  