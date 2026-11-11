using System;
using System.Collections;
using System.Collections.Generic;
using SmartX.Shared.Models;

namespace SmartX.API.Collections
{
    /// <summary>
    /// A custom priority queue for telemetry alerts.
    /// Regardless of arrival time, critical alerts are processed before warnings.
    /// Implements binary min-heap internally (lower priority number = higher priority).
    /// </summary>
    /// Priority mapping from highest to lowest:
    /// Critical = 0
    /// Medium = 1
    /// Low = 2
    /// Normal = 3
    public class PriorityAlertQueue<T> where T : class
    {
        private readonly List<Entry> _heap = new();
        private readonly Func<T, int> _prioritySelector;

        public PriorityAlertQueue(Func<T, int> prioritySelector) 
        {
            _prioritySelector = prioritySelector ?? throw new ArgumentNullException(nameof(prioritySelector));
        }

        public int Count => _heap.Count;
        public bool IsEmpty => _heap.Count == 0;

        // Adds an item to the queue. 0(log n).
        public void Enqueue(T item)
        {
        int priority = _prioritySelector(item);
            _heap.Add(new Entry(item, priority));
            BubbleUp(_heap.Count -1);
        }

        // Removes and returns the highest-priority item. 0(log n).
        public T? Dequeue()
        {
            if (_heap.Count == 0) return null;

            var root = _heap[0].Item;
            int lastIndex = _heap.Count - 1;
            _heap[0] = _heap[lastIndex];
            _heap.RemoveAt(lastIndex);

            if (_heap.Count > 0) BubbleDown(0);
            return root;
        }

        // Returns the highest-priority item without removing it.
        public T? Peek() => _heap.Count > 0 ? _heap[0].Item : null;

        // Returns a snapshot ordered by priority (highest first).
        public List<T> ToOrderedList()
        {
            var snapshot = new PriorityAlertQueue<T>(_prioritySelector);
            foreach (var entry in _heap) snapshot.Enqueue(entry.Item);

            var result = new List<T>();
            while (!snapshot.IsEmpty)
            {
                var next =  snapshot.Dequeue();
                if (next != null) result.Add(next);
            }
            return result;
        }

        // - Heap operations -
        private void BubbleUp(int index)
        {
            while (index > 0)
            {
                int parent = (index - 1) / 2;
                if(_heap[index].Priority >= _heap[parent].Priority) break;

                (_heap[index], _heap[parent]) = (_heap[parent], _heap[index]);
                index = parent;
            }
        }

        private void BubbleDown(int index)
        {
            int count = _heap.Count;
            while (true)
            {
                int left = 2 * index + 1;
                int right = 2 * index + 2;
                int smallest = index;

                if (left < count && _heap[left].Priority < _heap[smallest].Priority)
                    smallest = left;
                if (right < count && _heap[right].Priority < _heap[smallest].Priority)
                    smallest = right;

                if (smallest == index) break;

                (_heap[index], _heap[smallest]) = (_heap[smallest], _heap[index]);
                index = smallest;
            }
        }

        private readonly struct Entry
        {
            public T Item { get; }
            public int Priority { get; }
            public Entry(T item, int priority) { Item = item; Priority = priority; }
        }
    }
}

