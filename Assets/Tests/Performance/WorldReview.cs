#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Perfume;
using Unity.Collections;
using Unity.Profiling;
using Unity.XR.CoreUtils;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;
using PerfumeBottle = Perfume.PerfumeBottle;

namespace Performance.Tests
{
    /// <summary>
    /// Reviews one fragrance world without a headset: what each tone costs to draw from the visitor's standing
    /// spot, and an MP4 and stills of the whole visit. Runs by name only. Where the results go is set with
    /// environment variables: PERFUME_PERF_REPORT (the start of the file name, _W2.md is added) and
    /// PERFUME_REVIEW_DIR (a folder).
    /// </summary>
    [Category("Performance")]
    public partial class WorldReview
    {
        const string k_Apk = "Builds/PerfumeTryout.apk";
        const int k_WarnDrawCalls = 150;
        const int k_WarnTriangles = 150000;
        const int k_Width = 1280, k_Height = 960, k_Fps = 30;
        const float k_EyeHeight = 1.6f;
        static readonly string[] k_Tones = { "dawn / TOP", "midday / HEART", "sunset / BASE" };
        static readonly string[] k_ToneFiles = { "tone_1_dawn", "tone_2_midday", "tone_3_sunset" };

        SessionManager m_Visit;
        Camera m_Camera;
        RenderTexture m_Target;
        Texture2D m_Frame;
        MediaEncoder m_Encoder;
        Transform m_Hand;
        XRDirectInteractor m_Interactor;
        float m_Yaw, m_Pitch = 8f;
        Vector3 m_Reach, m_Feet;
        int m_Channels;
        float m_Loudest;
        int m_Filmed;

        static string Setting(string name, string fallback)
        {
            var value = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        [UnityTearDown]
        public IEnumerator End()
        {
            Time.captureFramerate = 0;
            if (m_Encoder != null)
                AudioRenderer.Stop();
            m_Encoder?.Dispose();
            m_Encoder = null;
            if (m_Camera != null)
                m_Camera.targetTexture = null;
            if (m_Target != null)
                Object.Destroy(m_Target);
            if (m_Frame != null)
                Object.Destroy(m_Frame);
            var worlds = Object.FindFirstObjectByType<PerfumeWorldManager>();
            if (worlds != null)
                yield return worlds.Loader.DropPreload();
            SessionLogger.Folder = null;
        }

        // ---------- cost per tone ----------

        [UnityTest, Explicit("Writes a report; run by name")]
        public IEnumerator Measure_World([Values(1, 2, 3, 4)] int code)
        {
            yield return Begin();
            m_Visit.Registry = Object.Instantiate(m_Visit.Registry);
            m_Visit.Registry.Find(code).inBuild = true;
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            Assert.IsTrue(m_Visit.Begin("T01", code, out var message), message);
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.Entrance, "the showroom");
            Grab(session.Assigned);
            yield return Frames(10);
            session.Enter();
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.InWorld && SceneManager.sceneCount == 2, "the world, alone with Core");

            var names = new[] { "Draw Calls Count", "Batches Count", "SetPass Calls Count", "Triangles Count", "Vertices Count" };
            var recorders = names.Select(n => ProfilerRecorder.StartNew(ProfilerCategory.Render, n)).ToArray();
            Assert.IsTrue(recorders.All(r => r.Valid), "The render counters are not available in this Editor.");
            var rows = new StringBuilder();
            var warnings = 0;
            try
            {
                for (var tone = 0; tone < 3; tone++)
                {
                    session.ChooseLayer(tone);
                    yield return Seconds(4f);
                    foreach (var yaw in new[] { 0f, 90f, 180f, 270f })
                    {
                        var max = new long[names.Length];
                        m_Yaw = yaw;
                        // The held bottle follows the hand with physics: wait until it has arrived.
                        yield return Seconds(1f);
                        for (var frame = 0; frame < 33; frame++)
                        {
                            Aim();
                            yield return null;
                            for (var i = 0; frame >= 3 && i < max.Length; i++)
                                max[i] = Math.Max(max[i], recorders[i].LastValue);
                        }

                        Assert.Greater(max[0], 0, "Nothing was drawn, so the numbers would be meaningless.");
                        var over = max[0] > k_WarnDrawCalls || max[3] > k_WarnTriangles;
                        warnings += over ? 1 : 0;
                        rows.AppendLine(string.Format(CultureInfo.InvariantCulture, "| {0} | {1:0}° | {2:N0} | {3:N0} | {4:N0} | {5:N0} | {6:N0} | {7} |",
                            k_Tones[tone], yaw, max[0], max[1], max[2], max[3], max[4], over ? "**over**" : "ok"));
                    }
                }
            }
            finally
            {
                foreach (var recorder in recorders)
                    recorder.Dispose();
            }

            WriteReport(m_Visit.World, rows.ToString(), warnings, SceneTextures());
        }

