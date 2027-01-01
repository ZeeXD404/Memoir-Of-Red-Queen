using System;
using System.Collections.Generic;

namespace RedQueen.Systems.Core
{
    public sealed class ServiceRegistry
    {
        private readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        private static ServiceRegistry _instance;
        public static ServiceRegistry Instance => _instance ??= new ServiceRegistry();

        public void Register<TService>(TService implementation) where TService : class
        {
            if (implementation == null)
            {
                throw new ArgumentNullException(nameof(implementation));
            }

            _services[typeof(TService)] = implementation;
        }

        public bool TryResolve<TService>(out TService service) where TService : class
        {
            if (_services.TryGetValue(typeof(TService), out object raw) && raw is TService typed)
            {
                service = typed;
                return true;
            }

            service = null;
            return false;
        }

        public TService Resolve<TService>() where TService : class
        {
            if (TryResolve<TService>(out TService service))
            {
                return service;
            }

            throw new InvalidOperationException($"Service of type {typeof(TService).Name} is not registered.");
        }

        public void Unregister<TService>() where TService : class
        {
            _services.Remove(typeof(TService));
        }

        public void Clear()
        {
            _services.Clear();
        }
    }
}
