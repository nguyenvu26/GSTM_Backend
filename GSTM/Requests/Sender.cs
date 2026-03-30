using System.Text.Json.Serialization;

namespace GSTM.Requests
{
    public class Sender
    {
        [JsonPropertyName("login")]
        public string Login { get; set; }

        [JsonPropertyName("id")]
        public int Id { get; set; }
    }
}