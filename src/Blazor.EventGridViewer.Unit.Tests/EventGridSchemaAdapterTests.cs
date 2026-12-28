using Azure.Messaging.EventGrid;
using Blazor.EventGridViewer.Core.Models;
using Blazor.EventGridViewer.Services.Adapters;
using Blazor.EventGridViewer.Services.Interfaces;
using System;
using System.Linq;
using Xunit;

namespace Blazor.EventGridViewer.Unit.Tests
{
    /// <summary>
    /// Test class used to test the EventGridSchemaAdapter
    /// </summary>
    public class EventGridSchemaAdapterTests
    {
        /// <summary>
        /// Testing that the Convert method throws an exception if the EventGridEvent is null
        /// </summary>
        [Fact]
        public void EventGridSchemaAdapterConvertNullThrowsExceptionTest()
        {
            // Arrange
            var adapter = new EventGridSchemaAdapter();

            // Act
            var exception = Record.Exception(() => adapter.Convert(null));

            // Assert
            Assert.NotNull(exception);
        }

        /// <summary>
        /// Testing that the Convert method can convert a EventGridEvent to a EventGridEventModel
        /// </summary>
        [Fact]
        public void EventGridSchemaAdapterConvertEventGridTest()
        {
            // Arrange
            BinaryData json = Data.GetMockEventGridEventJson();
            var adapter = new EventGridSchemaAdapter();
            var mockModel = EventGridEvent.ParseMany(json).FirstOrDefault();

            // Act
            var model = adapter.Convert(Data.GetMockEventGridEventJson()).FirstOrDefault();

            // Assert
            Assert.Equal(mockModel.Id, model.Id);
            Assert.Equal(mockModel.Subject, model.Subject);
            Assert.Equal(mockModel.EventType, model.EventType);
            Assert.Equal(mockModel.EventTime.ToString("o"), model.EventTime);
            Assert.Equal(mockModel.Data.ToString(), model.Data);
        }

        /// <summary>
        /// Testing that the Convert method can convert a CloudEvent to a EventGridEventModel
        /// </summary>
        [Fact]
        public void EventGridSchemaAdapterConvertCloudEventTest()
        {
            // Arrange
            BinaryData json = Data.GetMockCloudEventJson();
            var adapter = new EventGridSchemaAdapter();
            var mockModel = Azure.Messaging.CloudEvent.Parse(json);

            // Act
            var model = adapter.Convert(json).FirstOrDefault();

            // Assert
            Assert.Equal(mockModel.Id, model.Id);
            Assert.Equal(mockModel.Subject, model.Subject);
            Assert.Equal(mockModel.Type, model.EventType);
            Assert.Equal(mockModel.Time?.ToString("o"), model.EventTime);
            Assert.Equal(mockModel.Data.ToString(), model.Data);
        }
    }
}
