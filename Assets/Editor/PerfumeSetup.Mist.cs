using System.Linq;
using Perfume;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The spray's mist: a stream of fine mist ("Mist", at the nozzle), and as its children a soft cloud and a few droplets.
/// Three draw calls while a puff is in the air, none otherwise.
/// </summary>
public static partial class PerfumeSetup
{
    const string k_MistName = "Mist", k_CloudName = "Mist Cloud", k_DropletsName = "Mist Droplets";

    /// <summary>
    /// The new mist under every bottle prefab, a teammate's own bottle too. It keeps the "Mist" object and its particle
    /// system, so its place, its direction and every reference to it stay, and rebuilds nothing else. Safe to run again.
    /// </summary>
    [MenuItem(k_Menu + "4d Update Spray Mist (all bottles)", priority = 43)]
    public static void UpdateSprayMist()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { k_Prefabs }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<PerfumeBottle>(true) == null)
                continue;

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var mists = root.GetComponentsInChildren<ParticleSystem>(true).Where(s => s.name == k_MistName).ToList();
                foreach (var mist in mists)
                    ShapeMist(mist);
                if (mists.Count > 0)
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                Note($"Mist '{root.name}'", mists.Count > 0 ? "set" : "MISSING", mists.Count > 0
                    ? $"{path}: stream, cloud and droplets, at most {mists[0].GetComponentsInChildren<ParticleSystem>(true).Sum(s => s.main.maxParticles)} particles"
                    : $"{path}: no '{k_MistName}' particle system under this bottle");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        Summary("Spray mist");
    }

    /// <summary>The mist of a new bottle, at the nozzle.</summary>
    static ParticleSystem BuildMist(Transform parent, Vector3 worldPosition, Vector3 direction)
    {
        var go = new GameObject(k_MistName);
        go.transform.SetParent(parent, false);
        go.transform.position = worldPosition;
        go.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        var stream = go.AddComponent<ParticleSystem>();
        ShapeMist(stream);
        return stream;
    }

    static void ShapeMist(ParticleSystem stream)
    {
        var fine = ParticleMaterial("M_Mist_Fine", SoftDot(), additive: false);
        var soft = ParticleMaterial("M_Mist_Cloud", MistPuff(), additive: false);

        // The stream: 1/4 s long and getting weaker, like the hiss. It leaves at about 3 m/s and is spent 15 to 40 cm out.
        MistSystem(stream, seconds: 0.25f, max: 150, life: new Vector2(0.2f, 0.34f), speed: new Vector2(2.4f, 3.6f), size: new Vector2(0.0015f, 0.003f), halfAngle: 9f, opacity: 0.6f);
        var emission = stream.emission;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(560f, Line((0f, 1f), (0.4f, 1f), (1f, 0.3f)));
        Brake(stream, Line((0f, 1f), (0.15f, 0.64f), (0.35f, 0.35f), (0.65f, 0.14f), (1f, 0.05f)));
        Grow(stream, Line((0f, 0.7f), (1f, 1.6f)));
        Fade(stream, (0f, 1f), (0.4f, 0.8f), (1f, 0f));
        var streaks = Draw(stream, fine, maxSize: 0.05f);
        streaks.renderMode = ParticleSystemRenderMode.Stretch;
        streaks.lengthScale = 4f;
        streaks.velocityScale = 0f;
        streaks.cameraVelocityScale = 0f;

        // The cloud: soft puffs that overlap, so it reads as one body of mist: narrow and dense at the nozzle, they widen to
        // 5 to 8 cm, drift, sink a little and fade.
        var cloud = MistChild(stream.transform, k_CloudName);
        MistSystem(cloud, seconds: 0.25f, max: 100, life: new Vector2(0.7f, 1.4f), speed: new Vector2(1.2f, 2.8f), size: new Vector2(0.05f, 0.08f), halfAngle: 7f, opacity: 0.3f);
        var main = cloud.main;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 0.05f;
        emission = cloud.emission;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(400f, Line((0f, 1f), (0.4f, 1f), (1f, 0.35f)));
        Brake(cloud, Line((0f, 1f), (0.1f, 0.52f), (0.25f, 0.21f), (0.5f, 0.08f), (1f, 0.05f)));
        Grow(cloud, Line((0f, 0.12f), (0.15f, 0.6f), (0.4f, 0.85f), (1f, 1f)));
        Fade(cloud, (0f, 1f), (0.12f, 0.9f), (0.45f, 0.45f), (1f, 0f));
        var turn = cloud.rotationOverLifetime;
        turn.enabled = true;
        turn.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
        Draw(cloud, soft, maxSize: 0.15f).alignment = ParticleSystemRenderSpace.Facing;

        // The droplets: too heavy to be braked, so they fly on and fall.
        var droplets = MistChild(stream.transform, k_DropletsName);
        MistSystem(droplets, seconds: 0.1f, max: 30, life: new Vector2(0.25f, 0.4f), speed: new Vector2(1f, 1.8f), size: new Vector2(0.004f, 0.006f), halfAngle: 7f, opacity: 0.9f);
        main = droplets.main;
        main.gravityModifier = 1f;
        emission = droplets.emission;
        emission.rateOverTime = 90f;
        Fade(droplets, (0f, 1f), (0.7f, 0.8f), (1f, 0f));
        Draw(droplets, fine, maxSize: 0.05f);

        if (!stream.TryGetComponent<SprayMist>(out var mist))
            mist = stream.gameObject.AddComponent<SprayMist>();
        Set(mist, "m_Systems", new Object[] { stream, cloud, droplets });
    }

    static ParticleSystem MistChild(Transform mist, string name)
    {
        var child = mist.Find(name);
        if (child == null)
        {
            child = new GameObject(name).transform;
            child.SetParent(mist, false);
        }

        return child.TryGetComponent<ParticleSystem>(out var system) ? system : child.gameObject.AddComponent<ParticleSystem>();
    }

    /// <summary>What the three have in common: one short burst in a cone out of the nozzle, in world space, white to light grey.</summary>
    static void MistSystem(ParticleSystem system, float seconds, int max, Vector2 life, Vector2 speed, Vector2 size, float halfAngle, float opacity)
    {
        system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = seconds;
        main.maxParticles = max;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        // Two shades, so the mist has some body before a pale sky and before dark rock.
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.84f, 0.87f, 0.9f, opacity), new Color(1f, 1f, 1f, opacity));
        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = halfAngle;
        shape.radius = 0.001f;
        var drag = system.limitVelocityOverLifetime;
        drag.enabled = false;
    }

    /// <summary>
    /// Slows particles down along a curve of their speed. The drag setting is no use here: by default it is multiplied by a
    /// particle's size, which for mist is next to nothing.
    /// </summary>
    static void Brake(ParticleSystem system, AnimationCurve speed)
    {
        var velocity = system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.speedModifier = new ParticleSystem.MinMaxCurve(1f, speed);
    }

    static void Grow(ParticleSystem system, AnimationCurve size)
    {
        var grow = system.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1f, size);
    }

    static void Fade(ParticleSystem system, params (float time, float alpha)[] keys)
    {
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            keys.Select(k => new GradientAlphaKey(k.alpha, k.time)).ToArray());
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        fade.color = gradient;
    }

    static ParticleSystemRenderer Draw(ParticleSystem system, Material material, float maxSize)
    {
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.maxParticleSize = maxSize;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    /// <summary>A curve of straight lines through the points.</summary>
    static AnimationCurve Line(params (float time, float value)[] points)
    {
        var curve = new AnimationCurve(points.Select(p => new Keyframe(p.time, p.value)).ToArray());
        for (var i = 0; i < points.Length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
        }

        return curve;
    }

    /// <summary>A soft, slightly lumpy puff of mist.</summary>
    static Texture2D MistPuff() => SaveTexture("T_MistPuff", 128, (u, v) =>
    {
        var d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
        var lumps = 0.65f * Mathf.PerlinNoise(u * 3.5f + 7.3f, v * 3.5f + 2.1f) + 0.35f * Mathf.PerlinNoise(u * 8f + 1.7f, v * 8f + 9.4f);
        var edge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - d));
        return new Color(1f, 1f, 1f, edge * Mathf.Clamp01(0.35f + 1.1f * lumps));
    });
}
