using System;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Data.Handles
{
    internal class FallbackResolverHandle : IFallbackResolverHandle, IInternalInjectionHandle
    {
        private readonly Guid _id = Guid.NewGuid();

        private Action<FallbackResolverHandle> _releaseFunc;
        private bool _isDisposed;

        Guid IInternalInjectionHandle.Id => _id;
        bool IInjectionHandle.IsExtinguished => _isDisposed;

        public FallbackResolverHandle(Action<FallbackResolverHandle> releaseFunc) => _releaseFunc = releaseFunc;

        public void Dispose()
        {
            if (_isDisposed) return;

            _releaseFunc(this);
        }

        void IInternalInjectionHandle.InternalDispose()
        {
            if (_isDisposed) return;

            _releaseFunc = null;
            _isDisposed = true;
        }
    }
}
