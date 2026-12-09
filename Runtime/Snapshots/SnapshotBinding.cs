using System;
using System.Collections.Generic;
using BetterInjectionSystem.Data;
using BetterInjectionSystem.Enums;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>A binding of a map.</summary>
    internal sealed class SnapshotBinding
    {
        public Guid Id { get; }
        public Guid MapId { get; }
        public Guid OwnerLayerId { get; }
        public BindType BindType { get; }
        [NotNull] public Type InstanceType { get; }

        /// <summary>The alias types the binding resolves as besides <see cref="InstanceType"/>, after <c>As</c>, <c>AsAll</c> and <c>Except</c>, sorted by name.</summary>
        [NotNull] public IReadOnlyList<Type> AliasTypes { get; }

        /// <summary>Whether <c>AsAll</c> was called.</summary>
        public bool AddedBaseTypes { get; }

        /// <summary>Whether the binding was made with an existing instance (<c>Bind(instance)</c>) instead of a factory.</summary>
        public bool IsInstanceBinding { get; }

        public BindingInstanceState InstanceState { get; }

        /// <summary><see cref="InstanceType"/> followed by <see cref="AliasTypes"/>: every type the binding can be resolved as.</summary>
        [NotNull] public IReadOnlyList<Type> ProvidedTypes { get; }

        public SnapshotBinding(Guid id, Guid mapId, Guid ownerLayerId, BindType bindType, [NotNull] Type instanceType, [NotNull] IReadOnlyList<Type> aliasTypes, bool addedBaseTypes,
            bool isInstanceBinding, BindingInstanceState instanceState)
        {
            Id = id;
            MapId = mapId;
            OwnerLayerId = ownerLayerId;
            BindType = bindType;
            InstanceType = instanceType;
            AliasTypes = aliasTypes;
            AddedBaseTypes = addedBaseTypes;
            IsInstanceBinding = isInstanceBinding;
            InstanceState = instanceState;

            var provided = new List<Type>(aliasTypes.Count + 1) { instanceType };
            provided.AddRange(aliasTypes);
            ProvidedTypes = provided;
        }
    }
}
