using System;
using BetterInjectionSystem.Data;
using BetterInjectionSystem.Enums;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>
    /// One injected field and where its value came from. The provenance is the <see cref="BindingPointer"/> the field handle recorded at injection:
    /// the binding and map that supplied the instance and the layer it was requested from.
    /// </summary>
    internal sealed class SnapshotInjectedField
    {
        public int TargetId { get; }
        [NotNull] public string FieldName { get; }
        [NotNull] public Type DeclaringType { get; }

        /// <summary>The declared type of the field, the type that was resolved.</summary>
        [NotNull] public Type RequestedType { get; }

        public BindType BindType { get; }
        public bool IsFallback => BindType == BindType.Fallback;

        /// <summary>
        /// The legacy attribute of the fallback resolver the field was injected because of, <c>null</c> when it is marked <c>[Inject]</c>.
        /// Independent of <see cref="IsFallback"/>: such a field can get its value from a binding as well.
        /// </summary>
        [CanBeNull] public Type LegacyAttribute { get; }

        /// <summary>Whether the field was injected because of a legacy attribute, and still has to be marked <c>[Inject]</c>.</summary>
        public bool IsLegacy => LegacyAttribute != null;

        /// <summary><see cref="Guid.Empty"/> when resolved through the fallback resolver.</summary>
        public Guid MapId { get; }

        /// <summary><see cref="Guid.Empty"/> when resolved through the fallback resolver.</summary>
        public Guid BindingId { get; }

        /// <summary>The layer the injection asked, the layer of the target.</summary>
        public Guid RequestingLayerId { get; }

        /// <summary>The layer the supplying map is registered on: the requesting layer or one of its ancestors. <see cref="Guid.Empty"/> for the fallback resolver.</summary>
        public Guid OwnerLayerId { get; }

        /// <summary>The <see cref="SnapshotInstance.Key"/> of the instance the injection set, 0 when it set <c>null</c>.</summary>
        public int InjectedInstanceKey { get; }

        /// <summary>The <see cref="SnapshotInstance.Key"/> of the field's current value, 0 when it is <c>null</c>.</summary>
        public int CurrentInstanceKey { get; }

        /// <summary>Whether something other than the injection changed the field since: its value is not the injected instance.</summary>
        public bool Reassigned => InjectedInstanceKey != CurrentInstanceKey;

        public SnapshotInjectedField(int targetId, [NotNull] string fieldName, [NotNull] Type declaringType, [NotNull] Type requestedType, BindType bindType, Guid mapId, Guid bindingId,
            Guid requestingLayerId, Guid ownerLayerId, int injectedInstanceKey, int currentInstanceKey, [CanBeNull] Type legacyAttribute = null)
        {
            TargetId = targetId;
            FieldName = fieldName;
            DeclaringType = declaringType;
            RequestedType = requestedType;
            BindType = bindType;
            MapId = mapId;
            BindingId = bindingId;
            RequestingLayerId = requestingLayerId;
            OwnerLayerId = ownerLayerId;
            InjectedInstanceKey = injectedInstanceKey;
            CurrentInstanceKey = currentInstanceKey;
            LegacyAttribute = legacyAttribute;
        }
    }
}
