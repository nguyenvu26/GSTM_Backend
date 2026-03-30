using Newtonsoft.Json;
using System.Text.Json.Serialization;

namespace GSTM.Requests
{
    public class Repository
    {
        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }
    }
}