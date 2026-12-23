using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perfume.Tests
{
    /// <summary>
    /// Phase 6.5: the closed magnolia was the open flower folded together, its flat petals cutting through each other like a cut
    /// stone. It is now its own shape, smooth petals wrapped over each other; the folded pieces wait inside until it opens.
    /// </summary>
    public class MagnoliaBudTests
    {
        Scene m_World;
        IngredientBloom m_Bloom;
        Mesh m_Bud;

        [OneTimeSetUp]
        public void OpenWorld()
        {
            m_World = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Worlds/MojaveGhost_World.unity");
            m_Bloom = m_World.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<IngredientBloom>(true)).Single();
            m_Bud = m_Bloom.transform.Find("Bud").GetComponent<MeshFilter>().sharedMesh;
        }

        [OneTimeTearDown]
        public void CloseWorld() => EditorSceneManager.ClosePreviewScene(m_World);

        [Test]
        public void Petals_AreSmooth()
        {
            Vector3[] verts = m_Bud.vertices, normals = m_Bud.normals;
            var tris = m_Bud.triangles;
            var rough = 0;
            for (var t = 0; t < tris.Length; t += 3)
            {
                var face = Vector3.Cross(verts[tris[t + 1]] - verts[tris[t]], verts[tris[t + 2]] - verts[tris[t]]);
                if (face.magnitude > 1e-9f && Enumerable.Range(0, 3).Any(c => Vector3.Angle(face, normals[tris[t + c]]) > 25f))
                    rough++;
            }

            Assert.Less(rough / (tris.Length / 3f), 0.05f, "faces that show as facets");
        }

        /// <summary>Seen from any side but the stalk's the bud covers the folded pieces, so none shows before it opens.</summary>
        [Test]
        public void FoldedPieces_LieInsideTheBud()
        {
            var wired = new SerializedObject(m_Bloom).FindProperty("m_Pieces");
            var bud = new GameObject("Bud To Hit") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                SceneManager.MoveGameObjectToScene(bud, m_World);
                var both = Object.Instantiate(m_Bud);
                both.SetTriangles(m_Bud.triangles.Concat(m_Bud.triangles.Reverse()).ToArray(), 0);
                bud.AddComponent<MeshCollider>().sharedMesh = both;
                Physics.SyncTransforms();
                var physics = m_World.GetPhysicsScene();
                int inside = 0, all = 0;
                var stalk = Vector3.zero;
                for (var i = 0; i < wired.arraySize; i++)
                    if (((Transform)wired.GetArrayElementAtIndex(i).FindPropertyRelative("transform").objectReferenceValue).name == "Centre")
                        stalk = (wired.GetArrayElementAtIndex(i).FindPropertyRelative("pivot").vector3Value - m_Bud.bounds.center).normalized;
                Assert.AreNotEqual(Vector3.zero, stalk);
                for (var i = 0; i < wired.arraySize; i++)
                {
                    var piece = wired.GetArrayElementAtIndex(i);
                    var part = (Transform)piece.FindPropertyRelative("transform").objectReferenceValue;
                    if (!part.name.StartsWith("Petal"))
                        continue;
                    var turn = piece.FindPropertyRelative("closedRotation").quaternionValue;
                    var size = piece.FindPropertyRelative("closedScale").floatValue;
                    var shift = piece.FindPropertyRelative("closedPivot").vector3Value - turn * (piece.FindPropertyRelative("pivot").vector3Value * size);
                    foreach (var v in part.GetComponent<MeshFilter>().sharedMesh.vertices)
                    {
                        var p = turn * (v * size) + shift;
                        var outwards = (p - m_Bud.bounds.center).normalized;
                        if (Vector3.Angle(outwards, stalk) < 50f)
                            continue;
                        all++;
                        inside += physics.Raycast(p + outwards * 0.0001f, outwards, 0.05f) ? 1 : 0;
                    }
                }

                Assert.Greater(all, 0);
                Assert.Greater(inside / (float)all, 0.98f, $"{all - inside} of {all} points of the folded petals stick out");
            }
            finally
            {
                Object.DestroyImmediate(bud);
            }
        }
    }
}
