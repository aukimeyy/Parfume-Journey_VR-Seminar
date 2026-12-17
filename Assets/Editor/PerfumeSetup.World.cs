using System.Collections.Generic;
using System.IO;
using System.Linq;
using Perfume;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Object = UnityEngine.Object;

/// <summary>
/// World scenes. Each is authored with its origin at the entrance's start point and the floor at
/// y = 0, so loading it around the visitor moves nothing. The return rock stands exactly under the
/// table socket. Codes W1...: see Docs/STATUS_MojaveGhost.md.
/// </summary>
public static partial class PerfumeSetup
{
    const string k_WorldRoot = "World Rig";
    // The table socket: table at z 0.85, top 0.92 m, plus the 4 cm acrylic riser.
    static readonly Vector3 k_SocketBase = new Vector3(0f, 0.96f, 0.85f);

    [MenuItem(k_Menu + "5 Build Worlds (template + Mojave Ghost)", priority = 50)]
    public static void BuildWorlds()
    {
        var profile = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(MojaveProfilePath);
        if (profile == null)
        {
            Debug.LogError("[Perfume] Run '3 Create Perfume Profiles' first.");
            return;
        }

        EnsureFolder(WorldsFolder);
        s_SlotMaterials.Clear();
        BuildWorldScene(TemplateWorldPath, MojaveProfilePath, null);
        BuildWorldScene(MojaveWorldPath, MojaveProfilePath, PopulateMojave);
        Summary("Worlds");
    }

