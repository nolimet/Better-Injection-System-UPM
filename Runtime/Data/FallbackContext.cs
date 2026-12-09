using System;
using System.Collections.Generic;
using BetterInjectionSystem.Data.Handles;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Data
{
    /// <summary>
    /// The registered <see cref="IFallbackResolver"/> and everything resolved through it, the fallback counterpart of a <see cref="MapContext"/>.
    /// Only touched under the container lock.
    /// </summary>
    internal sealed class FallbackContext
    {
        internal readonly IFallbackResolver Resolver;
        internal readonly FallbackResolverHandle Handle;
        internal readonly Action<object> ForceReleasedHandler;

        internal bool IsDisposed { get; set; }

        /// <summary>Types resolved through the fallback at least once. They keep resolving through it, also once a layer binds them.</summary>
        internal readonly HashSet<Type> ResolvedTypes = new();

        /// <summary>
        /// For each type in <see cref="ResolvedTypes"/>, the ids of the layers it was resolved through the fallback on. Only for diagnostics
        /// (the inspector shows where a type still depends on the fallback resolver), it never changes how a type resolves. A released layer keeps its id here.
        /// Stays empty in builds without diagnostics (see <see cref="DiContainer.DiagnosticsSymbolEditor"/>).
        /// </summary>
        internal readonly Dictionary<Type, HashSet<Guid>> ResolvedTypeLayers = new();

        /// <summary>Types for which the warning that a layer binding was skipped has been logged.</summary>
        internal readonly HashSet<Type> OverrideWarnedTypes = new();

        internal readonly Dictionary<Guid, IInjectionInstanceHandle> InstanceHandles = new();
        internal readonly Dictionary<Guid, IInjectedFieldHandle> InjectedFieldHandles = new();

        public FallbackContext(IFallbackResolver resolver, FallbackResolverHandle handle, Action<FallbackContext, object> onForceReleased)
        {
            Resolver = resolver;
            Handle = handle;
            ForceReleasedHandler = instance => onForceReleased(this, instance);
        }
    }
}
