using Azure.Messaging.EventGrid;
using Azure.Messaging.EventGrid.SystemEvents;
using Blazor.EventGridViewer.Core.Models;
using Blazor.EventGridViewer.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Blazor.EventGridViewer.ServerApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EventGridController : ControllerBase
    {
        private readonly IEventGridService _eventGridService;
        private readonly IAdapter<BinaryData, List<EventGridEventModel>> _eventGridSchemaAdapter;
        private readonly ILogger<EventGridController> _logger;

        public EventGridController(
            IEventGridService eventGridService,
            IAdapter<BinaryData, List<EventGridEventModel>> eventGridSchemaAdapter,
            ILogger<EventGridController> logger)
        {
            _eventGridService = eventGridService ?? throw new ArgumentNullException(nameof(eventGridService));
            _eventGridSchemaAdapter = eventGridSchemaAdapter ?? throw new ArgumentNullException(nameof(eventGridSchemaAdapter));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            _logger.LogDebug("EventGridController initialized");
        }

        /// <summary>
        /// Test Endpoint
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public string Get()
        {
            _logger.LogInformation("GET request received on EventGridController");
            return "EventGridController is up and running...";
        }

        /// <summary>
        /// Webhook for the Azure EventGrid
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> Post(CancellationToken cancellationToken)
        {
            var stopwatch = Stopwatch.StartNew();
            var correlationId = Guid.NewGuid().ToString();

            _logger.LogInformation("EventGrid POST request started. CorrelationId: {CorrelationId}", correlationId);

            try
            {
                // Log request headers for debugging
                _logger.LogDebug("Request headers: {@Headers}", Request.Headers.Select(h => new { h.Key, h.Value }));

                BinaryData events = await BinaryData.FromStreamAsync(Request.Body, cancellationToken).ConfigureAwait(false);

                _logger.LogInformation("Received EventGrid payload. Length: {Length}, CorrelationId: {CorrelationId}",
                    events?.ToMemory().Length ?? 0, correlationId);

                if (events == null || events.ToMemory().Length == 0)
                {
                    _logger.LogWarning("Received empty payload. CorrelationId: {CorrelationId}", correlationId);
                    return BadRequest("Empty payload received");
                }

                // Log the raw payload in development for debugging
                if (Request.Headers.TryGetValue("aeg-event-type", out StringValues value1) && value1 == "SubscriptionValidation")
                {
                    _logger.LogInformation("Subscription validation request detected. CorrelationId: {CorrelationId}", correlationId);
                }
                else
                {
                    _logger.LogDebug("Raw EventGrid payload: {Payload}", events.ToString());
                }

                List<EventGridEventModel> eventGridEventModels;
                try
                {
                    eventGridEventModels = _eventGridSchemaAdapter.Convert(events);
                    _logger.LogInformation("Successfully parsed {EventCount} events. CorrelationId: {CorrelationId}",
                        eventGridEventModels?.Count ?? 0, correlationId);
                }
                catch (Exception adapterEx)
                {
                    _logger.LogError(adapterEx, "Failed to convert EventGrid payload. CorrelationId: {CorrelationId}, Payload: {Payload}",
                        correlationId, events.ToString());
                    return StatusCode(StatusCodes.Status500InternalServerError, "Failed to parse EventGrid payload");
                }

                if (eventGridEventModels == null || eventGridEventModels.Count == 0)
                {
                    _logger.LogWarning("No events found in payload. CorrelationId: {CorrelationId}", correlationId);
                    return Ok();
                }

                foreach (var model in eventGridEventModels)
                {
                    _logger.LogInformation("Processing event: {EventType}, Subject: {Subject}, Id: {EventId}, CorrelationId: {CorrelationId}",
                        model.EventType, model.Subject, model.Id, correlationId);

                    // EventGrid validation message
                    if (IsValidationEvent(model.OriginalEvent, out var eventData))
                    {
                        try
                        {
                            var responseData = new SubscriptionValidationResponse()
                            {
                                ValidationResponse = eventData.ValidationCode
                            };

                            _logger.LogInformation("Returning validation response. CorrelationId: {CorrelationId}", correlationId);
                            return Ok(responseData);
                        }
                        catch (Exception validationEx)
                        {
                            _logger.LogError(validationEx, "Failed to process validation event. CorrelationId: {CorrelationId}", correlationId);
                            return StatusCode(StatusCodes.Status500InternalServerError, "Failed to process validation event");
                        }
                    }

                    // handle all other events
                    try
                    {
                        HandleEvent(model);
                        _logger.LogInformation("Successfully handled event: {EventType}. CorrelationId: {CorrelationId}",
                            model.EventType, correlationId);
                    }
                    catch (Exception handleEx)
                    {
                        _logger.LogError(handleEx, "Failed to handle event: {EventType}, Subject: {Subject}. CorrelationId: {CorrelationId}",
                            model.EventType, model.Subject, correlationId);
                        return StatusCode(StatusCodes.Status500InternalServerError, "Failed to handle event");
                    }
                }

                stopwatch.Stop();
                _logger.LogInformation("EventGrid POST request completed successfully. Duration: {Duration}ms, CorrelationId: {CorrelationId}",
                    stopwatch.ElapsedMilliseconds, correlationId);

                return Ok();
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(ex, "Unhandled exception in EventGrid POST endpoint. Duration: {Duration}ms, CorrelationId: {CorrelationId}",
                    stopwatch.ElapsedMilliseconds, correlationId);

                return StatusCode(StatusCodes.Status500InternalServerError, "Internal server error occurred");
            }

            static bool IsSystemEvent(object originalEvent, out object systemEventData)
            {
                systemEventData = null;
                if (originalEvent is EventGridEvent eventGridEvent && eventGridEvent.TryGetSystemEventData(out var data))
                {
                    systemEventData = data;
                    return true;
                }
                if (originalEvent is Azure.Messaging.CloudEvent cloudEvent && cloudEvent.TryGetSystemEventData(out data))
                {
                    systemEventData = data;
                    return true;
                }
                return false;
            }
            static bool IsValidationEvent(object originalEvent, out SubscriptionValidationEventData eventData)
            {
                eventData = null;
                if (IsSystemEvent(originalEvent, out var systemEventData) && systemEventData is SubscriptionValidationEventData validationEventData)
                {
                    eventData = validationEventData;
                    return true;
                }
                return false;
            }
        }

        /// <summary>
        /// Handle EventGrid Event
        /// </summary>
        /// <param name="model">EventGridEventModel</param>
        private void HandleEvent(EventGridEventModel model)
        {
            try
            {
                _logger.LogDebug("Handling event: {EventType}, Subject: {Subject}, Id: {EventId}",
                    model.EventType, model.Subject, model.Id);

                if (_eventGridService == null)
                {
                    _logger.LogError("EventGrid service is null - cannot handle event");
                    throw new InvalidOperationException("EventGrid service is not available");
                }

                var result = _eventGridService.RaiseEventReceivedEvent(model);

                _logger.LogDebug("Event handling result: {Result} for event: {EventId}", result, model.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling event: {EventType}, Subject: {Subject}, Id: {EventId}",
                    model.EventType, model.Subject, model.Id);
                throw; // Re-throw to be caught by the calling method
            }
        }
    }
}
