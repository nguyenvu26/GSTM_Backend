using GSTM.Enums;
using Newtonsoft.Json;
using System.Reflection;
using System.Text.Json.Serialization;
using static Azure.Core.HttpHeader;

namespace GSTM.Requests
{
    public class WebhookPayload
    {
        [JsonPropertyName("action")]
        public string? Action { get; set; } // Có thể null cho push

        [JsonPropertyName("number")]
        public int? Number { get; set; } // Có thể null

        [JsonPropertyName("pull_request")]
        public PullRequest? PullRequest { get; set; } // Có thể null cho push

        [JsonPropertyName("ref")]
        public string? Ref { get; set; } // Thêm ref cho push

        [JsonPropertyName("commits")]
        public List<Commit>? Commits { get; set; } // Thêm commits cho push

        [JsonPropertyName("repository")]
        public Repository? Repository { get; set; }

        [JsonPropertyName("sender")]
        public Sender? Sender { get; set; }

        [JsonPropertyName("pusher")]
        public Pusher? Pusher { get; set; } // Có thể null cho pull_request

        public WebhookEventType EventType { get; set; }
    }
}