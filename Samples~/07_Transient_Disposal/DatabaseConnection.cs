using System;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._07_Transient_Disposal
{
    public class DatabaseConnection : IDisposable
    {
        private static int _opened;

        private readonly int _number;

        public DatabaseConnection()
        {
            _number = ++_opened;
            Debug.Log($"Connection #{_number} opened");
        }

        public void Query(string query) => Debug.Log($"Connection #{_number} runs: {query}");

        public void Dispose() => Debug.Log($"Connection #{_number} closed");
    }
}
