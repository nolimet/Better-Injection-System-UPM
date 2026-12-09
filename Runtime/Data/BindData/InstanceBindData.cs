using System;
using BetterInjectionSystem.Enums;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Data.BindData
{
    internal sealed class InstanceBindData<T> : BaseBindingData<T, IInstanceBinding<T>, IInstanceAllBinding<T>>, IInstanceAllBinding<T> where T : class
    {
        public InstanceBindData(T instance) => _instance = instance ?? throw new ArgumentNullException(nameof(instance));

        private readonly T _instance;

        public override object GetInstance(Guid layerId) => _instance;

        public override BindingInstanceState GetInstanceState() => new(true, Array.Empty<Guid>(), 0, 0);

        public void AsSingleton()
        {
            BindType = BindType.Singleton;
        }
    }
}
