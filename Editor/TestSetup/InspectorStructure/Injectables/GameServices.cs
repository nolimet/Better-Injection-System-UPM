#nullable enable
using System;

namespace TestSetup.InspectorStructure.Injectables
{

public interface ILogService { }

public class ConsoleLogService : ILogService { }

public interface IAudioService { }

public class AudioService : IAudioService, IDisposable
{
    public void Dispose() { }
}

/// <summary>Shadows <see cref="AudioService"/> in layers that should be silent, like menus and cinematics.</summary>
public class MutedAudioService : IAudioService { }

public interface ISaveService { }

public class LocalSaveService : ISaveService { }

public interface IInputService { }

public class KeyboardInputService : IInputService { }

/// <summary>Shadows <see cref="KeyboardInputService"/> in layers that are played with a controller.</summary>
public class GamepadInputService : IInputService { }

public interface IUiService { }

public class HudService : IUiService { }

public class ScoreTracker { }

public class EnemySpawner { }

public class Projectile { }

/// <summary>Bound as an instance, so the inspector shows a binding that was not created by the container.</summary>
public class SessionSettings
{
    public string PlayerName { get; }
    public int Difficulty { get; }

    public SessionSettings(string playerName, int difficulty)
    {
        PlayerName = playerName;
        Difficulty = difficulty;
    }
}
}
