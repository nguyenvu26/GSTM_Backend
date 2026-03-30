using Newtonsoft.Json;
using System.Text.Json.Serialization;

namespace GSTM.Requests
{
    public class Commit
    {
        [JsonPropertyName("id")]
        public string CommitId { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; }

        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        [JsonPropertyName("author")]
        public Author Author { get; set; }
    }
}