using System.Collections.Generic;
using SmartX.API.Services;
using SmartX.Shared.Models;
using Xunit;

namespace SmartX.Tests
{
    public class QueueAndStackTests
    {
        [Fact]
        public void FIFO_Queue_Returns_Items_In_Arrival_Order()
        {
            // Arrange
            var queue = new Queue<StreamPacket>();
            var p1 = new StreamPacket { DeviceId = "Node1" };
            var p2 = new StreamPacket { DeviceId = "Node2" };
            var p3 = new StreamPacket { DeviceId = "Node3" };

            // Act
            queue.Enqueue(p1);
            queue.Enqueue(p2);
            queue.Enqueue(p3);

            // Assert
            Assert.Equal("Node1", queue.Dequeue().DeviceId);
            Assert.Equal("Node2", queue.Dequeue().DeviceId);
            Assert.Equal("Node3", queue.Dequeue().DeviceId);
        }

        [Fact]
        public void Undo_Stack_Returns_Last_Issued_Command()
        {
            // Arrange
            var stack = new Stack<DeviceCommand>();
            var cmd1 = new DeviceCommand { DeviceId = "Node1", CommandType = "TriggerPump" };
            var cmd2 = new DeviceCommand { DeviceId = "Node2", CommandType = "OpenValve" };

            // Act
            stack.Push(cmd1);
            stack.Push(cmd2);

            // Assert - LIFO behaviour
            Assert.Equal("Node2", stack.Pop().DeviceId);
            Assert.Equal("Node1", stack.Pop().DeviceId);
        }

        [Fact]
        public void Undo_Stack_Empty_Returns_False_Without_Crashing()
        {
            // Arrange
            var stack = new Stack<DeviceCommand>();

            // Act & Assert
            Assert.Empty(stack);
            Assert.False(stack.TryPop(out _)); // Should not throw
        }
    }
}