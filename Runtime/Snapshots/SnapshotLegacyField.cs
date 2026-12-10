using System;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>
    /// A field that was injected because it is marked with a legacy attribute of the fallback resolver instead of <c>[Inject]</c>:
    /// it still has to be marked <c>[Inject]</c> to keep being injected once the fallback resolver is unregistered.
    /// </summary>
    internal sealed class SnapshotLegacyField
    {
        [NotNull] public Type DeclaringType { get; }
        [NotNull] public string FieldName { get; }
        [NotNull] public Type FieldType { get; }

        /// <summary>The legacy attribute the field is marked with.</summary>
        [NotNull] public Type Attribute { get; }

        public SnapshotLegacyField([NotNull] Type declaringType, [NotNull] string fieldName, [NotNull] Type fieldType, [NotNull] Type attribute)
        {
            DeclaringType = declaringType;
            FieldName = fieldName;
            FieldType = fieldType;
            Attribute = attribute;
        }
    }
}
