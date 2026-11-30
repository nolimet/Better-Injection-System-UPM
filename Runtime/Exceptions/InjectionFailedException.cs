using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BetterInjectionSystem.Exceptions
{
    /// <summary>
    /// Thrown when one or more <see cref="Attributes.InjectAttribute"/> fields of a target cannot be resolved.
    /// Every field that failed is reported as a <see cref="ResolveFailedException"/> in <see cref="InnerExceptions"/>.
    /// </summary>
    public class InjectionFailedException : Exception
    {
        /// <summary>The type of the object that could not be injected.</summary>
        public Type TargetType { get; }

        /// <summary>The name of the layer the injection was attempted on, or <c>null</c> when the layer has no name.</summary>
        public string LayerName { get; }

        /// <summary>One exception per field that could not be resolved.</summary>
        public IReadOnlyList<ResolveFailedException> InnerExceptions { get; }

        public InjectionFailedException(Type targetType, string layerName, IReadOnlyList<ResolveFailedException> innerExceptions)
            : base(BuildMessage(targetType, layerName, innerExceptions), innerExceptions?.FirstOrDefault())
        {
            TargetType = targetType;
            LayerName = layerName;
            InnerExceptions = innerExceptions ?? Array.Empty<ResolveFailedException>();
        }

        private static string BuildMessage(Type targetType, string layerName, IReadOnlyList<ResolveFailedException> innerExceptions)
        {
            var builder = new StringBuilder();
            builder.Append("Injection failed for ").Append(targetType?.FullName ?? "null");
            if (!string.IsNullOrEmpty(layerName)) builder.Append(" on layer '").Append(layerName).Append('\'');
            builder.Append(" for fields:");

            if (innerExceptions != null)
                foreach (var exception in innerExceptions)
                {
                    builder.AppendLine().Append("- ");
                    if (exception.Field != null)
                        builder.Append(exception.Field.Name).Append(" of type ").Append(exception.Field.FieldType.FullName);
                    else
                        builder.Append(exception.Message);
                }

            return builder.ToString();
        }
    }
}
