using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Interfaces;
using BetterInjectionSystem.Samples.Unity._00_Shared.Injectables;
using BetterInjectionSystem.Samples.Unity._00_Shared.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._02_Alias_Injection
{
    public class AliasInjectionTarget : MonoBehaviour
    {
        [Inject] private readonly IInjectableInterface _injectedInterface;
        [Inject] private readonly AliasInjectableObject _injectedAliasObject;
        [Inject] private readonly MyInjectableObject _injectedMyObject;

        private IInjectionMapHandle _mapHandle;
        private IInjectedObjectHandle _injectionHandle;

        private void Start()
        {
            _mapHandle = Injector.RegisterMap<AliasInjectionMap>(InjectionLayerManager.GetRootLayer());
            _injectionHandle = Injector.Inject(this, InjectionLayerManager.GetRootLayer());

            Debug.Log($"These are all the same instance! {nameof(_injectedInterface)}, {nameof(_injectedAliasObject)}, {nameof(_injectedMyObject)}");
            Debug.Log($"{nameof(_injectedInterface)} is the same as {nameof(_injectedAliasObject)}: {_injectedInterface == _injectedAliasObject}");
            Debug.Log($"{nameof(_injectedInterface)} is the same as {nameof(_injectedMyObject)}: {_injectedInterface == _injectedMyObject}");
            Debug.Log($"{nameof(_injectedAliasObject)} is the same as {nameof(_injectedMyObject)}: {_injectedAliasObject == _injectedMyObject}");
        }

        private void OnDestroy()
        {
            _injectionHandle.Dispose();
            _mapHandle.Dispose();
        }
    }
}
