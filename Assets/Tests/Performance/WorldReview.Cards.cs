#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Perfume;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;

namespace Performance.Tests
{
    public partial class WorldReview
    {
        /// <summary>
        /// Phase 6.3: every card in every tone, for three eye heights, with the item in the left and in the right hand:
        /// what it covers as the eyes see it (cards.csv, one row per overlap; "cards" counts the cards shown at once), and a
        /// still of each at 1.6 m.
        /// </summary>
        [UnityTest, Explicit("Writes pictures and a table; run by name"), Timeout(1800000)]
        public IEnumerator Capture_Cards()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return StandInMojave();
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            var manager = Object.FindFirstObjectByType<XRInteractionManager>();
            var paper = Object.FindFirstObjectByType<TestPaper>();
            var bottle = session.Assigned;
            var hands = new[] { ReviewHand("Card Hand Left"), ReviewHand("Card Hand Right") };
            // Dropped, the cap would float back onto the bottle: a third hand keeps it.
            var capHand = ReviewHand("Card Cap Hand");
            capHand.transform.position = new Vector3(-0.6f, 1.2f, -0.4f);
            var rows = new List<string> { "case,tone,eye_m,hand,cards,card,covers,degrees,from_its_thing" };
            var tone = 0;

            Vector3 At(int side, float eyes) => new Vector3(side == 0 ? -0.16f : 0.16f, eyes - 0.3f, 0.42f);

