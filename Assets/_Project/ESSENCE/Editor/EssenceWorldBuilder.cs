using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Object = UnityEngine.Object;

namespace Essence.EditorTools
{
    public static partial class EssenceSceneBuilder
    {
        /// <summary>Reusable scenery pieces. Each is baked to one mesh, then placed many times.</summary>
        class Props
        {
            readonly Transform m_Hidden;
            readonly Palette m_Palette;
            readonly Dictionary<string, GameObject> m_Prototypes = new Dictionary<string, GameObject>();

            public Props(Palette palette)
            {
                m_Palette = palette;
                m_Hidden = new GameObject("ESSENCE Prototypes (temporary)").transform;
            }

            public void Dispose() => Object.DestroyImmediate(m_Hidden.gameObject);

            GameObject Prototype(string key, Action<Transform> build)
            {
                if (m_Prototypes.TryGetValue(key, out var existing))
                    return existing;

                var root = Node(key, m_Hidden);
                build(root.transform);
                MeshKit.Combine(root, "Prop_" + key);
                m_Prototypes[key] = root;
                return root;
            }

            public GameObject Place(GameObject prototype, Transform parent, Vector3 localPosition, float yaw = 0f, float scale = 1f)
            {
                var copy = Object.Instantiate(prototype, parent);
                copy.name = prototype.name;
                copy.transform.localPosition = localPosition;
                copy.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                copy.transform.localScale = Vector3.one * scale;
                GameObjectUtility.SetStaticEditorFlags(copy, StaticEditorFlags.BatchingStatic);
                return copy;
            }

            public GameObject CitrusTree(Material leaf, Material fruit) => Prototype("CitrusTree", root =>
            {
                Shape("Trunk", root, m_Palette.trunk, m_Palette.bark, Vector3.zero, new Vector3(0.1f, 1.7f, 0.1f));
                var random = new System.Random(5);
                foreach (var offset in new[] { new Vector3(0f, 2.3f, 0f), new Vector3(0.55f, 2.0f, 0.2f), new Vector3(-0.5f, 2.05f, -0.25f), new Vector3(0.1f, 1.95f, -0.55f), new Vector3(-0.15f, 2.0f, 0.55f) })
                    Shape("Canopy", root, m_Palette.blobA, leaf, offset, new Vector3(1.35f, 1.1f, 1.35f), rotation: Quaternion.Euler(0f, random.Next(360), 0f));
                for (var i = 0; i < 11; i++)
                {
                    var direction = Quaternion.Euler(random.Next(-35, 50), random.Next(360), 0f) * Vector3.forward;
                    Prim(PrimitiveType.Sphere, "Fruit", root, new Vector3(0f, 2.1f, 0f) + direction * 0.92f, Vector3.one * 0.11f, fruit);
                }
            });

            public GameObject Cedar(Material needles) => Prototype("Cedar", root =>
            {
                Shape("Trunk", root, m_Palette.trunk, m_Palette.bark, Vector3.zero, new Vector3(0.24f, 9.5f, 0.24f));
                for (var i = 0; i < 6; i++)
                {
                    var t = i / 5f;
                    Shape("Tier", root, m_Palette.cone, needles, new Vector3(0f, 2.6f + i * 1.25f, 0f), new Vector3(Mathf.Lerp(2.3f, 0.7f, t), Mathf.Lerp(2.6f, 1.9f, t), Mathf.Lerp(2.3f, 0.7f, t)),
                        rotation: Quaternion.Euler(0f, i * 37f, 0f));
                }
            });

            public GameObject Cypress(Material foliage) => Prototype("Cypress", root =>
            {
                Shape("Trunk", root, m_Palette.trunk, m_Palette.bark, Vector3.zero, new Vector3(0.12f, 1.2f, 0.12f));
                Shape("Body", root, m_Palette.blobA, foliage, new Vector3(0f, 4.2f, 0f), new Vector3(1.5f, 8f, 1.5f));
            });

            public GameObject BlossomTree(Material blossom) => Prototype("BlossomTree_" + blossom.name, root =>
            {
                Shape("Trunk", root, m_Palette.trunk, m_Palette.bark, Vector3.zero, new Vector3(0.09f, 2.1f, 0.09f));
                foreach (var offset in new[] { new Vector3(0f, 2.9f, 0f), new Vector3(0.7f, 2.5f, 0.1f), new Vector3(-0.65f, 2.55f, 0.2f), new Vector3(0f, 2.45f, -0.7f) })
                    Shape("Blossom", root, m_Palette.blobB, blossom, offset, new Vector3(1.6f, 1.25f, 1.6f));
            });

            public GameObject FlowerBush(Material flower) => Prototype("FlowerBush_" + flower.name, root =>
            {
                Shape("Leaves", root, m_Palette.blobB, m_Palette.leaf, new Vector3(0f, 0.3f, 0f), new Vector3(0.95f, 0.7f, 0.95f));
                var random = new System.Random(flower.name.GetHashCode());
                for (var i = 0; i < 12; i++)
                {
                    var direction = Quaternion.Euler(-random.Next(15, 80), random.Next(360), 0f) * Vector3.forward;
                    Prim(PrimitiveType.Sphere, "Flower", root, new Vector3(0f, 0.3f, 0f) + Vector3.Scale(direction, new Vector3(0.47f, 0.36f, 0.47f)), Vector3.one * (0.09f + random.Next(5) * 0.01f), flower);
                }
            });

