#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.Aliases.Injectables;
using TestSetup.Aliases.Injected;
using TestSetup.Aliases.Maps;
using TestSetup.Cached.Maps;
using TestSetup.Factory.Maps;
using TestSetup.Injectables;
using TestSetup.InjectionTargets;
using TestSetup.InspectorStructure.Injectables;
using TestSetup.InspectorStructure.InjectionTargets;
using TestSetup.InspectorStructure.Maps;
using TestSetup.Maps;
using TestSetup.Pooled.Maps;

namespace TestSetup.InspectorStructure
{

/// <summary>
/// Builds layer hierarchies with maps and injected targets to test the injection inspector with. Uses the test data of
/// every binding feature: singleton, transient, cached, pooled, instance and factory bindings, aliases, <c>AsAll</c>,
/// <c>Except</c>, non lazy bindings and bindings that shadow a binding of a parent layer.
/// </summary>
public static class InspectorTestStructureBuilder
{
    private const string RootName = "Game";

    // Map keys, a target can only be injected in a layer that has all maps it needs in itself or one of its parents.
    private const string Gameplay = "Gameplay";
    private const string Weapons = "Weapons";
    private const string Ui = "Ui";
    private const string CharacterAlias = "CharacterAlias";
    private const string SimpleCached = "SimpleCached";
    private const string Factory = "Factory";
    private const string FourBaseAlias = "FourBaseAlias";
    private const string FourInterfacesAlias = "FourInterfacesAlias";
    private const string InstanceAlias = "InstanceAlias";

    private static readonly MapEntry[] MapPool =
    {
        new(Gameplay, _ => new GameplayMap()),
        new(Weapons, _ => new WeaponsMap()),
        new(Ui, _ => new UiMap()),
        new(CharacterAlias, _ => new CharacterAliasMap()),
        new("MutedAudio", _ => new MutedAudioMap()),
        new("GamepadInput", _ => new GamepadInputMap()),
        new("Session", r => new SessionMap(new SessionSettings($"Player{r.Next(1, 100)}", r.Next(1, 4)))),
        new(SimpleCached, _ => new SimpleCachedMap()),
        new("DisposableCached", _ => new DisposableCachedMap()),
        new("DefaultPooled", _ => new DefaultPooledMap()),
        new("CustomPooled", r => new CustomCapacityPooledMap(r.Next(4, 17), r.Next(0, 4))),
        new("WarmupPooled", _ => new WarmupNonLazyPooledMap()),
        new("AliasedPooled", _ => new AliasedPooledMap()),
        new("MultiPooled", _ => new MultiBindingPooledMap()),
        new(Factory, r => new ParameterizedFactoryMap($"loot{r.Next(1, 100)}", r.Next(1, 1000))),
        new(FourBaseAlias, _ => new FourBaseClassesAliasMap()),
        new(FourInterfacesAlias, _ => new FourInterfacesAliasMap()),
        new("MultipleAliasesTransient", _ => new MultipleAliasesTransientMap()),
        new(InstanceAlias, _ => new SpecificInstanceAliasMap(new DerivedClass())),
        new("SpecificInstance", _ => new SpecificInstanceMap<TypeA>(new TypeA())),
        new("InterfaceAliasTransient", _ => new InterfaceAliasTransientMap()),
        new("Simple", _ => new SimpleMap()),
    };

    private static readonly TargetEntry[] TargetPool =
    {
        // Only need the core maps of the root layer.
        new(() => new PlayerController()),
        new(() => new SaveSlotWidget()),
        new(() => new SimpleMapTarget()),
        new(() => new InheritedTarget()),

        new(() => new HudController(), Ui, Gameplay),
        new(() => new EnemyWaveController(), Gameplay),
        new(() => new WeaponController(), Weapons),
        new(() => new LootChest(), SimpleCached, Factory),
        new(() => new AliasedCharacter(), CharacterAlias),
        new(() => new SingleBaseClassAliasTarget(), FourBaseAlias),
        new(() => new MultiAliasInjectionTarget(), FourInterfacesAlias),
        new(() => new SingleInterfaceAliasTarget(), InstanceAlias),
    };

    private static readonly string[] AreaNames = { "Boot", "MainMenu", "Gameplay", "Multiplayer", "Cinematics", "Tutorial", "Loading", "Credits" };
    private static readonly string[] SceneNames = { "Forest", "Desert", "Cavern", "Harbor", "Citadel", "Swamp", "Tundra", "Volcano", "Ruins", "Skyport" };
    private static readonly string[] ZoneNames = { "Village", "Outpost", "Arena", "Dungeon", "Market", "Bridge", "Camp", "Shrine", "Tower", "Mine" };
    private static readonly string[] RoomNames = { "Wave", "Encounter", "Room", "Checkpoint", "Puzzle", "BossFight", "Ambush", "Corridor" };

