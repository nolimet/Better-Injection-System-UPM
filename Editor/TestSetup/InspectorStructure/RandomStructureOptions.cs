#nullable enable
using System;

namespace TestSetup.InspectorStructure
{

/// <summary>An inclusive range of counts.</summary>
public readonly struct IntRange
{
    public int Min { get; }
    public int Max { get; }

    public IntRange(int min, int max)
    {
        if (min < 0) throw new ArgumentOutOfRangeException(nameof(min), "Min cannot be negative.");
        if (max < min) throw new ArgumentOutOfRangeException(nameof(max), "Max cannot be smaller than min.");

        Min = min;
        Max = max;
    }

    /// <summary>A range that always yields <paramref name="value"/>.</summary>
    public static IntRange Exactly(int value) => new(value, value);

    internal int Next(Random random) => random.Next(Min, Max + 1);
}

/// <summary>Controls the shape of the structure built by <see cref="InspectorTestStructureBuilder.BuildRandom"/>.</summary>
public sealed class RandomStructureOptions
{
    /// <summary>Seed for the generator. Leave <c>null</c> for a new structure every call, the used seed ends up in <see cref="InspectorTestStructure.Seed"/>.</summary>
    public int? Seed { get; set; }

    /// <summary>How many layers deep each top level branch below the root goes.</summary>
    public IntRange Depth { get; set; } = new(2, 5);

    /// <summary>How many child layers a layer that is not at the bottom of its branch gets.</summary>
    public IntRange ChildrenPerLayer { get; set; } = new(1, 4);

    /// <summary>How many maps every layer below the root gets. The root always gets the core maps.</summary>
    public IntRange MapsPerLayer { get; set; } = new(0, 3);

    /// <summary>How many targets are injected in every layer.</summary>
    public IntRange TargetsPerLayer { get; set; } = new(0, 3);

    /// <summary>Chance between 0 and 1 for a layer to get <see cref="WideLayerChildren"/> children instead, to test wide layouts.</summary>
    public double WideLayerChance { get; set; } = 0.05;

    public int WideLayerChildren { get; set; } = 24;

    /// <summary>Hard cap on the amount of layers, so generous ranges cannot blow up.</summary>
    public int MaxLayers { get; set; } = 250;
}
}
