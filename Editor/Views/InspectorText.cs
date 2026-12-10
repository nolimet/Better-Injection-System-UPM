using System.Linq;
using BetterInjectionSystem.Enums;
using BetterInjectionSystem.Snapshots;

namespace BetterInjectionSystem.Editor.Views
{
    /// <summary>The wording the inspector uses for lifetimes, instance state, aliases and counts, so every tab says it the same way.</summary>
    internal static class InspectorText
    {
        public static string LifetimeName(BindType bindType) => bindType switch
        {
            BindType.Singleton => "singleton",
            BindType.Transient => "transient",
            BindType.Cached => "cached per layer",
            BindType.Pooled => "pooled",
            BindType.Fallback => "fallback",
            _ => "undefined"
        };

        /// <summary>What the binding holds right now, in words.</summary>
        public static string DescribeInstanceState(SnapshotBinding binding, InjectionSnapshotQuery query)
        {
            var state = binding.InstanceState;
            switch (binding.BindType)
            {
                case BindType.Singleton:
                    return state.HasSingletonInstance ? "instance created" : "not created yet (lazy)";
                case BindType.Cached:
                    return state.CachedLayerIds.Length == 0
                        ? "no instance cached yet"
                        : "cached for " + string.Join(", ", state.CachedLayerIds.Select(query.LayerName));
                case BindType.Pooled:
                    return $"{state.PooledIdleCount} of max {state.MaxPoolSize} idle in the pool";
                case BindType.Transient:
                    return "a new instance per injection";
                default:
                    return string.Empty;
            }
        }

        /// <summary>"as IFoo, IBar" or "AsAll: IFoo, Base", empty without aliases.</summary>
        public static string DescribeAliases(SnapshotBinding binding)
        {
            if (binding.AliasTypes.Count == 0) return binding.AddedBaseTypes ? "AsAll (every alias excluded)" : string.Empty;
            var names = string.Join(", ", binding.AliasTypes.Select(SnapshotTypeNames.Short));
            return binding.AddedBaseTypes ? "AsAll: " + names : "as " + names;
        }

        /// <summary>An attribute type as it is written on a field: "[OldInject]" for <c>OldInjectAttribute</c>.</summary>
        public static string AttributeName(System.Type attribute)
        {
            var name = SnapshotTypeNames.Short(attribute);
            const string suffix = "Attribute";
            if (name.EndsWith(suffix, System.StringComparison.Ordinal) && name.Length > suffix.Length) name = name.Substring(0, name.Length - suffix.Length);
            return $"[{name}]";
        }

        public static string Plural(int count, string singular, string plural = null) => $"{count} {(count == 1 ? singular : plural ?? singular + "s")}";
    }
}
