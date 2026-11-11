using System;
using System.Collections.Generic;
using SmartX.Shared.Models;

namespace SmartX.API.Collections
{
    public class TelemetryBST
    {
        public class Node
        {
            public DateTime Timestamp { get; set; }
            public List<AlertRecord> Readings { get; set; } = new();
            public Node? Left { get; set; }
            public Node? Right { get; set; }

            public Node(DateTime timestamp)
            {
                Timestamp = timestamp;
            }
        }

        private Node? _root;

        public void Insert(DateTime timestamp, AlertRecord reading)
        {
            _root = InsertRec(_root, timestamp, reading);
        }

        private Node InsertRec(Node? root, DateTime timestamp, AlertRecord reading)
        {
            if (root == null)
            {
                var newNode = new Node(timestamp);
                newNode.Readings.Add(reading);
                return newNode;
            }

            if (timestamp < root.Timestamp)
                root.Left = InsertRec(root.Left, timestamp, reading);
            else if (timestamp > root.Timestamp)
                root.Right = InsertRec(root.Right, timestamp, reading);
            else
                root.Readings.Add(reading); // Same timestamp

            return root;
        }

        // O(log n) range query
        public List<AlertRecord> GetRange(DateTime start, DateTime end)
        {
            var result = new List<AlertRecord>();
            GetRangeRec(_root, start, end, result);
            return result;
        }

        private void GetRangeRec(Node? node, DateTime start, DateTime end, List<AlertRecord> result)
        {
            if (node == null) return;

            if (node.Timestamp >= start && node.Timestamp <= end)
                result.AddRange(node.Readings);

            if (node.Timestamp > start)
                GetRangeRec(node.Left, start, end, result);

            if (node.Timestamp < end)
                GetRangeRec(node.Right, start, end, result);
        }
    }
}