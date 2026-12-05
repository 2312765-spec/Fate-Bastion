using System.Reflection;
using FateBastion.Core;
using UnityEngine;

namespace FateBastion.Tests.EditMode.S7
{
    /// <summary>
    /// Drives a real <see cref="InputRouter"/> for deterministic EditMode tests. Not a MonoBehaviour subclass: the
    /// EditMode test assembly is Editor-only and Unity refuses to add components defined there ("editor script").
    /// The router's protected Raise methods are reached by reflection instead.
    /// </summary>
    public sealed class MeteorTestInputRouter
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;

        /// <summary>Added on <paramref name="host"/>; Awake does not run in EditMode, so the scene singleton is untouched.</summary>
        public MeteorTestInputRouter(GameObject host)
        {
            Router = host.AddComponent<InputRouter>();
        }

        public InputRouter Router { get; }

        public void PressMeteor() => Raise("RaiseMeteor");
        public void SelectDeckSlot(int slot) => Raise("RaiseDeckSlot", slot);

        private void Raise(string method, params object[] args)
        {
            MethodInfo info = typeof(InputRouter).GetMethod(method, Flags)
                ?? throw new System.MissingMethodException(nameof(InputRouter), method);
            info.Invoke(Router, args);
        }
    }
}
