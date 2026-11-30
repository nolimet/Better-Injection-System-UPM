using System;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Data.Handles
{
    internal class MapHandle : IInjectionMapHandle, IInternalInjectionHandle
    {
        private readonly Guid _id;

        private Action<IInjectionMapHandle> _releaseFunc;
        private bool _isDisposed;

        Guid IInternalInjectionHandle.Id => _id;
        bool IInjectionHandle.IsExtinguished => _isDisposed;

        public MapHandle(Guid id, Action<IInjectionMapHandle> releaseFunc)
        {
            _releaseFunc = releaseFunc;
            _id = id;
        }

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
