using System;
using System.Collections.Generic;
using System.Reflection;
using BetterInjectionSystem.Data.Handles;
using BetterInjectionSystem.Helpers;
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

        /// <summary><c>[Inject]</c> and the <see cref="IFallbackResolver.LegacyInjectAttributes"/> read at registration.</summary>
        internal readonly InjectAttributeSet InjectAttributes;

        internal bool IsDisposed { get; set; }

        /// <summary>
        /// Every field injected because of a legacy attribute since the fallback resolver was registered, with that attribute.
        /// Its warning has been logged; the inspector lists them as still to be migrated to <c>[Inject]</c>.
        /// </summary>
        internal readonly Dictionary<FieldInfo, Type> LegacyInjectedFields = new();

        /// <summary>Types resolved through the fallback at least once. They keep resolving through it, also once a layer binds them.</summary>
        internal readonly HashSet<Type> ResolvedTypes = new();

        /// <summary>
        /// For each type in <see cref="ResolvedTypes"/>, the ids of the layers it was resolved through the fallback on. Only for diagnostics
        /// (the inspector shows where a type still depends on the fallback resolver), it never changes how a type resolves. A released layer keeps its id here.
        /// Stays empty in builds without diagnostics (see <see cref="DiContainer.DiagnosticsSymbolEditor"/>).
        /// </summary>
        internal readonly Dictionary<Type, HashSet<Guid>> ResolvedTypeLayers = new();

        /// <summary>
        /// Whether the warning that the fallback resolver is in use has been logged. It is logged once per registration, for the first type resolved through it
        /// or the first field injected because of a legacy attribute, whichever comes first; the inspector lists the rest.
        /// </summary>
        internal bool UsageWarned { get; set; }

        /// <summary>Types for which the warning that a layer binding was skipped has been logged.</summary>
        internal readonly HashSet<Type> OverrideWarnedTypes = new();

        internal readonly Dictionary<Guid, IInjectionInstanceHandle> InstanceHandles = new();
        internal readonly Dictionary<Guid, IInjectedFieldHandle> InjectedFieldHandles = new();

        public FallbackContext(IFallbackResolver resolver, InjectAttributeSet injectAttributes, FallbackResolverHandle handle, Action<FallbackContext, object> onForceReleased)
        {
            Resolver = resolver;
            InjectAttributes = injectAttributes;
            Handle = handle;
            ForceReleasedHandler = instance => onForceReleased(this, instance);
        }
    }
}
