#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.Injectables;

namespace TestSetup.Fallback
{

/// <summary>Conjured up by the <see cref="LegacyServiceLocator"/>, thrown away once nobody references it.</summary>
[LegacyInjectable]
public class LegacyAudioService { }

/// <summary>Conjured up by the <see cref="LegacyServiceLocator"/>, kept for good once created.</summary>
[LegacyInjectable(autoRelease: false)]
public class LegacySaveSystem { }

/// <summary>Only known to the <see cref="LegacyServiceLocator"/> through a registered instance.</summary>
public interface ILegacyClock { }

public class LegacyClock : ILegacyClock { }

public class LegacyTarget
{
    [Inject] public readonly LegacyAudioService? Audio;
    [Inject] public readonly LegacySaveSystem? Save;
}

/// <summary>One field from a map binding, one from the fallback resolver.</summary>
public class MixedLegacyTarget
{
    [Inject] public readonly TypeA? TypeAField;
    [Inject] public readonly LegacyAudioService? Audio;
}

public class LegacyClockTarget
{
    [Inject] public readonly ILegacyClock? Clock;
}

/// <summary>One field the fallback resolver can resolve, one that nothing can.</summary>
public class PartiallyLegacyTarget
{
    [Inject] public readonly LegacyAudioService? Audio;
    [Inject] public readonly UnboundType? Unbound;
}
}
