using System;
using System.Reflection;
using BetterInjectionSystem.Enums;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Data.Handles
{
    internal class InjectedFieldHandle : IInjectedFieldHandle, IInternalInjectionHandle
    {
        private readonly Guid _id;
        private readonly BindingPointer _bindingPointer;
        private object _target;
        private object _injectedInstance;
        private readonly FieldInfo _fieldInfo;
        private readonly BindType _bindType;
        private readonly Type _legacyAttribute;

        private Action<InjectedFieldHandle> _releaseFunc;
        private bool _isDisposed;

        Guid IInternalInjectionHandle.Id => _id;
        BindingPointer IInjectedFieldHandle.BindingPointer => _bindingPointer;
        FieldInfo IInjectedFieldHandle.FieldInfo => _fieldInfo;
        object IInjectedFieldHandle.Target => _target;
        BindType IInjectedFieldHandle.BindingType => _bindType;
        object IInjectedFieldHandle.Instance => _fieldInfo?.GetValue(_target);
        object IInjectedFieldHandle.InjectedInstance => _injectedInstance;
        Type IInjectedFieldHandle.LegacyAttribute => _legacyAttribute;
        public bool IsExtinguished => _isDisposed;

        public InjectedFieldHandle(BindingPointer bindingPointer, FieldInfo fieldInfo, object target, object injectedInstance, BindType bindType, Type legacyAttribute,
            Action<InjectedFieldHandle> releaseFunc)
        {
            _id = Guid.NewGuid();
            _bindingPointer = bindingPointer;
            _target = target;
            _injectedInstance = injectedInstance;
            _fieldInfo = fieldInfo;
            _bindType = bindType;
            _legacyAttribute = legacyAttribute;
            _releaseFunc = releaseFunc;
        }

        public void Dispose()
        {
            if (_isDisposed) return;

            _releaseFunc(this);
        }

        void IInternalInjectionHandle.InternalDispose()
        {
            _isDisposed = true;
            _target = null;
            _injectedInstance = null;
            _releaseFunc = null;
        }
    }
}
