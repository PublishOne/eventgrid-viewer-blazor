namespace Blazor.EventGridViewer.Core.Models
{
    /// <summary>
    /// Class used as a model for EventGrid Events
    /// </summary>
    public class EventGridEventModel
    {
        /// <summary>
        /// EventGrid Id
        /// </summary>
        public string Id { get; set; }
        /// <summary>
        /// EventGrid Event Type
        /// </summary>
        public string EventType { get; set; }
        /// <summary>
        /// The event data payload
        /// </summary>
        public string Data { get; set; }
        /// <summary>
        /// EventGrid Subject
        /// </summary>
        public string Subject { get; set; }
        /// <summary>
        /// EventGrid Data
        /// </summary>
        public object EventData { get; set; }
        /// <summary>
        /// EventGrid Event Time
        /// </summary>
        public string EventTime { get; set; }

        public object OriginalEvent { get; set; }
    }
}
