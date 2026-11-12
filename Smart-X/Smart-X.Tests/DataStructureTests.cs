using System;
using System.Collections.Generic;
using SmartX.API.Collections;
using SmartX.Shared.Models;
using Xunit;

namespace SmartX.Tests
{
    public class DataStructureTests
    {
        [Fact]
        public void BST_GetRange_Returns_Correct_Timestamps()
        {
            // Arrange
            var bst = new TelemetryBST();
            var baseTime = new DateTime(2026, 1, 1, 14, 0, 0);

            // Insert data at 14:00, 14:30, 15:00, 15:30, 16:00
            bst.Insert(baseTime, new AlertRecord { DeviceId = "N1", NumericValue = 1 });
            bst.Insert(baseTime.AddMinutes(30), new AlertRecord { DeviceId = "N1", NumericValue = 2 });
            bst.Insert(baseTime.AddMinutes(60), new AlertRecord { DeviceId = "N1", NumericValue = 3 });
            bst.Insert(baseTime.AddMinutes(90), new AlertRecord { DeviceId = "N1", NumericValue = 4 });
            bst.Insert(baseTime.AddMinutes(120), new AlertRecord { DeviceId = "N1", NumericValue = 5 });

            // Act - Query between 14:15 and 15:45
            var results = bst.GetRange(baseTime.AddMinutes(15), baseTime.AddMinutes(105));

            // Assert - Should only return the 14:30, 15:00, and 15:30 readings
            Assert.Equal(3, results.Count);
            Assert.Equal(2, results[0].NumericValue);
            Assert.Equal(3, results[1].NumericValue);
            Assert.Equal(4, results[2].NumericValue);
        }

        [Fact]
        public void Graph_BFS_Finds_All_Connected_Nodes()
        {
            // Arrange
            var graph = new MeshGraph();
            graph.AddEdge("A", "B", 1);
            graph.AddEdge("B", "C", 1);
            graph.AddEdge("C", "D", 1);
            graph.AddNode("E"); // Isolated node

            // Act
            var result = graph.BFS("A");

            // Assert
            Assert.Contains("A", result);
            Assert.Contains("B", result);
            Assert.Contains("C", result);
            Assert.Contains("D", result);
            Assert.DoesNotContain("E", result);
        }

        [Fact]
        public void Graph_MST_Finds_Minimum_Spanning_Tree()
        {
            // Arrange
            var graph = new MeshGraph();
            // Triangle: A-B (1), B-C (2), A-C (3)
            // MST should pick A-B and B-C (Total cost: 3), skipping A-C
            graph.AddEdge("A", "B", 1);
            graph.AddEdge("B", "C", 2);
            graph.AddEdge("A", "C", 3);

            // Act
            var mst = graph.GetMinimumSpanningTree();

            // Assert
            Assert.Equal(2, mst.Count); // 2 edges for 3 nodes
            var totalCost = 0;
            foreach (var edge in mst) totalCost += edge.Distance;

            Assert.Equal(3, totalCost);
        }
    }
}