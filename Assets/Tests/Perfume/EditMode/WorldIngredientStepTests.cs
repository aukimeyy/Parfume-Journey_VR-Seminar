using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>Phase 6.2: a teammate's objects become ingredients to pick up through the same builder step (menu 5f), by their names.</summary>
    public class WorldIngredientStepTests
    {
        static List<string> Run(WorldRig rig, PerfumeProfile profile) =>
            (List<string>)System.Type.GetType("PerfumeSetup, Assembly-CSharp-Editor").GetMethod("MakeWorldIngredients").Invoke(null, new object[] { rig, profile });

        [Test]
        public void ObjectsNamedAfterAResponse_BecomeMovable_Once()
        {
            var rig = OpenTemplate();
            var rose = Thing(rig, "Rose", 1);
            var figs = new[] { Thing(rig, "Fig A", 2), Thing(rig, "Fig B", 2) };
            var tray = Thing(rig, "Rose Tray", 1);
            var profile = ScriptableObject.CreateInstance<PerfumeProfile>();
            profile.ingredientResponses = new[] { new IngredientResponse { name = "Rose" }, new IngredientResponse { name = "Fig" } };

            CollectionAssert.AreEquivalent(new[] { "Rose", "Fig A", "Fig B" }, Run(rig, profile));
            Assert.IsEmpty(Run(rig, profile), "a second run makes nothing new");
            var item = rose.GetComponents<BaseIngredient>().Single();
            Assert.AreEqual(("Rose", 1, 1, false), (item.IngredientName, item.Layer, item.PartCount, item.InBoutique));
            Assert.IsNull(rose.GetComponent<SphereCollider>(), "its own collider made way for the grab boxes");
            Assert.IsNotEmpty(rose.GetComponents<BoxCollider>());
            Assert.IsNotNull(rose.GetComponent<ClosedHandGrip>());
            foreach (var fig in figs.Select(f => f.GetComponent<BaseIngredient>()))
                Assert.AreEqual(("Fig", 2, 2, fig.name), (fig.IngredientName, fig.Layer, fig.PartCount, fig.PartName));
            Assert.IsNull(tray.GetComponent<BaseIngredient>(), "other things stay fixed");
            Assert.AreEqual(3, rig.GetComponentsInChildren<IngredientCard>(true).Length, "a card each");
            Object.DestroyImmediate(profile);
        }

        [Test]
        public void AfterChangesInTheScene_ASecondRunBringsPiecesAndTonesUpToDate()
        {
            var rig = OpenTemplate();
            var first = Thing(rig, "Fig A", 1);
            var profile = ScriptableObject.CreateInstance<PerfumeProfile>();
            profile.ingredientResponses = new[] { new IngredientResponse { name = "Fig" } };
            Run(rig, profile);
            Thing(rig, "Fig B", 2);
            first.transform.SetParent(rig.SpawnGroup(2), false);
            CollectionAssert.AreEquivalent(new[] { "Fig B" }, Run(rig, profile));
            foreach (var fig in rig.GetComponentsInChildren<BaseIngredient>(true))
                Assert.AreEqual((2, 2), (fig.Layer, fig.PartCount), $"{fig.name}: tone and number of pieces");
            Assert.AreEqual(2, rig.SpawnGroup(2).GetComponentsInChildren<IngredientCard>(true).Length, "the cards show in the same tone");
            Object.DestroyImmediate(profile);
        }

        [Test]
        public void StretchedOrMirroredNeighbours_LoseNothingWhenApart_AndNeverOverlap([Values(1f, -1f)] float mirrored, [Values(0.06f, 0.045f)] float apart)
        {
            var rig = OpenTemplate();
            var profile = ScriptableObject.CreateInstance<PerfumeProfile>();
            profile.ingredientResponses = new[] { new IngredientResponse { name = "Bark" }, new IngredientResponse { name = "Twig" } };
            // Each 200 x 50 x 50 mm, so 60 mm apart leaves 10 mm and 45 mm is 5 mm too close.
            var things = new[] { Thing(rig, "Bark", 1, PrimitiveType.Cube), Thing(rig, "Twig", 1, PrimitiveType.Cube) };
            for (var i = 0; i < 2; i++)
            {
                things[i].transform.localScale = new Vector3(0.2f * mirrored, 0.05f, 0.05f);
                things[i].transform.localPosition = new Vector3(0f, 1f, apart * i);
            }

            Run(rig, profile);
            var boxes = things.Select(t => t.GetComponents<BoxCollider>()).ToArray();
            if (apart > 0.05f)
                foreach (var side in new[] { Vector3.right, Vector3.up, Vector3.forward }.SelectMany(s => new[] { s * 0.5f, s * -0.5f }))
                    foreach (var own in boxes)
                        Assert.IsTrue(own.Any(b => new Bounds(b.center, b.size + Vector3.one * 1e-3f).Contains(side)), $"{own[0].name}: the middle of its side {side} is trimmed off");

            Bounds InWorld(BoxCollider b) => new Bounds(b.transform.TransformPoint(b.center),
                Vector3.Scale(b.size, new Vector3(0.2f, 0.05f, 0.05f)) - Vector3.one * 2e-4f);
            foreach (var a in boxes[0])
                foreach (var b in boxes[1])
                    Assert.IsFalse(InWorld(a).Intersects(InWorld(b)), "two boxes overlap");
            Object.DestroyImmediate(profile);
        }

        static WorldRig OpenTemplate() =>
            EditorSceneManager.OpenScene("Assets/Scenes/Worlds/PerfumeWorld_Template.unity", OpenSceneMode.Single)
                .GetRootGameObjects().Select(g => g.GetComponentInChildren<WorldRig>(true)).First(r => r != null);

        static GameObject Thing(WorldRig rig, string name, int layer, PrimitiveType shape = PrimitiveType.Sphere)
        {
            var thing = GameObject.CreatePrimitive(shape);
            thing.name = name;
            thing.transform.SetParent(rig.SpawnGroup(layer), false);
            return thing;
        }
    }
}
