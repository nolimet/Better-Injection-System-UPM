namespace BetterInjectionSystem.Snapshots
{
    /// <summary>How a type resolves on a layer according to the current registrations.</summary>
    internal enum SnapshotResolutionKind
    {
        /// <summary>A binding of the layer or one of its ancestors supplies it.</summary>
        Binding,

        /// <summary>It went through the fallback resolver before, so it keeps resolving through it (as long as the fallback resolver can resolve it), even when bound.</summary>
        Fallback,

        /// <summary>No binding supplies it, the registered fallback resolver is asked.</summary>
        FallbackIfItCanResolve,

        /// <summary>No binding supplies it and there is no fallback resolver: resolving it fails.</summary>
        Unresolvable
    }
}