    /// <summary>
    /// Builds the exact same structure on every call: a game with menus, levels, a layer with 24 children and a chain that is
    /// 8 layers deep. Only layer names can differ, when a name is already taken in the container it gets a number appended.
    /// </summary>
    /// <param name="parent">The layer to build the structure under, the root layer of the container when <c>null</c>.</param>
    public static InspectorTestStructure BuildFixed(IInjectionLayerHandle? parent = null)
    {
        var names = new NameGenerator();
        var structure = CreateWithCoreMaps(parent, names, null, new SessionSettings("Player1", 2));
        var root = structure.Root;
        structure.Inject(root, new SaveSlotWidget());

        IInjectionLayerHandle Layer(IInjectionLayerHandle layerParent, string name, params IInjectionMap[] maps)
        {
            var layer = structure.AddLayer(layerParent, names.Unique(name));
            foreach (var map in maps) structure.AddMap(layer, map);
            return layer;
        }

        void Inject(IInjectionLayerHandle layer, params object[] targets)
        {
            foreach (var target in targets) structure.Inject(layer, target);
        }

        // A layer without any maps or targets.
        Layer(root, "Boot");

        var mainMenu = Layer(root, "MainMenu", new MutedAudioMap());
        Inject(mainMenu, new PlayerController(), new SaveSlotWidget());
        Inject(Layer(mainMenu, "Settings", new GamepadInputMap()), new PlayerController());
        Inject(Layer(mainMenu, "SaveSlots", new DisposableCachedMap()), new SaveSlotWidget(), new SaveSlotWidget(), new SaveSlotWidget());

        var gameplay = Layer(root, "Gameplay", new GameplayMap(), new UiMap(), new WeaponsMap());
        Inject(gameplay, new HudController(), new PlayerController(), new WeaponController());

        var forest = Layer(gameplay, "Forest", new DefaultPooledMap(), new CharacterAliasMap());
        Inject(forest, new EnemyWaveController(), new AliasedCharacter());
        Inject(Layer(forest, "Forest_Wave1"), new EnemyWaveController());
        Inject(Layer(forest, "Forest_Wave2", new MultiBindingPooledMap()), new EnemyWaveController(), new EnemyWaveController());
        Inject(Layer(forest, "Forest_Boss", new SpecificInstanceMap<TypeA>(new TypeA()), new WarmupNonLazyPooledMap()),
            new EnemyWaveController(), new SimpleMapTarget());

        var desert = Layer(gameplay, "Desert", new GamepadInputMap(), new AliasedPooledMap());
        Inject(desert, new PlayerController(), new EnemyWaveController());
        var oasis = Layer(desert, "Desert_Oasis", new SimpleCachedMap(), new ParameterizedFactoryMap("oasis", 7));
        Inject(oasis, new LootChest(), new LootChest());
        Inject(Layer(oasis, "Desert_Tomb", new FourBaseClassesAliasMap(), new FourInterfacesAliasMap()),
            new SingleBaseClassAliasTarget(), new MultiAliasInjectionTarget());

        // Wide layer, to test layouts with many children.
        var arena = Layer(gameplay, "Arena", new CustomCapacityPooledMap(12, 3));
        for (var i = 1; i <= 24; i++)
        {
            var spawner = i % 4 == 0
                ? Layer(arena, $"Arena_Spawner{i:00}", new InterfaceAliasTransientMap())
                : Layer(arena, $"Arena_Spawner{i:00}");
            Inject(spawner, new EnemyWaveController());
        }

        // Deep chain, to test layouts with deep trees.
        var floorMaps = new Func<IInjectionMap>[]
        {
            () => new SimpleMap(),
            () => new DefaultPooledMap(),
            () => new InterfaceAliasTransientMap(),
            () => new MutedAudioMap(),
        };
        var floor = Layer(gameplay, "Dungeon");
        for (var i = 1; i <= 8; i++)
        {
            floor = Layer(floor, $"Dungeon_Floor{i}", floorMaps[(i - 1) % floorMaps.Length]());
            if (i % 2 == 0) Inject(floor, new PlayerController());
        }

        Inject(Layer(floor, "Dungeon_Treasury", new SpecificInstanceAliasMap(new DerivedClass()), new MultipleAliasesTransientMap()),
            new SingleInterfaceAliasTarget(), new SingleBaseClassAliasTarget(), new InheritedTarget());

        var pauseMenu = Layer(gameplay, "PauseMenu", new MutedAudioMap());
        Inject(pauseMenu, new PlayerController());
        Layer(pauseMenu, "PauseSettings", new GamepadInputMap());

        Inject(Layer(root, "Cinematics", new MutedAudioMap(), new SessionMap(new SessionSettings("Narrator", 1))), new SaveSlotWidget());

        return structure;
    }

