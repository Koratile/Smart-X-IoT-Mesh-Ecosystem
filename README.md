# Smart-X IoT Mesh Ecosystem

A .NET 10 based IoT telemetry ingestion, real-time processing, and predictive gateway for the Smart-X hybrid IoT ecosystem.

Built as part of **PROG7312 / AAPD7112 – Portfolio of Evidence (Part 3)**.

---

## Video Demonstrations

- **Part 3 Demo:** [INSERT_PART_3_YOUTUBE_LINK_HERE]

---

## Table of Contents

- [Overview](#overview)
- [Architecture](#architecture)
- [Prerequisites](#prerequisites)
- [Getting Started](#getting-started)
- [Running the Application](#running-the-application)
- [Authentication](#authentication)
- [API Endpoints](#api-endpoints)
- [Project Structure](#project-structure)
- [Part 2 Data Structures](#part-2-data-structures)
- [Part 3: Trees and Graphs Implementation](#part-3-trees-and-graphs-implementation)
- [Testing the Queue and Dictionary](#testing-the-queue-and-dictionary)
- [Testing a High-Priority Alert](#testing-a-high-priority-alert)
- [Testing the Network Topology (Part 3)](#testing-the-network-topology-part-3)
- [Testing Bulk Device Import](#testing-bulk-device-import)
- [Docker](#docker)
- [Technology Stack](#technology-stack)
- [Project Scope](#project-scope)

---

## Overview

The Smart-X ecosystem ingests telemetry data from thousands of distributed IoT microcontrollers (ESP32 chips) publishing multi-typed sensor data back to a central gateway.

**Part 3 completes the system by adding the Network Topology and Mesh Routing module**, utilising advanced Graph and Tree data structures.

### What's new in Part 3

- **Binary Search Tree (BST)** — O(log n) historical telemetry queries.
- **Mesh Graph** — Graph structure modelling ESP32 nodes and wireless links.
- **Breadth-First Search (BFS)** — Subnet discovery and failover routing.
- **Prim's Algorithm (MST)** — Minimum Spanning Tree for power-efficient routing.
- **Automated Unit Tests** — xUnit test project proving Queue, BST, and MST behaviour.
- **State Caching** — AppState service prevents page reloads on navigation.

---

## Architecture

| Project | Type | Purpose |
|---------|------|---------|
| **Smart-X.API** | ASP.NET Core Minimal API | Ingestion, graphs, trees, prediction engine |
| **Smart-X.Client** | Blazor WebAssembly | Dashboard, topology visualisation, predictions |
| **Smart-X.Shared** | Class Library | Models and DTOs shared across both projects |
| **Smart-X.Tests** | xUnit Test Project | Automated tests for queues, BST, and MST |

### Data Flow

```text
ESP32 Sensors / Simulator
        │
        ▼
Smart-X API
        │
        ├─ DeviceRegistry (O(1) lookup)
        ├─ TelemetryQueue (FIFO)
        ├─ CriticalAlertQueue (PriorityQueue)
        ├─ CommandUndoStack (Stack)
        ├─ TelemetryBST (O(log n) range queries)
        ├─ MeshGraph (BFS + Prim's MST)
        ├─ DisconnectedNodes (HashSet)
        └─ PredictiveActionEngine
        │
        ▼
Smart-X Client (Blazor WASM)
        │
        ▼
Interactive Dashboard
```

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Git](https://git-scm.com/)
- A modern browser (Chrome, Edge, or Firefox)
- Visual Studio 2022 or VS Code
- *Optional:* [Docker Desktop](https://www.docker.com/products/docker-desktop/)

**Verify installation:**

```bash
dotnet --version
# Expected: 10.0.x or later
```

---

## Getting Started

### 1. Clone the Repository

```bash
git clone https://github.com/yourusername/Smart-X.git
cd Smart-X
```

### 2. Restore Dependencies

```bash
dotnet restore
```

### 3. Build the Solution

```bash
dotnet build
```

Expected output:

```text
Smart-X.Shared net10.0 succeeded
Smart-X.API net10.0 succeeded
Smart-X.Client net10.0 browser-wasm succeeded
Smart-X.Tests net10.0 succeeded

Build succeeded
```

---

## Running the Application

The application requires **two terminals**.

### Terminal 1 — Start the API

```bash
cd Smart-X.API
dotnet run --urls "https://localhost:5001;http://localhost:5000"
```

### Terminal 2 — Start the Client

```bash
cd Smart-X.Client
dotnet run --urls "https://localhost:5002;http://localhost:5003"
```

### Open the Application

| Service | URL |
|---------|-----|
| **Client (main dashboard)** | http://localhost:5003 |
| **API Swagger UI** | http://localhost:5000/swagger |

---

## Authentication

The application uses **Firebase Authentication with Google Sign-In**.

The login screen offers **three authentication tabs**:
1. **Firebase** — Google Sign-In
2. **API Key** — Direct API access
3. **Guest** — Demo mode (bypasses auth for quick walkthroughs)

*Note: If Firebase is not configured, use the **Guest** tab to bypass authentication.*

---

## API Endpoints

All endpoints are under `/api/v1`.

### Sensors
| Method | Endpoint | Description |
|--------|----------|-------------|
| `GET` | `/sensors` | List all registered sensors |
| `GET` | `/sensors/stats` | Dashboard statistics |
| `POST` | `/sensors` | Register a single sensor |
| `POST` | `/sensors/bulk-import` | Bulk import from `.txt`/`.csv` |
| `POST` | `/sensors/{mac}/attachment` | Upload encrypted attachment |
| `GET` | `/sensors/{mac}/attachments` | List attachments |

### Telemetry & Trees (Part 1 & 3)
| Method | Endpoint | Description |
|--------|----------|-------------|
| `GET` | `/telemetry/alerts` | Recent anomaly alerts |
| `GET` | `/telemetry/{deviceId}` | Telemetry history for device |
| `POST` | `/telemetry/float` | Ingest a float packet |
| `GET` | `/telemetry/range?start=...&end=...` | **Part 3 BST range query** |

### Command Stream (Part 2)
| Method | Endpoint | Description |
|--------|----------|-------------|
| `GET` | `/command-stream/queue` | Inspect FIFO queue |
| `GET` | `/command-stream/priority` | Inspect priority queue |
| `GET` | `/command-stream/stack` | Inspect undo stack |
| `POST` | `/command-stream/issue` | Issue manual override command |
| `POST` | `/command-stream/undo` | Undo last command |
| `GET` | `/command-stream/timeline` | Chronological timeline |
| `GET` | `/command-stream/disconnected` | Unique disconnected devices |

### Network Topology (Part 3)
| Method | Endpoint | Description |
|--------|----------|-------------|
| `GET` | `/topology/graph` | Get adjacency list of the mesh |
| `GET` | `/topology/mst` | **Get Minimum Spanning Tree** |
| `GET` | `/topology/bfs/{mac}` | **Get BFS traversal from node** |

---

## Project Structure

```text
Smart-X/
│
├── Smart-X.API/
│   ├── Collections/
│   │   ├── TelemetryRingBuffer.cs
│   │   ├── PriorityAlertQueue.cs
│   │   ├── SearchHistoryStore.cs
│   │   ├── SmartXDataStructures.cs
│   │   ├── TelemetryBST.cs             # Part 3: Binary Search Tree
│   │   └── MeshGraph.cs                # Part 3: Graph + BFS + MST
│   │
│   ├── Services/
│   │   ├── SensorService.cs
│   │   ├── CommandStreamService.cs
│   │   ├── PredictiveActionEngine.cs
│   │   ├── TelemetryTimelineService.cs
│   │   ├── BulkImportService.cs
│   │   ├── TelemetryProcessor.cs
│   │   ├── RecursiveValidator.cs
│   │   └── FileEncryptionService.cs
│   │
│   ├── Program.cs
│   └── Smart-X.API.csproj
│
├── Smart-X.Client/
│   ├── Layout/
│   ├── Pages/
│   │   ├── Login.razor
│   │   ├── Landing.razor
│   │   ├── Ingestion.razor
│   │   ├── BulkImport.razor
│   │   ├── Dashboard.razor
│   │   ├── CommandStream.razor
│   │   ├── PredictiveInsights.razor
│   │   ├── SignalRadar.razor
│   │   ├── TelemetryStream.razor
│   │   ├── DeploymentTree.razor
│   │   ├── FileAttachments.razor
│   │   ├── DataStructures.razor
│   │   └── MeshTopology.razor          # Part 3: BFS + MST UI
│   │
│   ├── Services/
│   │   └── AppState.cs                 # State caching
│   │
│   ├── wwwroot/
│   │   ├── css/app.css
│   │   ├── js/firebase-auth.js
│   │   └── logo.png
│   │
│   ├── Program.cs
│   └── Smart-X.Client.csproj
│
├── Smart-X.Shared/
│   ├── Models/
│   │   ├── Sensor.cs
│   │   ├── SensorCategory.cs
│   │   ├── SensorReading.cs
│   │   ├── TelemetryPacket.cs
│   │   └── DeviceCommand.cs
│   ├── DTOs/
│   │   ├── SensorRegistrationRequest.cs
│   │   ├── TelemetryIngestRequest.cs
│   │   ├── SensorStats.cs
│   │   ├── BulkImportResult.cs
│   │   ├── PredictionRequests.cs
│   │   └── MstEdge.cs                  # Part 3 MST DTO
│   │
│   └── Smart-X.Shared.csproj
│
├── Smart-X.Tests/                      # Automated Unit Tests
│   ├── QueueAndStackTests.cs
│   ├── DataStructureTests.cs
│   └── Smart-X.Tests.csproj
│
├── Dockerfile.api
├── Dockerfile.client
├── docker-compose.yml
├── nginx.conf
├── .gitignore
├── UPDATES.md                          # Feedback Ledger
├── Smart-X.slnx
└── README.md
```

---

## Part 2 Data Structures

All named structures live in one central class: **`SmartXDataStructures`**.

| Name | Type | Purpose |
|------|------|---------|
| **TelemetryQueue** | `Queue<StreamPacket>` | FIFO processing of incoming telemetry |
| **CriticalAlertQueue** | `PriorityAlertQueue<AlertRecord>` | Critical alerts bypass FIFO |
| **CommandUndoStack** | `Stack<DeviceCommand>` | LIFO undo for manual overrides |
| **DeviceRegistry** | `Dictionary<string, Sensor>` | O(1) MAC-address lookups |
| **SensorTimeline** | `SortedDictionary<DateTime, List<AlertRecord>>` | Chronological timeline |
| **DisconnectedNodes** | `HashSet<string>` | Unique disconnected devices |
| **ActiveAlertDevices** | `HashSet<string>` | Unique active alerts |

---

## Part 3: Trees and Graphs Implementation

### 1. Telemetry Binary Search Tree (BST)
Historical telemetry is stored in a custom `TelemetryBST`. Unlike a flat list where a range query requires O(n) iteration, the BST allows O(log n) time complexity queries per sensor.
- **File:** `Smart-X.API/Collections/TelemetryBST.cs`
- **Usage:** Retrieves all telemetry readings within a specific timestamp range.

**Code Example: Range Query (Pruning)**
```csharp
// Prunes subtrees that fall outside the time window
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
```

### 2. Mesh Network Graph & Routing
The physical network is modelled using a custom `MeshGraph` (Adjacency List).
- **File:** `Smart-X.API/Collections/MeshGraph.cs`
- **BFS (Breadth-First Search):** Used to discover all active nodes connected to a specific gateway.
- **MST (Prim's Algorithm):** Used to calculate the Minimum Spanning Tree, identifying the most power-efficient routing path.

**Code Example: Prim's Algorithm (MST)**
```csharp
while (priorityQueue.Count > 0 && visited.Count < _adjacencyList.Count)
{
    var edge = priorityQueue.Dequeue();
    if (visited.Contains(edge.To)) continue; // Skip stale entries

    visited.Add(edge.To);
    mst.Add(new MstEdge { From = edge.From, To = edge.To, Distance = edge.Distance });

    foreach (var nextEdge in _adjacencyList[edge.To])
    {
        if (!visited.Contains(nextEdge.Node))
            priorityQueue.Enqueue((edge.To, nextEdge.Node, nextEdge.Distance), nextEdge.Distance);
    }
}
```

---

## Testing the Queue and Dictionary

### 1. Test the FIFO Queue
```bash
curl http://localhost:5000/api/v1/command-stream/queue
```
*(Expected: `depth` and `packets` array ordered oldest → newest).*

### 2. Test O(1) Dictionary Lookups
```bash
curl http://localhost:5000/api/v1/sensors
```
*(Behind the scenes, `DeviceRegistry` is a `Dictionary<string, Sensor>` keyed on MAC address).*

---

## Testing a High-Priority Alert

### 1. Send a normal packet
```bash
curl -X POST http://localhost:5000/api/v1/telemetry/float \
  -H "Content-Type: application/json" \
  --data-raw "{\"deviceId\":\"ESP32-001\",\"macAddress\":\"AA:BB:CC:DD:EE:01\",\"sensorType\":1,\"value\":25.0,\"location\":\"Zone A\"}"
```

### 2. Send a critical packet
```bash
curl -X POST http://localhost:5000/api/v1/telemetry/float \
  -H "Content-Type: application/json" \
  --data-raw "{\"deviceId\":\"ESP32-001\",\"macAddress\":\"AA:BB:CC:DD:EE:01\",\"sensorType\":1,\"value\":48.5,\"location\":\"Zone A\"}"
```

### 3. Inspect the priority queue
```bash
curl http://localhost:5000/api/v1/command-stream/priority
```
*(Expected: the critical alert appears before lower-severity alerts).*

---

## Testing the Network Topology (Part 3)

### 1. Test the MST (Prim's Algorithm)
```bash
curl http://localhost:5000/api/v1/topology/mst
```
Expected: A JSON array of 4 edges showing the most power-efficient routing paths.

### 2. Test BFS (Subnet Discovery)
```bash
curl "http://localhost:5000/api/v1/topology/bfs/AA:BB:CC:DD:EE:01"
```
Expected: An array of all connected MAC addresses.

### 3. Test the BST (Historical Range Query)
```bash
# 1. Send a test packet
curl -X POST http://localhost:5000/api/v1/telemetry/float \
  -H "Content-Type: application/json" \
  --data-raw "{\"deviceId\":\"ESP32-001\",\"macAddress\":\"AA:BB:CC:DD:EE:01\",\"sensorType\":1,\"value\":25.5,\"location\":\"ZoneA\"}"

# 2. Query the tree (last 5 minutes)
$start = (Get-Date).AddMinutes(-5).ToString("yyyy-MM-ddTHH:mm:ss")
$end = (Get-Date).AddMinutes(5).ToString("yyyy-MM-ddTHH:mm:ss")
curl "http://localhost:5000/api/v1/telemetry/range?start=$start&end=$end"
```

### 4. Verify on the UI
1. Open `http://localhost:5003/mesh-topology`
2. The MST panel on the right will show the 4 optimal edges.
3. Select a MAC address from the dropdown and click **Run BFS** to see the connected nodes.

---

## Running the Automated Tests

The project includes a `Smart-X.Tests` xUnit project proving the behaviour of the data structures.

```bash
cd Smart-X.Tests
dotnet test
```

Expected output:
```text
Passed!  - Failed: 0, Passed: 6, Skipped: 0, Total: 6
```

*(These tests cover FIFO Queue, Priority Queue, Undo Stack, BST Range Queries, BFS Traversal, and Prim's MST).*

---

## Docker (Optional)

```bash
docker-compose up -d --build
```
- Client: http://localhost:5002
- API: http://localhost:5000

---

## Technology Stack

| Layer | Technology |
|-------|-----------|
| **Backend** | ASP.NET Core Minimal API (.NET 10) |
| **Frontend** | Blazor WebAssembly (.NET 10) |
| **Authentication** | Firebase Authentication (Google Sign-In) |
| **Data Structures** | Queue, PriorityQueue, Stack, Dictionary, SortedDictionary, HashSet, BST, Graph |
| **Algorithms** | BFS, Prim's MST |
| **Testing** | xUnit |
| **Encryption** | AES-256-CBC |
| **Containerisation** | Docker, Docker Compose |

---

## Project Scope

### Implemented across all parts
- ✅ Firebase Google Sign-In authentication
- ✅ Real-time command stream with Queue, PriorityQueue, Stack
- ✅ Dictionary for O(1) device lookups
- ✅ SortedDictionary for chronological timeline
- ✅ HashSet for unique disconnected nodes
- ✅ Predictive Action Engine with pattern analysis
- ✅ Signal Radar visualisation
- ✅ Bulk device import from `.txt`/`.csv`
- ✅ **Binary Search Tree for historical range queries**
- ✅ **Graph structure with BFS traversal**
- ✅ **Prim's Algorithm for Minimum Spanning Tree (MST)**
- ✅ **Automated unit tests for all major data structures**
- ✅ **Network Topology visualisation page**
- ✅ **Feedback Incorporation Ledger (`UPDATES.md`)**

---

## Author

**Khumo Oratile Machoga**
**Student Number:** ST10396677
**Module:** PROG7312 / AAPD7112
**Institution:** The Independent Institute of Education (IIE)

---

## License

This project is submitted as academic work for **PROG7312 / AAPD7112**.

All rights reserved.
```
