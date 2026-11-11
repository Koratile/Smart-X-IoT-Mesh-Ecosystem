using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartX.API.Services
{
    /// <summary>
    /// Recursive validation for nested device deployment trees.
    /// Validates: Sub-Zone B -> Zone 1 -> Facility A
    /// </summary>
    public class RecursiveValidator
    {
        public class DeviceNode
        {
            public string Id { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Type { get; set; } = string.Empty; // "Facility", "Zone", "SubZone", "Node"
            public List<DeviceNode> Children { get; set; } = new();
            public bool IsValid { get; set; } = true;
            public string? ValidationError { get; set; }
            public DateTime CreatedAt { get; set; }
            public string? MacAddress { get; set; }
        }

        private int _maxDepth = 100;

        /// <summary>
        /// Validates a device deployment tree recursively.
        /// The validation path starts at the leaf and walks upward to the root.
        /// </summary>
        public bool ValidateDeviceTree(DeviceNode node, List<string> validationPath, int depth = 0)
        {
            if (depth > _maxDepth)
            {
                node.ValidationError = $"Maximum recursion depth exceeded ({_maxDepth} levels)";
                node.IsValid = false;
                return false;
            }

            // Base case: path exhausted → we've reached the leaf
            if (!validationPath.Any())
            {
                return ValidateLeafNode(node);
            }

            // The first element of the remaining path MUST match this node's name
            string currentTarget = validationPath.First();
            var remainingPath = validationPath.Skip(1).ToList();

            if (node.Name != currentTarget)
            {
                node.ValidationError = $"Expected '{currentTarget}', found '{node.Name}'";
                node.IsValid = false;
                return false;
            }

            // If there's no more path, this node IS the leaf
            if (!remainingPath.Any())
            {
                return ValidateLeafNode(node);
            }

            // Find the next child and recurse
            string nextTarget = remainingPath.First();
            var child = FindChildByName(node, nextTarget);

            if (child == null)
            {
                node.ValidationError = $"Child '{nextTarget}' not found in node '{node.Name}'";
                node.IsValid = false;
                return false;
            }

            return ValidateDeviceTree(child, remainingPath, depth + 1);
        }

        /// <summary>
        /// Recursively searches descendants for a matching node name.
        /// </summary>
        private DeviceNode? FindChildByNameRecursive(DeviceNode node,string name)
        {
            if (node.Name == name)
                return node;

            foreach (var child in node.Children)
            {
                var found = FindChildByNameRecursive(child, name);

                if (found != null)
                    return found;
            }

            return null;
        }

        // Recursively find a device by ID with depth tracking.
        public DeviceNode? FindDeviceRecursive(DeviceNode node,string deviceId,int depth = 0)
        {
            // Limit recursion depth to prevent stack overflow.
            if (depth > _maxDepth)
            {
                throw new InvalidOperationException(
                    $"Maximum recursion depth exceeded ({_maxDepth} levels)");
            }

            if (node.Id == deviceId)
            {
                return node;
            }

            foreach (var child in node.Children)
            {
                var result = FindDeviceRecursive(
                    child,
                    deviceId,
                    depth + 1);

                if (result != null)
                {
                    return result;
                }
            }

            return null;
        }

        /// <summary>
        /// Get the full path of a device recursively.
        /// </summary>
        public string GetDevicePath(DeviceNode node,string deviceId,string currentPath = "",int depth = 0)
        {
            if (depth > _maxDepth)
            {
                return string.Empty;
            }

            string newPath = string.IsNullOrEmpty(currentPath)
                ? node.Name
                : $"{currentPath} -> {node.Name}";

            if (node.Id == deviceId)
            {
                return newPath;
            }

            foreach (var child in node.Children)
            {
                var result = GetDevicePath(
                    child,
                    deviceId,
                    newPath,
                    depth + 1);

                if (!string.IsNullOrEmpty(result))
                {
                    return result;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Count total nodes in tree recursively.
        /// </summary>
        public int CountNodes(DeviceNode node)
        {
            int count = 1; // Count this node.

            foreach (var child in node.Children)
            {
                count += CountNodes(child);
            }

            return count;
        }

        /// <summary>
        /// Find all nodes of a specific type recursively.
        /// </summary>
        public List<DeviceNode> FindNodesByType(DeviceNode node,string type)
        {
            var result = new List<DeviceNode>();

            if (node.Type == type)
            {
                result.Add(node);
            }

            foreach (var child in node.Children)
            {
                result.AddRange(
                    FindNodesByType(child, type));
            }

            return result;
        }

        /// <summary>
        /// Validates that the current node matches the expected level
        /// and that the node structure is correct.
        /// </summary>
        private bool ValidateNodeLevel(DeviceNode node,string expectedName)
        {
            if (node.Name != expectedName)
            {
                node.ValidationError =
                    $"Expected '{expectedName}', found '{node.Name}'";

                node.IsValid = false;
                return false;
            }

            // Additional validation logic per type.
            switch (node.Type)
            {
                case "Facility":

                    if (!node.Children.Any(
                        c => c.Type == "Zone"))
                    {
                        node.ValidationError =
                            "Facility must have at least one zone";

                        node.IsValid = false;
                        return false;
                    }

                    break;

                case "Zone":

                    if (!node.Children.Any())
                    {
                        node.ValidationError =
                            "Zone must have at least one SubZone";

                        node.IsValid = false;
                        return false;
                    }

                    break;

                case "SubZone":

                    if (!node.Children.Any(
                        c => c.Type == "Node"))
                    {
                        node.ValidationError =
                            "SubZone must have at least one Node";

                        node.IsValid = false;
                        return false;
                    }

                    break;
            }

            return true;
        }

        /// <summary>
        /// Validates the leaf node.
        /// </summary>
        private bool ValidateLeafNode(DeviceNode node)
        {
            if (node.Children.Any())
            {
                node.ValidationError =
                    "Leaf node should have no children";

                node.IsValid = false;
                return false;
            }

            if (node.Type != "Node")
            {
                node.ValidationError =
                    $"Leaf node should be of type 'Node', found '{node.Type}'";

                node.IsValid = false;
                return false;
            }

            // Validate MAC address if present.
            if (!string.IsNullOrEmpty(node.MacAddress)&& !IsValidMacAddress(node.MacAddress))
            {
                node.ValidationError =
                    $"Invalid MAC address: {node.MacAddress}";

                node.IsValid = false;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Finds a direct child by name.
        /// </summary>
        private DeviceNode? FindChildByName(DeviceNode node,string name)
        {
            return node.Children
                .FirstOrDefault(c => c.Name == name);
        }

        /// <summary>
        /// Validates a MAC address in AA:BB:CC:DD:EE:FF format.
        /// </summary>
        private bool IsValidMacAddress(string mac)
        {
            // Simple MAC validation:
            // AA:BB:CC:DD:EE:FF format.
            var parts = mac.Split(':');

            if (parts.Length != 6)
                return false;

            foreach (var part in parts)
            {
                if (part.Length != 2)
                    return false;

                if (!System.Text.RegularExpressions.Regex.IsMatch(
                    part,
                    @"^[0-9A-Fa-f]{2}$"))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Builds a sample validation path for testing.
        /// </summary>
        public static DeviceNode BuildSampleDeviceTree()
        {
            return new DeviceNode
            {
                Id = "FAC-001",
                Name = "Facility A",
                Type = "Facility",
                CreatedAt = DateTime.UtcNow,

                Children = new List<DeviceNode>
                {
                    new DeviceNode
                    {
                        Id = "ZONE-001",
                        Name = "Zone 1",
                        Type = "Zone",
                        CreatedAt = DateTime.UtcNow,

                        Children = new List<DeviceNode>
                        {
                            new DeviceNode
                            {
                                Id = "SUBZ-001",
                                Name = "Sub-Zone B",
                                Type = "SubZone",
                                CreatedAt = DateTime.UtcNow,

                                Children = new List<DeviceNode>
                                {
                                    new DeviceNode
                                    {
                                        Id = "NODE-001",
                                        Name = "Node 42",
                                        Type = "Node",
                                        MacAddress = "AA:BB:CC:DD:EE:42",
                                        CreatedAt = DateTime.UtcNow,
                                        Children = new()
                                    },

                                    new DeviceNode
                                    {
                                        Id = "NODE-002",
                                        Name = "Node 43",
                                        Type = "Node",
                                        MacAddress = "AA:BB:CC:DD:EE:43",
                                        CreatedAt = DateTime.UtcNow,
                                        Children = new()
                                    }
                                }
                            }
                        }
                    }
                }
            };
        }
    }
}