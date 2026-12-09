using System;
using System.Collections.Generic;
using BetterInjectionSystem.Enums;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Data.BindData
{
    internal sealed class FactoryBindData<T> : BaseBindingData<T, IFactoryBinding<T>, IFactoryAllBinding<T>>, IDisposable, IFactoryBinding, IFactoryAllBinding<T>, INonLazyableBinding where T : class
    {
        private readonly object _lock = new();

        private Dictionary<Guid, T> _cachedInstances;
        private List<T> _pooledInstances;

        private T _instance;
        private int _maxPoolSize;
        private int _poolWarmupSize;

        private readonly Func<T> _factory;

        public FactoryBindData(Func<T> factory)
        {
            _factory = factory;
        }

        #region Instance Handling

        public override object GetInstance(Guid layerId) =>
            BindType switch
            {
                BindType.Transient => _factory(),
                BindType.Singleton => GetSingletonInstance(),
                BindType.Cached => GetCachedInstance(layerId),
                BindType.Pooled => GetPooledInstance(),
                _ => null
            };

        private object GetPooledInstance()
        {
            lock (_lock)
            {
                if (_pooledInstances is { Count: > 0 })
                {
                    var instance = _pooledInstances[^1];
                    _pooledInstances.RemoveAt(_pooledInstances.Count - 1);
                    return instance;
                }
            }

            return _factory();
        }

        private T GetSingletonInstance()
        {
            if (_instance != null) return _instance;
            lock (_lock)
            {
                return _instance ??= _factory();
            }
        }

        private T GetCachedInstance(Guid layerId)
        {
            lock (_lock)
            {
                if (_cachedInstances.TryGetValue(layerId, out var instance)) return instance;
                return _cachedInstances[layerId] = _factory();
            }
        }

        public override BindingInstanceState GetInstanceState()
        {
            lock (_lock)
            {
                var cachedLayerIds = _cachedInstances == null || _cachedInstances.Count == 0 ? Array.Empty<Guid>() : new List<Guid>(_cachedInstances.Keys).ToArray();
                return new BindingInstanceState(_instance != null, cachedLayerIds, _pooledInstances?.Count ?? 0, BindType == BindType.Pooled ? _maxPoolSize : 0);
            }
        }

        void IFactoryBinding.RemoveInstanceForLayer(Guid layerId)
        {
            if (_cachedInstances == null) return;

            lock (_lock)
            {
                if (_cachedInstances.Remove(layerId, out var instance))
                    if (instance is IDisposable disposable)
                        disposable.Dispose();
            }
        }

        void IFactoryBinding.ReturnPooledInstance(object obj)
        {
            if (obj is not T instance) return;
            lock (_lock)
            {
                _pooledInstances ??= new List<T>();
                if (_pooledInstances.Count < _maxPoolSize)
                    _pooledInstances.Add(instance);
                else if (instance is IDisposable disposableInstance)
                    disposableInstance.Dispose();
            }
        }

        #endregion Instance Handling

        #region DataBinding

        INonLazyableBinding IFactoryBinding<T>.AsPooled(int maxPoolSize, int poolWarmup)
        {
            if (poolWarmup > maxPoolSize) throw new ArgumentException("Pool warmup size can't be greater than max pool size");
            if (maxPoolSize <= 0) throw new ArgumentException("Max pool size can't be less than or equal to zero");
            if (poolWarmup < 0) throw new ArgumentException("Pool warmup size can't be less than zero");

            _maxPoolSize = maxPoolSize;
            _poolWarmupSize = poolWarmup;
            BindType = BindType.Pooled;
            return this;
        }

        INonLazyableBinding IFactoryBinding<T>.AsSingleton()
        {
            BindType = BindType.Singleton;
            return this;
        }

        void INonLazyableBinding.NonLazy()
        {
            switch (BindType)
            {
                case BindType.Singleton:
                    _instance = GetSingletonInstance();
                    break;
                case BindType.Pooled:
                    if (_poolWarmupSize > 0)
                    {
                        _pooledInstances = new List<T>();
                        for (var i = 0; i < _poolWarmupSize; i++) _pooledInstances.Add(_factory());
                    }

                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        void IFactoryBinding<T>.AsTransient() => BindType = BindType.Transient;

        void IFactoryBinding<T>.AsCached()
        {
            BindType = BindType.Cached;
            _cachedInstances = new Dictionary<Guid, T>();
        }

        #endregion

        /// <summary>
        /// Called when the map of this binding is released. The binding owns the instances it created and keeps: the singleton,
        /// the cached instances and the idle pooled instances are disposed here, and only here.
        /// </summary>
        public void Dispose()
        {
            lock (_lock)
            {
                if (_instance is IDisposable disposableSingleton) disposableSingleton.Dispose();
                _instance = null;

                if (_cachedInstances != null)
                {
                    foreach (var instance in _cachedInstances.Values)
                        if (instance is IDisposable disposable)
                            disposable.Dispose();
                    _cachedInstances.Clear();
                }

                if (_pooledInstances == null) return;
                {
                    foreach (var instance in _pooledInstances)
                        if (instance is IDisposable disposable)
                            disposable.Dispose();
                    _pooledInstances.Clear();
                }
            }
        }
    }
}
