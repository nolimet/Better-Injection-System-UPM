using System;
using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Samples.Unity._16_Deferred_Injection
{
    public class PlayerProfile
    {
        public string Name { get; } = "Player One";
    }

    // Exists before the profile is loaded, so it can only be injected once the ProfileMap is registered
    public class WelcomeMessage
    {
        [Inject] private readonly PlayerProfile _profile;

        public bool IsInjected => _profile != null;
        public string Text => $"Welcome back, {_profile.Name}";
    }

    public class ProfileMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            container.Bind<PlayerProfile>().AsSingleton();
        }

        public void Deconstruct() { }
    }

    // Binds the profile, but creating it fails, which fails the deferred injection it completes
    public class BrokenProfileMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            container.Bind<PlayerProfile>(() => throw new InvalidOperationException("The profile could not be loaded")).AsSingleton();
        }

        public void Deconstruct() { }
    }
}
