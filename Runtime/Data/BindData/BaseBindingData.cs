using System;
using BetterInjectionSystem.Enums;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Data.BindData
{
    internal abstract class BaseBindingData<T, TBinding, TAllBinding> : IBindData, IBinding<T, TBinding, TAllBinding>, IExceptBinding<T, TAllBinding>
        where T : class
        where TBinding : IBinding<T, TBinding, TAllBinding>
        where TAllBinding : TBinding
    {
        public Guid Id { get; } = Guid.NewGuid();
        public BindType BindType { get; protected set; }
        public Type InstanceType { get; } = typeof(T);
        public AliasData Alias { get; } = new();

        public abstract object GetInstance(Guid layerId);

        public abstract BindingInstanceState GetInstanceState();

        public TAllBinding Except(params Type[] types)
        {
            Alias.RemoveTypes<T>(types);
            return (TAllBinding)(object)this;
        }

        public TAllBinding Except<T1>() where T1 : class => Except(typeof(T1));

        public TAllBinding Except<T1, T2>() where T1 : class where T2 : class => Except(typeof(T1), typeof(T2));

        public TAllBinding Except<T1, T2, T3>() where T1 : class where T2 : class where T3 : class => Except(typeof(T1), typeof(T2), typeof(T3));

        public TAllBinding Except<T1, T2, T3, T4>() where T1 : class where T2 : class where T3 : class where T4 : class => Except(typeof(T1), typeof(T2), typeof(T3), typeof(T4));

        public TAllBinding AsAll()
        {
            if (!Alias.AddedBaseType) Alias.AddBaseTypes(InstanceType);
            return (TAllBinding)(object)this;
        }

        public TBinding As(params Type[] types)
        {
            Alias.AddTypes<T>(types);
            return (TBinding)(object)this;
        }

        public TBinding As<T1>() where T1 : class => As(typeof(T1));

        public TBinding As<T1, T2>() where T1 : class where T2 : class => As(typeof(T1), typeof(T2));

        public TBinding As<T1, T2, T3>() where T1 : class where T2 : class where T3 : class => As(typeof(T1), typeof(T2), typeof(T3));

        public TBinding As<T1, T2, T3, T4>() where T1 : class where T2 : class where T3 : class where T4 : class => As(typeof(T1), typeof(T2), typeof(T3), typeof(T4));
    }
}
