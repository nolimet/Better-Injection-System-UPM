using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using BetterInjectionSystem.Data;
using BetterInjectionSystem.Interfaces;
using BetterInjectionSystem.Resolvers;

namespace BetterInjectionSystem
{
    public partial class DiContainer
    {
        internal readonly Dictionary<Guid, IInjectionLayerHandle> LayerHandles = new();
        internal readonly Dictionary<string, IInjectionLayerHandle> LayerHandlesByName = new();
        internal readonly Dictionary<Guid, MapContext> Maps = new();

        internal readonly InstanceResolver InstanceResolver;
        internal readonly ObjectResolver ObjectResolver;

        public DiContainer()
        {
            InstanceResolver = new InstanceResolver(this);
            ObjectResolver = new ObjectResolver(this);
        }

        internal object SyncLock { get; } = new();

        internal InjectionLayer RootLayer { get; private set; }

        /// <summary>
        /// The build symbols under which <see cref="MarkChanged"/> and the other diagnostics writes are compiled: the Unity editor, Unity development builds,
        /// .NET debug builds, or <c>BIS_DIAGNOSTICS</c> to opt in elsewhere. In other builds the calls are removed, so a shipped game pays nothing for the inspector.
        /// </summary>
        internal const string DiagnosticsSymbolEditor = "UNITY_EDITOR";

        internal const string DiagnosticsSymbolDevelopmentBuild = "DEVELOPMENT_BUILD";
        internal const string DiagnosticsSymbolDebug = "DEBUG";
        internal const string DiagnosticsSymbolOptIn = "BIS_DIAGNOSTICS";

        //A long because Interlocked has no ulong overloads on netstandard2.1, exposed unsigned through Version
        private long _version;

        /// <summary>
        /// Changes whenever something an <see cref="Snapshots.InjectionSnapshot"/> shows changes: a layer, map, injection, instance handle or the fallback resolver
        /// is added or released, or an instance is created for a binding. Reading state never changes it. Only for diagnostics, safe to read without the lock.
        /// Stays 0 in builds without diagnostics (see <see cref="DiagnosticsSymbolEditor"/>).
        /// </summary>
        internal ulong Version => unchecked((ulong)Interlocked.Read(ref _version));

        /// <summary>Marks a change for <see cref="Version"/>. Safe to call with or without the lock. Removed in builds without diagnostics.</summary>
        [Conditional(DiagnosticsSymbolEditor)]
        [Conditional(DiagnosticsSymbolDevelopmentBuild)]
        [Conditional(DiagnosticsSymbolDebug)]
        [Conditional(DiagnosticsSymbolOptIn)]
        internal void MarkChanged() => Interlocked.Increment(ref _version);

        /// <summary>
        /// Whether this build of the library keeps the diagnostics writes (see <see cref="DiagnosticsSymbolEditor"/>). Lets tests of the inspector data tell a
        /// build without diagnostics apart from a broken one.
        /// </summary>
        internal static bool DiagnosticsCompiledIn { get; } = DetectDiagnostics();

        private static bool DetectDiagnostics()
        {
            var compiledIn = false;
            SetWhenDiagnosticsCompiledIn(ref compiledIn);
            return compiledIn;
        }

        //Same conditions as MarkChanged, so the call is removed exactly when the diagnostics writes are
        [Conditional(DiagnosticsSymbolEditor)]
        [Conditional(DiagnosticsSymbolDevelopmentBuild)]
        [Conditional(DiagnosticsSymbolDebug)]
        [Conditional(DiagnosticsSymbolOptIn)]
        // ReSharper disable once RedundantAssignment, only written: a [Conditional] method can't have an out parameter
        private static void SetWhenDiagnosticsCompiledIn(ref bool compiledIn) => compiledIn = true;
    }
}
