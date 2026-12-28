using Azure.Messaging.EventGrid;
using Blazor.EventGridViewer.Core.Models;
using Blazor.EventGridViewer.Services.Interfaces;
using System;
using System.Collections.Generic;

namespace Blazor.EventGridViewer.Services.Adapters
{
    /// <summary>
    /// Class used to convert EventGrid messages from multiple schemas to a custom EventGridEventModel
    /// </summary>
    public class EventGridSchemaAdapter : IAdapter<BinaryData, List<EventGridEventModel>>
    {
        /// <summary>
        /// Method used to convert a schema to a EventGridEventModel
        /// </summary>
        /// <param name="t">json</param>
        /// <returns>EventGridEvent list</returns>
        public List<EventGridEventModel> Convert(BinaryData t)
        {
            ArgumentNullException.ThrowIfNull(t);

            if (TryParseMany(t, out var models))
                return models;
            else
                models = AdaptCloudEvent(t);

            return models;
        }

        private static bool TryParseMany(BinaryData t, out List<EventGridEventModel> models)
        {
            try
            {
                models = AdaptEventGridEvent(t);
                return true;
            }
            catch (ArgumentException)
            {
                models = null;
                return false;
            }
        }

        /// <summary>
        /// Method used to convert a CloudEvent to a EventGridEventModel
        /// </summary>
        /// <param name="t">json</param>
        /// <returns>EventGrid list</returns>
        private static List<EventGridEventModel> AdaptCloudEvent(BinaryData t)
        {
            var cloudEvent = Azure.Messaging.CloudEvent.Parse(t);

            List<EventGridEventModel> models = [ new EventGridEventModel
                {
                    Id = cloudEvent.Id,
                    EventType = cloudEvent.Type,
                    Subject = string.IsNullOrEmpty(cloudEvent.Subject) ? cloudEvent.Type : cloudEvent.Subject,
                    Data = cloudEvent.Data.ToString(),
                    EventData = cloudEvent.Data,
                    EventTime = cloudEvent.Time?.ToString("o"), // https://docs.microsoft.com/en-us/dotnet/api/system.datetime.tostring?view=netcore-3.1
                    OriginalEvent = cloudEvent
                }
            ];
            return models;
        }

        /// <summary>
        /// Method used to convert a EventGridEvent to a EventGridEventModel
        /// </summary>
        /// <param name="t">json</param>
        /// <returns>EventGrid list</returns>
        private static List<EventGridEventModel> AdaptEventGridEvent(BinaryData t)
        {
            var eventGridEvents = EventGridEvent.ParseMany(t);
            List<EventGridEventModel> models = [with(eventGridEvents.Length)];
            foreach (var eventGridEvent in eventGridEvents)
            {
                models.Add(new()
                {
                    Id = eventGridEvent.Id,
                    EventType = eventGridEvent.EventType,
                    Subject = string.IsNullOrEmpty(eventGridEvent.Subject) ? eventGridEvent.EventType : eventGridEvent.Subject,
                    Data = eventGridEvent.Data.ToString(),
                    EventData = eventGridEvent.Data,
                    EventTime = eventGridEvent.EventTime.ToString("o"), // https://docs.microsoft.com/en-us/dotnet/api/system.datetime.tostring?view=netcore-3.1
                    OriginalEvent = eventGridEvent
                });
            }
            return models;
        }
    }
}
