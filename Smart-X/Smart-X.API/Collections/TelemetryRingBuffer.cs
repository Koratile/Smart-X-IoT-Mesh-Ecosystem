using System;
using System.Collections;
using System.Collections.Generic;

namespace SmartX.API.Collections
{
    /// <summary>
    /// A bounded ring buffer that stores the most recent N telemetry packets.
    /// When the buffer is full, the oldest packet is overwritten by the newest.
    /// </summary>
    /// <remarks>
    /// This is a custom collection — it manages its own internal array and
    /// pointer state, rather than delegating to a built-in collection type.
    /// Wraparound is handled in O(1) per write. Iteration returns items from
    /// newest to oldest, which is the order most consumers need.
    /// </remarks>
    public class TelemetryRingBuffer<T> : IEnumerable<T>
    {
        private readonly T[] _buffer;
        private readonly int _capacity;
        private int _head;      // next write index
        private int _count;     // current number of stored items

        public TelemetryRingBuffer(int capacity)
        {
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero.");

            _capacity = capacity;
            _buffer = new T[capacity];
            _head = 0;
            _count = 0;
        }

        // Fixed capacity of the buffer.
        public int Capacity => _capacity;

        // Current number of stored items (never exceeds capacity).
        public int Count => _count;

        // True when no items have been written yet.
        public bool IsEmpty => _count == 0;

        // True when the buffer has wrapped at least once.
        public bool IsFull => _count == _capacity;


        // Adds a new item. If the buffer is full, the oldest item is overwritten.
        // O(1) per write.

        public void Add(T item)
        {
            _buffer[_head] = item;
            _head = (_head + 1) % _capacity;

            if (_count < _capacity)
                _count++;
        }

        // Returns the most recently added item (or default if empty).
        public T? PeekLatest()
        {
            if (_count == 0) return default;

            int lastIndex = (_head - 1 + _capacity) % _capacity;
            return _buffer[lastIndex];
        }

        // Returns the oldest item currently stored (or default if empty).
        public T? PeekOldest()
        {
            if (_count == 0) return default;

            int oldestIndex = _count < _capacity
                ? 0
                : _head;

            return _buffer[oldestIndex];
        }

        // Clears the buffer without reallocating.
        public void Clear()
        {
            Array.Clear(_buffer, 0, _buffer.Length);
            _head = 0;
            _count = 0;
        }

        // Converts the buffer to a list, ordered from newest to oldest.
        public List<T> ToList()
        {
            var result = new List<T>(_count);

            for (int i = 0; i < _count; i++)
            {
                int index = (_head - 1 - i + _capacity * 2) % _capacity;
                result.Add(_buffer[index]);
            }

            return result;
        }

        // Iterates from newest to oldest.
        public IEnumerator<T> GetEnumerator()
        {
            for (int i = 0; i < _count; i++)
            {
                int index = (_head - 1 - i + _capacity * 2) % _capacity;
                yield return _buffer[index];
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}