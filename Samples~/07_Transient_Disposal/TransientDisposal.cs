using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._07_Transient_Disposal
{
    public class TransientDisposal : MonoBehaviour
    {
        [Inject] private readonly DatabaseConnection _connection;

        private IInjectionMapHandle _mapHandle;
        private IInjectedObjectHandle _injectionHandle;

        private void Start()
        {
            _mapHandle = Injector.RegisterMap<ConnectionMap>(InjectionLayerManager.GetRootLayer());

            // A resolved transient lives as long as its handle, the using closes the connection at the end of the block
            using (var handle = Injector.ResolveHandle<DatabaseConnection>(InjectionLayerManager.GetRootLayer()))
            {
                handle.GetInstance().Query("SELECT * FROM Players");
            }

            // An injected transient lives as long as the injection, it is closed in OnDestroy
            _injectionHandle = Injector.Inject(this, InjectionLayerManager.GetRootLayer());
            _connection.Query("SELECT * FROM HighScores");
        }

        private void OnDestroy()
        {
            _injectionHandle.Dispose();
            _mapHandle.Dispose();
        }
    }
}
