using System.Text.Json.Serialization;

namespace GSTM.Requests
{
    public class Pusher
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("email")]
        public string Email { get; set; }
    }
}