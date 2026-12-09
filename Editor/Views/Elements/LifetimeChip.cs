using BetterInjectionSystem.Enums;
using BetterInjectionSystem.Snapshots;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>A <see cref="ChipKind.Lifetime"/> chip naming the lifetime of a binding, "instance" for <c>Bind(instance)</c>.</summary>
    internal class LifetimeChip : Chip
    {
        private const string InstanceBindingTooltip = "Bound to an existing instance with Bind(instance), always a singleton";

        public LifetimeChip(SnapshotBinding binding)
            : base(binding.IsInstanceBinding ? "instance" : InspectorText.LifetimeName(binding.BindType), ChipKind.Lifetime,
                binding.IsInstanceBinding ? InstanceBindingTooltip : null)
        {
        }

        public LifetimeChip(BindType bindType) : base(InspectorText.LifetimeName(bindType), ChipKind.Lifetime)
        {
        }
    }
}
