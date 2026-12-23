using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>
    /// Drives the real showroom and the Mojave Ghost world: hold, Enter, choose tones,
    /// put the bottle down without leaving, go back with the back button. Long waits run at 4x time scale.
    /// </summary>
    public class MojaveGhostTests : PerfumeRoomFixture
    {
        // ------------------------------------------------------------------ R, C: entrance at rest

        [UnityTest]
        public IEnumerator StartsInEntrance_BottleInSocket_CardFilled()
        {
            Assert.AreEqual(PerfumeWorldManager.State.Entrance, m_Worlds.Current);
            Assert.AreEqual(0, PerfumeWorldManager.CountLoadedWorlds(), "no world loaded at start");
            Assert.IsTrue(m_Bottle.IsHome, "the bottle starts in its socket");
            Assert.IsTrue(m_Bottle.Cap != null && m_Bottle.Cap.IsOn, "cap on");
            var card = Object.FindObjectsByType<SpecCardView>(FindObjectsSortMode.None).FirstOrDefault(c => c.Profile == m_Bottle.Profile);
            Assert.IsNotNull(card, "spec card missing");
            var text = string.Join("\n", card.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text));
            StringAssert.Contains("MOJAVE GHOST", text);
            StringAssert.Contains("Jérôme Epinette", text);
            StringAssert.Contains("Cedarwood, Musk, Vetiver", text);
            Assert.AreEqual(4, Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name.StartsWith("Coaster ")), "four ingredient coasters");
            yield return null;
        }

        // ------------------------------------------------------------------ W, T1: hold shows the prompt, Enter loads the world

        [UnityTest]
        public IEnumerator Hold_ShowsPrompt_NoWorldUntilEnter()
        {
            yield return Hold();
            yield return WaitFor(() => m_Menu.PromptShown, 1f, "Enter prompt while holding");
            Assert.IsFalse(m_Menu.TonesShown, "no tone panel in the boutique");
            yield return Wait(2f);
            Assert.AreEqual(PerfumeWorldManager.State.Entrance, m_Worlds.Current, "holding alone never enters");
            Assert.IsFalse(m_Session.Entered);

            yield return Let(m_HandA, Grab(m_Bottle));
            yield return WaitFor(() => !m_Menu.PromptShown, 1f, "prompt goes when the bottle is let go");
            yield return WaitFor(() => m_Bottle.IsHome, 3f, "floats back to its riser");
            Assert.IsNull(m_Session.Active);
        }

        /// <summary>Phase 6.6: the prompt covered the top of the perfume card. Checked at the start spot, short to tall visitors.</summary>
        [UnityTest]
        public IEnumerator Prompt_LeavesThePerfumeCardFree([Values(1.45f, 1.6f, 1.8f)] float eyes)
        {
            var head = Camera.main.transform;
            foreach (var driver in head.GetComponents<Behaviour>().Where(b => b.GetType().Name == "TrackedPoseDriver"))
                driver.enabled = false;
            // A participant's boutique has one bottle, 14 cm left of the middle; this one shows all four, so stand before this one.
            head.SetPositionAndRotation(new Vector3(m_Bottle.transform.position.x + 0.14f, eyes, 0f), Quaternion.Euler(20f, 0f, 0f));
            yield return Hold();
            yield return WaitFor(() => m_Menu.PromptShown, 1f, "Enter prompt while holding");
            // The highest corner of the card and the lowest of the prompt, in degrees above eye level.
            float[] Heights(Component canvas)
            {
                var corners = new Vector3[4];
                ((RectTransform)canvas.transform).GetWorldCorners(corners);
                return corners.Select(c => Mathf.Asin((c - head.position).normalized.y) * Mathf.Rad2Deg).ToArray();
            }

            var prompt = m_Menu.EnterButton.GetComponentInParent<Canvas>();
            // The card on the table, not its copy beside the prompt.
            var card = Object.FindObjectsByType<SpecCardView>(FindObjectsSortMode.None).Single(c => c.Profile == m_Bottle.Profile && !c.transform.IsChildOf(prompt.transform)).GetComponentInParent<Canvas>();
            Assert.Greater(Heights(prompt).Min(), Heights(card).Max() + 1f, "the prompt stands over the card");
            Assert.Less(Heights(prompt).Max(), 12f, "without looking up");
        }

        [UnityTest]
        public IEnumerator Enter_LoadsWorldAdditively_HidesEntranceAndOtherBottles()
        {
            yield return Hold();
            yield return WaitFor(() => m_Menu.PromptShown, 1f, "Enter prompt");
            m_Menu.EnterButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.Entering || m_Worlds.Current == PerfumeWorldManager.State.InWorld, 5f, "world starts loading");
            Assert.AreEqual(1, PerfumeWorldManager.CountLoadedWorlds(), "the world is loaded additively");
            Assert.IsTrue(SceneManager.GetSceneByPath(ScenePath).isLoaded, "the entrance stays loaded");
            Assert.AreEqual(m_Bottle.Profile.worldScenePath, SceneManager.GetActiveScene().path, "the world's own sky, fog and ambient light count");
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.InWorld, m_Worlds.EnterSeconds + 2f, "in the world after T1");
            yield return WaitFor(() => !ShowroomLoaded(), 5f, "the showroom is unloaded after T1");
            Assert.IsNull(TableTop());
            Assert.IsTrue(m_Bottle.IsHeld, "the bottle stays in hand");
            Assert.IsNotNull(m_Worlds.Rig, "world rig found");
            Assert.AreEqual(m_Bottle.Profile.worldScenePath, m_Worlds.LoadedWorld.path);
            Assert.IsTrue(m_Session.WorldReturn.socketActive, "the return rock's socket is live in the world");
            CollectionAssert.AreEqual(new[] { m_Bottle }, Bottles(), "only the visitor's bottle came along");
            Assert.IsTrue(m_Menu.TonesShown, "tone panel at the side");
            Assert.IsFalse(m_Menu.PromptShown, "prompt gone");
        }

        // ------------------------------------------------------------------ M, B: tone buttons drive the spawn groups

        [UnityTest]
        public IEnumerator ToneButtons_SwitchLayers_NoTimer()
        {
            yield return HoldAndEnter();
            yield return Wait(1.6f);
            Assert.AreEqual(0, m_Session.Layer, "starts on the top tone");
            var reveal = Shader.GetGlobalVector(Reveal);
            Assert.Greater(reveal.x, 0.5f, "top group revealed");
            Assert.AreEqual(0f, reveal.y, 0.001f, "heart group hidden");

            Time.timeScale = 4f;
            yield return Wait(24f);
            Time.timeScale = 1f;
            Assert.AreEqual(0, m_Session.Layer, "holding longer no longer changes the tone");

            m_Menu.ToneButton(1).onClick.Invoke();
            Assert.AreEqual(1, m_Session.Layer, "heart chosen");
            yield return Wait(1.6f);
            Assert.Greater(Shader.GetGlobalVector(Reveal).y, 0.99f, "heart group revealed");
            Assert.AreEqual(0f, Shader.GetGlobalVector(Reveal).z, 0.001f, "base still hidden");

            m_Menu.ToneButton(2).onClick.Invoke();
            Assert.AreEqual(2, m_Session.Layer, "base chosen");
            yield return Wait(1.6f);
            var all = Shader.GetGlobalVector(Reveal);
            Assert.Greater(Mathf.Min(all.x, all.y, all.z), 0.99f, "base shows the whole world");

            m_Menu.ToneButton(0).onClick.Invoke();
            Assert.AreEqual(0, m_Session.Layer, "back to top");
            yield return Wait(1.6f);
            var back = Shader.GetGlobalVector(Reveal);
            Assert.Greater(back.x, 0.99f);
            Assert.Less(Mathf.Max(back.y, back.z), 0.01f, "heart and base fade away again");
        }

        // ------------------------------------------------------------------ T2: only the back button leaves

        [UnityTest]
        public IEnumerator PutOnRock_StaysInWorld_BackSendsBottleToTable()
        {
            yield return HoldAndEnter();
            m_Manager.SelectExit((IXRSelectInteractor)m_HandA, Grab(m_Bottle));
            m_Manager.SelectEnter((IXRSelectInteractor)m_Session.WorldReturn, Grab(m_Bottle));
            yield return null;
            yield return null;
            Assert.IsTrue(m_Bottle.IsAway, "resting on the rock");
            yield return Wait(2f);
            Assert.AreEqual(PerfumeWorldManager.State.InWorld, m_Worlds.Current, "putting the bottle down keeps the world");
            Assert.IsTrue(m_Session.Entered);
            Assert.IsTrue(m_Menu.TonesShown, "the tone panel stays");
            Assert.IsFalse(m_Menu.PromptShown, "no Enter prompt inside a world");

            m_Menu.ToneButton(1).onClick.Invoke();
            Assert.AreEqual(1, m_Session.Layer, "tones still switch with the bottle down");

            m_Menu.LeaveButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.Entrance, m_Worlds.ExitSeconds + 6f, "back in the entrance");
            Assert.AreEqual(0, PerfumeWorldManager.CountLoadedWorlds(), "world unloaded");
            Assert.IsNotNull(TableTop(), "the showroom is back");
            Assert.AreEqual(ScenePath, SceneManager.GetActiveScene().path, "with its own lighting settings");
            Assert.IsTrue(Bottles().Length == 4 && Bottles().All(b => b.IsShown), "every bottle back on show, each once");
            yield return WaitFor(() => m_Bottle.IsHome, 3f, "the bottle floats back to its riser");
            Assert.IsNull(m_Session.Active);
            Assert.IsFalse(m_Session.WorldReturn.socketActive, "rock socket off in the boutique");
        }

        [UnityTest]
        public IEnumerator Drop_FloatsToRock_StaysInWorld_PickUpAgain()
        {
            yield return HoldAndEnter();
            yield return Let(m_HandA, Grab(m_Bottle));
            Assert.IsFalse(m_Bottle.IsHeld);
            Assert.IsTrue(m_Bottle.IsReturning, "a dropped bottle starts its return");
            yield return WaitFor(() => m_Bottle.IsAway, 3f, "floated onto the rock");
            yield return Wait(1.5f);
            Assert.AreEqual(PerfumeWorldManager.State.InWorld, m_Worlds.Current, "the world stays");
            Assert.IsTrue(m_Session.Entered);

            yield return Hold();
            Assert.IsTrue(m_Bottle.IsHeld, "picked up again from the rock");
            Assert.AreEqual(PerfumeWorldManager.State.InWorld, m_Worlds.Current);
            Assert.IsFalse(m_Menu.PromptShown, "no Enter prompt inside a world");
        }

        [UnityTest]
        public IEnumerator BackButton_EmptiesTheHand_BottleGoesHome_PickUpBringsThePromptAgain()
        {
            yield return HoldAndEnter();
            m_Menu.ToneButton(2).onClick.Invoke();
            m_Menu.LeaveButton.onClick.Invoke();
            Assert.IsFalse(m_Session.Entered);
            Assert.IsFalse(m_Bottle.IsHeld, "the hand is emptied at once");
            Assert.IsTrue(m_Bottle.IsFrozen, "the bottle hangs still where the hand left it");
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.Entrance, m_Worlds.ExitSeconds + 6f, "back in the entrance");
            Assert.AreEqual(-1, m_Session.Layer, "no tone in the boutique");
            yield return WaitForBottleHome();
            Assert.IsFalse(m_Menu.PromptShown, "no Enter prompt while the bottle rests");

            yield return Hold();
            yield return WaitFor(() => m_Menu.PromptShown, 1f, "Enter prompt again");
            Assert.IsFalse(m_Menu.TonesShown);

            m_Menu.EnterButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.InWorld, 8f, "enters again");
            Assert.AreEqual(0, m_Session.Layer, "starts on top again");
        }

        // ------------------------------------------------------------------ Scaling: one world at a time

        [UnityTest]
        public IEnumerator TwoProfiles_NeverLoadTwoWorlds()
        {
            var a = Dummy("Dummy A", m_Bottle.Profile.worldScenePath);
            var b = Dummy("Dummy B", TemplateWorld);
            var peak = 0;
            IEnumerator Watch(float seconds)
            {
                var end = Time.time + seconds;
                while (Time.time < end)
                {
                    peak = Mathf.Max(peak, PerfumeWorldManager.CountLoadedWorlds());
                    yield return null;
                }
            }

            m_Worlds.Enter(b);
            yield return Watch(0.4f);
            m_Worlds.Enter(a);
            yield return Watch(m_Worlds.EnterSeconds * 2f + 8f);
            Assert.AreEqual(PerfumeWorldManager.State.InWorld, m_Worlds.Current);
            Assert.AreSame(a, m_Worlds.ActiveProfile, "the last perfume asked for wins");
            Assert.AreEqual(a.worldScenePath, m_Worlds.LoadedWorld.path);
            m_Worlds.Exit();
            yield return Watch(m_Worlds.ExitSeconds + 6f);
            Assert.LessOrEqual(peak, 1, "never two worlds at once");
            Assert.LessOrEqual(m_Worlds.MaxWorldsLoaded, 1);
            Assert.AreEqual(0, PerfumeWorldManager.CountLoadedWorlds());
            Object.Destroy(a);
            Object.Destroy(b);
        }

        PerfumeProfile Dummy(string name, string world)
        {
            var p = Object.Instantiate(m_Bottle.Profile);
            p.name = name;
            p.displayName = name;
            p.worldScenePath = world;
            return p;
        }

        // ------------------------------------------------------------------ Cap and spray

        [UnityTest]
        public IEnumerator Cap_ComesOff_SnapsBackWithin2cm_ElseFallsAndStaysOff()
        {
            var cap = m_Bottle.Cap;
            var capGrab = cap.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            yield return Hold();
            yield return Wait(0.2f);

            // Second hand right at the seat: released within 2 cm it snaps straight back on.
            m_HandB.transform.position = cap.Seat.position + Vector3.up * 0.01f;
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, capGrab);
            yield return null;
            Assert.IsFalse(cap.IsOn, "cap off while held");
            cap.transform.SetPositionAndRotation(cap.Seat.position + Vector3.up * 0.015f, cap.Seat.rotation * Quaternion.Euler(0f, 70f, 10f));
            yield return Let(m_HandB, capGrab);
            Assert.IsTrue(cap.IsOn, "snaps on within 2 cm and upright (turning about its own axis does not matter)");
            Assert.Less(Vector3.Distance(cap.transform.position, cap.Seat.position), 0.001f);
            Assert.Less(Quaternion.Angle(cap.transform.rotation, cap.Seat.rotation), 0.5f, "turned straight onto the seat");

            // Close enough but tipped over (60 degrees): it does not reattach.
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, capGrab);
            yield return null;
            cap.transform.SetPositionAndRotation(cap.Seat.position + Vector3.up * 0.01f, cap.Seat.rotation * Quaternion.Euler(60f, 0f, 0f));
            yield return Let(m_HandB, capGrab);
            Assert.IsFalse(cap.IsOn, "a tipped cap does not snap on");
            yield return WaitFor(() => cap.IsLoose, 1f, "it slides off beside the bottle, then falls");
            Assert.IsFalse(cap.IsOn, "still off");
            cap.SnapOn();
            yield return null;

            // Released away from the seat it does not snap or float back: it is a loose, falling object with no parent.
            m_HandB.transform.position = cap.Seat.position + new Vector3(-0.3f, 0.1f, 0f);
            m_Manager.SelectEnter((IXRSelectInteractor)m_HandB, capGrab);
            // XRI eases a grabbed object onto the hand over about 0.15 s: let go only once the hand has it.
            yield return WaitFor(() => Vector3.Distance(cap.transform.position, m_HandB.transform.position) < 0.005f, 1f, "the cap follows hand B");
            var released = cap.transform.position;
            yield return Let(m_HandB, capGrab);
            Assert.IsFalse(cap.IsOn, "released away from the seat it stays off");
            Assert.IsTrue(cap.IsLoose, "a dynamic body once let go");
            Assert.IsNull(cap.transform.parent, "not parented back to the bottle");
            Assert.Less(Vector3.Distance(released, cap.transform.position), 0.01f, "it starts falling from where the hand left it");
            yield return Wait(0.5f);
            Assert.IsFalse(cap.IsOn, "no snap-back");
            Assert.Less(cap.transform.position.y, released.y - 0.02f, "it falls");
        }

        [UnityTest]
        public IEnumerator Spray_OnlyWithTheCapOff_OncePer06Seconds()
        {
            var mist = m_Bottle.GetComponentInChildren<ParticleSystem>();
            Assert.IsTrue(Bottles().All(b => b.SprayRequiresCapOff), "every bottle on the table needs its cap off to spray");
            yield return Hold();
            Assert.IsTrue(m_Bottle.Cap.IsOn);
            Grab(m_Bottle).activated.Invoke(new ActivateEventArgs { interactorObject = m_HandA, interactableObject = Grab(m_Bottle) });
            yield return null;
            Assert.AreEqual(0, mist.particleCount, "no mist with the cap on");
            Assert.IsFalse(m_Bottle.Spray(), "no spray while the cap is on");

            ParkCap();
            Grab(m_Bottle).activated.Invoke(new ActivateEventArgs { interactorObject = m_HandA, interactableObject = Grab(m_Bottle) });
            yield return null;
            Assert.Greater(mist.particleCount, 0, "mist burst with the cap off");
            Assert.LessOrEqual(mist.particleCount, 150);
            Assert.IsFalse(m_Bottle.Spray(), "a second puff within 0.6 s is ignored");
            yield return Wait(1.6f);
            Assert.AreEqual(0, mist.particleCount, "mist gone within 1.5 s");
        }

        [UnityTest]
        public IEnumerator Particles_StayWithinBudget_ThroughEveryLayer()
        {
            var peak = 0;
            yield return HoldAndEnter();
            ParkCap();
            Time.timeScale = 4f;
            for (var layer = 0; layer < 3; layer++)
            {
                var puffs = 0;
                m_Menu.ToneButton(layer).onClick.Invoke();
                var end = Time.time + 8f;
                while (Time.time < end)
                {
                    if (Time.frameCount % 30 == 0 && m_Bottle.Spray())
                        puffs++;
                    peak = Mathf.Max(peak, Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Sum(p => p.particleCount));
                    yield return null;
                }

                Assert.Greater(puffs, 0, $"tone {layer}: the bottle really sprayed");
            }

            Assert.AreEqual(2, m_Session.Layer);
            Debug.Log($"[Perfume] Peak particles on screen during the test: {peak}");
            Assert.LessOrEqual(peak, 800);
        }

        // ------------------------------------------------------------------ Stills for the status page

        /// <summary>Renders stills of the entrance, the table, the prompt, the dissolve, each tone and the tone panel to Docs/stills.</summary>
        [UnityTest, Explicit("Rewrites Docs/stills; run by name when the stills need updating")]
        public IEnumerator CaptureStills()
        {
            var camera = Object.FindFirstObjectByType<XROrigin>().Camera;
            var x = m_Bottle.transform.position.x;
            Directory.CreateDirectory("Docs/stills");
            yield return Wait(1f);
            Shoot(camera, "warmup", new Vector3(0f, 1.6f, -0.2f), 14f, 0f);
            File.Delete("Docs/stills/warmup.jpg");
            yield return Wait(0.3f);
            Shoot(camera, "1_entrance", new Vector3(0f, 1.6f, -0.9f), 16f, 0f, 75f);
            Shoot(camera, "2_table", new Vector3(x + 0.12f, 1.22f, 0.32f), 34f, 0f);
            Shoot(camera, "2b_bottle", new Vector3(x, 1.06f, 0.6f), 8f, 0f, 30f);
            Shoot(camera, "2c_empty_slot", new Vector3(BottleNamed("Perfume 2").transform.position.x + 0.12f, 1.22f, 0.32f), 34f, 0f);

            Pose(camera, new Vector3(x, 1.6f, 0.1f), 10f, 0f);
            yield return Hold();
            yield return Wait(0.5f);
            Shoot(camera, "2d_prompt", new Vector3(x, 1.6f, 0.1f), 10f, 0f);

            m_Menu.EnterButton.onClick.Invoke();
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.Entering, 5f, "entering");
            yield return Wait(m_Worlds.EnterSeconds * 0.45f);
            Shoot(camera, "3_dissolve", new Vector3(0f, 1.6f, -0.2f), 10f, 0f);
            yield return WaitFor(() => m_Worlds.Current == PerfumeWorldManager.State.InWorld, 4f, "in the world");
            yield return Wait(3f);
            Shoot(camera, "4_top_dawn", new Vector3(0f, 1.6f, -0.2f), 6f, 0f);
            Shoot(camera, "4b_top_flowers", new Vector3(0f, 1.6f, -0.2f), 22f, 40f);
            Pose(camera, new Vector3(0f, 1.6f, -0.2f), 12f, -30f);
            yield return Wait(0.5f);
            Shoot(camera, "4c_tone_panel", new Vector3(0f, 1.6f, -0.2f), 12f, -30f);

            m_Menu.ToneButton(1).onClick.Invoke();
            yield return Wait(3f);
            Shoot(camera, "5_heart_midday", new Vector3(0f, 1.6f, -0.2f), 6f, 0f);
            Shoot(camera, "5b_heart_side", new Vector3(0f, 1.6f, -0.2f), 14f, -50f);

            m_Menu.ToneButton(2).onClick.Invoke();
            yield return Wait(3f);
            Shoot(camera, "6_base_sunset", new Vector3(0f, 1.6f, -0.2f), 6f, 0f);
            Shoot(camera, "6b_base_west", new Vector3(0f, 1.6f, -0.2f), 4f, -100f);
        }

        static void Pose(Camera camera, Vector3 position, float pitch, float yaw) =>
            camera.transform.SetPositionAndRotation(position, Quaternion.Euler(pitch, yaw, 0f));

        static void Shoot(Camera camera, string name, Vector3 position, float pitch, float yaw, float fov = 0f)
        {
            // Without a headset the tracked pose driver does not move the camera; place it by hand.
            Pose(camera, position, pitch, yaw);
            var previousFov = camera.fieldOfView;
            if (fov > 0f)
                camera.fieldOfView = fov;
            var target = new RenderTexture(1280, 960, 24);
            var previous = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes($"Docs/stills/{name}.jpg", image.EncodeToJPG(88));
            RenderTexture.active = null;
            camera.targetTexture = previous;
            camera.fieldOfView = previousFov;
            Object.Destroy(image);
            Object.Destroy(target);
        }
    }
}
