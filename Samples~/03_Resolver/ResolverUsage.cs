using BetterInjectionSystem.Interfaces;
using BetterInjectionSystem.Samples.Unity._00_Shared.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._03_Resolver
{
    public class ResolverUsage : MonoBehaviour
    {
        private IInjectionMapHandle _mapHandle;

        private void Start()
        {
            _mapHandle = Injector.RegisterMap<ResolverMap>(InjectionLayerManager.GetRootLayer());

            using var alias = Injector.ResolveHandle<IInjectableInterface>(InjectionLayerManager.GetRootLayer());
            Debug.Log(alias.GetInstance().InterfaceValue);
        }

        private void OnDestroy()
        {
            _mapHandle.Dispose();
        }
    }
}
