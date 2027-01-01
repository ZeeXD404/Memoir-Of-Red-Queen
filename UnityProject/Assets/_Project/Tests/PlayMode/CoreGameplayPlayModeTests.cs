using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using RedQueen.Gameplay.Interaction;
using RedQueen.Gameplay.Inventory;
using RedQueen.Systems.Core;

namespace RedQueen.Tests.PlayMode
{
    public sealed class CoreGameplayPlayModeTests
    {
        [UnityTest]
        public IEnumerator DoorInteractable_UnlocksWithInventoryKeycardAndTogglesOpen()
        {
            ServiceRegistry.Instance.Clear();
            var invGo = new GameObject("InvHost");
            invGo.AddComponent<InventoryHost>();

            var doorGo = new GameObject("TestDoor");
            var door = doorGo.AddComponent<DoorInteractable>();
            var ctx = new InteractionContext(invGo, Vector3.zero, 1.2f);
            Assert.IsTrue(ServiceRegistry.Instance.TryResolve<IInventoryService>(out _));
            Assert.IsTrue(door.CanInteract(in ctx));
            Assert.IsFalse(door.IsOpen);

            door.Interact(in ctx);
            yield return null;

            Assert.IsTrue(door.IsOpen);

            Object.Destroy(doorGo);
            Object.Destroy(invGo);
            ServiceRegistry.Instance.Clear();
        }
    }
}
