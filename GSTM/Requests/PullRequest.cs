using Newtonsoft.Json;
using System.Text.Json.Serialization;

namespace GSTM.Requests
{
    public class PullRequest
    {
        [JsonPropertyName("user")]
        public User User { get; set; }

        [JsonPropertyName("number")]
        public int Number { get; set; } // MergeRequestId

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("body")]
        public string? Body { get; set; }

        [JsonPropertyName("merged")]
        public bool Merged { get; set; }
    }
}