            IEnumerator Look(string what, int side, float eyes, Object own)
            {
                m_Camera.transform.SetPositionAndRotation(Vector3.up * eyes, Quaternion.Euler(32f, side == 0 ? -8f : 12f, 0f));
                yield return Still(1f);
                var shown = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.enabled && (c.GetComponent<IngredientCard>() || c.GetComponent<SprayHintCard>())).ToArray();
                var things = Things(session, paper, bottle, tone);
                foreach (var card in shown)
                    things.Add((card.name, card, Seen(Corners(card), Vector3.up * eyes)));
                // How far from the thing one looks at the furthest corner of its card is.
                var middle = own is BaseIngredient ingredient ? ingredient.Centre : own is PerfumeBottle ? bottle.transform.position + Vector3.up * 0.06f : paper.transform.position;
                var away = shown.Length == 0 ? 0f : Corners(shown[0]).Max(c => Vector3.Angle(c - Vector3.up * eyes, middle - Vector3.up * eyes));
                var found = 0;
                foreach (var card in shown)
                {
                    var rect = Seen(Corners(card), Vector3.up * eyes);
                    foreach (var (name, thing, area) in things.Where(t => t.thing != card))
                    {
                        var deep = -Gap(rect, area);
                        if (deep <= 0.05f)
                            continue;
                        rows.Add(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5},{6},{7:0.0},{8:0}", what, k_ToneFiles[tone], eyes, side == 0 ? "left" : "right",
                            shown.Length, card.name, thing == own ? name + " (its own)" : name, deep, away));
                        found++;
                    }
                }

                if (found == 0)
                    rows.Add(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5},nothing,0,{6:0}", what, k_ToneFiles[tone], eyes, side == 0 ? "left" : "right", shown.Length, shown.Length > 0 ? shown[0].name : "none", away));
                if (Mathf.Approximately(eyes, k_EyeHeight))
                {
                    Capture();
                    Shoot(folder, $"{k_ToneFiles[tone]}_{what}_{(side == 0 ? "left" : "right")}".ToLowerInvariant().Replace(' ', '_'));
                }
            }

            IEnumerator Take(int side, XRGrabInteractable thing, Vector3 at)
            {
                hands[side].transform.SetPositionAndRotation(thing.transform.position, Quaternion.identity);
                yield return Frames(3);
                manager.SelectEnter((IXRSelectInteractor)hands[side], thing);
                hands[side].transform.position = at;
                yield return Still(0.4f);
            }

            IEnumerator Drop(int side)
            {
                while (hands[side].hasSelection)
                    manager.SelectExit((IXRSelectInteractor)hands[side], hands[side].firstInteractableSelected);
                yield return Still(0.2f);
            }

            for (tone = 0; tone < 3; tone++)
            {
                session.ChooseLayer(tone);
                yield return Still(4f);
                var items = Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).Where(i => i.CanTake).OrderBy(i => i.name).ToArray();
                foreach (var side in new[] { 0, 1 })
                {
                    foreach (var item in items)
                    {
                        yield return Take(side, item.GetComponent<XRGrabInteractable>(), At(side, k_EyeHeight));
                        yield return WaitFor(() => item.CardReady, "its card");
                        foreach (var eyes in new[] { 1.45f, 1.6f, 1.8f })
                        {
                            hands[side].transform.position = At(side, eyes);
                            yield return Look(item.name, side, eyes, item);
                        }

                        yield return Drop(side);
                        yield return WaitFor(() => item.IsHome, "home");
                    }

                    // Two things: the last item in this hand, the bottle with its cap off, pointed at the strip, in the other.
                    var other = 1 - side;
                    yield return Take(other, bottle.GetComponent<XRGrabInteractable>(), At(other, k_EyeHeight));
                    foreach (var eyes in new[] { 1.45f, 1.6f, 1.8f })
                    {
                        hands[other].transform.position = At(other, eyes);
                        yield return Look("bottle cap on", other, eyes, bottle);
                    }

                    var cap = bottle.Cap;
                    yield return WaitFor(() => cap.GetComponent<XRGrabInteractable>().enabled, "the cap can come off");
                    manager.SelectEnter((IXRSelectInteractor)capHand, cap.GetComponent<XRGrabInteractable>());
                    var nozzle = bottle.GetComponentInChildren<ParticleSystem>().transform;
                    foreach (var eyes in new[] { 1.45f, 1.6f, 1.8f })
                    {
                        hands[other].transform.position += paper.transform.position - nozzle.forward * 0.14f - nozzle.position;
                        yield return Look("bottle aimed at the strip", other, eyes, bottle);
                    }

                    var last = items.Last();
                    yield return Take(side, last.GetComponent<XRGrabInteractable>(), At(side, k_EyeHeight));
                    foreach (var eyes in new[] { 1.45f, 1.6f, 1.8f })
                    {
                        hands[side].transform.position = At(side, eyes);
                        yield return Look($"aiming and holding {last.name}", side, eyes, last);
                    }

                    yield return Drop(side);
                    yield return Take(side, paper.GetComponent<XRGrabInteractable>(), Vector3.zero);
                    foreach (var eyes in new[] { 1.45f, 1.6f, 1.8f })
                    {
                        hands[side].transform.position += new Vector3(0f, eyes - 0.06f, 0.1f) - paper.transform.position;
                        yield return Look("dry strip at the face", side, eyes, bottle);
                    }

                    yield return Drop(side);
                    cap.PutBack();
                    yield return Drop(other);
                    yield return WaitFor(() => bottle.IsAway && paper.IsAtRest, "everything back");
                }

                foreach (var eyes in new[] { 1.45f, 1.6f, 1.8f })
                    yield return Look("bottle on the rock with its cap on", 1, eyes, bottle);

                if (tone == 0)
                {
                    var halves = items.Where(i => i.IngredientName == "Naseberry").ToArray();
                    yield return Take(0, halves[0].GetComponent<XRGrabInteractable>(), At(0, k_EyeHeight));
                    yield return Take(1, halves[1].GetComponent<XRGrabInteractable>(), At(1, k_EyeHeight));
                    yield return Look("a naseberry half in each hand", 1, k_EyeHeight, halves[1]);
                    yield return Drop(0);
                    yield return Drop(1);
                    yield return Still(14f);
                }
            }

            tone = 2;
            paper.Moment.Spray();
            foreach (var eyes in new[] { 1.45f, 1.6f, 1.8f })
                yield return Look("strip damp", 1, eyes, paper);
            File.WriteAllLines(Path.Combine(folder, "cards.csv"), rows);
        }

        /// <summary>Waits without aiming the camera.</summary>
        static IEnumerator Still(float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
                yield return null;
        }

        static XRDirectInteractor ReviewHand(string name)
        {
            var hand = new GameObject(name);
            Object.DontDestroyOnLoad(hand);
            hand.AddComponent<SphereCollider>().isTrigger = true;
            return hand.AddComponent<XRDirectInteractor>();
        }

        static Vector3[] Corners(Component board)
        {
            var corners = new Vector3[4];
            ((RectTransform)board.transform).GetWorldCorners(corners);
            return corners;
        }

        /// <summary>What a card should leave free: strip, bottle, tray, tone panel and everything held.</summary>
        static List<(string name, Object thing, Rect area)> Things(PerfumeSession session, TestPaper paper, PerfumeBottle bottle, int tone)
        {
            var eyes = Camera.main.transform.position;
            var things = new List<(string, Object, Rect)>
            {
                ("Strip", paper, Seen(Corners(paper.GetComponentInChildren<Renderer>()), eyes)),
                ("Bottle", bottle, Seen(bottle.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).SelectMany(Corners), eyes)),
            };
            foreach (var tray in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name == "Still Life" && r.sharedMaterial.name.EndsWith($"_{tone}")))
                things.Add(("Tray", tray, Seen(Corners(tray), eyes)));
            var panel = GameObject.Find("Tone Panel");
            if (panel != null)
                things.Add(("Tone panel", panel, Seen(Corners(panel.transform), eyes)));
            foreach (var item in Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).Where(i => i.IsHeld))
                things.Add((item.name, item, Seen(item.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).SelectMany(Corners), eyes)));
            return things;
        }
    }
}
#endif
