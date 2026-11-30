using System;
using BetterInjectionSystem.Enums;
using BetterInjectionSystem.Exceptions;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Data.Handles
{
    internal class SingleValueHandle<T> : IInjectionInstanceHandle<T>, IInternalInjectionInstanceHandle where T : class
    {
        private readonly object _lock = new();
        private readonly BindingPointer _bindingPointer;

        private Action<IInjectionInstanceHandle> _releaseFunc;
        private Func<Guid, object> _instanceFactory;
        private bool _isDisposed;

        private T _resolvedValue;
        private readonly BindType _bindType;

        BindingPointer IInternalInjectionInstanceHandle.BindingPointer => _bindingPointer;
        BindType IInternalInjectionInstanceHandle.BindingType => _bindType;
        object IInternalInjectionInstanceHandle.Instance => _resolvedValue;
        Type IInternalInjectionInstanceHandle.RequestedType => typeof(T);
        Guid IInternalInjectionHandle.Id { get; } = Guid.NewGuid();
        bool IInjectionHandle.IsExtinguished => _isDisposed;

        public SingleValueHandle(Action<IInjectionInstanceHandle> releaseFunc, BindType bindType,
            Func<Guid, object> instanceFactory, BindingPointer bindingPointer)
        {
            _releaseFunc = releaseFunc;
            _instanceFactory = instanceFactory;
            _bindType = bindType;
            _bindingPointer = bindingPointer;
        }

        public T GetInstance()
        {
            ExtinguishedHandleException.ThrowIfExtinguished(this);

            if (_instanceFactory == null) return null;
            if (_resolvedValue != null) return _resolvedValue;

            lock (_lock)
            {
                if (_isDisposed) return null;
                return _resolvedValue ??= (T)_instanceFactory(_bindingPointer.LayerId);
            }
        }

        public void Dispose()
        {
            if (_isDisposed) return;

            _releaseFunc(this);
        }

        void IInternalInjectionHandle.InternalDispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            _instanceFactory = null;
            _resolvedValue = null;
            _releaseFunc = null;
        }
    }
}