            public GameObject LavenderRow(Material bloom) => Prototype("LavenderRow", root =>
            {
                Shape("Mound", root, m_Palette.blobB, m_Palette.leaf, new Vector3(0f, 0.12f, 0f), new Vector3(1.9f, 0.35f, 0.6f));
                var random = new System.Random(9);
                for (var i = 0; i < 16; i++)
                {
                    var x = -0.8f + i * 0.107f;
                    Shape("Spike", root, m_Palette.cone, bloom, new Vector3(x, 0.2f, (random.Next(100) - 50) * 0.003f), new Vector3(0.035f, 0.45f + random.Next(10) * 0.012f, 0.035f),
                        rotation: Quaternion.Euler(random.Next(-8, 8), 0f, random.Next(-8, 8)));
                }
            });

            public GameObject Rock(Material stone) => Prototype("Rock_" + stone.name, root =>
            {
                Shape("A", root, m_Palette.rock, stone, new Vector3(0f, 0.3f, 0f), new Vector3(1.3f, 0.8f, 1f));
                Shape("B", root, m_Palette.rock, stone, new Vector3(0.6f, 0.18f, 0.3f), new Vector3(0.7f, 0.45f, 0.6f), rotation: Quaternion.Euler(0f, 70f, 0f));
            });

            public GameObject Hill(Material ground) => Prototype("Hill_" + ground.name, root =>
                Shape("Hill", root, m_Palette.blobA, ground, Vector3.zero, new Vector3(34f, 12f, 30f)));

            public GameObject Column(Material stone) => Prototype("Column_" + stone.name, root =>
                Shape("Shaft", root, m_Palette.column, stone, Vector3.zero, new Vector3(0.2f, 3.2f, 0.2f)));

            public GameObject PottedCitrus(Material leaf, Material fruit) => Prototype("PottedCitrus", root =>
            {
                Shape("Pot", root, m_Palette.pot, m_Palette.terracotta, Vector3.zero, Vector3.one * 1.4f);
                Shape("Stem", root, m_Palette.trunk, m_Palette.bark, new Vector3(0f, 0.4f, 0f), new Vector3(0.035f, 0.7f, 0.035f));
                Shape("Crown", root, m_Palette.blobA, leaf, new Vector3(0f, 1.35f, 0f), new Vector3(0.95f, 0.85f, 0.95f));
                var random = new System.Random(3);
                for (var i = 0; i < 7; i++)
                {
                    var direction = Quaternion.Euler(random.Next(-30, 40), random.Next(360), 0f) * Vector3.forward;
                    Prim(PrimitiveType.Sphere, "Fruit", root, new Vector3(0f, 1.35f, 0f) + direction * 0.45f, Vector3.one * 0.085f, fruit);
                }
            });

            public GameObject Lantern(Material frame, Material glow) => Prototype("Lantern", root =>
            {
                Prim(PrimitiveType.Cube, "Base", root, new Vector3(0f, 0.03f, 0f), new Vector3(0.24f, 0.06f, 0.24f), frame);
                Prim(PrimitiveType.Cube, "Glow", root, new Vector3(0f, 0.24f, 0f), new Vector3(0.17f, 0.36f, 0.17f), glow);
                Prim(PrimitiveType.Cube, "Top", root, new Vector3(0f, 0.45f, 0f), new Vector3(0.26f, 0.05f, 0.26f), frame);
            });

            public GameObject GlowStand(Material stand, Material glow) => Prototype("GlowStand_" + glow.name, root =>
            {
                Shape("Stem", root, m_Palette.trunk, stand, Vector3.zero, new Vector3(0.03f, 0.9f, 0.03f));
                Prim(PrimitiveType.Sphere, "Orb", root, new Vector3(0f, 1.02f, 0f), Vector3.one * 0.26f, glow);
            });

            public GameObject LogPile() => Prototype("LogPile", root =>
            {
                foreach (var (position, radius) in new[] { (new Vector3(0f, 0.16f, 0f), 0.16f), (new Vector3(0f, 0.16f, 0.34f), 0.15f), (new Vector3(0f, 0.43f, 0.17f), 0.14f) })
                    Prim(PrimitiveType.Cylinder, "Log", root, position, new Vector3(radius * 2f, 0.7f, radius * 2f), m_Palette.bark, rotation: Quaternion.Euler(0f, 0f, 90f));
            });
        }

