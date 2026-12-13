using System;
using System.Collections.Generic;
using BetterInjectionSystem.Exceptions;
using BetterInjectionSystem.Helpers;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Data
{
    internal sealed class AliasData
    {
        [ItemNotNull] [NotNull] public HashSet<Type> Types { get; } = new();

        public bool AddedBaseType { get; private set; }

        public void AddTypes<T>([ItemNotNull] [NotNull] Type[] types) => AddTypes(typeof(T), types);

        public void AddTypes(Type targetType, Type[] types)
        {
            if (targetType == null) throw new ArgumentNullException(nameof(targetType));
            if (types == null) throw new ArgumentNullException(nameof(types));

            foreach (var type in types)
            {
                if (type == null) throw new InvalidArgumentTypeException("Type array cannot contain null.", nameof(types));
                if (type == typeof(object)) throw new InvalidArgumentTypeException("Type array cannot contain a type of object as type is not a valid injectable target", nameof(types));

                var isValidAlias =
                    type != targetType &&
                    type.IsAssignableFrom(targetType);

                if (!isValidAlias)
                    throw new InvalidArgumentTypeException($"{type.FullName} must be a base class of {targetType.FullName} or an interface implemented by {targetType.FullName}.", nameof(types));

                Types.Add(type);
            }
        }

        public void AddBaseTypes<T>()
        {
            AddBaseTypes(typeof(T));
        }

        public void AddBaseTypes(Type targetType)
        {
            if (targetType == null) throw new ArgumentNullException(nameof(targetType));

            AddedBaseType = true;

            //Interfaces from the .NET SDK (IDisposable, IEquatable<T>, IEnumerable<T>...) are left out: they describe what a type can do,
            //not a service to inject, and every other type implements them too. As<T>() still adds one explicitly.
            foreach (var type in targetType.GetInterfaces())
                if (!type.IsDotNetSdkType())
                    Types.Add(type);

            foreach (var type in targetType.GetBaseTypes())
                Types.Add(type);
        }

        public void RemoveTypes<T>(Type[] types) => RemoveTypes(typeof(T), types);

        public void RemoveTypes(Type targetType, Type[] types)
        {
            if (targetType == null) throw new ArgumentNullException(nameof(targetType));
            if (types == null) throw new ArgumentNullException(nameof(types));
            foreach (var type in types)
            {
                if (type == null) throw new InvalidArgumentTypeException("Type array cannot contain a null type", nameof(types));

                var isValidAlias = type != targetType && type.IsAssignableFrom(targetType);

                if (!isValidAlias)
                    throw new InvalidArgumentTypeException($"{type.FullName} must be a base class of {targetType.FullName} or an interface implemented by {targetType.FullName}.", nameof(types));

                Types.Remove(type);
            }
        }
    }
}
