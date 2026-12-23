using System.Collections.Generic;
using System.IO;
using System.Linq;
using Perfume;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Phase 5.7: puts a teammate's world together from a folder, so nobody has to place things in the scene by hand. The
/// folder holds models/, textures/, placement.json (what stands where, how many, in which groups) and sources.csv (link,
/// author and licence of each file). Everything is merged per quarter and material and gets baked light, as in the Mojave.
/// </summary>
public static partial class PerfumeSetup
{
    public const string AssembledName = "Assembled";

    [System.Serializable]
    class AssemblyPlan
    {
        // One picture for all solid things and one, with cut-out edges, for all plants; each may be left out.
        public string solidPicture, solidNormals, plantPicture;
        public FloraRule[] rules = new FloraRule[0];
        public FloraFixed[] @fixed = new FloraFixed[0];
    }

    [MenuItem(k_Menu + "Assemble World From Folder (open world scene)…", priority = 7)]
    static void AssembleWorldMenu()
    {
        var folder = EditorUtility.OpenFolderPanel("Your world's folder, with placement.json in it", "Assets/Perfume/Teams", "");
        if (string.IsNullOrEmpty(folder))
            return;
        var project = Path.GetFullPath(".").Replace('\\', '/') + "/";
        if (!folder.StartsWith(project + "Assets/"))
            Debug.LogError("[Perfume] The folder must be inside this project's Assets folder.");
        else
            AssembleWorld(folder.Substring(project.Length));
    }

