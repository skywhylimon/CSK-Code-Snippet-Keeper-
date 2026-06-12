using System;
using System.Collections.Generic;

namespace CSK
{
    public class Snippet
    {
        public string Title { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Language { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime ModifiedAt { get; set; } = DateTime.Now;
        public bool IsFavorite { get; set; } = false;
        public List<string> Tags { get; set; } = new List<string>();   
    }
}
