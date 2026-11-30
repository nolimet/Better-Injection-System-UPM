using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Samples.Unity._12_Composing_Maps
{
    public class AudioMap : IInjectionMap
    {
        public virtual void Construct(DiContainer container)
        {
            // AsAll registers every interface of AudioPlayer, Except leaves IVolumeControl out again,
            // so the volume can't be changed by just anyone that asks for it
            container.Bind<AudioPlayer>().AsAll().Except<IVolumeControl>().AsSingleton();
        }

        public void Deconstruct() { }
    }

    // Reuses AudioMap, but swaps the player for one that stays silent
    public class MutedAudioMap : AudioMap
    {
        public override void Construct(DiContainer container)
        {
            base.Construct(container);

            container.UnBind<AudioPlayer>();
            container.Bind<MutedAudioPlayer>().As<IAudioPlayer>().AsSingleton();
        }
    }

    // A map that registers another map, so a scene only has to register one map
    public class GameMap : IInjectionMap
    {
        private readonly bool _muted;
        private readonly IInjectionLayerHandle _layer;

        private IInjectionMapHandle _audioMap;

        public GameMap(IInjectionLayerHandle layer, bool muted)
        {
            _layer = layer;
            _muted = muted;
        }

        public void Construct(DiContainer container)
        {
            _audioMap = _muted ? Injector.RegisterMap<MutedAudioMap>(_layer) : Injector.RegisterMap<AudioMap>(_layer);

            container.Bind<InputReader>().AsSingleton();
        }

        public void Deconstruct()
        {
            // The nested map has a handle of its own, so it is removed here together with this map.
            // Deconstruct is also called when Construct fails, so a nested map never stays behind.
            _audioMap.Dispose();
        }
    }
}
