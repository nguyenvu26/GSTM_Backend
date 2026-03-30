using System.Text.Json.Serialization;

namespace GSTM.Requests
{
    public class User
    {
        [JsonPropertyName("login")]
        public string? Login { get; set; }

        [JsonPropertyName("email")]
        public string? Email { get; set; } // Thêm email (có thể cần cấu hình GitHub)
    }
}