        static void WriteReport(WorldEntry world, string rows, int warnings, List<(string name, string size, string format, long bytes)> textures)
        {
            var path = Setting("PERFUME_PERF_REPORT", "Docs/perf/latest") + $"_W{world.code}.md";
            var md = new StringBuilder();
            md.AppendLine($"# World {world.code}, {world.fragranceName}: what each tone costs to draw");
            md.AppendLine();
            md.AppendLine($"Written by `Assets/Tests/Performance/WorldReview.cs` on {DateTime.Now:yyyy-MM-dd}, Unity {Application.unityVersion}, in the Editor on a Mac " +
                          $"({SystemInfo.graphicsDeviceType}). The camera stands at the visitor's start point, {k_EyeHeight.ToString(CultureInfo.InvariantCulture)} m high and 8° down, with the bottle in hand. " +
                          "Each number is the highest of 30 frames, for one eye. These are counts, not speed: **they say nothing about the Quest's frame rate.**");
            md.AppendLine();
            md.AppendLine($"Team warning levels: {k_WarnDrawCalls} draw calls, {k_WarnTriangles:N0} triangles. **Views over a level: {warnings}.**");
            md.AppendLine();
            md.AppendLine("| Tone | Direction | Draw calls | Batches | SetPass | Triangles | Vertices | Level |");
            md.AppendLine("|---|---|---|---|---|---|---|---|");
            md.Append(rows);
            md.AppendLine();
            md.AppendLine("## Memory and size");
            md.AppendLine();
            md.AppendLine($"- **Textures on everything loaded** (hands, panels, bottle and world; with mipmaps, in the format of the active build target): " +
                          $"{Mb(textures.Sum(t => t.bytes))} MB in {textures.Count} textures.");
            md.AppendLine(File.Exists(k_Apk)
                ? $"- **APK:** {Mb(new FileInfo(k_Apk).Length)} MB, development build of {File.GetLastWriteTime(k_Apk):yyyy-MM-dd}."
                : "- **APK:** not built.");
            md.AppendLine();
            md.AppendLine("| Largest textures | Size | Format | MB |");
            md.AppendLine("|---|---|---|---|");
            foreach (var t in textures.Take(8))
                md.AppendLine($"| {t.name} | {t.size} | {t.format} | {Mb(t.bytes)} |");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, md.ToString().Replace("\r\n", "\n"));
            Debug.Log($"[Review] Written to {path}");
        }

        static string Mb(long bytes) => (bytes / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture);

        /// <summary>Every texture used by a material, image or text in the loaded scenes, largest first.</summary>
        static List<(string name, string size, string format, long bytes)> SceneTextures()
        {
            var found = new HashSet<Texture>();
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                foreach (var material in renderer.sharedMaterials.Where(m => m != null))
                {
                    foreach (var id in material.GetTexturePropertyNameIDs())
                        found.Add(material.GetTexture(id));
                }
            }

            foreach (var graphic in Object.FindObjectsByType<UnityEngine.UI.Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                found.Add(graphic.mainTexture);
            found.RemoveWhere(t => t == null);
            return found.Select(t =>
            {
                var faces = t is Cubemap ? 6 : 1;
                var bytes = faces * (long)GraphicsFormatUtility.ComputeMipChainSize(t.width, t.height, t.graphicsFormat, t.mipmapCount);
                return (t.name, $"{t.width}×{t.height}", t.graphicsFormat.ToString(), bytes);
            }).OrderByDescending(t => t.bytes).ToList();
        }

        // ---------- video and stills ----------

        [UnityTest, Explicit("Writes an MP4 and stills; run by name"), Timeout(1800000)]
        public IEnumerator Record_MojaveGhostVisit()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return Begin();
            StartVideo(Path.Combine(folder, "visit.mp4"));
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            var menu = Object.FindFirstObjectByType<PerfumeMenu>();
            var panel = Object.FindFirstObjectByType<ParticipantIdPanel>();

            yield return Film(1.5f);
            foreach (var key in "T01")
            {
                panel.Type(key);
                yield return Film(0.4f);
            }

            Shoot(folder, "start_1_id");
            panel.OkButton.onClick.Invoke();
            yield return Film(1.5f);
            Shoot(folder, "start_2_check");
            panel.StartButton.onClick.Invoke();
            yield return FilmUntil(() => session.Worlds.Current == PerfumeWorldManager.State.Entrance, "the showroom");
            yield return Film(1.5f, -25f, 22f);
            Shoot(folder, "showroom");
            Grab(session.Assigned);
            yield return Film(2f, 0f, 10f);
            Shoot(folder, "enter_prompt");
            menu.EnterButton.onClick.Invoke();
            yield return FilmUntil(() => session.Worlds.Current == PerfumeWorldManager.State.Entering, "the dissolve");
            yield return Film(session.Worlds.EnterSeconds * 0.45f);
            Shoot(folder, "dissolve_half");
            yield return FilmUntil(() => session.Worlds.Current == PerfumeWorldManager.State.InWorld, "the world");
            for (var tone = 0; tone < 3; tone++)
            {
                if (tone > 0)
                    menu.ToneButton(tone).onClick.Invoke();
                yield return Film(3f, 0f, 6f);
                Shoot(folder, k_ToneFiles[tone]);
                yield return Film(2f, 45f, 14f);
                yield return Film(3f, -45f, 14f);
            }

            yield return Film(0.5f, 0f, 8f);
            yield return SmellThePaper(session, s => Film(s), () => Shoot(folder, "smell_moment"));
            menu.LeaveButton.onClick.Invoke();
            var survey = Object.FindFirstObjectByType<PostSurveyPanel>();
            yield return FilmUntil(() => survey.Shown, "the survey in the boutique");
            yield return Film(2f);
            Shoot(folder, "survey_0_intro");
            PressButton(survey, "Start Button");
            for (var page = 0; page < PostSurveyItems.Pages.Count; page++)
            {
                yield return Film(0.5f);
                for (var row = 0; row < PostSurveyItems.Pages[page].Count; row++)
                {
                    survey.Choose(row, (row + page) % 4);
                    yield return Film(0.3f);
                }

                Shoot(folder, $"survey_{page + 1}");
                PressButton(survey, "Next Button");
            }

            yield return Film(1.5f);
            Shoot(folder, "survey_end");
            var log = Object.FindFirstObjectByType<SessionLogger>();
            log.Close("finished");
            File.Copy(log.FilePath, Path.Combine(folder, "T01_W2.csv"), true);
        }

        /// <summary>
        /// Films a visit as a participant would make it, a still at every step: the start panel; the boutique; the first 30 s in the world
        /// without a hint (a walk past the ghost flowers, two things from the tray); then the "Remove the cap." card, cap off,
        /// one-hand spray at the strip, the smell moment; the second naseberry half, sandalwood, magnolia, vetiver and cedar in
        /// their tones; the return with the cap in the hand, and the first survey page answered with a fingertip. Under
        /// 180 s. Also copies the session file.
        /// </summary>
        [UnityTest, Explicit("Writes an MP4 and stills; run by name"), Timeout(1800000)]
        public IEnumerator Record_MojaveInteractions()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return Begin();
            UseRightHand();
            StartVideo(Path.Combine(folder, "interactions.mp4"));
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            var menu = Object.FindFirstObjectByType<PerfumeMenu>();
            var manager = Object.FindFirstObjectByType<XRInteractionManager>();
            var wide = m_Camera.fieldOfView;
            var otherHand = ReviewHand("Review Hand B");
            var other = otherHand.transform;
            var number = 0;

            void Shot(string name) => Shoot(folder, $"{++number:00}_{name}");
            Vector3 View(float x, float y, float z) => m_Camera.transform.position + Quaternion.Euler(0f, m_Yaw, 0f) * new Vector3(x, y, z);

            IEnumerator LookAt(Vector3 point, float seconds, float angle)
            {
                var turn = Quaternion.LookRotation(point - m_Camera.transform.position).eulerAngles;
                yield return Film(seconds, Mathf.DeltaAngle(0f, turn.y), Mathf.DeltaAngle(0f, turn.x), angle);
            }

            IEnumerator Take(XRGrabInteractable what)
            {
                other.position = what.transform.position;
                yield return Film(0.1f);
                manager.SelectEnter((IXRSelectInteractor)otherHand, what);
                yield return Film(0.3f);
                Assert.IsTrue(what.isSelected, $"{what.name} is in the other hand");
            }

            IEnumerator Carry(Vector3 to, float seconds)
            {
                var from = other.position;
                for (var i = 1; i <= 15; i++)
                {
                    other.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, i / 15f));
                    yield return Film(seconds / 15f);
                }
            }

            void Drop(XRGrabInteractable what) => manager.SelectExit((IXRSelectInteractor)otherHand, what);

            // The start panel: type the ID, check it, start.
            var start = Object.FindFirstObjectByType<ParticipantIdPanel>();
            yield return Film(1.5f);
            foreach (var key in "T01")
                yield return Touch(start.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(k => k.name == $"Key {key}"));
            Assert.AreEqual("T01", start.Typed, "the finger typed the ID");
            Shot("start_id");
            yield return Touch(start.OkButton);
            yield return Film(0.8f);
            Shot("start_check");
            yield return Touch(start.StartButton);
            Assert.IsTrue(m_Visit.Running, "the visit has started");

            // The boutique: pick up the bottle, press Enter.
            yield return FilmUntil(() => session.Worlds.Current == PerfumeWorldManager.State.Entrance, "the showroom");
            var bottle = session.Assigned;

            IEnumerator TakeBottle()
            {
                yield return MoveHand(ReachFor(bottle.transform.TransformPoint(bottle.AttachOffset)), 0.4f);
                Grab(bottle);
                Assert.IsTrue(bottle.IsHeld, "the bottle is in the hand");
                yield return MoveHand(Vector3.zero, 0.6f);
            }

            IEnumerator PutBottleDown()
            {
                yield return MoveHand(ReachFor(session.WorldReturn.attachTransform.position), 0.6f);
                manager.SelectExit((IXRSelectInteractor)m_Interactor, bottle.GetComponent<XRGrabInteractable>());
                yield return MoveHand(Vector3.zero, 0.4f);
            }

            yield return LookAt(bottle.transform.position + Vector3.up * 0.05f, 1.2f, wide);
            yield return TakeBottle();
            yield return Film(1.5f, 0f, 10f);
            Shot("enter_prompt");
            Click(menu.EnterButton);
            yield return FilmUntil(() => session.Worlds.Current == PerfumeWorldManager.State.InWorld, "the world");

            // The first 30 s: no hint. Put the bottle down, a few steps past the ghost flowers, two things from the tray.
            SprayHintCard Hint(SprayHintCard.Kind kind) => Object.FindObjectsByType<SprayHintCard>(FindObjectsSortMode.None).Single(c => c.CardKind == kind);
            var capCard = Hint(SprayHintCard.Kind.RemoveCap);
            var aimCard = Hint(SprayHintCard.Kind.Aim);
            var stripCard = Hint(SprayHintCard.Kind.PickUp);
            yield return Film(2f, 0f, 6f);
            Shot("arrival_without_a_card");
            Assert.IsFalse(capCard.Wants, "no cap card on arrival");
            var rock = session.WorldReturn.attachTransform.position;
            yield return LookAt(rock, 0.6f, wide);
            yield return PutBottleDown();
            yield return Film(1.2f, -35f, 4f);

            var sounds = Object.FindFirstObjectByType<WorldSounds>();
            var stepsBefore = sounds.StepCount;
            var flowers = new Vector3(1.85f, 0.15f, 1.75f);
            yield return Walk(new Vector3(1.9f, 0f, 0.1f), flowers);
            yield return Walk(new Vector3(2.9f, 0f, 1.3f), flowers);
            yield return Film(1.2f);
            Shot("ghost_flowers");
            yield return Walk(new Vector3(3f, 0f, 3.4f), new Vector3(1f, 1.2f, 12f));
            yield return Film(0.8f);
            Shot("from_the_edge");

            // At the tray: near enough to see its shadows, the held thing to the left of it so it hides none.
            var tray = new Vector3(0.445f, 1f, 0.945f);
            var atTheTray = new Vector3(0.14f, 0f, 0.3f);
            yield return Walk(new Vector3(2.4f, 0f, 0.2f), new Vector3(-6f, 1.2f, -3f));
            yield return Walk(atTheTray, tray);
            Assert.Greater(sounds.StepCount, stepsBefore + 5, "footsteps on the walk");
            Assert.IsTrue(bottle.IsAway, "the bottle stands on the rock");

            IEnumerator PickUp(BaseIngredient ingredient, float seconds)
            {
                var name = ingredient.name.ToLowerInvariant().Replace(' ', '_');
                yield return LookAt(tray, 0.5f, wide);
                Shot($"{name}_on_the_tray");
                yield return Take(ingredient.GetComponent<XRGrabInteractable>());
                yield return Carry(View(-0.2f, -0.38f, 0.5f), 0.5f);
                if (!ingredient.CardReady)
                {
                    yield return Film(1f);
                    Shot($"{name}_opening");
                    yield return FilmUntil(() => ingredient.CardReady, "the open flower");
                }

                // Read the card: the eyes go up to it, and the item stays in the picture.
                var card = Object.FindObjectsByType<IngredientCard>(FindObjectsSortMode.None).Single(c => c.Ingredient == ingredient && c.Kind == IngredientCard.CardKind.WhileHeld);
                yield return LookAt(Vector3.Lerp(ingredient.Centre, card.transform.position, 0.7f), 0.5f, wide);
                yield return Film(seconds - 0.5f);
                Shot($"{name}_card");
                Assert.IsTrue(card.Showing, $"the card of {name} shows");
            }

            IEnumerator LetGo(BaseIngredient ingredient)
            {
                Drop(ingredient.GetComponent<XRGrabInteractable>());
                yield return Film(1.5f);
            }

            BaseIngredient[] Named(string name) =>
                Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).Where(i => !i.InBoutique && i.IngredientName == name).OrderBy(i => i.name).ToArray();
            var ambrette = Named("Ambrette").Single();
            var halves = Named("Naseberry");
            yield return PickUp(ambrette, 2.3f);
            yield return LetGo(ambrette);
            yield return PickUp(halves[0], 2f);
            yield return LetGo(halves[0]);

            // 30 s after arriving: the cap card, above the bottle on the rock, then above the bottle in the hand.
            yield return Walk(Vector3.zero, rock);
            yield return LookAt(rock + Vector3.up * 0.1f, 0.8f, 42f);
            Assert.Less(m_Visit.WorldTime, 30f, "all this within the first 30 s");
            Assert.IsFalse(capCard.Wants, "no cap card before 30 s");
            yield return FilmUntil(() => capCard.Alpha >= 1f, "the cap card");
            Assert.GreaterOrEqual(m_Visit.WorldTime, 30f, "the cap card waits for 30 s");
            yield return Film(1.2f);
            Shot("cap_card_on_the_rock");
            yield return TakeBottle();
            yield return Film(1.6f, 0f, 12f, wide);
            Shot("cap_card_in_the_hand");

            // Cap, spray, strip.
            var cap = bottle.Cap.GetComponent<XRGrabInteractable>();
            yield return Take(cap);
            yield return Carry(View(-0.2f, -0.25f, 0.42f), 0.6f);
            yield return Film(2.3f);
            Shot("aim_card");
            Assert.IsTrue(aimCard.Showing && !capCard.Wants, "the aim card in place of the cap card");
            var paper = Object.FindFirstObjectByType<TestPaper>();
            var strip = paper.GetComponent<XRGrabInteractable>();
            yield return LookAt(paper.transform.position, 0.8f, 34f);
            var nozzle = bottle.GetComponentInChildren<ParticleSystem>().transform;
            for (var i = 0; i < 40; i++)
            {
                m_Reach += (paper.transform.position - nozzle.forward * 0.14f - nozzle.position) * 0.2f;
                yield return FilmFrame();
            }

            Shot("nozzle_at_the_strip");
            yield return PressTheNozzle(bottle, () => Shot("one_hand_puff"));
            Assert.IsTrue(paper.IsSprayed, "the puff reached the strip");
            yield return Film(0.4f);
            yield return MoveHand(Vector3.zero, 0.6f);
            yield return LookAt(paper.transform.position + Vector3.up * 0.08f, 0.5f, 42f);
            yield return Film(2.4f);
            Shot("strip_card");
            Assert.IsTrue(stripCard.Showing, "the strip's card");
            Assert.AreEqual(SprayHintCard.PickUpWords, stripCard.Text);
            yield return Film(0.5f, 0f, 20f, wide);
            yield return Carry(bottle.Cap.Seat.position, 0.6f);
            Drop(cap);
            yield return Film(0.3f);
            if (!bottle.Cap.IsOn)
                bottle.Cap.PutBack();
            yield return PutBottleDown();
            yield return FilmUntil(() => bottle.IsAway, "the bottle on the rock");
            yield return LookAt(paper.transform.position, 0.5f, wide);
            yield return Take(strip);
            yield return Carry(other.position + m_Camera.transform.position + m_Camera.transform.forward * 0.1f - m_Camera.transform.up * 0.03f - paper.transform.position, 1f);
            yield return Film(2f);
            Shot("smell_moment");
            Assert.AreEqual(1, paper.KeyMoments, "the smell moment");
            Drop(strip);
            yield return Film(1.8f, 0f, 14f);

            // The second naseberry half: the desert answers.
            var lookAround = Object.FindObjectsByType<IngredientCard>(FindObjectsSortMode.None).Single(c => c.Kind == IngredientCard.CardKind.FollowUp);
            yield return Walk(atTheTray, tray);
            yield return PickUp(halves[1], 1.8f);
            Drop(halves[1].GetComponent<XRGrabInteractable>());
            yield return Walk(Vector3.zero, lookAround.transform.position);
            yield return LookAt(lookAround.transform.position, 0.8f, 45f);
            yield return FilmUntil(() => lookAround.Alpha >= 1f, "the look-around card");
            yield return Film(2.2f);
            Shot("look_around_card");
            yield return Film(1.8f, 38f, 5f, wide);
            Shot("naseberry_right");
            yield return Film(1.8f, -38f, 5f);
            Shot("naseberry_left");

            IEnumerator ChooseTone(int tone)
            {
                yield return LookAt(menu.TonePanel.position, 0.8f, wide);
                Click(menu.ToneButton(tone));
                yield return Film(0.3f);
                Assert.AreEqual(tone, session.Layer, "the tone of the button");
                yield return Film(3f, 0f, 6f);
                Shot(new[] { "dawn", "midday", "sunset" }[tone]);
                yield return Walk(atTheTray, tray);
            }

            yield return ChooseTone(1);
            var sandalwood = Named("Sandalwood").Single();
            var magnolia = Named("Magnolia").Single();
            yield return PickUp(sandalwood, 2.4f);
            yield return LetGo(sandalwood);
            yield return PickUp(magnolia, 2.4f);
            yield return LetGo(magnolia);
            yield return Film(1f);
            Shot("magnolia_mist");
            yield return Walk(Vector3.zero, tray);

            yield return ChooseTone(2);
            var vetiver = Named("Vetiver").Single();
            var cedar = Named("Cedar").Single();
            yield return PickUp(vetiver, 2.4f);
            yield return LetGo(vetiver);
            yield return PickUp(cedar, 2.4f);
            yield return LetGo(cedar);
            yield return Walk(Vector3.zero, tray);
            yield return Film(2f, 0f, 6f);
            Shot("cedar_response");

            // Return with the cap in the hand.
            yield return LookAt(rock, 0.5f, wide);
            yield return TakeBottle();
            yield return Take(cap);
            yield return Carry(View(-0.2f, -0.25f, 0.42f), 0.5f);
            Click(menu.LeaveButton);
            Assert.IsTrue(bottle.Cap.IsOn && !bottle.IsHeld, "the hands are empty, the cap is on");
            yield return Film(session.Worlds.ExitSeconds * 0.5f, 0f, 10f);
            Shot("on_the_way_back");

            // The survey: start, answer the first page, see the second.
            var survey = Object.FindFirstObjectByType<PostSurveyPanel>();
            yield return FilmUntil(() => survey.Shown, "the survey in the boutique");
            UnityEngine.UI.Button ButtonNamed(string name) => survey.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b => b.name == name);
            yield return Film(0.1f);
            yield return LookAt(survey.GetComponentInChildren<Canvas>().transform.position, 0.8f, 50f);
            yield return Film(1.5f);
            Shot("survey_intro");
            yield return Touch(ButtonNamed("Start Button"));
            Assert.AreEqual(PostSurveyPanel.Step.Asking, survey.Current, "the finger pressed Start");
            yield return Film(1.2f);
            var answers = new[] { 5, 4, 5 };
            Assert.AreEqual(answers.Length, PostSurveyItems.Pages[0].Count, "one answer per row of the first page");
            for (var row = 0; row < answers.Length; row++)
            {
                yield return Touch(ButtonNamed($"Row {row + 1} Option {answers[row] + 1}"));
                Assert.AreEqual(answers[row], survey.ChoiceOf(row), "the finger pressed the answer");
            }

            yield return Film(0.6f);
            Shot("survey_page_1_answered");
            yield return Touch(ButtonNamed("Next Button"));
            Assert.AreEqual(1, survey.Page, "the finger pressed Next");
            yield return Film(2.5f);
            Shot("survey_page_2");
            var log = Object.FindFirstObjectByType<SessionLogger>();
            log.Close("finished");
            File.Copy(log.FilePath, Path.Combine(folder, "T01_W2_interactions.csv"), true);
            var length = m_Filmed / (float)k_Fps;
            Debug.Log($"[Perfume] ===== filmed {length:0.0} s; loudest sound {m_Loudest:0.000}");
            Assert.Greater(m_Loudest, 0.01f, "the video has sound");
            Assert.Less(length, 180f, "seconds of film");
        }

        static void PressButton(PostSurveyPanel survey, string name) => survey.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b => b.name == name).onClick.Invoke();

        /// <summary>
        /// One sheet per tone from the standing spot, with the bottle on the rock: ahead and right above, behind and
        /// left below. And one close look at the rock and what lies around the bottle.
        /// </summary>
        [UnityTest, Explicit("Writes pictures; run by name"), Timeout(1800000)]
        public IEnumerator Photograph_MojaveGhost()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return Begin();
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            Assert.IsTrue(m_Visit.Begin("T01", 2, out var message), message);
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.Entrance, "the showroom");
            Grab(session.Assigned);
            yield return Frames(10);
            session.Enter();
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.InWorld && SceneManager.sceneCount == 2, "the world, alone with Core");
            m_Interactor.interactionManager.SelectExit((IXRSelectInteractor)m_Interactor, session.Assigned.GetComponent<XRGrabInteractable>());
            yield return WaitFor(() => session.Assigned.IsAway, "the rock");
            m_Camera.fieldOfView = 80f;
            m_Frame = new Texture2D(k_Width, k_Height, TextureFormat.RGBA32, false);
            var sheet = new Texture2D(2 * k_Width, 2 * k_Height, TextureFormat.RGBA32, false);
            for (var tone = 0; tone < 3; tone++)
            {
                session.ChooseLayer(tone);
                yield return Seconds(4f);
                for (var i = 0; i < 4; i++)
                {
                    (m_Yaw, m_Pitch) = (i * 90f, 5f);
                    yield return Seconds(0.2f);
                    Capture();
                    sheet.SetPixels32(i % 2 * k_Width, (1 - i / 2) * k_Height, k_Width, k_Height, m_Frame.GetPixels32());
                }

                File.WriteAllBytes(Path.Combine(folder, $"views_{k_ToneFiles[tone]}.jpg"), sheet.EncodeToJPG(85));
                (m_Yaw, m_Pitch) = (0f, 36f);
                m_Camera.fieldOfView = 62f;
                yield return Seconds(0.2f);
                Capture();
                Shoot(folder, $"rock_{k_ToneFiles[tone]}");
                m_Camera.fieldOfView = 80f;
            }

            var paper = Object.FindFirstObjectByType<TestPaper>().transform.position;
            var look = Quaternion.LookRotation(paper - m_Camera.transform.position).eulerAngles;
            (m_Yaw, m_Pitch) = (look.y, Mathf.DeltaAngle(0f, look.x));
            m_Camera.fieldOfView = 34f;
            yield return Seconds(0.2f);
            Capture();
            Shoot(folder, "paper_rest");
            Object.Destroy(sheet);
        }

        static readonly string[] k_Bookmarks = { "1_front", "2_left60", "3_right60", "4_slab", "5_bottle", "6_back" };

        /// <summary>
        /// Phase 4 A2, the camera bookmarks: six fixed views per tone from the standing spot at eye height (front
        /// horizon, 60° left, 60° right, the slab from 45° above, the bottle at 35 cm, back towards the rock face),
        /// saved as PNG, plus one contact sheet per tone with each view beside its reference photo. The references
        /// come from <c>Docs/art/reference/bookmarks.txt</c>, lines like <c>*/1_front: file.jpg</c> or
        /// <c>tone_1_dawn/1_front: file.jpg</c>; a view without one gets a dark panel. Run by name after every
        /// sub-phase, with PERFUME_REVIEW_DIR set to <c>Docs/review/&lt;date&gt;/&lt;subphase&gt;</c>.
        /// </summary>
        [UnityTest, Explicit("Writes pictures; run by name"), Timeout(1800000)]
        public IEnumerator Capture_Bookmarks()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return StandInMojave();
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            var references = BookmarkReferences();
            for (var tone = 0; tone < 3; tone++)
            {
                session.ChooseLayer(tone);
                yield return Seconds(4f);
                var sheet = new Texture2D(4 * k_Width / 2, 3 * k_Height / 2, TextureFormat.RGBA32, false);
                for (var view = 0; view < k_Bookmarks.Length; view++)
                {
                    (m_Yaw, m_Pitch) = view switch { 1 => (-60f, 4f), 2 => (60f, 4f), 3 => (0f, 45f), 5 => (180f, 4f), _ => (0f, 2f) };
                    m_Camera.fieldOfView = view == 4 ? 40f : 70f;
                    yield return Seconds(0.25f);
                    if (view == 4)
                    {
                        // 35 cm from the bottle, from the visitor's side, slightly above.
                        var bottle = session.Assigned.transform.position + Vector3.up * 0.055f;
                        var eye = bottle + new Vector3(0f, 0.12f, -0.33f).normalized * 0.35f;
                        m_Camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(bottle - eye));
                    }

                    Capture();
                    var name = $"{k_ToneFiles[tone]}_{k_Bookmarks[view]}";
                    File.WriteAllBytes(Path.Combine(folder, name + ".png"), m_Frame.EncodeToPNG());
                    int cx = view % 2 * k_Width, cy = (2 - view / 2) * k_Height / 2;
                    Blit(m_Frame, sheet, cx, cy);
                    references.TryGetValue($"{k_ToneFiles[tone]}/{k_Bookmarks[view]}", out var reference);
                    if (reference == null)
                        references.TryGetValue($"*/{k_Bookmarks[view]}", out reference);
                    Blit(reference, sheet, cx + k_Width / 2, cy);
                }

                File.WriteAllBytes(Path.Combine(folder, $"sheet_{k_ToneFiles[tone]}.jpg"), sheet.EncodeToJPG(85));
                Object.Destroy(sheet);
            }

            m_Camera.fieldOfView = 70f;
            foreach (var reference in references.Values.Distinct())
                Object.Destroy(reference);
        }

        /// <summary>
        /// Phase 5.1: photographs candidate skies behind the scene as it is, so one can be chosen before the light is
        /// matched to it. PERFUME_SKY_DIR holds strips from <c>Tools/Blender/build_mojave_sky.py</c>, named
        /// <c>&lt;tone 1-3&gt;_&lt;name&gt;.png</c>; each is compressed as on the Quest (ASTC 6x6). Per sky: a sheet with
        /// ahead, 60° left, 60° right and towards the sun. Also writes skyline.csv, how high the land beyond 200 m
        /// stands in each direction; without PERFUME_SKY_DIR only that.
        /// </summary>
        [UnityTest, Explicit("Writes pictures; run by name"), Timeout(1800000)]
        public IEnumerator Preview_Skies()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return StandInMojave();
            File.WriteAllLines(Path.Combine(folder, "skyline.csv"),
                Skyline(200f).Select((height, yaw) => FormattableString.Invariant($"{yaw},{height:0.00}")).Prepend("yaw,degrees"));

            var strips = Setting("PERFUME_SKY_DIR", "");
            if (strips.Length == 0)
                yield break;
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            var rig = Object.FindFirstObjectByType<WorldRig>();
            // The rig has made its own copy of the sky material, so the asset stays as it is.
            var sky = rig.transform.Find("Sky").GetComponent<Renderer>().sharedMaterial;
            var slots = new[] { "_SkyDawn", "_SkyMidday", "_SkySunset" };
            m_Camera.fieldOfView = 70f;
            for (var tone = 0; tone < 3; tone++)
                yield return PhotographSky(session, rig, folder, $"{tone + 1}_now", tone);

            sky.SetVector("_Exposure", Vector4.one);
            foreach (var path in Directory.GetFiles(strips, "?_*.png").OrderBy(f => f))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                var slot = slots[name[0] - '1'];
                var strip = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp };
                strip.LoadImage(File.ReadAllBytes(path));
                UnityEditor.EditorUtility.CompressTexture(strip, TextureFormat.ASTC_6x6, UnityEditor.TextureCompressionQuality.Normal);
                sky.SetTexture(slot, strip);
                yield return PhotographSky(session, rig, folder, name, name[0] - '1');
                sky.SetTexture(slot, null);
                Object.Destroy(strip);
            }
        }

        /// <summary>
        /// The far background (the picture ring beyond 120 m) in each tone: stills all round from the standing spot and from the
        /// edge of the teleport floor, where a seam or a slide would show, and cost.csv (draw calls and triangles per view).
        /// </summary>
        [UnityTest, Explicit("Writes pictures; run by name"), Timeout(1800000)]
        public IEnumerator Capture_Distance()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return StandInMojave();
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            m_Camera.fieldOfView = 70f;
            var cost = new List<string> { "tone,view,draw calls,triangles" };
            for (var tone = 0; tone < 3; tone++)
            {
                if (session.Layer != tone)
                {
                    session.ChooseLayer(tone);
                    yield return Seconds(4f);
                }

                yield return PhotographDistance(folder, new[] { "dawn", "midday", "sunset" }[tone], cost);
            }

            File.WriteAllLines(Path.Combine(folder, "cost.csv"), cost);
        }

        IEnumerator PhotographDistance(string folder, string version, List<string> cost)
        {
            using var calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var home = m_Camera.transform.position;
            foreach (var (view, yaw, away) in new[] { ("ahead", 0f, Vector3.zero), ("left60", -60f, Vector3.zero), ("right60", 60f, Vector3.zero), ("back", 180f, Vector3.zero),
                                                      ("ahead_from_the_edge", 0f, new Vector3(5.5f, 0f, 2f)), ("right_from_the_edge", 60f, new Vector3(-4f, 0f, -4f)),
                                                      ("back_left", 140f, Vector3.zero), ("back_right", 220f, Vector3.zero), ("back_from_the_edge", 180f, new Vector3(0f, 0f, -5.5f)) })
            {
                (m_Yaw, m_Pitch) = (yaw, 2f);
                yield return Seconds(0.3f);
                m_Camera.transform.position = home + away;
                yield return null;
                yield return null;
                m_Camera.transform.position = home + away;
                cost.Add($"{version},{view},{calls.LastValue},{triangles.LastValue}");
                Capture();
                File.WriteAllBytes(Path.Combine(folder, $"{version}_{view}.jpg"), m_Frame.EncodeToJPG(95));
                m_Camera.transform.position = home;
            }

            // The ghost flowers (Phase 5.5): beside the slab from the standing spot, and a clump close by.
            foreach (var (view, from, to) in new[] { ("flowers_right", home, new Vector3(1.6f, 0.2f, 1.6f)), ("flowers_close", new Vector3(0.45f, 0.65f, 2.55f), new Vector3(0.62f, 0.15f, 3.3f)) })
            {
                var turn = Quaternion.LookRotation(to - from).eulerAngles;
                (m_Yaw, m_Pitch) = (turn.y, turn.x);
                yield return Seconds(0.3f);
                m_Camera.transform.position = from;
                yield return null;
                yield return null;
                m_Camera.transform.position = from;
                Capture();
                File.WriteAllBytes(Path.Combine(folder, $"{version}_{view}.jpg"), m_Frame.EncodeToJPG(95));
                m_Camera.transform.position = home;
            }
        }

        IEnumerator PhotographSky(PerfumeSession session, WorldRig rig, string folder, string name, int tone)
        {
            if (session.Layer != tone)
            {
                session.ChooseLayer(tone);
                yield return Seconds(4f);
            }

            var sunYaw = rig.Sun.transform.eulerAngles.y - 180f;
            var sheet = new Texture2D(2 * k_Width, 2 * k_Height, TextureFormat.RGBA32, false);
            var views = new[] { ("front", 0f, 2f), ("left60", -60f, 2f), ("right60", 60f, 2f), ("sun", sunYaw, tone == 1 ? -26f : -8f) };
            for (var view = 0; view < views.Length; view++)
            {
                string label;
                (label, m_Yaw, m_Pitch) = views[view];
                yield return Seconds(0.25f);
                Capture();
                File.WriteAllBytes(Path.Combine(folder, $"{name}_{label}.png"), m_Frame.EncodeToPNG());
                sheet.SetPixels32(view % 2 * k_Width, (1 - view / 2) * k_Height, k_Width, k_Height, m_Frame.GetPixels32());
            }

            File.WriteAllBytes(Path.Combine(folder, $"sky_{name}.jpg"), sheet.EncodeToJPG(88));
            Object.Destroy(sheet);
        }

        /// <summary>For every whole degree of yaw: how many degrees above the eyes the land beyond <paramref name="from"/> metres reaches.</summary>
        static float[] Skyline(float from)
        {
            var heights = new float[360];
            var eyes = Vector3.up * k_EyeHeight;
            foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (filter.name == "Sky" || filter.sharedMesh == null || !filter.sharedMesh.isReadable)
                    continue;
                foreach (var vertex in filter.sharedMesh.vertices)
                {
                    var to = filter.transform.TransformPoint(vertex) - eyes;
                    var across = new Vector2(to.x, to.z).magnitude;
                    if (across < from)
                        continue;
                    var yaw = (Mathf.RoundToInt(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg) + 360) % 360;
                    heights[yaw] = Mathf.Max(heights[yaw], Mathf.Atan2(to.y, across) * Mathf.Rad2Deg);
                }
            }

            return heights;
        }

        /// <summary>A visit to the Mojave with the bottle put down on the rock, ready for stills from the standing spot.</summary>
        IEnumerator StandInMojave()
        {
            yield return Begin();
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            Assert.IsTrue(m_Visit.Begin("T01", 2, out var message), message);
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.Entrance, "the showroom");
            Grab(session.Assigned);
            yield return Frames(10);
            session.Enter();
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.InWorld && SceneManager.sceneCount == 2, "the world, alone with Core");
            m_Interactor.interactionManager.SelectExit((IXRSelectInteractor)m_Interactor, session.Assigned.GetComponent<XRGrabInteractable>());
            yield return WaitFor(() => session.Assigned.IsAway, "the rock");
            m_Frame = new Texture2D(k_Width, k_Height, TextureFormat.RGBA32, false);
        }

        /// <summary>The reference photos named in Docs/art/reference/bookmarks.txt, by "tone/view" or "*/view".</summary>
        static Dictionary<string, Texture2D> BookmarkReferences()
        {
            var found = new Dictionary<string, Texture2D>();
            var list = "Docs/art/reference/bookmarks.txt";
            if (!File.Exists(list))
                return found;
            var loaded = new Dictionary<string, Texture2D>();
            foreach (var line in File.ReadAllLines(list))
            {
                var parts = line.Split(new[] { ':' }, 2);
                if (line.TrimStart().StartsWith("#") || parts.Length != 2)
                    continue;
                var file = Path.Combine("Docs/art/reference", parts[1].Trim());
                if (!File.Exists(file))
                    continue;
                if (!loaded.TryGetValue(file, out var texture))
                {
                    texture = new Texture2D(2, 2);
                    texture.LoadImage(File.ReadAllBytes(file));
                    loaded[file] = texture;
                }

                found[parts[0].Trim()] = texture;
            }

            return found;
        }

        /// <summary>Draws <paramref name="source"/> scaled to fill a half-size cell (cropping the longer side); dark grey without a source.</summary>
        static void Blit(Texture2D source, Texture2D sheet, int x, int y)
        {
            int w = k_Width / 2, h = k_Height / 2;
            var pixels = new Color32[w * h];
            float sx = 1f, sy = 1f;
            if (source != null)
            {
                var cell = (float)w / h;
                var image = (float)source.width / source.height;
                if (image > cell)
                    sx = cell / image;
                else
                    sy = image / cell;
            }

            for (var j = 0; j < h; j++)
            {
                for (var i = 0; i < w; i++)
                {
                    pixels[j * w + i] = source == null
                        ? new Color32(38, 36, 34, 255)
                        : (Color32)source.GetPixelBilinear(0.5f + ((i + 0.5f) / w - 0.5f) * sx, 0.5f + ((j + 0.5f) / h - 0.5f) * sy);
                }
            }

            sheet.SetPixels32(x, y, w, h, pixels);
        }

        /// <summary>
        /// A made-up visit at normal speed, for a look at the session file: every event that exists so far.
        /// (While a video is recorded, game time and real time differ, so that file would mislead.)
        /// </summary>
        [UnityTest, Explicit("Writes a CSV; run by name")]
        public IEnumerator Sample_SessionFile()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return Begin();
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            var menu = Object.FindFirstObjectByType<PerfumeMenu>();
            var log = Object.FindFirstObjectByType<SessionLogger>();
            Assert.IsTrue(m_Visit.Begin("T01", 2, out var message), message);
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.Entrance, "the showroom");
            var toBottle = Quaternion.LookRotation(session.Assigned.transform.position + Vector3.up * 0.05f - m_Camera.transform.position).eulerAngles;
            (m_Yaw, m_Pitch) = (toBottle.y, toBottle.x);
            yield return Seconds(2f);
            yield return PickUpOnce("Magnolia");
            Grab(session.Assigned);
            yield return Seconds(1f);
            (m_Yaw, m_Pitch) = (0f, 8f);
            menu.EnterButton.onClick.Invoke();
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.InWorld, "the world");
            yield return Seconds(1f);
            yield return PickUpOnce("Ambrette");
            menu.ToneButton(1).onClick.Invoke();
            yield return SmellThePaper(session, Seconds, null);
            yield return Seconds(1f);
            m_Interactor.interactionManager.SelectExit((IXRSelectInteractor)m_Interactor, session.Assigned.GetComponent<XRGrabInteractable>());
            yield return WaitFor(() => session.Assigned.IsAway, "the rock");
            menu.LeaveButton.onClick.Invoke();
            yield return WaitFor(() => Object.FindFirstObjectByType<PostSurveyPanel>().Shown, "the survey in the boutique");
            yield return WaitFor(() => session.Active == null, "the bottle's place on the table");
            log.Close("finished");
            File.Copy(log.FilePath, Path.Combine(folder, Path.GetFileName(log.FilePath)), true);
        }

        /// <summary>A second stand-in hand takes an ingredient for a second and lets it go.</summary>
        IEnumerator PickUpOnce(string ingredient)
        {
            var grab = Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).First(i => i.CanTake && i.IngredientName == ingredient).GetComponent<XRGrabInteractable>();
            var hand = new GameObject("Review Hand B") { transform = { position = grab.transform.position } };
            hand.AddComponent<SphereCollider>().isTrigger = true;
            var interactor = hand.AddComponent<XRDirectInteractor>();
            var manager = Object.FindFirstObjectByType<XRInteractionManager>();
            manager.SelectEnter((IXRSelectInteractor)interactor, grab);
            yield return Seconds(1f);
            manager.SelectExit((IXRSelectInteractor)interactor, grab);
            yield return Seconds(1f);
            Object.Destroy(hand);
        }

        void StartVideo(string path)
        {
            File.Delete(path);
            Time.captureFramerate = k_Fps;
            m_Frame = new Texture2D(k_Width, k_Height, TextureFormat.RGBA32, false);
            Assert.AreEqual(AudioSpeakerMode.Stereo, AudioSettings.speakerMode);
            m_Channels = 2;
            m_Encoder = new MediaEncoder(path, new VideoTrackEncoderAttributes(new H264EncoderAttributes
            {
                gopSize = k_Fps, numConsecutiveBFrames = 0, profile = UnityEditor.VideoEncodingProfile.H264High,
            })
            {
                frameRate = new MediaRational(k_Fps), width = k_Width, height = k_Height, targetBitRate = 6000000,
            }, new AudioTrackAttributes
            {
                sampleRate = new MediaRational(AudioSettings.outputSampleRate), channelCount = (ushort)m_Channels, language = "en",
            });
            m_Loudest = 0f;
            m_Filmed = 0;
            Assert.IsTrue(AudioRenderer.Start(), "the sound is recorded");
        }

        /// <summary>Films for some seconds while the view turns smoothly to the given direction, and closes in to the given angle of view.</summary>
        IEnumerator Film(float seconds, float? yaw = null, float? pitch = null, float? angle = null)
        {
            float fromYaw = m_Yaw, fromPitch = m_Pitch, fromAngle = m_Camera.fieldOfView;
            var frames = Mathf.Max(1, Mathf.RoundToInt(seconds * k_Fps));
            for (var i = 1; i <= frames; i++)
            {
                var t = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, i / (frames * 0.7f)));
                m_Yaw = Mathf.Lerp(fromYaw, yaw ?? fromYaw, t);
                m_Pitch = Mathf.Lerp(fromPitch, pitch ?? fromPitch, t);
                m_Camera.fieldOfView = Mathf.Lerp(fromAngle, angle ?? fromAngle, t);
                yield return FilmFrame();
            }
        }

        IEnumerator FilmUntil(Func<bool> done, string what)
        {
            for (var i = 0; i < 20 * k_Fps && !done(); i++)
                yield return FilmFrame();
            Assert.IsTrue(done(), $"timed out waiting for {what}");
        }

        IEnumerator FilmFrame()
        {
            Aim();
            yield return null;
            Capture();
            Assert.IsTrue(m_Encoder.AddFrame(m_Frame), "the video encoder refused a frame");
            m_Filmed++;
            using var sound = new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * m_Channels, Allocator.Temp);
            if (sound.Length == 0)
                yield break;
            Assert.IsTrue(AudioRenderer.Render(sound) && m_Encoder.AddSamples(sound), "the video encoder refused the sound");
            foreach (var sample in sound)
                m_Loudest = Mathf.Max(m_Loudest, Mathf.Abs(sample));
        }

        /// <summary>Films a walk on the floor at an easy pace, looking at a point on the way.</summary>
        IEnumerator Walk(Vector3 to, Vector3 lookAt)
        {
            var from = m_Feet;
            var frames = Mathf.CeilToInt(Vector3.Distance(from, to) / 1.1f * k_Fps);
            for (var i = 1; i <= frames; i++)
            {
                m_Feet = Vector3.Lerp(from, to, (float)i / frames);
                var turn = Quaternion.LookRotation(lookAt - m_Feet - Vector3.up * k_EyeHeight).eulerAngles;
                m_Yaw += Mathf.DeltaAngle(m_Yaw, turn.y) * 0.08f;
                m_Pitch += Mathf.DeltaAngle(m_Pitch, turn.x) * 0.08f;
                yield return FilmFrame();
            }

            m_Yaw = Mathf.DeltaAngle(0f, m_Yaw);
            m_Pitch = Mathf.DeltaAngle(0f, m_Pitch);
        }

        /// <summary>Films the stand-in hand on its way to <paramref name="reach"/>, its distance from where it is held in front of the view.</summary>
        IEnumerator MoveHand(Vector3 reach, float seconds)
        {
            var from = m_Reach;
            var frames = Mathf.RoundToInt(seconds * k_Fps);
            for (var i = 1; i <= frames; i++)
            {
                m_Reach = Vector3.Lerp(from, reach, Mathf.SmoothStep(0f, 1f, (float)i / frames));
                yield return FilmFrame();
            }
        }

        /// <summary>The reach that brings the stand-in hand to a point, with the view as it is now.</summary>
        Vector3 ReachFor(Vector3 point) => point - (m_Hand.position - m_Reach);

        void Capture()
        {
            m_Camera.Render();
            RenderTexture.active = m_Target;
            m_Frame.ReadPixels(new Rect(0, 0, k_Width, k_Height), 0, 0);
            m_Frame.Apply();
            RenderTexture.active = null;
        }

        void Shoot(string folder, string name) => File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), m_Frame.EncodeToJPG(88));

        // ---------- shared ----------

        /// <summary>
        /// The test paper: a second stand-in hand picks it up, holds it 12 cm in front of the held bottle's nozzle, a
        /// puff goes off (the development trigger: a stand-in hand cannot press with a fingertip), then the strip comes
        /// to the eyes for the smell moment and is let go.
        /// </summary>
        IEnumerator SmellThePaper(PerfumeSession session, Func<float, IEnumerator> pause, Action atTheNose)
        {
            var paper = Object.FindFirstObjectByType<TestPaper>();
            var grab = paper.GetComponent<XRGrabInteractable>();
            var manager = Object.FindFirstObjectByType<XRInteractionManager>();
            var hand = new GameObject("Review Hand B");
            hand.transform.position = paper.transform.position;
            hand.AddComponent<SphereCollider>().isTrigger = true;
            var interactor = hand.AddComponent<XRDirectInteractor>();
            manager.SelectEnter((IXRSelectInteractor)interactor, grab);
            yield return pause(0.5f);

            IEnumerator Bring(Vector3 target, float seconds)
            {
                var from = hand.transform.position;
                var to = from + target - paper.transform.position;
                for (var i = 1; i <= 12; i++)
                {
                    hand.transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, i / 12f));
                    yield return pause(seconds / 12f);
                }
            }

            var nozzle = session.Assigned.GetComponentInChildren<ParticleSystem>().transform;
            yield return Bring(nozzle.position + nozzle.forward * 0.12f, 1f);
            // It sprays only with its cap off: held still below the picture, and back on after the puff.
            var cap = session.Assigned.Cap;
            cap.TakeOff(Vector3.down * 0.6f);
            cap.GetComponent<Rigidbody>().isKinematic = true;
            Assert.IsTrue(session.Assigned.Spray(), "a puff at the paper");
            yield return pause(1f);
            Assert.IsTrue(paper.IsSprayed, "the puff reached the paper");
            cap.PutBack();
            var head = m_Camera.transform;
            yield return Bring(head.position + head.forward * 0.1f - head.up * 0.03f, 1.2f);
            yield return pause(1f);
            Assert.AreEqual(1, paper.KeyMoments, "the smell moment");
            atTheNose?.Invoke();
            yield return pause(0.5f);
            manager.SelectExit((IXRSelectInteractor)interactor, grab);
            yield return pause(2f);
            Object.Destroy(hand);
        }

        IEnumerator Begin()
        {
            SessionLogger.Folder = Path.Combine(Application.temporaryCachePath, "PerfumeReview");
            if (Directory.Exists(SessionLogger.Folder))
                Directory.Delete(SessionLogger.Folder, true);
            yield return WorldLoader.Begin(SessionManager.ScenePath, LoadSceneMode.Single);
            yield return Frames(5);
            m_Visit = Object.FindFirstObjectByType<SessionManager>();
            m_Visit.WorldSeconds = 1000f;
            // Without a headset nothing tracks the camera, so the review aims it.
            m_Camera = Object.FindFirstObjectByType<XROrigin>().Camera;
            foreach (var behaviour in m_Camera.GetComponents<Behaviour>().Where(b => b.GetType().Name.Contains("TrackedPoseDriver")))
                behaviour.enabled = false;
            m_Target = new RenderTexture(k_Width, k_Height, 24);
            m_Camera.targetTexture = m_Target;
            m_Hand = new GameObject("Review Hand").transform;
            m_Hand.gameObject.AddComponent<SphereCollider>().isTrigger = true;
            m_Interactor = m_Hand.gameObject.AddComponent<XRDirectInteractor>();
            Aim();
            yield return Frames(3);
        }

        /// <summary>Points the view and keeps the stand-in hand in front of it, low and to the right.</summary>
        void Aim()
        {
            var turn = Quaternion.Euler(0f, m_Yaw, 0f);
            m_Camera.transform.SetPositionAndRotation(m_Feet + Vector3.up * k_EyeHeight, Quaternion.Euler(m_Pitch, m_Yaw, 0f));
            m_Hand.SetPositionAndRotation(m_Feet + Vector3.up * k_EyeHeight + turn * new Vector3(0.16f, -0.24f, 0.42f) + m_Reach, turn);
        }

        void Grab(PerfumeBottle bottle) =>
            Object.FindFirstObjectByType<XRInteractionManager>().SelectEnter((IXRSelectInteractor)m_Interactor, bottle.GetComponent<XRGrabInteractable>());

        static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
                yield return null;
        }

        IEnumerator Seconds(float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                Aim();
                yield return null;
            }
        }

        static IEnumerator WaitFor(Func<bool> done, string what)
        {
            var end = Time.realtimeSinceStartup + 20f;
            while (!done() && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.IsTrue(done(), $"timed out waiting for {what}");
        }
    }
}
#endif