    static Scene NewWorldScene(string path)
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            throw new System.OperationCanceledException("Scene switch cancelled.");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, path);
        return scene;
    }

    static void BuildWorldScene(string path, string profilePath, System.Action<WorldRig, Transform[]> populate)
    {
        var scene = NewWorldScene(path);
        // Opening a scene unloads assets loaded before it, so the profile (and its clips) load after.
        s_SlotMaterials.Clear();
        var first = AssetDatabase.LoadAssetAtPath<PerfumeProfile>(profilePath).World(0);
        var root = new GameObject(k_WorldRoot);
        var rig = root.AddComponent<WorldRig>();

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.transform.SetParent(root.transform, false);
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.None;
        sun.color = first.sunColor;
        sun.intensity = first.sunIntensity;
        sun.transform.rotation = Quaternion.Euler(first.sunPitch, first.sunYaw + 180f, 0f);

        var skyMat = new Material(Shader.Find("Perfume/Sky"));
        skyMat.SetColor("_TopColor", first.skyTop);
        skyMat.SetColor("_HorizonColor", first.skyHorizon);
        skyMat.SetColor("_GroundColor", first.skyGround);
        skyMat.SetFloat("_Group", GroupWorld);
        skyMat = SaveAsset(skyMat, $"{k_Materials}/M_Sky_{Path.GetFileNameWithoutExtension(path)}.mat");
        var sky = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sky.name = "Sky";
        Object.DestroyImmediate(sky.GetComponent<Collider>());
        sky.transform.SetParent(root.transform, false);
        sky.transform.localScale = Vector3.one * 800f;
        var skyRenderer = sky.GetComponent<MeshRenderer>();
        skyRenderer.sharedMaterial = skyMat;
        skyRenderer.shadowCastingMode = ShadowCastingMode.Off;

        // W1: a plain sand floor for a new world. A world with its own landscape brings its own ground, which must
        // stay flat where the visitor can walk or teleport (radius 6 m).
        if (populate == null)
        {
            var sand = DissolveMaterial("M_World_Sand", Hex("#E2D3B8"), 0.08f, GroupWorld, map: SandTexture(), tiling: new Vector2(40f, 40f), specular: 0.05f);
            var groundMesh = SaveMesh(TerrainDisc("Terrain_Template", 25f));
            Part("Ground", root.transform, groundMesh, sand, Vector3.zero).AddComponent<MeshCollider>().sharedMesh = groundMesh;
        }

        var floorMesh = SaveMesh(Lathe("TeleportFloor", new[] { new Vector2(0f, 0.002f), new Vector2(6f, 0.002f) }, 48, false, outward: true, facesUp: true));
        var floor = new GameObject("Teleport Floor (6 m)");
        floor.transform.SetParent(root.transform, false);
        floor.AddComponent<MeshCollider>().sharedMesh = floorMesh;
        var area = floor.AddComponent<TeleportationArea>();
        area.interactionLayers = 1 << k_TeleportLayer;

        var groups = new Transform[3];
        var groupNames = new[] { "Top", "Heart", "Base" };
        for (var i = 0; i < 3; i++)
        {
            groups[i] = new GameObject($"Spawn {groupNames[i]}").transform;
            groups[i].SetParent(root.transform, false);
        }

        // Return rock: a sandstone block whose flat top is where the bottle stands, with a soft glowing ring.
        var rockMat = DissolveMaterial("M_World_Sandstone", Hex("#CDB49A"), 0.12f, GroupWorld, map: SandTexture(), tiling: new Vector2(3f, 3f));
        var rockMesh = SaveMesh(Blob("ReturnRock", new Vector3(0.5f, 1.15f, 0.42f), 3, 0.12f, k_SocketBase.y));
        var rock = Part("Return Rock", root.transform, rockMesh, rockMat, new Vector3(k_SocketBase.x, 0f, k_SocketBase.z));
        rock.AddComponent<MeshCollider>().sharedMesh = rockMesh;
        var ringMat = DissolveMaterial("M_World_ReturnRing", Hex("#FFE8C8"), 0.3f, GroupWorld, emission: new Color(1.3f, 1.05f, 0.75f));
        var ringMesh = SaveMesh(Lathe("ReturnRing", new[] { new Vector2(0.04f, 0f), new Vector2(0.052f, 0f) }, 40, false, outward: true, facesUp: true));
        Part("Glow Ring", rock.transform, ringMesh, ringMat, new Vector3(0f, k_SocketBase.y + 0.0015f, 0f), isStatic: false);

        // Particles and sound.
        var dot = ParticleMaterial("M_Particle_Dot", SoftDot());
        var petal = ParticleMaterial("M_Particle_Petal", Petal());
        var pa = MoodParticles("World Particles A", root.transform, dot);
        var pb = MoodParticles("World Particles B", root.transform, dot);
        AudioSource Loop(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(root.transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        var shadowMat = BlobShadowMaterial("M_BlobShadow", GroupWorld, 0.42f);
        var playerBlob = Shadow(root.transform, Vector3.zero, 0.55f, shadowMat, "Player Blob Shadow");
        Shadow(rock.transform, new Vector3(0f, 0.01f, 0f), 0.9f, shadowMat);

        Set(rig, "m_Sun", sun);
        Set(rig, "m_Sky", skyRenderer);
        Set(rig, "m_SpawnGroups", groups.Cast<Object>().ToArray());
        Set(rig, "m_ReturnRock", rock.transform);
        Set(rig, "m_PlayerBlob", playerBlob);
        Set(rig, "m_ParticlesA", pa);
        Set(rig, "m_ParticlesB", pb);
        Set(rig, "m_DotMaterial", dot);
        Set(rig, "m_PetalMaterial", petal);
        Set(rig, "m_AmbientA", Loop("Ambient A"));
        Set(rig, "m_AmbientB", Loop("Ambient B"));
        Set(rig, "m_SparkleA", Loop("Sparkle A"));
        Set(rig, "m_SparkleB", Loop("Sparkle B"));

        populate?.Invoke(rig, groups);
        SetWorldLighting(AssetDatabase.LoadAssetAtPath<PerfumeProfile>(profilePath).World(0), rig);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Note($"World {Path.GetFileNameWithoutExtension(path)}", "set", path);
    }

    static Transform Shadow(Transform parent, Vector3 worldPosition, float size, Material material, string name = "Blob Shadow")
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = worldPosition;
        go.transform.localScale = new Vector3(size, 1f, size);
        go.AddComponent<MeshFilter>().sharedMesh = GroundQuad();
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return go.transform;
    }

    static Material BlobShadowMaterial(string name, int group, float strength)
    {
        var m = new Material(Shader.Find("Perfume/Blob Shadow"));
        m.SetFloat("_Group", group);
        m.SetFloat("_Strength", strength);
        m.enableInstancing = true;
        return SaveAsset(m, $"{k_Materials}/{name}.mat");
    }

    // ------------------------------------------------------------------ World meshes

    static Mesh TerrainDisc(string name, float radius)
    {
        const int rings = 44, segs = 72;
        var verts = new List<Vector3> { Vector3.zero };
        var uvs = new List<Vector2> { Vector2.zero };
        var tris = new List<int>();
        for (var i = 1; i <= rings; i++)
        {
            var r = radius * Mathf.Pow((float)i / rings, 1.6f);
            for (var j = 0; j < segs; j++)
            {
                var a = 2f * Mathf.PI * j / segs;
                var x = Mathf.Sin(a) * r;
                var z = Mathf.Cos(a) * r;
                verts.Add(new Vector3(x, 0f, z));
                uvs.Add(new Vector2(x / radius, z / radius));
            }
        }

        for (var j = 0; j < segs; j++)
            tris.AddRange(new[] { 0, 1 + j, 1 + (j + 1) % segs });
        for (var i = 1; i < rings; i++)
        {
            for (var j = 0; j < segs; j++)
            {
                int a = 1 + (i - 1) * segs + j, b = 1 + (i - 1) * segs + (j + 1) % segs;
                int c = a + segs, d = b + segs;
                tris.AddRange(new[] { a, c, b, b, c, d });
            }
        }

        var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        if (mesh.normals[1].y < 0f)
        {
            for (var t = 0; t < tris.Count; t += 3)
                (tris[t + 1], tris[t + 2]) = (tris[t + 2], tris[t + 1]);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
        }

        mesh.RecalculateBounds();
        return mesh;
    }

    static Texture2D SandTexture() => SaveTexture("T_Sand", 128, (u, v) =>
    {
        // Tileable fine grain: noise blended with its own copies one tile over, so the edges meet.
        float Tile(float f, float o)
        {
            float N(float x, float y) => Mathf.PerlinNoise(x * f + o, y * f + o);
            return N(u, v) * (1f - u) * (1f - v) + N(u - 1f, v) * u * (1f - v) + N(u, v - 1f) * (1f - u) * v + N(u - 1f, v - 1f) * u * v;
        }

        var k = 0.88f + 0.08f * (Tile(8f, 3.1f) - 0.5f) + 0.06f * (Tile(32f, 7.7f) - 0.5f);
        return new Color(k, k * 0.98f, k * 0.95f, 1f);
    }, repeat: true);
}
