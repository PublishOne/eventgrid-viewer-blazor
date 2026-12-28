using System.Text.Json.Serialization;

namespace Blazor.EventGridViewer.Core.Models
{
    // Reference: https://github.com/cloudevents/spec/blob/v1.0/spec.md#example
    public class CloudEvent
    {
        [JsonPropertyName("specversion")]
        public string SpecVersion { get; set; }

        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("source")]
        public string Source { get; set; }

        [JsonPropertyName("subject")]
        public string Subject { get; set; }

        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("time")]
        public string Time { get; set; }

        [JsonPropertyName("data")]
        public object Data { get; set; }
    }
}
