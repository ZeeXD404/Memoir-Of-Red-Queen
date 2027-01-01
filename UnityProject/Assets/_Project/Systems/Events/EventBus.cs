using System;
using System.Collections.Generic;

namespace RedQueen.Systems.Events
{
    public interface IEventBus
    {
        void Subscribe<TEvent>(Action<TEvent> handler);
        void Unsubscribe<TEvent>(Action<TEvent> handler);
        void Publish<TEvent>(in TEvent payload);
        void Clear();
    }

    public sealed class EventBus : IEventBus
    {
        private readonly Dictionary<Type, List<Delegate>> _subscribers = new Dictionary<Type, List<Delegate>>();
        private readonly List<Delegate> _dispatchBuffer = new List<Delegate>(16);

        private static EventBus _global;
        public static EventBus Global => _global ??= new EventBus();

        public void Subscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            Type key = typeof(TEvent);
            if (!_subscribers.TryGetValue(key, out List<Delegate> handlers))
            {
                handlers = new List<Delegate>(8);
                _subscribers[key] = handlers;
            }

            if (!handlers.Contains(handler))
            {
                handlers.Add(handler);
            }
        }

        public void Unsubscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null)
            {
                return;
            }

            Type key = typeof(TEvent);
            if (_subscribers.TryGetValue(key, out List<Delegate> handlers))
            {
                handlers.Remove(handler);
            }
        }

        public void Publish<TEvent>(in TEvent payload)
        {
            Type key = typeof(TEvent);
            if (!_subscribers.TryGetValue(key, out List<Delegate> handlers) || handlers.Count == 0)
            {
                return;
            }

            _dispatchBuffer.Clear();
            for (int i = 0; i < handlers.Count; i++)
            {
                _dispatchBuffer.Add(handlers[i]);
            }

            for (int i = 0; i < _dispatchBuffer.Count; i++)
            {
                if (_dispatchBuffer[i] is Action<TEvent> typed)
                {
                    typed.Invoke(payload);
                }
            }
        }

        public void Clear()
        {
            _subscribers.Clear();
            _dispatchBuffer.Clear();
        }
    }
}
