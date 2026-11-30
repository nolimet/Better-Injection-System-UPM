using System;
using System.Collections.Generic;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Data.Handles
{
    internal class InjectedObjectHandle : IInternalInjectedObjectHandle
    {
        private readonly Guid _id;

        private Action<IInjectedObjectHandle> _releaseFunc;

        protected object Target;
        protected bool IsDisposed;
        protected IReadOnlyList<IInjectedFieldHandle> InjectedFieldHandles;
        protected readonly IInjectionLayerHandle LayerHandle;

        Guid IInternalInjectionHandle.Id => _id;
        IInjectionLayerHandle IInternalInjectedObjectHandle.LayerHandle => LayerHandle;
        object IInternalInjectedObjectHandle.Target => Target;
        IReadOnlyList<IInjectedFieldHandle> IInternalInjectedObjectHandle.FieldHandles => InjectedFieldHandles;
        bool IInjectionHandle.IsExtinguished => IsDisposed;

        public InjectedObjectHandle(IInjectionLayerHandle layerHandle, Action<IInjectedObjectHandle> releaseFunc, object target, IReadOnlyList<IInjectedFieldHandle> injectedFieldHandles)
        {
            LayerHandle = layerHandle;
            _releaseFunc = releaseFunc;
            _id = Guid.NewGuid();
            Target = target;
            InjectedFieldHandles = injectedFieldHandles;
        }

        public virtual void Dispose()
        {
            if (IsDisposed) return;

            _releaseFunc(this);
        }

        public virtual void InternalDispose()
        {
            if (IsDisposed)
                return;

            IsDisposed = true;
            Target = null;
            _releaseFunc = null;
        }
    }
}