        static void BuildPresentation(Context c)
        {
            var p = c.palette;
            var stage = Node("World Stage", c.presentation);
            c.worldStage = stage;

            // Shared by both research conditions: the same floor, display, card, stands and controls.
            Shape("Plaza Ring", stage.transform, p.disc, p.bronze, Vector3.zero, new Vector3(4.3f, 0.03f, 4.3f), shadows: false);
            Shape("Plaza", stage.transform, p.disc, p.plazaStone, Vector3.zero, new Vector3(4.2f, 0.04f, 4.2f), shadows: false);

            var floor = Prim(PrimitiveType.Cylinder, "Presentation Floor", stage.transform, new Vector3(0f, -0.05f, 0f), new Vector3(26f, 0.05f, 26f), p.plazaStone, isStatic: false, shadows: false);
            floor.GetComponent<MeshRenderer>().enabled = false;
            var floorCollider = floor.AddComponent<MeshCollider>();
            floorCollider.sharedMesh = floor.GetComponent<MeshFilter>().sharedMesh;
            var area = floor.AddComponent<TeleportationArea>();
            area.interactionLayers = 1 << k_TeleportLayer;
            area.teleportationProvider = c.teleport;

            Shape("Display Pedestal", stage.transform, p.pedestal, p.lightStone, Vector3.zero);
            Shape("Display Ring", stage.transform, p.disc, p.bronze, new Vector3(0f, 0.9f, 0f), new Vector3(0.15f, 0.006f, 0.15f), shadows: false);
            c.presentationSocket = BottleSocket("Display Socket", stage.transform, new Vector3(0f, 0.975f, 0f));
            c.presentationArrival = Node("Anchor Arrival", stage.transform, new Vector3(0f, 0f, -2.2f)).transform;

            var viewer = new Vector3(0f, 0f, -1.4f);
            var cardPosition = new Vector3(1.15f, 1.45f, 0.35f);
            Prim(PrimitiveType.Cube, "Card Post", stage.transform, new Vector3(cardPosition.x, 0.55f, cardPosition.z + 0.03f), new Vector3(0.05f, 1.1f, 0.05f), p.bronze);
            c.presentationCard = BuildStoryCard(c, "Presentation Card", stage.transform, cardPosition, Quaternion.LookRotation(Flat(cardPosition - viewer)), new Vector2(1.04f, 0.76f), true, null, null);

            var names = new[] { "TOP NOTE", "HEART NOTE", "BASE NOTE" };
            var positions = new[] { new Vector3(-0.85f, 0f, -0.3f), new Vector3(-1.15f, 0f, 0.35f), new Vector3(-0.9f, 0f, 1.0f) };
            for (var i = 0; i < 3; i++)
            {
                var stand = Node($"Info Point {(NoteLayer)i}", stage.transform, positions[i], Quaternion.LookRotation(Flat(positions[i] - viewer)));
                Shape("Stem", stand.transform, p.trunk, p.bronze, Vector3.zero, new Vector3(0.022f, 0.98f, 0.022f));
                Prim(PrimitiveType.Cylinder, "Foot", stand.transform, new Vector3(0f, 0.01f, 0f), new Vector3(0.2f, 0.01f, 0.2f), p.darkStone);
                var orb = Prim(PrimitiveType.Sphere, "Orb", stand.transform, new Vector3(0f, 1.05f, 0f), Vector3.one * 0.14f, p.orb, isStatic: false, shadows: false);
                Text3D("Caption", stand.transform, new Vector3(0f, 1.22f, 0f), Quaternion.identity, new Vector2(0.4f, 0.07f), names[i], 0.4f, k_Ivory, FontStyles.Bold, 10f);

                var hit = stand.AddComponent<SphereCollider>();
                hit.center = new Vector3(0f, 1.05f, 0f);
                hit.radius = 0.13f;
                var interactable = stand.AddComponent<XRSimpleInteractable>();
                interactable.interactionLayers = 1;
                var point = stand.AddComponent<NoteInfoPoint>();
                Set(point, "m_Layer", (NoteLayer)i);
                Set(point, "m_OrbRenderer", orb.GetComponent<Renderer>());
                Set(point, "m_Presenter", c.presentationCard);
                Set(point, "m_Audio", c.audio);
                c.infoPoints.Add(point);
            }

            var controlsPosition = new Vector3(-1.25f, 1.3f, -1.15f);
            Prim(PrimitiveType.Cube, "Controls Post", stage.transform, new Vector3(controlsPosition.x, 0.5f, controlsPosition.z + 0.03f), new Vector3(0.05f, 1f, 0.05f), p.bronze);
            var controls = Panel(c, "Controls Panel", stage.transform, controlsPosition, Quaternion.LookRotation(Flat(controlsPosition - new Vector3(0f, 0f, -2.2f))), new Vector2(0.86f, 0.6f));
            var title = Label(controls, "Title", "Explore", 50f, k_Ivory, new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.96f), TextAlignmentOptions.Center, FontStyles.Bold, 8f);
            var body = Label(controls, "Body", string.Empty, 29f, k_Ivory, new Vector2(0.07f, 0.34f), new Vector2(0.93f, 0.78f), TextAlignmentOptions.Top);
            var back = MakeButton(c, controls, "Return Button", "Return to atelier", new Vector2(0.28f, 0.15f), new Vector2(380f, 96f), false, out _, c.flow.ReturnToAtelier);
            var finish = MakeButton(c, controls, "Finish Button", "Finish", new Vector2(0.76f, 0.15f), new Vector2(300f, 96f), true, out _, c.flow.Finish);
            var restart = MakeButton(c, controls, "Restart Button", "Start again", new Vector2(0.5f, 0.15f), new Vector2(380f, 96f), true, out var restartLabel, c.flow.Restart);
            restart.gameObject.SetActive(false);

