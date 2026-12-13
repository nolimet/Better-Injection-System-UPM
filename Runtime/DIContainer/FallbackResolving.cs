using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using BetterInjectionSystem.Data;
using BetterInjectionSystem.Data.Handles;
using BetterInjectionSystem.Exceptions;
using BetterInjectionSystem.Helpers;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem
{
    public partial class DiContainer
    {
        /// <summary>The registered fallback resolver, <c>null</c> when there is none. Only touched under the lock.</summary>
        internal FallbackContext Fallback { get; private set; }

        internal IFallbackResolverHandle RegisterFallbackResolver(IFallbackResolver resolver)
        {
            if (resolver == null) throw new ArgumentNullException(nameof(resolver));

            FallbackResolverHandle handle;
            DeferredInjectionHandle[] callbacksToInvoke = null;
            lock (SyncLock)
            {
                if (Fallback != null)
                    throw new InvalidOperationException($"A fallback resolver ({Fallback.Resolver.GetType().FullName}) is already registered, dispose its handle before registering another one");

                var injectAttributes = InjectAttributeSet.FromResolver(resolver);
                handle = new FallbackResolverHandle(ReleaseFallbackResolver);
                var context = new FallbackContext(resolver, injectAttributes, handle, OnFallbackForceReleased);
                resolver.ForceReleased += context.ForceReleasedHandler;
                Fallback = context;
                MarkChanged();
                ClearBindingCycleResults();

                //Fields with a legacy attribute are injectable from now on, so the cached fields and what pending injections wait for are outdated
                if (injectAttributes.HasLegacyAttributes) ObjectResolver.OnInjectAttributesChanged();

                //Pending deferred injections waiting for a type only the fallback has can be completed now
                var injectedHandles = new List<DeferredInjectionHandle>();
                RootLayer?.ProcessDeferredHandlesRecursive(injectedHandles, FallbackCanResolve);

                //Registered from within a map registration, its callbacks are invoked once the outermost registration has released the lock
                if (_mapRegistrationDepth > 0) _injectedDeferredHandles.AddRange(injectedHandles);
                else if (injectedHandles.Count > 0) callbacksToInvoke = injectedHandles.ToArray();
            }

            //Outside the lock, so a callback can safely register maps, inject or dispose handles
            if (callbacksToInvoke != null)
                foreach (var deferredHandle in callbacksToInvoke)
                    deferredHandle.InvokeCallback();

            return handle;
        }

        /// <summary>
        /// Whether <paramref name="type"/> resolves through the fallback resolver on <paramref name="layer"/>: a type resolved through it before
        /// keeps resolving through it, any other type only when the layer cannot resolve it. Creates nothing. Called under the lock.
        /// </summary>
        internal bool ResolvesThroughFallback(InjectionLayer layer, Type type)
        {
            var fallback = Fallback;
            if (fallback == null) return false;
            if (!fallback.ResolvedTypes.Contains(type) && layer.CanResolve(type)) return false;

            return fallback.Resolver.CanResolve(type);
        }

        /// <summary>Whether the fallback resolver, if there is one, can resolve <paramref name="type"/>. Called under the lock.</summary>
        internal bool FallbackCanResolve(Type type) => Fallback != null && Fallback.Resolver.CanResolve(type);

        /// <summary>
        /// Resolves <paramref name="type"/> through the fallback resolver, after <see cref="ResolvesThroughFallback"/> chose it.
        /// Logs a warning the first time anything goes through the registered fallback resolver (see <see cref="WarnFallbackUsed"/>), and the first time a type is
        /// resolved through it although <paramref name="layer"/> binds it.
        /// </summary>
        internal object ResolveFromFallback(InjectionLayer layer, Type type)
        {
            lock (SyncLock)
            {
                var fallback = Fallback ?? throw new ResolveFailedException(type);
                var instance = fallback.Resolver.Resolve(type);

                if (instance == null) throw new InvalidFallbackInstanceException(type, null);
                if (!type.IsInstanceOfType(instance))
                {
                    //Resolved all the same, hand it back so a reference count in the fallback stays correct
                    fallback.Resolver.Release(type, instance);
                    throw new InvalidFallbackInstanceException(type, instance.GetType());
                }

                MarkChanged();
                RecordFallbackResolution(fallback, type, layer);

                if (fallback.ResolvedTypes.Add(type))
                {
                    //From now on it skips layer bindings, so a cycle check that went through a binding of this type is outdated
                    ClearBindingCycleResults();
                    WarnFallbackUsed(fallback, $"{type.FullName} was resolved through it on layer '{GetLayerName(layer)}'");
                }
                else if (layer.CanResolve(type) && fallback.OverrideWarnedTypes.Add(type))
                {
                    UnityEngine.Debug.LogWarning($"{type.FullName} is bound on layer '{GetLayerName(layer)}', but was resolved through the fallback resolver {fallback.Resolver.GetType().FullName} " +
                                   "because it was resolved through it before. The binding is used once the fallback resolver is unregistered or no longer resolves it.");
                }

                return instance;
            }
        }

        /// <summary>
        /// <paramref name="field"/> was injected because of the legacy attribute <paramref name="legacyAttribute"/> of the fallback resolver.
        /// Remembers it for the inspector, which lists the fields still to be marked <c>[Inject]</c>, and logs the warning of <see cref="WarnFallbackUsed"/>
        /// when nothing went through the fallback resolver before. Called under the lock.
        /// </summary>
        internal void OnLegacyFieldInjected(FieldInfo field, Type legacyAttribute)
        {
            var fallback = Fallback;
            if (fallback == null || fallback.LegacyInjectedFields.ContainsKey(field)) return;

            fallback.LegacyInjectedFields.Add(field, legacyAttribute);
            WarnFallbackUsed(fallback, $"{field.DeclaringType?.FullName}.{field.Name} was injected because it is marked with its legacy attribute {legacyAttribute.FullName}");
        }

        /// <summary>
        /// Logs one warning per registration of a fallback resolver, the first time a type is resolved through it or a field is injected because of one of its
        /// legacy attributes. <paramref name="first"/> says which. Everything after that is listed by the inspector's Fallback resolver tab instead of the console,
        /// which a large project would otherwise flood with a warning per type and per field. Called under the lock.
        /// </summary>
        private static void WarnFallbackUsed(FallbackContext fallback, string first)
        {
            if (fallback.UsageWarned) return;

            fallback.UsageWarned = true;
            UnityEngine.Debug.LogWarning($"The fallback resolver {fallback.Resolver.GetType().FullName} is in use: {first}. Open {InspectorLinks.To(InspectorLinks.FallbackTab)} " +
                           "(Fallback resolver tab) to see every type and legacy inject field that still depends on it. This is only logged once while it is registered.");
        }

        /// <summary>Remembers which layer <paramref name="type"/> was resolved through the fallback on, for the inspector. Removed in builds without diagnostics.</summary>
        [Conditional(DiagnosticsSymbolEditor)]
        [Conditional(DiagnosticsSymbolDevelopmentBuild)]
        [Conditional(DiagnosticsSymbolDebug)]
        [Conditional(DiagnosticsSymbolOptIn)]
        private static void RecordFallbackResolution(FallbackContext fallback, Type type, InjectionLayer layer)
        {
            if (!fallback.ResolvedTypeLayers.TryGetValue(type, out var layers)) fallback.ResolvedTypeLayers[type] = layers = new HashSet<Guid>();
            layers.Add(layer.Id);
        }

        /// <summary>
        /// The fallback resolver released <paramref name="instance"/> itself: every field holding it is cleared and every instance handle holding it extinguished,
        /// like releasing a map does for its bindings. The fallback resolver is not asked to release it again.
        /// </summary>
        private void OnFallbackForceReleased(FallbackContext context, object instance)
        {
            if (instance == null) return;

            lock (SyncLock)
            {
                if (Fallback != context || context.IsDisposed) return;
                MarkChanged();

                foreach (var fieldHandle in context.InjectedFieldHandles.Values.ToArray())
                    if (ReferenceEquals(fieldHandle.Instance, instance))
                        ObjectResolver.ForceReleaseFallbackField(fieldHandle);

                foreach (var instanceHandle in context.InstanceHandles.Values.ToArray())
                    if (ReferenceEquals(((IInternalInjectionInstanceHandle)instanceHandle).Instance, instance))
                        InstanceResolver.ForceReleaseFallbackInstance(instanceHandle);
            }
        }

        private void ReleaseFallbackResolver(FallbackResolverHandle handle)
        {
            List<Exception> exceptions = null;
            DeferredInjectionHandle[] callbacksToInvoke = null;
            lock (SyncLock)
            {
                var context = Fallback;
                if (context == null || context.Handle != handle) return;

                context.IsDisposed = true;
                MarkChanged();
                context.Resolver.ForceReleased -= context.ForceReleasedHandler;

                try
                {
                    //Released like a map releases its bindings: the fallback resolver is told about each instance, the fields holding them are cleared
                    foreach (var instanceHandle in context.InstanceHandles.Values.ToArray()) Run(instanceHandle.Dispose, ref exceptions);
                    foreach (var fieldHandle in context.InjectedFieldHandles.Values.ToArray()) Run(fieldHandle.Dispose, ref exceptions);
                }
                finally
                {
                    context.InstanceHandles.Clear();
                    context.InjectedFieldHandles.Clear();
                    Fallback = null;
                    ((IInternalInjectionHandle)handle).InternalDispose();
                    ClearBindingCycleResults();

                    //Fields with a legacy attribute are no longer injectable: a pending injection may no longer wait for one, or have no fields left at all
                    if (context.InjectAttributes.HasLegacyAttributes)
                    {
                        ObjectResolver.OnInjectAttributesChanged();

                        var injectedHandles = new List<DeferredInjectionHandle>();
                        RootLayer?.ProcessDeferredHandlesRecursive(injectedHandles, null);

                        //Unregistered from within a map registration, its callbacks are invoked once the outermost registration has released the lock
                        if (_mapRegistrationDepth > 0) _injectedDeferredHandles.AddRange(injectedHandles);
                        else if (injectedHandles.Count > 0) callbacksToInvoke = injectedHandles.ToArray();
                    }
                }
            }

            //Outside the lock, so a callback can safely register maps, inject or dispose handles
            if (callbacksToInvoke != null)
                foreach (var deferredHandle in callbacksToInvoke)
                    deferredHandle.InvokeCallback();

            if (exceptions == null) return;
            if (exceptions.Count == 1) ExceptionDispatchInfo.Capture(exceptions[0]).Throw();
            throw new AggregateException(exceptions);

            static void Run(Action release, ref List<Exception> exceptions)
            {
                try
                {
                    release();
                }
                catch (Exception e)
                {
                    (exceptions ??= new List<Exception>()).Add(e);
                }
            }
        }

        /// <summary>Which types resolve through the fallback resolver changed, so the cached cycle checks of every layer may be outdated.</summary>
        private void ClearBindingCycleResults() => RootLayer?.ClearBindingCycleResultsRecursive();

        private static string GetLayerName(InjectionLayer layer) => layer.LayerName ?? (layer.Parent == null ? "root" : layer.Id.ToString());
    }
}
