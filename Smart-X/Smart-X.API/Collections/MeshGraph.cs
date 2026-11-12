using System;
using System.Collections.Generic;
using System.Linq;
using SmartX.Shared.DTOs;

namespace SmartX.API.Collections
{
    public class MeshGraph
    {
        private readonly Dictionary<string, List<(string Node, int Distance)>> _adjacencyList = new();

        public void AddNode(string mac)
        {
            if (!_adjacencyList.ContainsKey(mac))
                _adjacencyList[mac] = new List<(string, int)>();
        }

        public void AddEdge(string mac1, string mac2, int distance)
        {
            if (!_adjacencyList.ContainsKey(mac1)) AddNode(mac1);
            if (!_adjacencyList.ContainsKey(mac2)) AddNode(mac2);

            _adjacencyList[mac1].Add((mac2, distance));
            _adjacencyList[mac2].Add((mac1, distance)); // Undirected
        }

        // BFS: Find all nodes connected to a specific subnet/gateway
        public List<string> BFS(string startNode)
        {
            var visited = new HashSet<string>();
            var queue = new Queue<string>();
            var result = new List<string>();

            if (!_adjacencyList.ContainsKey(startNode)) return result;

            queue.Enqueue(startNode);
            visited.Add(startNode);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                result.Add(current);

                foreach (var neighbor in _adjacencyList[current])
                {
                    if (!visited.Contains(neighbor.Node))
                    {
                        visited.Add(neighbor.Node);
                        queue.Enqueue(neighbor.Node);
                    }
                }
            }
            return result;
        }

        // MST (Prim's Algorithm): Most power-efficient routing path
        public List<MstEdge> GetMinimumSpanningTree()
        {
            var mst = new List<MstEdge>();
            var visited = new HashSet<string>();
            var priorityQueue = new PriorityQueue<(string From, string To, int Distance), int>();

            if (_adjacencyList.Count == 0) return mst;

            // Start from the first node
            string start = _adjacencyList.Keys.First();
            visited.Add(start);

            foreach (var edge in _adjacencyList[start])
                priorityQueue.Enqueue((start, edge.Node, edge.Distance), edge.Distance);

            while (priorityQueue.Count > 0 && visited.Count < _adjacencyList.Count)
            {
                var edge = priorityQueue.Dequeue();
                if (visited.Contains(edge.To)) continue;

                visited.Add(edge.To);

                // Create the DTO object instead of adding a tuple
                mst.Add(new MstEdge
                {
                    From = edge.From,
                    To = edge.To,
                    Distance = edge.Distance
                });

                foreach (var nextEdge in _adjacencyList[edge.To])
                {
                    if (!visited.Contains(nextEdge.Node))
                        priorityQueue.Enqueue((edge.To, nextEdge.Node, nextEdge.Distance), nextEdge.Distance);
                }
            }

            return mst;
        }

        public Dictionary<string, List<(string Node, int Distance)>> GetAdjacencyList() => _adjacencyList;
    }
}