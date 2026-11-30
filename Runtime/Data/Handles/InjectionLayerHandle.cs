using System;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Data.Handles
{
    internal class InjectionLayerHandle : IInjectionLayerHandle, IInternalInjectionLayerHandle
    {
        private readonly Guid _id;

        private InjectionLayer _layer;
        private Action<IInjectionLayerHandle> _releaseFunc;
        private bool _isDisposed;

        Guid IInternalInjectionHandle.Id => _id;
        InjectionLayer IInternalInjectionLayerHandle.Layer => _layer;
        bool IInjectionHandle.IsExtinguished => _isDisposed || (_layer?.IsDisposed ?? true);

        public InjectionLayerHandle(InjectionLayer layer, Action<IInjectionLayerHandle> releaseFunc)
        {
            _id = layer.Id;
            _layer = layer;
            _releaseFunc = releaseFunc;
        }

        public void Dispose()
        {
            if (_isDisposed) return;

            _releaseFunc(this);
        }

        void IInternalInjectionHandle.InternalDispose()
        {
            if (_isDisposed) return;

            _layer = null;
            _isDisposed = true;
            _releaseFunc = null;
        }
    }
}
