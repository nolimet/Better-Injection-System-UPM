using System;
using System.Collections.Generic;
using BetterInjectionSystem.Helpers;
using BetterInjectionSystem.Interfaces;
using BetterInjectionSystem.Resolvers;

namespace BetterInjectionSystem.Data.Handles
{
    internal sealed class DeferredInjectionHandle : InjectedObjectHandle
    {
        public readonly Action Callback;
        public readonly Action<Exception> OnFailed;
        public readonly List<Type> RequiredTypes = new();
        private readonly ObjectResolver _resolver;
        private Action<DeferredInjectionHandle, IInjectionLayerHandle> _releaseFunc;

        private Exception _failure;

        public DeferredInjectionHandle(ObjectResolver resolver, IInjectionLayerHandle layerHandle,
            Action<DeferredInjectionHandle, IInjectionLayerHandle> releaseFunc, object target,
            IReadOnlyList<IInjectedFieldHandle> injectedFieldHandles, Action callback, Action<Exception> onFailed)
            : base(layerHandle, null, target, injectedFieldHandles ?? Array.Empty<IInjectedFieldHandle>())
        {
            Callback = callback;
            OnFailed = onFailed;
            _resolver = resolver;
            _releaseFunc = releaseFunc;
        }

        /// <summary>
        /// Injects the target, called under the container lock. Never throws: when the injection fails the target is left untouched,
        /// the handle is released and the failure is reported by <see cref="InvokeCallback"/>.
        /// </summary>
        public void Resolve()
        {
            try
            {
                InjectedFieldHandles = _resolver.ResolveFieldHandlesForObject(Target, LayerHandle);
                _resolver.CompletePendingInjection(this);
            }
            catch (Exception e)
            {
                _failure = e;
                Dispose();
            }
        }

        /// <summary>
        /// Invokes the callback, or reports the failure of <see cref="Resolve"/>, outside the container lock.
        /// The callback is skipped when the handle was disposed in the meantime, for instance by an earlier callback.
        /// </summary>
        public void InvokeCallback()
        {
            if (_failure != null)
            {
                var failure = _failure;
                _failure = null;
                ReportFailure(failure);
                return;
            }

            if (IsDisposed) return;

            try
            {
                Callback?.Invoke();
            }
            catch (Exception e)
            {
                //The injection itself succeeded, so this does not go to OnFailed
                UnityEngine.Debug.LogException(e);
            }
        }

        /// <summary>Passes the failure to <see cref="OnFailed"/>, or logs it when there is none or it throws. Never throws, the other pending callbacks still have to run.</summary>
        private void ReportFailure(Exception failure)
        {
            if (OnFailed == null)
            {
                UnityEngine.Debug.LogException(failure);
                return;
            }

            try
            {
                OnFailed(failure);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogException(new AggregateException(failure, e));
            }
        }

        public override void Dispose()
        {
            if (IsDisposed) return;

            _releaseFunc(this, LayerHandle);
        }

        public override void InternalDispose()
        {
            if (IsDisposed)
                return;

            IsDisposed = true;
            Target = null;
            _releaseFunc = null;
        }
    }
}