    /// <summary>Builds a randomly generated structure, shaped by <paramref name="options"/>.</summary>
    /// <param name="options">The shape of the structure, the defaults of <see cref="RandomStructureOptions"/> when <c>null</c>.</param>
    /// <param name="parent">The layer to build the structure under, the root layer of the container when <c>null</c>.</param>
    public static InspectorTestStructure BuildRandom(RandomStructureOptions? options = null, IInjectionLayerHandle? parent = null)
    {
        options ??= new RandomStructureOptions();
        var seed = options.Seed ?? Environment.TickCount;
        var random = new Random(seed);
        var names = new NameGenerator();

        var structure = CreateWithCoreMaps(parent, names, seed, new SessionSettings("Player1", random.Next(1, 4)));
        var layerCount = 1;

        PopulateTargets(structure.Root, new HashSet<string>());

        var topLevelCount = options.ChildrenPerLayer.Next(random);
        for (var i = 0; i < topLevelCount && layerCount < options.MaxLayers; i++)
            Grow(structure.Root, 1, options.Depth.Next(random), new HashSet<string>());

        return structure;

        void Grow(IInjectionLayerHandle layerParent, int level, int depth, HashSet<string> parentMapKeys)
        {
            var layer = structure.AddLayer(layerParent, NextName(level));
            layerCount++;

            var mapKeys = new HashSet<string>(parentMapKeys);
            foreach (var entry in MapPool.OrderBy(_ => random.Next()).Take(options.MapsPerLayer.Next(random)))
            {
                structure.AddMap(layer, entry.Create(random));
                mapKeys.Add(entry.Key);
            }

            PopulateTargets(layer, mapKeys);

            if (level >= depth) return;

            var childCount = random.NextDouble() < options.WideLayerChance ? options.WideLayerChildren : options.ChildrenPerLayer.Next(random);
            for (var i = 0; i < childCount && layerCount < options.MaxLayers; i++)
                Grow(layer, level + 1, depth, mapKeys);
        }

        void PopulateTargets(IInjectionLayerHandle layer, HashSet<string> mapKeys)
        {
            var available = TargetPool.Where(t => t.RequiredMaps.All(mapKeys.Contains)).ToArray();
            var count = options.TargetsPerLayer.Next(random);
            for (var i = 0; i < count; i++)
                structure.Inject(layer, available[random.Next(available.Length)].Create());
        }

        string NextName(int level) => level switch
        {
            1 => names.Unique(AreaNames[random.Next(AreaNames.Length)]),
            2 => names.Unique(SceneNames[random.Next(SceneNames.Length)]),
            3 => names.Unique(ZoneNames[random.Next(ZoneNames.Length)]),
            _ => names.Numbered(RoomNames[random.Next(RoomNames.Length)]),
        };
    }

    private static InspectorTestStructure CreateWithCoreMaps(IInjectionLayerHandle? parent, NameGenerator names, int? seed, SessionSettings settings)
    {
        var structure = new InspectorTestStructure(parent ?? InjectionLayerManager.GetRootLayer(), names.Unique(RootName), seed);
        structure.AddMap(structure.Root, new CoreServicesMap());
        structure.AddMap(structure.Root, new LegacyTypesMap());
        structure.AddMap(structure.Root, new SessionMap(settings));
        return structure;
    }

    private sealed class MapEntry
    {
        public readonly string Key;
        public readonly Func<Random, IInjectionMap> Create;

        public MapEntry(string key, Func<Random, IInjectionMap> create) => (Key, Create) = (key, create);
    }

    private sealed class TargetEntry
    {
        public readonly Func<object> Create;
        public readonly string[] RequiredMaps;

        public TargetEntry(Func<object> create, params string[] requiredMaps) => (Create, RequiredMaps) = (create, requiredMaps);
    }

    /// <summary>Layer names have to be unique within the whole container, this hands out names that are not taken yet.</summary>
    private sealed class NameGenerator
    {
        private readonly Dictionary<string, int> _counters = new();

        /// <summary>The name itself the first time, numbered from 2 onwards after that.</summary>
        public string Unique(string name) => Next(name, false);

        /// <summary>Always numbered, starting at 1.</summary>
        public string Numbered(string name) => Next(name, true);

        private string Next(string name, bool alwaysNumbered)
        {
            while (true)
            {
                _counters.TryGetValue(name, out var count);
                _counters[name] = ++count;

                var candidate = alwaysNumbered || count > 1 ? $"{name}_{count}" : name;
                if (!InjectionLayerManager.TryGetLayer(candidate, out _)) return candidate;
            }
        }
    }
}
}
