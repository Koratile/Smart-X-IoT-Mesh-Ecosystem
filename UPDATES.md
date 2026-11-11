# Smart-X Project - Feedback Incorporation Ledger

This document tracks the structural improvements and bug fixes applied to the Smart-X ecosystem based on lecturer feedback from Parts 1 and 2.

## Part 1 Feedback (Received: 12 Oct 2026)
- **Feedback:** The generic `TelemetryPacket<T>` lacked a `where T : struct` constraint, leading to implicit boxing when stored as `object`. The collections were all built-in (List, Dictionary).
  - **Fix:** Added the `where T : struct` constraint to `TelemetryPacket<T>`. Refactored `SensorService` to use strongly-typed ring buffers. Created a custom `TelemetryRingBuffer<T>` collection to manage memory bounds and satisfy the custom collection requirement.

## Part 2 Feedback (Received: 8 Nov 2026)
- **Feedback:** "A few pages reload their data when you come back, which cost some navigation marks."
  - **Fix:** Implemented a `AppState` singleton service in the Client. `Landing.razor`, `PredictiveInsights.razor`, and `DataStructures.razor` now check this state before re-fetching, preserving dashboard state across asynchronous navigation.
- **Feedback:** "To go further, link searches to the commands that followed them and show how many times each pattern has been seen."
  - **Fix:** Updated `PredictiveActionEngine.cs`. The pattern-matching algorithm now uses a sliding 60-second window. The UI now explicitly outputs: *"Seen X time(s): You searched 'A' and then issued 'B'"*.
- **Feedback:** "A one timeline for every sensor layout would make per sensor charts simpler."
  - **Fix (Implementation in Part 3):** The `SensorTimeline` is now backed by a custom `BinarySearchTree` (`TelemetryBST`). This allows efficient O(log n) range queries per sensor instead of iterating a massive dictionary, preparing the system for per-sensor charts.
