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

        // W1: sand floor, flat where the visitor can walk or teleport (radius 6 m).
        var populated = populate != null;
        var sand = DissolveMaterial("M_World_Sand", Color.white, 0.08f, GroupWorld, map: DesertTexture($"{k_Textures}/Desert/sand_03/sand_03_Diffuse_2k.jpg"), tiling: new Vector2(4f, 4f), specular: 0.05f);
        UsePbr(sand, $"{k_Textures}/Desert/sand_03/sand_03_nor_gl_2k.jpg", $"{k_Textures}/Desert/sand_03/sand_03_Rough_2k.jpg", $"{k_Textures}/Desert/sand_03/sand_03_AO_2k.jpg");
        var groundMesh = SaveMesh(TerrainDisc(populated ? "Terrain_Mojave" : "Terrain_Template", populated ? 70f : 25f, populated));
        var ground = Part("Ground", root.transform, groundMesh, sand, Vector3.zero);
        ground.AddComponent<MeshCollider>().sharedMesh = groundMesh;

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
        var rockMat = DissolveMaterial("M_World_Sandstone", Color.white, 0.12f, GroupWorld, map: DesertTexture($"{Root}/Models/Desert/rock_boulder_dry/textures/rock_boulder_dry_diff_2k.jpg"), tiling: new Vector2(3f, 3f));
        UsePbr(rockMat, $"{Root}/Models/Desert/rock_boulder_dry/textures/rock_boulder_dry_nor_gl_2k.jpg", $"{Root}/Models/Desert/rock_boulder_dry/textures/rock_boulder_dry_arm_2k.jpg", $"{Root}/Models/Desert/rock_boulder_dry/textures/rock_boulder_dry_arm_2k.jpg");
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

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Note($"World {Path.GetFileNameWithoutExtension(path)}", "set", path);
    }

    // ------------------------------------------------------------------ Mojave Ghost: dry wash at dawn, midday and dusk

    static void PopulateMojave(WorldRig rig, Transform[] groups)
    {
        var root = rig.transform;
        var rng = new System.Random(20141);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        Vector3 Ring(float minR, float maxR, float minAngle = -180f, float maxAngle = 180f)
        {
            var a = R(minAngle, maxAngle) * Mathf.Deg2Rad;
            var r = R(minR, maxR);
            return new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
        }

        bool Clear(Vector3 p, float margin) => p.magnitude > 0.8f + margin && Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(k_SocketBase.x, 0f, k_SocketBase.z)) > 0.6f + margin;

        var shadow = BlobShadowMaterial("M_BlobShadow", GroupWorld, 0.42f);
        var props = new GameObject("Props").transform;
        props.SetParent(root, false);

        // W2: distant mountains, a broken silhouette ring the fog softens.
        var mountainMat = DissolveMaterial("M_World_Mountains", Hex("#8C7486"), 0.05f, GroupWorld, specular: 0f);
        Part("Mountains", props, SaveMesh(MountainRing("Mountains", 180f, 96)), mountainMat, Vector3.zero);

        // W3: smooth wash stones along the dry channel and a few near the visitor.
        var stoneMat = DissolveMaterial("M_World_WashStone", Hex("#B8AA98"), 0.35f, GroupWorld, specular: 0.2f);
        var stoneMeshes = Enumerable.Range(0, 6).Select(i => SaveMesh(Blob($"WashStone_{i}", Vector3.one, 11 + i, 0.14f))).ToArray();
        for (var i = 0; i < 26; i++)
        {
            var near = i < 8;
            var p = near ? Ring(1.4f, 5.5f) : WashPoint(R(-25f, 25f), R(-1.2f, 1.2f));
            if (!Clear(p, 0.2f))
                continue;
            var size = near ? new Vector3(R(0.15f, 0.35f), R(0.08f, 0.16f), R(0.12f, 0.3f)) : new Vector3(R(0.25f, 0.8f), R(0.15f, 0.4f), R(0.2f, 0.7f));
            var go = Part($"Stone {i}", props, stoneMeshes[i % stoneMeshes.Length], stoneMat, new Vector3(p.x, TerrainHeight(p.x, p.z) - 0.03f, p.z));
            go.transform.localScale = size;
            go.transform.localRotation = Quaternion.Euler(0f, R(0f, 360f), 0f);
            Shadow(props, new Vector3(p.x, TerrainHeight(p.x, p.z) + 0.01f, p.z), Mathf.Max(size.x, size.z) * 1.4f, shadow);
        }

        // W4: low creosote bushes; W5: four Joshua trees at 8 to 25 m.
        for (var i = 0; i < 14; i++)
        {
            var p = Ring(3f, 16f);
            if (!Clear(p, 0.6f))
                continue;
            var bush = ModelInstance($"{k_ModelWorld}/World_Creosote.fbx", GroupWorld, props);
            bush.transform.SetPositionAndRotation(new Vector3(p.x, TerrainHeight(p.x, p.z), p.z), Quaternion.Euler(0f, R(0f, 360f), 0f));
            bush.transform.localScale = Vector3.one * R(0.7f, 1.3f);
            MarkStatic(bush);
            Shadow(props, new Vector3(p.x, TerrainHeight(p.x, p.z) + 0.01f, p.z), 1.1f * bush.transform.localScale.x, shadow);
        }

        foreach (var (angle, dist) in new[] { (35f, 9f), (-50f, 14f), (150f, 19f), (-130f, 24f) })
        {
            var p = new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad) * dist, 0f, Mathf.Cos(angle * Mathf.Deg2Rad) * dist);
            var tree = ModelInstance($"{k_ModelWorld}/World_JoshuaTree.fbx", GroupWorld, props);
            tree.transform.SetPositionAndRotation(new Vector3(p.x, TerrainHeight(p.x, p.z), p.z), Quaternion.Euler(0f, R(0f, 360f), 0f));
            tree.transform.localScale = Vector3.one * R(0.9f, 1.2f);
            MarkStatic(tree);
            Shadow(props, new Vector3(p.x, TerrainHeight(p.x, p.z) + 0.01f, p.z), 3.2f, shadow);
        }

        // Hero: ghost flowers (Mohavea confertiflora), combined into two meshes; they open with the bloom.
        var plants = new List<GameObject>();
        for (var i = 0; plants.Count < 32 && i < 400; i++)
        {
            // Half of them within 3.2 m, where the opening is easy to see.
            var p = plants.Count < 16 ? Ring(0.9f, 3.2f) : Ring(1.0f, 5.8f);
            if (!Clear(p, 0.05f) || plants.Any(o => Vector3.Distance(o.transform.position, p) < 0.35f))
                continue;
            var plant = ModelInstance($"{k_ModelWorld}/World_GhostFlower.fbx", GroupWorld, props);
            plant.transform.SetPositionAndRotation(new Vector3(p.x, TerrainHeight(p.x, p.z), p.z), Quaternion.Euler(0f, R(0f, 360f), 0f));
            plant.transform.localScale = Vector3.one * R(0.8f, 1.5f);
            plants.Add(plant);
        }

        var stems = plants.SelectMany(p => p.GetComponentsInChildren<MeshRenderer>(true)).Where(r => !r.name.StartsWith("Flower_")).ToList();
        var heads = plants.SelectMany(p => p.GetComponentsInChildren<MeshRenderer>(true)).Where(r => r.name.StartsWith("Flower_")).ToList();
        var stemMesh = SaveAsset(CombineByMaterial("GhostFlowers_Plants", stems, root, out var stemMats), $"{k_ModelWorld}/Generated/GhostFlowers_Plants.asset");
        var headMesh = SaveAsset(CombineByMaterial("GhostFlowers_Heads", heads, root, out var headMats, r => r.transform.position), $"{k_ModelWorld}/Generated/GhostFlowers_Heads.asset");
        foreach (var p in plants)
            Object.DestroyImmediate(p);
        var stemGo = Part("Ghost Flowers (stems)", root, stemMesh, stemMats[0], Vector3.zero);
        stemGo.GetComponent<MeshRenderer>().sharedMaterials = stemMats;
        var headGo = Part("Ghost Flowers (heads)", root, headMesh, headMats[0], Vector3.zero);
        headGo.GetComponent<MeshRenderer>().sharedMaterials = headMats;

        // Top (dawn): nesberries on a flat stone near the visitor; ambrette seed pods on dry stems.
        var g = groups[0];
        var flat = Part("Flat Stone", g, SaveMesh(Blob("FlatStone", new Vector3(0.6f, 0.4f, 0.5f), 5, 0.1f, 0.26f)), WithGroup(stoneMat, GroupTop), new Vector3(-0.85f, 0f, 1.25f), isStatic: false);
        var berries = ModelInstance($"{k_ModelIngredients}/Ingredient_Nesberry.fbx", GroupTop, g);
        berries.transform.SetPositionAndRotation(flat.transform.position + new Vector3(0f, 0.262f, 0f), Quaternion.Euler(0f, 160f, 0f));
        Shadow(g, flat.transform.position + new Vector3(0f, 0.01f, 0f), 0.8f, WithGroup(shadow, GroupTop));
        for (var i = 0; i < 4; i++)
        {
            var p = Ring(1.6f, 2.8f, -80f, 80f);
            var pods = ModelInstance($"{k_ModelWorld}/World_AmbrettePods.fbx", GroupTop, g);
            pods.transform.SetPositionAndRotation(new Vector3(p.x, TerrainHeight(p.x, p.z), p.z), Quaternion.Euler(0f, R(0f, 360f), 0f));
        }

        // Heart (midday): violet clusters among the ghost flowers, a magnolia branch, a sandalwood log by the rock.
        g = groups[1];
        for (var i = 0; i < 6; i++)
        {
            var p = Ring(1.2f, 3.2f);
            if (!Clear(p, 0.1f))
                continue;
            var violets = ModelInstance($"{k_ModelWorld}/World_VioletCluster.fbx", GroupHeart, g);
            violets.transform.SetPositionAndRotation(new Vector3(p.x, TerrainHeight(p.x, p.z), p.z), Quaternion.Euler(0f, R(0f, 360f), 0f));
            violets.transform.localScale = Vector3.one * 1.6f;
        }

        var branchStone = Part("Branch Stone", g, stoneMeshes[2], WithGroup(stoneMat, GroupHeart), new Vector3(1.45f, -0.03f, 1.7f), isStatic: false);
        branchStone.transform.localScale = new Vector3(0.7f, 0.35f, 0.5f);
        var branch = ModelInstance($"{k_ModelWorld}/World_MagnoliaBranch.fbx", GroupHeart, g);
        branch.transform.SetPositionAndRotation(new Vector3(1.25f, 0.3f, 1.65f), Quaternion.Euler(0f, -40f, -20f));
        var log = ModelInstance($"{k_ModelWorld}/World_SandalwoodLog.fbx", GroupHeart, g);
        log.transform.SetPositionAndRotation(new Vector3(0.62f, 0f, 1.12f), Quaternion.Euler(0f, 70f, 0f));
        Shadow(g, new Vector3(0.62f, 0.01f, 1.12f), 1.0f, WithGroup(shadow, GroupHeart));

        // Base (dusk): a Utah juniper (a Mojave cousin of cedar), cedar logs, soft white musk veils.
        g = groups[2];
        var cedar = ModelInstance($"{k_ModelWorld}/World_UtahJuniper.fbx", GroupBase, g);
        cedar.transform.SetPositionAndRotation(new Vector3(-3.6f, TerrainHeight(-3.6f, 5.4f), 5.4f), Quaternion.identity);
        cedar.transform.localScale = Vector3.one * 1.3f;
        Shadow(g, new Vector3(-3.6f, 0.01f, 5.4f), 2.4f, WithGroup(shadow, GroupBase));
        var logs = ModelInstance($"{k_ModelWorld}/World_CedarLogs.fbx", GroupBase, g);
        logs.transform.SetPositionAndRotation(new Vector3(2.3f, 0f, 2.7f), Quaternion.Euler(0f, 25f, 0f));
        Shadow(g, new Vector3(2.3f, 0.01f, 2.7f), 1.3f, WithGroup(shadow, GroupBase));
        var veil = PetalMaterial("M_World_MuskVeil", new Color(1f, 0.98f, 0.95f, 0.1f), GroupBase, SoftDot(), 0.2f, queueOffset: 5);
        var quad = SaveMesh(VeilQuad());
        for (var i = 0; i < 3; i++)
        {
            var p = Ring(2.8f, 4.2f, -120f + 80f * i, -60f + 80f * i);
            var v = Part($"Musk Veil {i}", g, quad, veil, new Vector3(p.x, 0.9f, p.z), isStatic: false);
            v.transform.localRotation = Quaternion.LookRotation(new Vector3(p.x, 0f, p.z).normalized);
            v.transform.localScale = new Vector3(2.6f, 1.5f, 1f);
        }

        Note("Mojave world", "set", $"{plants.Count} ghost flowers (2 combined meshes), 4 Joshua trees, creosote, wash stones, mountains, 3 spawn groups");
    }

    static void MarkStatic(GameObject go)
    {
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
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

    /// <summary>The dry wash: a shallow channel curving past about 9 m in front of the visitor.</summary>
    static Vector3 WashPoint(float x, float across) => new Vector3(x, 0f, WashCentre(x) + across);

    static float WashCentre(float x) => 9f + 2.5f * Mathf.Sin(x * 0.11f);

    static float TerrainHeight(float x, float z)
    {
        var r = Mathf.Sqrt(x * x + z * z);
        var outside = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6.5f, 10f, r));
        var dunes = (Mathf.PerlinNoise(x * 0.06f + 3f, z * 0.06f + 7f) - 0.4f) * 1.6f + (Mathf.PerlinNoise(x * 0.2f, z * 0.2f) - 0.5f) * 0.25f;
        var across = (z - WashCentre(x)) / 1.8f;
        var wash = 0.35f * Mathf.Exp(-across * across);
        return outside * (Mathf.Max(0f, dunes) * Mathf.InverseLerp(10f, 40f, r) * 3f - wash);
    }

    static Mesh TerrainDisc(string name, float radius, bool shaped)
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
                verts.Add(new Vector3(x, shaped ? TerrainHeight(x, z) : 0f, z));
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

    static Mesh MountainRing(string name, float radius, int segs)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (var j = 0; j <= segs; j++)
        {
            var a = 2f * Mathf.PI * j / segs;
            // Noise sampled on circles, so the ring closes without a step.
            var h = 14f + 26f * Mathf.PerlinNoise(Mathf.Cos(a) * 1.8f + 5f, Mathf.Sin(a) * 1.8f + 2.3f) + 8f * Mathf.PerlinNoise(Mathf.Cos(a) * 7.6f + 11f, Mathf.Sin(a) * 7.6f + 9.1f);
            var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            verts.Add(d * radius + Vector3.down * 3f);
            verts.Add(d * (radius - 6f) + Vector3.up * h);
        }

        for (var j = 0; j < segs; j++)
        {
            int a = j * 2, b = a + 2;
            tris.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
        }

        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        // Faces must look inwards, towards the visitor.
        if (Vector3.Dot(mesh.normals[0], -verts[0]) < 0f)
        {
            for (var t = 0; t < tris.Count; t += 3)
                (tris[t + 1], tris[t + 2]) = (tris[t + 2], tris[t + 1]);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
        }

        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh VeilQuad()
    {
        var mesh = new Mesh { name = "VeilQuad" };
        mesh.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) });
        mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
        mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // Poly Haven CC0 photo textures (2K), see Docs/AssetAttributions.md. Fails loudly if a file is missing.
    // Sets the Poly Haven PBR maps on a Perfume/Dissolve Lit material. Normal maps are imported as normal maps;
    // roughness and occlusion as linear data. Roughness is read from green and occlusion from red,
    // so a packed ARM texture can serve both.
    static void UsePbr(Material material, string normalPath, string roughPath, string occlusionPath)
    {
        ImportAs(normalPath, TextureImporterType.NormalMap, true);
        ImportAs(roughPath, TextureImporterType.Default, false);
        ImportAs(occlusionPath, TextureImporterType.Default, false);
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        material.SetTexture("_RoughMap", AssetDatabase.LoadAssetAtPath<Texture2D>(roughPath));
        material.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(occlusionPath));
        material.SetFloat("_PBRMaps", 1f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
    }

    static void ImportAs(string path, TextureImporterType type, bool sRGB)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            throw new System.IO.FileNotFoundException($"Desert texture missing: {path}");
        if (importer.textureType == type && importer.sRGBTexture == sRGB)
            return;
        importer.textureType = type;
        importer.sRGBTexture = sRGB;
        importer.SaveAndReimport();
    }

    static Texture2D DesertTexture(string path)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture == null)
            throw new System.IO.FileNotFoundException($"Desert texture missing: {path}");
        return texture;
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