            c.completion = controls.gameObject.AddComponent<ExperienceCompletionController>();
            Set(c.completion, "m_Root", controls.gameObject);
            Set(c.completion, "m_Title", title);
            Set(c.completion, "m_Body", body);
            Set(c.completion, "m_ReturnButton", back.gameObject);
            Set(c.completion, "m_FinishButton", finish.gameObject);
            Set(c.completion, "m_RestartButton", restart.gameObject);
            Set(c.completion, "m_RestartLabel", restartLabel);

            var props = new Props(p);
            var worlds = Node("Worlds", c.presentation);
            BuildNeutralStudio(c, worlds.transform);
            BuildCitrusGrove(c, worlds.transform, props);
            BuildBotanicalGarden(c, worlds.transform, props);
            BuildCedarForest(c, worlds.transform, props);
            BuildAmberTwilight(c, worlds.transform, props);
            BuildCoastalHaze(c, worlds.transform, props);
            props.Dispose();
        }

        // ------------------------------------------------------------------ World helpers

        static Transform WorldRoot(Context c, Transform parent, string profileId, out EnvironmentPresetView view)
        {
            var profile = SpaceProfile(profileId);
            var root = Node(profile.displayName, parent);
            view = root.AddComponent<EnvironmentPresetView>();
            c.worlds.Add((profile, view));
            return root.transform;
        }

        static void Ground(Context c, Transform world, Material material, float radius = 140f, float y = 0f) =>
            Shape("Ground", world, c.palette.disc, material, new Vector3(0f, y - 0.05f, 0f), new Vector3(radius, 0.05f, radius), shadows: false);

        /// <summary>Places copies on a ring around the display, leaving the plaza and the accent ring free.</summary>
        static void Scatter(Props props, Transform parent, GameObject prototype, int count, float minRadius, float maxRadius, int seed, float minScale, float maxScale, float y = 0f)
        {
            var random = new System.Random(seed);
            for (var i = 0; i < count; i++)
            {
                var angle = (i + (float)random.NextDouble() * 0.8f) / count * Mathf.PI * 2f;
                var radius = Mathf.Lerp(minRadius, maxRadius, Mathf.Sqrt((float)random.NextDouble()));
                var scale = Mathf.Lerp(minScale, maxScale, (float)random.NextDouble());
                props.Place(prototype, parent, new Vector3(Mathf.Sin(angle) * radius, y, Mathf.Cos(angle) * radius), random.Next(360), scale);
            }
        }

