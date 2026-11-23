using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Essence.EditorTools
{
    public static partial class EssenceSceneBuilder
    {
        /// <summary>Shared materials, textures and meshes: one restrained palette for the whole experience.</summary>
        class Palette
        {
            public readonly Texture2D softDot = TextureKit.SoftDot("T_SoftDot");
            public readonly Texture2D beam = TextureKit.Beam("T_Beam");
            public readonly Texture2D grain = TextureKit.Grain("T_Grain", 6f, 0.16f);
            public readonly Cubemap reflection = ReflectionCube();

            public readonly Material floorStone, plaster, ceiling, darkStone, lightStone, darkGlass, bronze, wood, warmGlow, sectionAccent, ring;
            public readonly Material vialGlass, vialContent, capMetal, liquid, glass, accentMetal, lacquer, label, fade, portal, orb;
            public readonly Material particleSoft, particleGlow, leaf, bark, terracotta, plazaStone;
            public readonly Material[] decorGlass;

            public readonly Mesh pedestal, vialBody, vialFill, pot, cone, trunk, column, blobA, blobB, rock, disc;

            public Palette()
            {
                floorStone = MaterialKit.Lit("M_FloorStone", new Color(0.63f, 0.61f, 0.58f), 0f, 0.5f, TextureKit.StoneTiles("T_StoneTiles", 8));
                plaster = MaterialKit.Lit("M_Plaster", new Color(0.86f, 0.83f, 0.78f), 0f, 0.08f);
                ceiling = MaterialKit.Lit("M_Ceiling", new Color(0.78f, 0.75f, 0.7f), 0f, 0.05f);
                darkStone = MaterialKit.Lit("M_DarkStone", new Color(0.16f, 0.15f, 0.14f), 0f, 0.45f, grain, 2f);
                lightStone = MaterialKit.Lit("M_LightStone", new Color(0.8f, 0.77f, 0.72f), 0f, 0.4f, grain, 2f);
                darkGlass = MaterialKit.Lit("M_DarkGlass", new Color(0.035f, 0.035f, 0.04f), 0.2f, 0.78f);
                bronze = MaterialKit.Lit("M_Bronze", new Color(0.72f, 0.56f, 0.36f), 0.9f, 0.6f);
                wood = MaterialKit.Lit("M_Walnut", new Color(0.36f, 0.24f, 0.15f), 0f, 0.3f, grain, 1.5f);
                warmGlow = MaterialKit.Lit("M_WarmGlow", new Color(1f, 0.85f, 0.6f), 0f, 0.2f, null, 1f, new Color(1.7f, 1.3f, 0.85f));
                sectionAccent = MaterialKit.Lit("M_SectionAccent", new Color(0.55f, 0.48f, 0.38f), 0.6f, 0.5f, null, 1f, new Color(0.28f, 0.24f, 0.19f));
                ring = MaterialKit.Lit("M_SelectionRing", new Color(0.16f, 0.15f, 0.14f), 0.5f, 0.6f, null, 1f, Color.black);

                vialGlass = MaterialKit.Lit("M_VialGlass", new Color(0.92f, 0.96f, 1f, 0.2f), 0f, 0.95f);
                vialContent = MaterialKit.Lit("M_VialContent", Color.white, 0f, 0.5f, null, 1f, Color.black);
                capMetal = MaterialKit.Lit("M_CapMetal", new Color(0.75f, 0.7f, 0.62f), 1f, 0.7f);
                liquid = MaterialKit.Lit("M_BottleLiquid", Color.white, 0f, 0.6f, null, 1f, Color.black);
                glass = MaterialKit.Lit("M_BottleGlass", new Color(0.95f, 0.97f, 1f, 0.18f), 0f, 0.96f);
                accentMetal = MaterialKit.Lit("M_BottleAccent", new Color(0.7f, 0.62f, 0.48f), 0.9f, 0.65f, null, 1f, Color.black);
                lacquer = MaterialKit.Lit("M_Lacquer", new Color(0.05f, 0.05f, 0.055f), 0.1f, 0.85f);
                label = MaterialKit.Lit("M_BottleLabel", new Color(0.93f, 0.9f, 0.84f), 0f, 0.2f);
                fade = MaterialKit.Unlit("M_ScreenFade", new Color(0.03f, 0.03f, 0.03f, 0f), null, false, true);
                portal = MaterialKit.Unlit("M_PortalGlow", new Color(1f, 1f, 1f, 0.25f), beam);
                orb = MaterialKit.Lit("M_InfoOrb", Color.white, 0f, 0.7f, null, 1f, Color.black);

                particleSoft = MaterialKit.Particle("M_ParticleSoft", softDot, false);
                particleGlow = MaterialKit.Particle("M_ParticleGlow", softDot, true);
                leaf = MaterialKit.Lit("M_Leaf", new Color(0.24f, 0.42f, 0.18f), 0f, 0.15f);
                bark = MaterialKit.Lit("M_Bark", new Color(0.3f, 0.2f, 0.13f), 0f, 0.1f, grain, 2f);
                terracotta = MaterialKit.Lit("M_Terracotta", new Color(0.7f, 0.42f, 0.28f), 0f, 0.2f);
                plazaStone = MaterialKit.Lit("M_PlazaStone", new Color(0.8f, 0.78f, 0.74f), 0f, 0.35f, grain, 4f);
                decorGlass = new[]
                {
                    MaterialKit.Lit("M_DecorGlassAmber", new Color(0.75f, 0.45f, 0.15f), 0f, 0.9f),
                    MaterialKit.Lit("M_DecorGlassRose", new Color(0.8f, 0.5f, 0.55f), 0f, 0.9f),
                    MaterialKit.Lit("M_DecorGlassTeal", new Color(0.3f, 0.55f, 0.55f), 0f, 0.9f),
                };

                pedestal = MeshKit.Lathe("Pedestal", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.24f, 0f), new Vector2(0.24f, 0f), new Vector2(0.24f, 0.04f), new Vector2(0.24f, 0.04f),
                    new Vector2(0.17f, 0.08f), new Vector2(0.15f, 0.8f), new Vector2(0.2f, 0.86f), new Vector2(0.2f, 0.86f), new Vector2(0.2f, 0.9f),
                    new Vector2(0.2f, 0.9f), new Vector2(0f, 0.9f),
                }, 32);
                vialBody = MeshKit.Lathe("VialBody", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.02f, 0f), new Vector2(0.022f, 0.004f), new Vector2(0.022f, 0.07f), new Vector2(0.012f, 0.082f),
                    new Vector2(0.012f, 0.092f), new Vector2(0.012f, 0.092f), new Vector2(0f, 0.092f),
                }, 20);
                vialFill = MeshKit.Lathe("VialFill", new[]
                {
                    new Vector2(0f, 0.004f), new Vector2(0.0185f, 0.004f), new Vector2(0.0185f, 0.004f), new Vector2(0.0185f, 0.06f),
                    new Vector2(0.0185f, 0.06f), new Vector2(0f, 0.06f),
                }, 20);
                pot = MeshKit.Lathe("Planter", new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.16f, 0f), new Vector2(0.16f, 0f), new Vector2(0.24f, 0.36f), new Vector2(0.24f, 0.36f),
                    new Vector2(0.2f, 0.36f), new Vector2(0.2f, 0.36f), new Vector2(0.15f, 0.3f), new Vector2(0f, 0.3f),
                }, 20);
                cone = MeshKit.Lathe("Cone", new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f) }, 10);
                trunk = MeshKit.Lathe("Trunk", new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.55f, 1f), new Vector2(0.55f, 1f), new Vector2(0f, 1f) }, 8);
                column = MeshKit.Lathe("Column", new[]
                {
                    new Vector2(0f, 0f), new Vector2(1.25f, 0f), new Vector2(1.25f, 0f), new Vector2(1.25f, 0.03f), new Vector2(1.25f, 0.03f), new Vector2(1f, 0.05f),
                    new Vector2(0.9f, 0.96f), new Vector2(1.2f, 0.98f), new Vector2(1.2f, 0.98f), new Vector2(1.2f, 1f), new Vector2(1.2f, 1f), new Vector2(0f, 1f),
                }, 14);
                disc = MeshKit.Lathe("Disc", new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f) }, 72, true);
                blobA = MeshKit.Blob("Blob_A", 7, 10, 0.35f, 1);
                blobB = MeshKit.Blob("Blob_B", 6, 9, 0.5f, 2);
                rock = MeshKit.Blob("Rock", 5, 7, 0.6f, 3);
            }

            // One fixed, neutral reflection for every space, so glossy surfaces never show a stale sky.
            static Cubemap ReflectionCube()
            {
                var cube = new Cubemap(32, TextureFormat.RGBA32, true);
                var top = new Color(0.2f, 0.19f, 0.18f);
                var horizon = new Color(0.3f, 0.28f, 0.26f);
                var bottom = new Color(0.1f, 0.095f, 0.09f);
                foreach (CubemapFace face in System.Enum.GetValues(typeof(CubemapFace)))
                {
                    if (face == CubemapFace.Unknown)
                        continue;

                    var pixels = new Color[32 * 32];
                    for (var y = 0; y < 32; y++)
                    {
                        for (var x = 0; x < 32; x++)
                        {
                            Color color;
                            if (face == CubemapFace.PositiveY) color = top;
                            else if (face == CubemapFace.NegativeY) color = bottom;
                            else color = y < 16 ? Color.Lerp(top, horizon, y / 16f) : Color.Lerp(horizon, bottom, (y - 16) / 16f);
                            pixels[y * 32 + x] = color;
                        }
                    }

                    cube.SetPixels(pixels, face);
                }

                cube.Apply(true);
                return EssencePaths.SaveAsset(cube, $"{EssencePaths.Textures}/Reflection.cubemap");
            }
        }

        static readonly (NoteLayer layer, float angle, string title, string subtitle)[] k_Sections =
        {
            (NoteLayer.Top, -80f, "TOP NOTES", "The opening impression"),
            (NoteLayer.Heart, -27f, "HEART NOTES", "The main character"),
            (NoteLayer.Base, 27f, "BASE NOTES", "The lasting foundation"),
        };

        const float k_StationRadius = 1.25f;
        const float k_ConsoleTop = 0.77f;

        static void BuildAtelier(Context c)
        {
            var p = c.palette;
            BuildRoom(c);

            var stations = Node("Creation Stations", c.atelier);
            Shape("Station Inlay Ring", stations.transform, p.disc, p.bronze, Vector3.zero, new Vector3(2.46f, 0.006f, 2.46f), shadows: false);
            Shape("Station Inlay", stations.transform, p.disc, p.darkStone, Vector3.zero, new Vector3(2.4f, 0.012f, 2.4f), shadows: false);

            for (var i = 0; i < k_Sections.Length; i++)
                BuildSection(c, stations.transform, i);
            BuildCreationStation(c, stations.transform);

            // Guide line above the stations: the second read-out of the tutorial.
            var guide = Panel(c, "Station Guide", stations.transform, new Vector3(0f, 2.02f, 1.75f), Quaternion.Euler(-10f, 0f, 0f), new Vector2(1.5f, 0.2f), false);
            c.stationHint = Label(guide, "Hint", string.Empty, 34f, k_Ivory, Vector2.zero, Vector2.one);

            c.teleportMarker = Shape("Tutorial Teleport Marker", c.atelier, p.disc, p.warmGlow, new Vector3(0f, 0.012f, 0f), new Vector3(0.38f, 0.006f, 0.38f), false, false);
            c.teleportMarker.SetActive(false);

            BuildWelcome(c);
            BuildPortal(c);

            c.atelierStartAnchor = Node("Anchor Start", c.atelier, k_AtelierStart).transform;
            c.atelierReturn = Node("Anchor Return", c.atelier, new Vector3(0f, 0f, 3.4f), Quaternion.Euler(0f, 180f, 0f)).transform;

            // Where hands can move to: start, the middle of the stations (the tutorial's target) and the doorway.
            TeleportSpotAt(c, "Teleport Spot Start", k_AtelierStart);
            TeleportSpotAt(c, "Teleport Spot Stations", Vector3.zero);
            TeleportSpotAt(c, "Teleport Spot Doorway", new Vector3(0f, 0f, 3.4f));

            Lamp("Spot Stations Left", c.atelier, new Vector3(-1.1f, 3.35f, 0.7f), LightType.Spot, new Color(1f, 0.9f, 0.76f), 9f, 6f, 78f);
            Lamp("Spot Stations Right", c.atelier, new Vector3(1.1f, 3.35f, 0.7f), LightType.Spot, new Color(1f, 0.9f, 0.76f), 9f, 6f, 78f);
            Lamp("Spot Welcome", c.atelier, new Vector3(0.3f, 3.35f, -3.4f), LightType.Spot, new Color(1f, 0.92f, 0.8f), 7f, 6f, 85f);
        }

        static void BuildRoom(Context c)
        {
            var p = c.palette;
            var room = Node("Room", c.atelier);
            const float half = 6f, height = 3.6f;

            Prim(PrimitiveType.Cube, "Wall Back", room.transform, new Vector3(0f, height / 2f, half + 0.1f), new Vector3(12.4f, height, 0.2f), p.plaster, shadows: false);
            Prim(PrimitiveType.Cube, "Wall Front", room.transform, new Vector3(0f, height / 2f, -half - 0.1f), new Vector3(12.4f, height, 0.2f), p.plaster, shadows: false);
            Prim(PrimitiveType.Cube, "Wall Left", room.transform, new Vector3(-half - 0.1f, height / 2f, 0f), new Vector3(0.2f, height, 12.4f), p.plaster, shadows: false);
            Prim(PrimitiveType.Cube, "Wall Right", room.transform, new Vector3(half + 0.1f, height / 2f, 0f), new Vector3(0.2f, height, 12.4f), p.plaster, shadows: false);
            Prim(PrimitiveType.Cube, "Ceiling", room.transform, new Vector3(0f, height + 0.1f, 0f), new Vector3(12.4f, 0.2f, 12.4f), p.ceiling, shadows: false);

            // Dark glass panels and a bronze line give the walls rhythm without decoration.
            foreach (var z in new[] { -4.2f, -1.4f, 1.4f, 4.2f })
            {
                Prim(PrimitiveType.Cube, "Glass Panel L", room.transform, new Vector3(-half + 0.02f, 1.55f, z), new Vector3(0.04f, 2.7f, 1.5f), p.darkGlass, shadows: false);
                Prim(PrimitiveType.Cube, "Glass Panel R", room.transform, new Vector3(half - 0.02f, 1.55f, z), new Vector3(0.04f, 2.7f, 1.5f), p.darkGlass, shadows: false);
            }

            Prim(PrimitiveType.Cube, "Inlay Back", room.transform, new Vector3(0f, 2.95f, half - 0.005f), new Vector3(12f, 0.02f, 0.01f), p.bronze, shadows: false);
            Prim(PrimitiveType.Cube, "Inlay Front", room.transform, new Vector3(0f, 2.95f, -half + 0.005f), new Vector3(12f, 0.02f, 0.01f), p.bronze, shadows: false);
            Prim(PrimitiveType.Cube, "Light Strip L", room.transform, new Vector3(-2.4f, height - 0.01f, 0f), new Vector3(0.1f, 0.02f, 9f), p.warmGlow, shadows: false);
            Prim(PrimitiveType.Cube, "Light Strip R", room.transform, new Vector3(2.4f, height - 0.01f, 0f), new Vector3(0.1f, 0.02f, 9f), p.warmGlow, shadows: false);
            Prim(PrimitiveType.Cube, "Skirting Back", room.transform, new Vector3(0f, 0.06f, half - 0.01f), new Vector3(12f, 0.12f, 0.02f), p.darkStone, shadows: false);
            Prim(PrimitiveType.Cube, "Skirting Front", room.transform, new Vector3(0f, 0.06f, -half + 0.01f), new Vector3(12f, 0.12f, 0.02f), p.darkStone, shadows: false);

            // Display consoles with finished bottles along the side walls, as in a boutique.
            for (var side = -1; side <= 1; side += 2)
            {
                var console = Node(side < 0 ? "Display Console L" : "Display Console R", room.transform, new Vector3(side * 5.55f, 0f, 0f));
                Prim(PrimitiveType.Cube, "Body", console.transform, new Vector3(0f, 0.36f, 0f), new Vector3(0.5f, 0.72f, 3.2f), p.wood);
                Prim(PrimitiveType.Cube, "Top", console.transform, new Vector3(0f, 0.74f, 0f), new Vector3(0.56f, 0.04f, 3.3f), p.lightStone);
                Prim(PrimitiveType.Cube, "Glow", console.transform, new Vector3(-side * 0.255f, 0.7f, 0f), new Vector3(0.01f, 0.012f, 3.2f), p.warmGlow, shadows: false);
                for (var i = 0; i < 5; i++)
                {
                    var bottle = Node("Decor Bottle", console.transform, new Vector3(0f, 0.76f, -1.2f + i * 0.6f), Quaternion.Euler(0f, side * 90f + (i % 2 == 0 ? 8f : -12f), 0f));
                    var tall = i % 2 == 0;
                    Prim(PrimitiveType.Cube, "Body", bottle.transform, new Vector3(0f, tall ? 0.07f : 0.05f, 0f), new Vector3(0.07f, tall ? 0.14f : 0.1f, 0.04f), p.decorGlass[i % 3]);
                    Prim(PrimitiveType.Cylinder, "Cap", bottle.transform, new Vector3(0f, tall ? 0.165f : 0.125f, 0f), new Vector3(0.03f, 0.025f, 0.03f), p.lacquer);
                    MeshKit.Combine(bottle, $"DecorBottle_{(side < 0 ? "L" : "R")}{i}");
                    MarkStatic(bottle);
                }
            }

            foreach (var corner in new[] { new Vector3(-5.2f, 0f, 5.2f), new Vector3(5.2f, 0f, 5.2f), new Vector3(-5.2f, 0f, -5.2f), new Vector3(5.2f, 0f, -5.2f) })
            {
                var planter = Node("Planter", room.transform, corner);
                Shape("Pot", planter.transform, p.pot, p.darkStone, Vector3.zero, Vector3.one * 1.6f);
                Shape("Plant A", planter.transform, p.blobA, p.leaf, new Vector3(0f, 1.0f, 0f), new Vector3(0.9f, 1.3f, 0.9f));
                Shape("Plant B", planter.transform, p.blobB, p.leaf, new Vector3(0.15f, 1.55f, 0.1f), new Vector3(0.6f, 0.8f, 0.6f));
                MeshKit.Combine(planter, $"Planter_{corner.x:0}_{corner.z:0}");
                MarkStatic(planter);
            }
        }

        static Transform StationRoot(string name, Transform parent, float angle)
        {
            var direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            return Node(name, parent, direction * k_StationRadius, Quaternion.LookRotation(direction)).transform;
        }

        static void BuildSection(Context c, Transform parent, int index)
        {
            var p = c.palette;
            var (layer, angle, title, subtitle) = k_Sections[index];
            var station = StationRoot($"Section {layer}", parent, angle);

            Prim(PrimitiveType.Cube, "Console Base", station, new Vector3(0f, 0.36f, 0.02f), new Vector3(0.74f, 0.72f, 0.34f), p.darkStone);
            Prim(PrimitiveType.Cube, "Console Top", station, new Vector3(0f, 0.745f, 0f), new Vector3(0.86f, 0.05f, 0.44f), p.lightStone);
            var accent = Prim(PrimitiveType.Cube, "Accent Line", station, new Vector3(0f, 0.712f, -0.225f), new Vector3(0.86f, 0.014f, 0.012f), p.sectionAccent, isStatic: false, shadows: false);
            c.sectionAccents[index] = accent.GetComponent<Renderer>();

            Prim(PrimitiveType.Cube, "Back Plate", station, new Vector3(0f, 1.22f, 0.3f), new Vector3(0.86f, 0.5f, 0.02f), p.darkGlass, rotation: Quaternion.Euler(8f, 0f, 0f));
            var plate = Panel(c, "Section Sign", station, new Vector3(0f, 1.22f, 0.286f), Quaternion.Euler(8f, 0f, 0f), new Vector2(0.82f, 0.46f), false);
            Label(plate, "Title", title, 64f, k_Bronze, new Vector2(0.04f, 0.6f), new Vector2(0.96f, 0.95f), TextAlignmentOptions.Center, FontStyles.Bold, 14f);
            Label(plate, "Subtitle", subtitle, 34f, k_Muted, new Vector2(0.04f, 0.38f), new Vector2(0.96f, 0.6f));
            c.sectionStatus[index] = Label(plate, "Status", "Choose one", 40f, k_Ivory, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.36f));

            var notes = c.catalog.NotesFor(layer);
            for (var i = 0; i < notes.Count; i++)
                BuildVial(c, station, notes[i], new Vector3((i - (notes.Count - 1) * 0.5f) * 0.26f, k_ConsoleTop, 0.03f));
        }

        static void BuildVial(Context c, Transform station, PerfumeNoteDefinition note, Vector3 localPosition)
        {
            var p = c.palette;
            var slot = Node($"Slot {note.displayName}", station, localPosition);
            var ring = Prim(PrimitiveType.Cylinder, "Selection Ring", slot.transform, new Vector3(0f, 0.004f, 0f), new Vector3(0.1f, 0.004f, 0.1f), p.ring, isStatic: false, shadows: false);
            Text3D("Name", slot.transform, new Vector3(0f, 0.004f, -0.125f), Quaternion.Euler(65f, 0f, 0f), new Vector2(0.24f, 0.04f), note.displayName, 0.3f, new Color(0.15f, 0.13f, 0.11f), FontStyles.Bold, 4f);

            var puff = Particles("Select Puff", slot.transform, new Vector3(0f, 0.1f, 0f), p.particleGlow, 16, 0f, 1.1f, 0.014f, 0.12f,
                new Color(note.primaryColor.r, note.primaryColor.g, note.primaryColor.b, 0.9f), ParticleSystemShapeType.Sphere, Vector3.one * 0.06f, false);
            var emission = puff.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });

            var vial = Node($"Vial {note.displayName}", station, localPosition + new Vector3(0f, 0.01f, 0f));
            Shape("Glass", vial.transform, p.vialBody, p.vialGlass, Vector3.zero, null, false, false);
            var content = Shape("Content", vial.transform, p.vialFill, p.vialContent, Vector3.zero, null, false, false);
            Prim(PrimitiveType.Cylinder, "Cap", vial.transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.03f, 0.008f, 0.03f), p.capMetal, isStatic: false);

            var capsule = vial.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.055f, 0f);
            capsule.radius = 0.032f;
            capsule.height = 0.13f;

            var body = vial.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            var grab = vial.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.useDynamicAttach = true;
            grab.interactionLayers = 1;

            var sample = vial.AddComponent<IngredientSample>();
            Set(sample, "m_Note", note);
            Set(sample, "m_Composer", c.composer);
            Set(sample, "m_Audio", c.audio);
            Set(sample, "m_ContentRenderer", content.GetComponent<Renderer>());
            Set(sample, "m_RingRenderer", ring.GetComponent<Renderer>());
            Set(sample, "m_SelectParticles", puff);
            c.samples.Add(sample);

            // Show the note's colour in the editor too; at runtime the sample drives it.
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", note.primaryColor);
            content.GetComponent<Renderer>().SetPropertyBlock(block);
        }

        static void BuildCreationStation(Context c, Transform parent)
        {
            var p = c.palette;
            var station = StationRoot("Your Fragrance", parent, 80f);
            Shape("Pedestal", station, p.pedestal, p.lightStone, Vector3.zero);
            Shape("Pedestal Ring", station, p.disc, p.bronze, new Vector3(0f, 0.9f, 0f), new Vector3(0.15f, 0.006f, 0.15f), shadows: false);
            c.atelierSocket = BottleSocket("Bottle Socket", station, new Vector3(0f, 0.975f, 0f));

            var light = Lamp("Creation Light", station, new Vector3(0f, 2.3f, -0.2f), LightType.Spot, new Color(1f, 0.86f, 0.62f), 14f, 3.5f, 42f, new Vector3(0f, 0.95f, 0f));
            var sparkle = Particles("Creation Sparkle", station, new Vector3(0f, 1.0f, 0f), p.particleGlow, 40, 0f, 1.8f, 0.02f, 0.18f,
                new Color(1f, 0.86f, 0.6f, 0.9f), ParticleSystemShapeType.Sphere, Vector3.one * 0.18f, false);
            var burst = sparkle.emission;
            burst.SetBursts(new[] { new ParticleSystem.Burst(0f, 14), new ParticleSystem.Burst(0.5f, 14) });
            Set(c.atelierController, "m_CreationLight", light);
            Set(c.atelierController, "m_CreationParticles", sparkle);

            Prim(PrimitiveType.Cube, "Panel Back", station, new Vector3(0f, 1.56f, 0.45f), new Vector3(0.98f, 0.72f, 0.02f), p.darkGlass, rotation: Quaternion.Euler(6f, 0f, 0f));
            var pose = new Vector3(0f, 1.56f, 0.436f);
            var tilt = Quaternion.Euler(6f, 0f, 0f);

            // Formula view: what is chosen, and the two actions.
            var formula = Panel(c, "Formula Panel", station, pose, tilt, new Vector2(0.94f, 0.68f), false);
            Label(formula, "Title", "YOUR FRAGRANCE", 46f, k_Bronze, new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.98f), TextAlignmentOptions.Center, FontStyles.Bold, 14f);
            var rows = new TextMeshProUGUI[3];
            var names = new[] { "Top", "Heart", "Base" };
            for (var i = 0; i < 3; i++)
            {
                var top = 0.84f - i * 0.105f;
                Label(formula, names[i] + " Caption", names[i], 32f, k_Muted, new Vector2(0.1f, top - 0.1f), new Vector2(0.32f, top), TextAlignmentOptions.Left);
                rows[i] = Label(formula, names[i] + " Value", string.Empty, 38f, k_Ivory, new Vector2(0.32f, top - 0.1f), new Vector2(0.95f, top), TextAlignmentOptions.Left, FontStyles.Bold);
            }

            var impression = Label(formula, "Impression", string.Empty, 28f, k_Bronze, new Vector2(0.05f, 0.435f), new Vector2(0.95f, 0.51f));
            var detail = Label(formula, "Detail", string.Empty, 27f, k_Ivory, new Vector2(0.06f, 0.3f), new Vector2(0.94f, 0.43f));
            var message = Label(formula, "Message", string.Empty, 27f, new Color(0.98f, 0.62f, 0.45f), new Vector2(0.06f, 0.215f), new Vector2(0.94f, 0.295f));
            MakeButton(c, formula, "Create Button", "Create My Perfume", new Vector2(0.37f, 0.105f), new Vector2(460f, 96f), true, out var createLabel, c.atelierController.CreatePerfume);
            MakeButton(c, formula, "Reset Button", "Start over", new Vector2(0.82f, 0.105f), new Vector2(240f, 96f), false, out _, c.atelierController.ResetCreation);

            c.formulaView = formula.gameObject;
            c.formulaPanel = formula.gameObject.AddComponent<FormulaPanel>();
            Set(c.formulaPanel, "m_Composer", c.composer);
            Set(c.formulaPanel, "m_TopText", rows[0]);
            Set(c.formulaPanel, "m_HeartText", rows[1]);
            Set(c.formulaPanel, "m_BaseText", rows[2]);
            Set(c.formulaPanel, "m_ImpressionText", impression);
            Set(c.formulaPanel, "m_DetailText", detail);
            Set(c.formulaPanel, "m_MessageText", message);
            Set(c.formulaPanel, "m_CreateLabel", createLabel);
            Set(c.formulaPanel, "m_ReadyColor", new Color(0.1f, 0.08f, 0.06f));
            Set(c.formulaPanel, "m_WaitingColor", new Color(0.1f, 0.08f, 0.06f, 0.45f));

            // Perfume card: replaces the formula once the perfume exists.
            c.perfumeCard = BuildStoryCard(c, "Perfume Card", station, pose, tilt, new Vector2(0.94f, 0.68f), false, "Create another", c.atelierController.ResetCreation);
        }

        /// <summary>The perfume card used in the atelier and in the presentation space.</summary>
        static FragranceStoryPresenter BuildStoryCard(Context c, string name, Transform parent, Vector3 position, Quaternion rotation, Vector2 size, bool background,
            string demoActionLabel, UnityEngine.Events.UnityAction demoAction)
        {
            var card = Panel(c, name, parent, position, rotation, size, background);
            var presenter = card.gameObject.AddComponent<FragranceStoryPresenter>();
            var title = Label(card, "Title", "Perfume", 62f, k_Ivory, new Vector2(0.05f, 0.8f), new Vector2(0.95f, 0.97f), TextAlignmentOptions.Center, FontStyles.Bold, 8f);
            var subtitle = Label(card, "Subtitle", string.Empty, 30f, k_Bronze, new Vector2(0.05f, 0.71f), new Vector2(0.95f, 0.8f));
            var body = Label(card, "Body", string.Empty, 34f, k_Ivory, new Vector2(0.07f, 0.26f), new Vector2(0.93f, 0.7f), TextAlignmentOptions.Top);
            body.lineSpacing = 12f;

            MakeButton(c, card, "Story Tab", "Story", new Vector2(0.16f, 0.12f), new Vector2(200f, 88f), false, out _, presenter.ShowStory);
            MakeButton(c, card, "Notes Tab", "Notes", new Vector2(0.39f, 0.12f), new Vector2(200f, 88f), false, out _, presenter.ShowNotes);

            // Shown in Demo Mode only, so both research conditions offer exactly the same card.
            var demoOnly = UIChild("Demo Only", card);
            Stretch(demoOnly);
            MakeButton(c, demoOnly, "World Tab", "World", new Vector2(0.62f, 0.12f), new Vector2(200f, 88f), false, out _, presenter.ShowWorld);
            if (demoAction != null)
                MakeButton(c, demoOnly, "Demo Action", demoActionLabel, new Vector2(0.86f, 0.12f), new Vector2(230f, 88f), true, out _, demoAction);

            Set(presenter, "m_Root", card.gameObject);
            Set(presenter, "m_Title", title);
            Set(presenter, "m_Subtitle", subtitle);
            Set(presenter, "m_Body", body);
            Set(presenter, "m_WorldTab", demoOnly.gameObject);
            card.gameObject.SetActive(false);
            return presenter;
        }

        static void BuildWelcome(Context c)
        {
            var p = c.palette;
            var area = Node("Welcome Area", c.atelier);

            var welcomePosition = new Vector3(-1.55f, 1.45f, -2.85f);
            var welcomeRotation = Quaternion.LookRotation(Flat(welcomePosition - k_AtelierStart));
            Prim(PrimitiveType.Cube, "Welcome Stand", area.transform, new Vector3(welcomePosition.x, 0.5f, welcomePosition.z + 0.03f), new Vector3(0.05f, 1f, 0.05f), p.bronze);
            Prim(PrimitiveType.Cylinder, "Welcome Foot", area.transform, new Vector3(welcomePosition.x, 0.012f, welcomePosition.z + 0.03f), new Vector3(0.5f, 0.012f, 0.5f), p.darkStone);

            var welcome = Panel(c, "Welcome Panel", area.transform, welcomePosition, welcomeRotation, new Vector2(1.2f, 0.84f));
            var title = Label(welcome, "Title", "ESSENCE", 78f, k_Ivory, new Vector2(0.06f, 0.76f), new Vector2(0.94f, 0.95f), TextAlignmentOptions.Center, FontStyles.Bold, 22f);
            var step = Label(welcome, "Step", string.Empty, 26f, k_Bronze, new Vector2(0.06f, 0.69f), new Vector2(0.94f, 0.76f), TextAlignmentOptions.Center, FontStyles.Normal, 6f);
            var body = Label(welcome, "Body", string.Empty, 34f, k_Ivory, new Vector2(0.08f, 0.3f), new Vector2(0.92f, 0.69f), TextAlignmentOptions.Center);
            body.lineSpacing = 10f;

            var start = UIChild("Start Buttons", welcome);
            Stretch(start);
            MakeButton(c, start, "Begin Button", "Begin", new Vector2(0.3f, 0.17f), new Vector2(340f, 104f), true, out _, c.flow.StartDemo);
            MakeButton(c, start, "Skip Tutorial Button", "Skip tutorial", new Vector2(0.67f, 0.17f), new Vector2(340f, 104f), false, out _, c.flow.StartDemoWithoutTutorial);
            MakeButton(c, start, "Research Button", "Research session", new Vector2(0.83f, 0.05f), new Vector2(300f, 56f), false, out var researchLabel, c.flow.StartResearch);
            researchLabel.color = k_Muted;

            var next = MakeButton(c, welcome, "Continue Button", "Continue", new Vector2(0.3f, 0.17f), new Vector2(340f, 104f), true, out _, c.onboarding.Continue);
            var skip = MakeButton(c, welcome, "Skip Button", "Skip tutorial", new Vector2(0.67f, 0.17f), new Vector2(340f, 104f), false, out _, c.onboarding.Skip);
            next.gameObject.SetActive(false);
            skip.gameObject.SetActive(false);

            Set(c.onboarding, "m_Title", title);
            Set(c.onboarding, "m_Body", body);
            Set(c.onboarding, "m_StepLabel", step);
            Set(c.onboarding, "m_StartButtons", start.gameObject);
            Set(c.onboarding, "m_ContinueButton", next.gameObject);
            Set(c.onboarding, "m_SkipButton", skip.gameObject);
            body.text = "Create a fragrance. Enter its world.";

            // Consent gate, beside the welcome panel. Hidden unless a research session is being started.
            var consentPosition = new Vector3(-0.2f, 1.45f, -2.6f);
            var consentPanel = Panel(c, "Consent Panel", area.transform, consentPosition, Quaternion.LookRotation(Flat(consentPosition - k_AtelierStart)), new Vector2(1.25f, 0.95f));
            var consentTitle = Label(consentPanel, "Title", "Research session", 54f, k_Ivory, new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.96f), TextAlignmentOptions.Center, FontStyles.Bold, 8f);
            var consentBody = Label(consentPanel, "Body", string.Empty, 29f, k_Ivory, new Vector2(0.07f, 0.3f), new Vector2(0.93f, 0.83f), TextAlignmentOptions.TopLeft);
            consentBody.lineSpacing = 8f;
            var sessionLabel = Label(consentPanel, "Session", string.Empty, 26f, k_Bronze, new Vector2(0.07f, 0.22f), new Vector2(0.93f, 0.29f), TextAlignmentOptions.Left);
            c.consent = consentPanel.gameObject.AddComponent<ResearchConsentController>();
            MakeButton(c, consentPanel, "Agree Button", "I agree", new Vector2(0.3f, 0.1f), new Vector2(380f, 100f), true, out _, c.consent.Agree);
            MakeButton(c, consentPanel, "Decline Button", "I do not agree", new Vector2(0.7f, 0.1f), new Vector2(380f, 100f), false, out _, c.consent.Decline);
            Set(c.consent, "m_Root", consentPanel.gameObject);
            Set(c.consent, "m_Title", consentTitle);
            Set(c.consent, "m_Body", consentBody);
            Set(c.consent, "m_SessionLabel", sessionLabel);
            consentPanel.gameObject.SetActive(false);
        }

        /// <summary>
        /// A floor ring with a Teleportation Anchor: a hand's Near-Far ray only lands on anchors, because
        /// teleport areas need a ray hit point that only the controllers' teleport arc provides.
        /// </summary>
        static void TeleportSpotAt(Context c, string name, Vector3 position)
        {
            var spot = Node(name, c.atelier, position);
            var ring = Shape("Ring", spot.transform, c.palette.disc, c.palette.warmGlow, new Vector3(0f, 0.008f, 0f), new Vector3(0.5f, 0.004f, 0.5f), false, false);
            var collider = spot.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.02f, 0f);
            collider.size = new Vector3(0.6f, 0.04f, 0.6f);

            var anchor = spot.AddComponent<TeleportationAnchor>();
            anchor.interactionLayers = (1 << k_TeleportLayer) | (1 << EssenceHands.HandTeleportLayer);
            anchor.teleportationProvider = c.teleport;
            anchor.teleportAnchorTransform = spot.transform;
            anchor.matchOrientation = MatchOrientation.TargetUpAndForward;

            var view = spot.AddComponent<TeleportSpot>();
            Set(view, "m_Ring", ring.GetComponent<Renderer>());
            Set(view, "m_Head", c.head.transform);
        }

        static void BuildPortal(Context c)
        {
            var p = c.palette;
            var portal = Node("Doorway", c.atelier, new Vector3(0f, 0f, 5.86f));
            Prim(PrimitiveType.Cube, "Pillar L", portal.transform, new Vector3(-0.95f, 1.4f, 0f), new Vector3(0.3f, 2.8f, 0.3f), p.darkStone);
            Prim(PrimitiveType.Cube, "Pillar R", portal.transform, new Vector3(0.95f, 1.4f, 0f), new Vector3(0.3f, 2.8f, 0.3f), p.darkStone);
            Prim(PrimitiveType.Cube, "Lintel", portal.transform, new Vector3(0f, 2.95f, 0f), new Vector3(2.2f, 0.3f, 0.3f), p.darkStone);
            Prim(PrimitiveType.Cube, "Backing", portal.transform, new Vector3(0f, 1.4f, 0.1f), new Vector3(1.6f, 2.8f, 0.04f), p.darkGlass, shadows: false);
            Prim(PrimitiveType.Cube, "Threshold", portal.transform, new Vector3(0f, 0.01f, -0.25f), new Vector3(1.6f, 0.02f, 0.5f), p.bronze, shadows: false);
            var surface = Prim(PrimitiveType.Quad, "Glow", portal.transform, new Vector3(0f, 1.4f, 0.06f), new Vector3(1.6f, 2.8f, 1f), p.portal, isStatic: false, shadows: false);
            var light = Lamp("Doorway Light", portal.transform, new Vector3(0f, 1.6f, -0.9f), LightType.Point, new Color(1f, 0.85f, 0.6f), 6f, 5f);
            light.enabled = false;

            // Lectern beside the doorway with the one action that leaves the atelier.
            Prim(PrimitiveType.Cube, "Lectern Post", c.atelier, new Vector3(1.55f, 0.52f, 4.63f), new Vector3(0.06f, 1.04f, 0.06f), p.bronze);
            Prim(PrimitiveType.Cylinder, "Lectern Foot", c.atelier, new Vector3(1.55f, 0.012f, 4.63f), new Vector3(0.4f, 0.012f, 0.4f), p.darkStone);
            var lecternPosition = new Vector3(1.55f, 1.18f, 4.6f);
            var lectern = Panel(c, "Doorway Panel", c.atelier, lecternPosition,
                Quaternion.LookRotation(Flat(lecternPosition - new Vector3(0f, 0f, 3.4f))) * Quaternion.Euler(18f, 0f, 0f), new Vector2(0.7f, 0.46f));
            var title = Label(lectern, "Title", "Your fragrance world", 40f, k_Ivory, new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.95f), TextAlignmentOptions.Center, FontStyles.Bold, 4f);
            var hint = Label(lectern, "Hint", string.Empty, 27f, k_Muted, new Vector2(0.06f, 0.42f), new Vector2(0.94f, 0.68f));
            var enter = MakeButton(c, lectern, "Enter Button", "Enter", new Vector2(0.5f, 0.2f), new Vector2(380f, 100f), true, out var enterLabel, c.flow.EnterPresentation);

            Set(c.atelierController, "m_PortalSurface", surface.GetComponent<Renderer>());
            Set(c.atelierController, "m_PortalLight", light);
            Set(c.atelierController, "m_PortalTitle", title);
            Set(c.atelierController, "m_PortalHint", hint);
            Set(c.atelierController, "m_EnterButton", enter.gameObject);
            Set(c.atelierController, "m_EnterLabel", enterLabel);
            hint.text = "Create your perfume to open this doorway.";
            enter.gameObject.SetActive(false);
        }

        static Vector3 Flat(Vector3 vector)
        {
            vector.y = 0f;
            return vector.sqrMagnitude < 0.0001f ? Vector3.forward : vector.normalized;
        }
    }
}