    /// <summary>Builds, or builds again, the "Assembled" part of the open world from <paramref name="folder"/>. False if something is missing.</summary>
    public static bool AssembleWorld(string folder)
    {
        bool Stop(string why)
        {
            Debug.LogError($"[Perfume] Nothing was assembled: {why}");
            return false;
        }

        var scene = SceneManager.GetActiveScene();
        var rig = scene.GetRootGameObjects().Select(g => g.GetComponentInChildren<WorldRig>(true)).FirstOrDefault(r => r != null);
        if (rig == null)
            return Stop("open your world scene first (Assets/Scenes/Worlds/<Name>_World.unity).");
        var ground = rig.transform.Find("Ground") is Transform g0 ? g0.GetComponent<MeshCollider>() : null;
        if (ground == null)
            return Stop("the World Rig has no 'Ground' with a Mesh Collider to stand things on.");
        if (!File.Exists($"{folder}/placement.json") || !File.Exists($"{folder}/sources.csv"))
            return Stop($"{folder} needs placement.json and sources.csv.");
        var files = new[] { "models", "textures", "sounds" }.Where(d => Directory.Exists($"{folder}/{d}"))
            .SelectMany(d => Directory.GetFiles($"{folder}/{d}", "*", SearchOption.AllDirectories)).Select(f => f.Replace('\\', '/').Substring(folder.Length + 1))
            .Where(f => !f.EndsWith(".meta") && !Path.GetFileName(f).StartsWith(".")).ToList();
        var unclear = WorldSources.WithoutLicence(files, File.ReadAllText($"{folder}/sources.csv"));
        if (unclear.Count > 0)
            return Stop($"no accepted licence in sources.csv (CC0, public domain or own work) for: {string.Join(", ", unclear)}");

        var plan = JsonUtility.FromJson<AssemblyPlan>(File.ReadAllText($"{folder}/placement.json"));
        var names = plan.rules.SelectMany(r => r.assets).Concat(plan.@fixed.Select(f => f.asset)).Distinct().ToList();
        var missing = names.Where(n => AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/models/{n}.fbx") == null).ToList();
        if (missing.Count > 0)
            return Stop($"no such model in {folder}/models: {string.Join(", ", missing)}");

        var old = rig.transform.Find(AssembledName);
        if (old != null)
            Object.DestroyImmediate(old.gameObject);
        Physics.SyncTransforms();
        var solid = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        var plants = Enumerable.Range(0, 4).Select(_ => new Pile()).ToArray();
        var random = new System.Random(7);
        var placed = 0;

        void Place(string asset, float[] lodEnds, Vector2 at, float yaw, float scale, float sink, bool rock)
        {
            // Models may hold detail levels named <asset>_LOD0, _LOD1 ...; lodEnds says up to how many metres each is used.
            var levels = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/models/{asset}.fbx").GetComponentsInChildren<MeshFilter>(true).OrderBy(f => f.name).ToList();
            var level = lodEnds == null ? 0 : lodEnds.Count(end => at.magnitude > end);
            var model = levels[Mathf.Min(level, levels.Count - 1)];
            var foot = new Vector3(at.x, GroundAt(ground, at.x, at.y) - sink, at.y);
            var place = Matrix4x4.TRS(foot, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale) * model.transform.localToWorldMatrix;
            (rock ? solid : plants)[Quarter(at)].AddTextured(model.sharedMesh, place, keepColours: !rock);
            placed++;
        }

        var rules = plan.rules.Select(r => new ScatterPlanner.Rule
        {
            species = r.species, spacing = r.spacing, otherSpacing = r.otherSpacing, clusterMin = Mathf.Max(1, r.clusterMin), clusterMax = Mathf.Max(1, r.clusterMax),
            clusterRadius = r.clusterRadius, densityPlain = r.densityPlain, densityWash = r.densityPlain, innerRadius = r.innerRadius, outerRadius = r.outerRadius,
            scaleMin = r.scaleMin, scaleMax = r.scaleMax, sinkMin = r.sinkMin, sinkMax = r.sinkMax,
        }).ToList();
        foreach (var p in ScatterPlanner.Plan(rules, null, k_FlatRadius, 4242))
        {
            var rule = plan.rules.First(r => r.species == p.species);
            Place(rule.assets[Pick(rule.weights, random)], rule.lodEnds, p.position, p.yaw, p.scale, rule.sinkMetres, rule.rock);
        }

        foreach (var f in plan.@fixed)
            Place(f.asset, f.lodEnds, new Vector2(f.x, f.z), f.yaw, f.scale, 0.02f, f.rock);

        // Light: everything blocks everything else, with colliders that are thrown away afterwards.
        var profiles = AssetDatabase.FindAssets("t:PerfumeProfile").Select(g => AssetDatabase.LoadAssetAtPath<PerfumeProfile>(AssetDatabase.GUIDToAssetPath(g))).ToList();
        var profile = profiles.FirstOrDefault(p => p.worldScenePath == scene.path) ?? AssetDatabase.LoadAssetAtPath<PerfumeProfile>(MojaveProfilePath);
        var suns = SunDirections(profile.worldLayers);
        var blockers = new GameObject("Blockers (baking only)").transform;
        var parent = new GameObject(AssembledName).transform;
        parent.SetParent(rig.transform, false);
        var built = new List<(string name, Mesh mesh, bool rock)>();
        var sides = new[] { "Front", "Right", "Behind", "Left" };
        for (var i = 0; i < 4; i++)
        {
            foreach (var (pile, rock) in new[] { (solid[i], true), (plants[i], false) })
            {
                if (pile.IsEmpty)
                    continue;
                var name = $"{(rock ? "Solid" : "Plants")} {sides[i]}";
                var mesh = pile.ToMesh($"{scene.name}_{name.Replace(' ', '_')}");
                built.Add((name, mesh, rock));
                var blocker = new GameObject(name);
                blocker.transform.SetParent(blockers, false);
                blocker.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }

        foreach (var (_, mesh, rock) in built)
        {
            if (rock)
                BakeIntoVertices(mesh, Matrix4x4.identity, suns, 1.5f);
            else
                BakeIntoUV3(mesh, suns, 1.5f);
        }

        Object.DestroyImmediate(blockers.gameObject);
        var triangles = built.Sum(b => (int)b.mesh.GetIndexCount(0) / 3);
        Material solidMaterial = null, plantMaterial = null;
        if (built.Any(b => b.rock))
            solidMaterial = SaveAsset(Solid(), $"{folder}/built/M_{scene.name}_Solid.mat");
        if (built.Any(b => !b.rock))
            plantMaterial = SaveAsset(Plant(), $"{folder}/built/M_{scene.name}_Plants.mat");
        foreach (var (name, mesh, rock) in built)
            Part(name, parent, SaveAsset(mesh, $"{folder}/built/{mesh.name}.asset"), rock ? solidMaterial : plantMaterial, Vector3.zero, isStatic: false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Perfume] {scene.name}: {placed} things from {folder} in {built.Count} merged parts, {triangles} triangles, light baked for {suns.Length} tones.");
        return true;

        Material Solid()
        {
            var m = new Material(Shader.Find("Perfume/Desert"));
            m.SetTexture(s_BaseMap, WorldTexture($"{folder}/textures/{plan.solidPicture}"));
            if (!string.IsNullOrEmpty(plan.solidNormals))
            {
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_UseNormalMap", 1f);
                m.SetTexture("_BumpMap", WorldTexture($"{folder}/textures/{plan.solidNormals}", normal: true));
            }

            m.SetFloat("_Group", GroupWorld);
            return m;
        }

        Material Plant()
        {
            var m = new Material(Shader.Find("Perfume/Vegetation"));
            m.SetTexture("_BaseMap", WorldTexture($"{folder}/textures/{plan.plantPicture}", cutOut: true, aniso: 2));
            m.SetFloat("_Group", GroupWorld);
            m.SetFloat("_BakedUV3", 1f);
            m.EnableKeyword("_BAKED_UV3");
            m.SetFloat("_AlphaToMask", 1f);
            m.SetFloat("_Cull", 0f);
            return m;
        }
    }
}