        static Vector3 OnRing(float angleDegrees, float radius, float y = 0f)
        {
            var radians = angleDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians) * radius, y, Mathf.Cos(radians) * radius);
        }

        /// <summary>
        /// The nine note accents. Every fragrance world gets the same kit at the same places, so any
        /// recipe adds visible details of its own notes on top of the world's base scenery.
        /// </summary>
        static void BuildAccents(Context c, Transform world, Props props, EnvironmentPresetView view, WorldMaterials m)
        {
            var p = c.palette;
            var groups = new List<GameObject>();
            Transform Group(string tag)
            {
                var group = Node("Accent_" + tag, world);
                groups.Add(group);
                return group.transform;
            }

            var citrus = Group("Citrus");
            props.Place(props.PottedCitrus(m.citrusLeaf, m.citrusFruit), citrus, OnRing(-58f, 5.4f), 20f);
            props.Place(props.PottedCitrus(m.citrusLeaf, m.citrusFruit), citrus, OnRing(-47f, 6.3f), 140f, 0.85f);

            var marine = Group("Marine");
            Prim(PrimitiveType.Cylinder, "Basin", marine, OnRing(0f, 7.6f, 0.06f), new Vector3(3.6f, 0.06f, 3.6f), p.lightStone);
            Prim(PrimitiveType.Cylinder, "Water", marine, OnRing(0f, 7.6f, 0.125f), new Vector3(3.3f, 0.004f, 3.3f), m.water, shadows: false);
            props.Place(props.Rock(m.paleRock), marine, OnRing(9f, 6.9f), 30f, 0.5f);
            props.Place(props.Rock(m.paleRock), marine, OnRing(-11f, 8.6f), 200f, 0.65f);
            Lamp("Cool Fill", marine, OnRing(0f, 6f, 2.6f), LightType.Point, new Color(0.6f, 0.88f, 1f), 3f, 9f);

            var spice = Group("Spice");
            props.Place(props.FlowerBush(m.pinkBerry), spice, OnRing(36f, 5.2f), 0f, 0.8f);
            props.Place(props.FlowerBush(m.pinkBerry), spice, OnRing(44f, 6.1f), 90f, 0.65f);
            Particles("Sparkle", spice, new Vector3(0f, 1.6f, 1.5f), p.particleGlow, 30, 9f, 3f, 0.03f, 0.1f, new Color(1f, 0.62f, 0.5f, 0.85f), ParticleSystemShapeType.Sphere, Vector3.one * 5f, true);

            var jasmine = Group("Jasmine");
            foreach (var (angle, radius) in new[] { (-36f, 5.3f), (-28f, 6.2f), (-41f, 6.6f) })
                props.Place(props.FlowerBush(m.whiteFlower), jasmine, OnRing(angle, radius), angle * 3f, 0.9f);

            var lavender = Group("Lavender");
            foreach (var (angle, radius) in new[] { (55f, 5.3f), (58f, 6.2f), (61f, 7.1f) })
                props.Place(props.LavenderRow(m.lavender), lavender, OnRing(angle, radius), angle + 90f);

            var rose = Group("Rose");
            foreach (var (angle, radius) in new[] { (15f, 6.2f), (22f, 5.5f), (19f, 7.1f) })
                props.Place(props.FlowerBush(m.rose), rose, OnRing(angle, radius), angle * 5f, 0.95f);

            var cedar = Group("Cedar");
            props.Place(props.Cedar(m.cedarNeedles), cedar, OnRing(-76f, 6.4f), 10f, 0.42f);
            props.Place(props.Cedar(m.cedarNeedles), cedar, OnRing(-68f, 7.6f), 80f, 0.34f);
            props.Place(props.LogPile(), cedar, OnRing(-80f, 5.2f), 20f);

            var amber = Group("Amber");
            foreach (var (angle, radius) in new[] { (75f, 5.2f), (68f, 6.2f), (82f, 6.4f) })
                props.Place(props.Lantern(p.lacquer, m.amberGlow), amber, OnRing(angle, radius), angle);
            Lamp("Amber Glow", amber, OnRing(75f, 5.6f, 1.2f), LightType.Point, new Color(1f, 0.62f, 0.25f), 5f, 8f);

            var vanilla = Group("Vanilla");
            foreach (var (angle, radius) in new[] { (-15f, 6.3f), (-9f, 5.5f), (-20f, 7.2f) })
                props.Place(props.GlowStand(p.bronze, m.creamGlow), vanilla, OnRing(angle, radius));
            Lamp("Cream Glow", vanilla, OnRing(-15f, 6f, 1.5f), LightType.Point, new Color(1f, 0.93f, 0.78f), 3.5f, 8f);

            // Three low stones at the plaza edge take the colours of the perfume's own three notes.
            var stones = new List<Renderer>();
            foreach (var angle in new[] { 155f, 180f, 205f })
            {
                var stone = Shape("Note Stone", world, p.rock, p.orb, OnRing(angle, 4.55f, 0.12f), new Vector3(0.5f, 0.3f, 0.5f), false, false, Quaternion.Euler(0f, angle * 2f, 0f));
                stones.Add(stone.GetComponent<Renderer>());
            }

            var motes = Particles("Atmosphere", world, new Vector3(0f, 1.7f, 1f), p.particleGlow, 60, 10f, 6f, m.moteSize, 0.12f, new Color(1f, 1f, 1f, 0.7f),
                ParticleSystemShapeType.Box, new Vector3(14f, 3f, 14f), true, m.moteGravity);

            Set(view, "m_AccentGroups", groups.ToArray());
            Set(view, "m_TintedParticles", new[] { motes });
            Set(view, "m_TintedRenderers", stones.ToArray());
            foreach (var group in groups)
                group.SetActive(false);
        }

        /// <summary>Materials that keep their meaning in every world (a rose is always rose-coloured).</summary>
        class WorldMaterials
        {
            public readonly Material citrusLeaf = MaterialKit.Lit("M_CitrusLeaf", new Color(0.2f, 0.4f, 0.16f), 0f, 0.25f);
            public readonly Material citrusFruit = MaterialKit.Lit("M_CitrusFruit", new Color(0.97f, 0.62f, 0.1f), 0f, 0.35f);
            public readonly Material whiteFlower = MaterialKit.Lit("M_WhiteFlower", new Color(0.97f, 0.95f, 0.88f), 0f, 0.2f);
            public readonly Material rose = MaterialKit.Lit("M_RoseFlower", new Color(0.86f, 0.3f, 0.42f), 0f, 0.25f);
            public readonly Material pinkFlower = MaterialKit.Lit("M_PinkFlower", new Color(0.95f, 0.68f, 0.76f), 0f, 0.2f);
            public readonly Material violetFlower = MaterialKit.Lit("M_VioletFlower", new Color(0.62f, 0.5f, 0.82f), 0f, 0.2f);
            public readonly Material lavender = MaterialKit.Lit("M_LavenderBloom", new Color(0.56f, 0.44f, 0.8f), 0f, 0.15f);
            public readonly Material pinkBerry = MaterialKit.Lit("M_PinkPepperBerry", new Color(0.93f, 0.4f, 0.45f), 0f, 0.4f);
            public readonly Material cedarNeedles = MaterialKit.Lit("M_CedarNeedles", new Color(0.11f, 0.24f, 0.19f), 0f, 0.1f);
            public readonly Material cypress = MaterialKit.Lit("M_Cypress", new Color(0.08f, 0.13f, 0.1f), 0f, 0.1f);
            public readonly Material paleRock = MaterialKit.Lit("M_PaleRock", new Color(0.78f, 0.77f, 0.73f), 0f, 0.3f);
            public readonly Material mossRock = MaterialKit.Lit("M_MossRock", new Color(0.3f, 0.34f, 0.28f), 0f, 0.15f);
            public readonly Material water = MaterialKit.Lit("M_Water", new Color(0.16f, 0.42f, 0.46f), 0.1f, 0.93f);
            public readonly Material amberGlow = MaterialKit.Lit("M_AmberGlow", new Color(1f, 0.6f, 0.2f), 0f, 0.3f, null, 1f, new Color(2.2f, 1.1f, 0.3f));
            public readonly Material creamGlow = MaterialKit.Lit("M_CreamGlow", new Color(1f, 0.94f, 0.8f), 0f, 0.3f, null, 1f, new Color(1.5f, 1.35f, 1.05f));
            public readonly Material paleColumn = MaterialKit.Lit("M_PaleColumn", new Color(0.9f, 0.86f, 0.78f), 0f, 0.25f);
            public readonly Material hedge = MaterialKit.Lit("M_Hedge", new Color(0.16f, 0.3f, 0.17f), 0f, 0.1f);
            public float moteSize = 0.035f;
            public float moteGravity;
        }

        // ------------------------------------------------------------------ The spaces

        static void BuildNeutralStudio(Context c, Transform parent)
        {
            // Condition A: deliberately plain. No scenery, no particles, no accents, no ambience.
            var root = Node("Neutral Studio", parent);
            c.neutralRoot = root;
            var floor = MaterialKit.Lit("M_StudioFloor", new Color(0.66f, 0.66f, 0.66f), 0f, 0.2f);
            var wall = MaterialKit.Lit("M_StudioWall", new Color(0.74f, 0.74f, 0.74f), 0f, 0.1f);
            Ground(c, root.transform, floor);
            foreach (var angle in new[] { -72f, -36f, 0f, 36f, 72f, 108f, 144f, 180f, 216f, 252f })
                Prim(PrimitiveType.Cube, "Backdrop", root.transform, OnRing(angle, 13f, 1.8f), new Vector3(8.6f, 3.6f, 0.2f), wall, shadows: false, rotation: Quaternion.Euler(0f, angle, 0f));
            root.SetActive(false);
        }

        static void BuildCitrusGrove(Context c, Transform parent, Props props)
        {
            var p = c.palette;
            var world = WorldRoot(c, parent, "citrus_grove", out var view);
            var m = new WorldMaterials();
            var ground = MaterialKit.Lit("M_GroveGround", new Color(0.78f, 0.68f, 0.5f), 0f, 0.1f, p.grain, 40f);
            var hill = MaterialKit.Lit("M_GroveHill", new Color(0.62f, 0.6f, 0.38f), 0f, 0.05f);
            Ground(c, world, ground);

            Scatter(props, world, props.CitrusTree(m.citrusLeaf, m.citrusFruit), 18, 9.5f, 30f, 11, 0.85f, 1.25f);
            Scatter(props, world, props.Rock(m.paleRock), 9, 9f, 24f, 12, 0.4f, 0.9f);
            Scatter(props, world, props.Hill(hill), 7, 62f, 80f, 13, 0.8f, 1.3f, -3f);

            // A pale stone pergola behind the display and low walls: a Mediterranean terrace.
            var pergola = Node("Pergola", world);
            foreach (var x in new[] { -2.2f, 2.2f })
            {
                foreach (var z in new[] { 11f, 14.5f })
                    props.Place(props.Column(m.paleColumn), pergola.transform, new Vector3(x, 0f, z));
                Prim(PrimitiveType.Cube, "Beam", pergola.transform, new Vector3(x, 3.3f, 12.75f), new Vector3(0.22f, 0.2f, 4.6f), p.wood);
            }

            for (var i = 0; i < 7; i++)
                Prim(PrimitiveType.Cube, "Slat", pergola.transform, new Vector3(0f, 3.48f, 11f + i * 0.58f), new Vector3(5.2f, 0.1f, 0.12f), p.wood);
            foreach (var angle in new[] { -115f, 115f })
                Prim(PrimitiveType.Cube, "Low Wall", world, OnRing(angle, 8.4f, 0.35f), new Vector3(5.5f, 0.7f, 0.5f), m.paleColumn, rotation: Quaternion.Euler(0f, angle, 0f));
            foreach (var angle in new[] { -128f, 128f })
                props.Place(props.PottedCitrus(m.citrusLeaf, m.citrusFruit), world, OnRing(angle, 4.7f), angle);

            m.moteSize = 0.03f;
            BuildAccents(c, world, props, view, m);
            world.gameObject.SetActive(false);
        }

        static void BuildBotanicalGarden(Context c, Transform parent, Props props)
        {
            var p = c.palette;
            var world = WorldRoot(c, parent, "botanical_garden", out var view);
            var m = new WorldMaterials();
            var ground = MaterialKit.Lit("M_GardenGround", new Color(0.42f, 0.55f, 0.38f), 0f, 0.08f, p.grain, 40f);
            var hill = MaterialKit.Lit("M_GardenHill", new Color(0.46f, 0.58f, 0.46f), 0f, 0.05f);
            var blossomPink = MaterialKit.Lit("M_BlossomPink", new Color(0.97f, 0.78f, 0.84f), 0f, 0.15f);
            var blossomIvory = MaterialKit.Lit("M_BlossomIvory", new Color(0.96f, 0.93f, 0.86f), 0f, 0.15f);
            Ground(c, world, ground);

            Scatter(props, world, props.BlossomTree(blossomPink), 9, 10f, 26f, 21, 0.9f, 1.3f);
            Scatter(props, world, props.BlossomTree(blossomIvory), 6, 12f, 28f, 22, 0.9f, 1.2f);
            Scatter(props, world, props.FlowerBush(m.pinkFlower), 14, 9f, 20f, 23, 0.8f, 1.2f);
            Scatter(props, world, props.FlowerBush(m.violetFlower), 12, 9f, 22f, 24, 0.8f, 1.2f);
            Scatter(props, world, props.FlowerBush(m.whiteFlower), 10, 9.5f, 21f, 25, 0.7f, 1.1f);
            Scatter(props, world, props.Hill(hill), 7, 62f, 80f, 26, 0.7f, 1.1f, -4f);

            foreach (var angle in new[] { -100f, -140f, 100f, 140f, 180f })
                Prim(PrimitiveType.Cube, "Hedge", world, OnRing(angle, 8.6f, 0.45f), new Vector3(4.6f, 0.9f, 0.7f), m.hedge, rotation: Quaternion.Euler(0f, angle, 0f));

            // Two white garden arches frame the view behind the display.
            foreach (var x in new[] { -3.4f, 3.4f })
            {
                var arch = Node("Arch", world, new Vector3(x, 0f, 10.5f));
                props.Place(props.Column(m.paleColumn), arch.transform, new Vector3(-0.9f, 0f, 0f), 0f, 0.8f);
                props.Place(props.Column(m.paleColumn), arch.transform, new Vector3(0.9f, 0f, 0f), 0f, 0.8f);
                Prim(PrimitiveType.Cube, "Lintel", arch.transform, new Vector3(0f, 2.66f, 0f), new Vector3(2.4f, 0.18f, 0.4f), m.paleColumn);
                Shape("Climber", arch.transform, p.blobB, blossomPink, new Vector3(0f, 2.9f, 0f), new Vector3(2.2f, 0.6f, 0.8f));
            }

            Particles("Petals", world, new Vector3(0f, 4.5f, 2f), p.particleSoft, 60, 9f, 7f, 0.06f, 0.25f, new Color(0.98f, 0.8f, 0.86f, 0.9f),
                ParticleSystemShapeType.Box, new Vector3(16f, 0.5f, 16f), true, 0.03f);

            m.moteSize = 0.03f;
            BuildAccents(c, world, props, view, m);
            world.gameObject.SetActive(false);
        }

        static void BuildCedarForest(Context c, Transform parent, Props props)
        {
            var p = c.palette;
            var world = WorldRoot(c, parent, "cedar_forest", out var view);
            var m = new WorldMaterials();
            var ground = MaterialKit.Lit("M_ForestGround", new Color(0.2f, 0.26f, 0.17f), 0f, 0.05f, p.grain, 40f);
            var fern = MaterialKit.Lit("M_Fern", new Color(0.2f, 0.36f, 0.2f), 0f, 0.1f);
            var shaft = MaterialKit.Unlit("M_LightShaft", new Color(1f, 0.9f, 0.7f, 0.11f), p.beam, true, true);
            var mist = MaterialKit.Particle("M_Mist", p.softDot, false);
            Ground(c, world, ground);

            Scatter(props, world, props.Cedar(m.cedarNeedles), 20, 9.5f, 22f, 31, 0.8f, 1.25f);
            Scatter(props, world, props.Cedar(m.cedarNeedles), 22, 22f, 42f, 32, 1f, 1.6f);
            Scatter(props, world, props.Rock(m.mossRock), 16, 9f, 24f, 33, 0.5f, 1.4f);
            foreach (var (angle, radius, scale) in new[] { (140f, 5.2f, 0.7f), (-150f, 5.6f, 0.9f), (100f, 8.4f, 1.1f), (-105f, 8.2f, 1f), (175f, 6.4f, 0.6f) })
                Shape("Fern", world, p.blobB, fern, OnRing(angle, radius, 0.2f), new Vector3(1.2f, 0.55f, 1.2f) * scale);

            // Shafts of warm light between the trunks: a few large, faint quads instead of a costly effect.
            foreach (var (position, yaw) in new[] { (new Vector3(-6f, 0f, 9f), 20f), (new Vector3(5f, 0f, 12f), -15f), (new Vector3(-2f, 0f, 16f), 5f), (new Vector3(9f, 0f, 6f), -40f), (new Vector3(-10f, 0f, 3f), 55f) })
                Prim(PrimitiveType.Quad, "Light Shaft", world, position + new Vector3(0f, 5.5f, 0f), new Vector3(3.2f, 11f, 1f), shaft, isStatic: false, shadows: false,
                    rotation: Quaternion.Euler(0f, yaw, 22f) * Quaternion.Euler(0f, 0f, 180f));

            Particles("Mist", world, new Vector3(0f, 0.9f, 4f), mist, 18, 2.2f, 9f, 5f, 0.15f, new Color(0.8f, 0.87f, 0.84f, 0.07f),
                ParticleSystemShapeType.Box, new Vector3(26f, 0.6f, 26f), true);

            m.moteSize = 0.028f;
            BuildAccents(c, world, props, view, m);
            world.gameObject.SetActive(false);
        }

        static void BuildAmberTwilight(Context c, Transform parent, Props props)
        {
            var p = c.palette;
            var world = WorldRoot(c, parent, "amber_twilight", out var view);
            var m = new WorldMaterials();
            var ground = MaterialKit.Lit("M_TwilightGround", new Color(0.5f, 0.36f, 0.24f), 0f, 0.12f, p.grain, 40f);
            var ruin = MaterialKit.Lit("M_TwilightStone", new Color(0.42f, 0.29f, 0.2f), 0f, 0.2f);
            var mesa = MaterialKit.Lit("M_TwilightMesa", new Color(0.24f, 0.15f, 0.12f), 0f, 0.05f);
            Ground(c, world, ground);

            // A broken colonnade against the low sun: silhouettes and long shadows.
            var colonnade = Node("Colonnade", world);
            var angles = new[] { -62f, -44f, -26f, -8f, 10f, 28f, 46f, 64f };
            for (var i = 0; i < angles.Length; i++)
            {
                var height = i == 2 || i == 6 ? 0.55f : 1.15f;
                props.Place(props.Column(ruin), colonnade.transform, OnRing(angles[i], 11.5f), 0f, 1f).transform.localScale = new Vector3(1.5f, height, 1.5f);
                if (i < angles.Length - 1 && i != 1 && i != 2 && i != 5 && i != 6)
                    Prim(PrimitiveType.Cube, "Lintel", colonnade.transform, OnRing((angles[i] + angles[i + 1]) * 0.5f, 11.5f, 3.85f), new Vector3(3.9f, 0.4f, 0.7f), ruin,
                        rotation: Quaternion.Euler(0f, (angles[i] + angles[i + 1]) * 0.5f, 0f));
            }

            Scatter(props, world, props.Cypress(m.cypress), 14, 15f, 34f, 41, 0.8f, 1.3f);
            Scatter(props, world, props.Rock(ruin), 10, 9f, 22f, 42, 0.5f, 1.2f);
            Scatter(props, world, props.Hill(mesa), 8, 60f, 80f, 43, 0.9f, 1.5f, -2f);
            foreach (var angle in new[] { 120f, 150f, 210f, 240f })
                props.Place(props.Lantern(p.lacquer, m.amberGlow), world, OnRing(angle, 4.6f), angle);

            m.moteSize = 0.04f;
            BuildAccents(c, world, props, view, m);
            world.gameObject.SetActive(false);
        }

        static void BuildCoastalHaze(Context c, Transform parent, Props props)
        {
            var p = c.palette;
            var world = WorldRoot(c, parent, "coastal_haze", out var view);
            var m = new WorldMaterials();
            var sand = MaterialKit.Lit("M_CoastSand", new Color(0.84f, 0.82f, 0.75f), 0f, 0.15f, p.grain, 12f);
            var sea = MaterialKit.Lit("M_Sea", new Color(0.2f, 0.47f, 0.52f), 0.1f, 0.9f);
            var grass = MaterialKit.Lit("M_DuneGrass", new Color(0.56f, 0.64f, 0.46f), 0f, 0.1f);

            // A pale stone terrace surrounded by calm water.
            Shape("Terrace", world, p.disc, sand, new Vector3(0f, -0.4f, 0f), new Vector3(16f, 0.4f, 16f), shadows: false);
            Ground(c, world, sea, 160f, -0.3f);
            Prim(PrimitiveType.Cube, "Jetty", world, new Vector3(0f, -0.08f, 22f), new Vector3(2.4f, 0.16f, 14f), m.paleColumn);
            foreach (var x in new[] { -1.1f, 1.1f })
            {
                foreach (var z in new[] { 17f, 21f, 25f, 29f })
                    Prim(PrimitiveType.Cylinder, "Jetty Post", world, new Vector3(x, 0.2f, z), new Vector3(0.16f, 0.5f, 0.16f), p.bark);
            }

            Scatter(props, world, props.Rock(m.paleRock), 14, 9.5f, 15f, 51, 0.5f, 1.3f);
            Scatter(props, world, props.Rock(m.paleRock), 7, 26f, 55f, 52, 3f, 7f, -0.6f);
            foreach (var (angle, radius, scale) in new[] { (95f, 9.6f, 1f), (120f, 11f, 1.3f), (-100f, 10f, 1.1f), (-130f, 12f, 0.9f), (160f, 10.5f, 1.2f), (-165f, 9.4f, 0.8f) })
                Shape("Dune Grass", world, p.blobB, grass, OnRing(angle, radius, 0.2f), new Vector3(1.4f, 0.6f, 1.1f) * scale);

            Particles("Sea Mist", world, new Vector3(0f, 0.8f, 18f), MaterialKit.Particle("M_SeaMist", p.softDot, false), 16, 2f, 9f, 6f, 0.2f, new Color(0.9f, 0.96f, 0.98f, 0.06f),
                ParticleSystemShapeType.Box, new Vector3(40f, 0.5f, 18f), true);

            m.moteSize = 0.025f;
            BuildAccents(c, world, props, view, m);
            world.gameObject.SetActive(false);
        }
    }
}
