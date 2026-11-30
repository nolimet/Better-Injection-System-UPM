using System;
using BetterInjectionSystem.Data.BindData;
using BetterInjectionSystem.Interfaces;
using JetBrains.Annotations;

namespace BetterInjectionSystem
{
    public sealed partial class DiContainer
    {
        public void UnBind<T>() where T : class
        {
            lock (SyncLock)
            {
                if (_currentContext == null) throw new InvalidOperationException("No binding context set. Do not call from outside the map.");

                _currentContext.RemoveBinding<T>();
            }
        }

        public IFactoryBinding<T> Bind<T>() where T : class, new()
        {
            lock (SyncLock)
            {
                if (_currentContext == null) throw new InvalidOperationException("No binding context set. Do not call from outside the map.");
                if (typeof(T) == typeof(object)) throw new InvalidOperationException("Cannot bind to object");

                var bindData = new FactoryBindData<T>(() => new T());
                _currentContext.AddBinding(bindData);
                return bindData;
            }
        }

        public IInstanceBinding<T> Bind<T>([NotNull] T instance) where T : class
        {
            lock (SyncLock)
            {
                if (_currentContext == null) throw new InvalidOperationException("No binding context set. Do not call from outside the map.");
                if (typeof(T) == typeof(object)) throw new InvalidOperationException("Cannot bind to object");

                var bindData = new InstanceBindData<T>(instance);
                _currentContext.AddBinding(bindData);
                return bindData;
            }
        }

        public IFactoryBinding<T> Bind<T>([NotNull] Func<T> factoryMethod) where T : class
        {
            lock (SyncLock)
            {
                if (_currentContext == null) throw new InvalidOperationException("No binding context set. Do not call from outside the map.");

                var bindData = new FactoryBindData<T>(factoryMethod);
                _currentContext.AddBinding(bindData);
                return bindData;
            }
        }
    }
}
