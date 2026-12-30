using BloodAndGlory.Combat.Editor;
using BloodAndGlory.Combat.Runtime.Weapons;
using UnityEditor;
using NUnit.Framework;
using UnityEngine;

namespace BloodAndGlory.Combat.Tests.EditMode
{
    public sealed class CombatContentBuilderTests
    {
        private GameObject root;

        [TearDown]
        public void TearDown()
        {
            if (root != null)
                Object.DestroyImmediate(root);
        }

        [Test]
        public void EquipEnemyBroadsword_UsesRightHandAndBladeMarkersWithoutPlayerPhysics()
        {
            const string path = "Assets/_BloodAndGlory/CombatContent/Prefabs/Enemies/PeasantBrown_Combat.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab);
            root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);

            var sword = CombatContentBuilder.EquipEnemyBroadswordForTests(root);

            Assert.AreEqual("Enemy Broadsword", sword.name);
            Assert.AreEqual("Hand_R", sword.transform.parent.name);
            Assert.IsNotNull(sword.GetComponentInChildren<Renderer>());
            Assert.IsNull(sword.GetComponentInChildren<Rigidbody>());
            foreach (var behaviour in sword.GetComponentsInChildren<MonoBehaviour>(true))
                Assert.AreNotEqual("XRGrabInteractable", behaviour.GetType().Name);
            Assert.IsNull(sword.GetComponentInChildren<WeaponSweepDriver>());
            foreach (var collider in sword.GetComponentsInChildren<Collider>(true))
                Assert.IsFalse(collider.enabled, "Enemy blade physics is deferred until contact detection is implemented.");

            var markers = sword.GetComponent<WeaponMarkerSet>();
            Assert.IsNotNull(markers);
            Assert.AreEqual(4, markers.Count);
            Assert.AreEqual("Guard", markers.GetMarker(0).name);
            Assert.AreEqual("Tip", markers.GetMarker(3).name);
            Assert.Greater(Vector3.Distance(markers.GetMarker(0).position, markers.GetMarker(3).position), 0.01f);

            // A second authoring pass must not spawn duplicate swords or overwrite grip calibration.
            var calibratedPosition = sword.transform.localPosition + Vector3.up * 0.02f;
            sword.transform.localPosition = calibratedPosition;
            var second = CombatContentBuilder.EquipEnemyBroadswordForTests(root);
            Assert.AreSame(sword, second);
            Assert.AreEqual(calibratedPosition, second.transform.localPosition);
            Assert.AreEqual(4, second.GetComponent<WeaponMarkerSet>().Count);
        }

        [Test]
        public void EquipEnemyBroadsword_MissingRightHandFailsClearly()
        {
            root = new GameObject("Broken Peasant");
            var error = Assert.Throws<System.InvalidOperationException>(
                () => CombatContentBuilder.EquipEnemyBroadswordForTests(root));
            Assert.That(error.Message, Does.Contain("Hand_R"));
        }

        [Test]
        public void GetOrCreateRootSceneObjectForTests_ReusesExistingObject()
        {
            root = new GameObject("Existing Scene Object");

            var result = CombatContentBuilder.GetOrCreateRootSceneObjectForTests(root.name);

            Assert.AreSame(root, result);
        }

        [Test]
        public void GetOrCreateChildSceneObjectForTests_PreservesExistingTransform()
        {
            root = new GameObject("Parent");
            var child = new GameObject("Combat Debug Text");
            child.transform.SetParent(root.transform, false);
            child.transform.localPosition = new Vector3(1.2f, 3.4f, 5.6f);
            child.transform.localRotation = Quaternion.Euler(10f, 20f, 30f);
            child.transform.localScale = new Vector3(0.2f, 0.3f, 0.4f);

            var result = CombatContentBuilder.GetOrCreateChildSceneObjectForTests(root.transform, child.name, out var created);

            Assert.IsFalse(created);
            Assert.AreSame(child, result);
            Assert.AreEqual(new Vector3(1.2f, 3.4f, 5.6f), result.transform.localPosition);
            Assert.AreEqual(Quaternion.Euler(10f, 20f, 30f), result.transform.localRotation);
            Assert.AreEqual(new Vector3(0.2f, 0.3f, 0.4f), result.transform.localScale);
        }
    }
}
