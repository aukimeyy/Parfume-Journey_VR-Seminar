#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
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
        /// Phase 6.2: a video of all 13 ingredients, each picked up once, turned and let go: the four on the boutique table,
        /// then the nine in the world. Also a still of each in the hand, and the list of their grab boxes (boxes.md).
        /// </summary>
        [UnityTest, Explicit("Writes an MP4, stills and a list; run by name"), Timeout(1800000)]
        public IEnumerator Record_Ingredients()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return Begin();
            StartVideo(Path.Combine(folder, "every_ingredient.mp4"));
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            var menu = Object.FindFirstObjectByType<PerfumeMenu>();
            var manager = Object.FindFirstObjectByType<XRInteractionManager>();
            Assert.IsTrue(m_Visit.Begin("T01", 2, out var message), message);
            yield return FilmUntil(() => session.Worlds.Current == PerfumeWorldManager.State.Entrance, "the showroom");

            var hand = new GameObject("Review Hand B").transform;
            // It outlives the boutique, whose scene is the active one before ENTER.
            Object.DontDestroyOnLoad(hand.gameObject);
            hand.gameObject.AddComponent<SphereCollider>().isTrigger = true;
            var interactor = hand.gameObject.AddComponent<XRDirectInteractor>();
            var boxes = new List<string> { "| Where | Item | Size (mm, wide x high x deep) | Boxes |", "|---|---|---|---|" };
            var number = 0;

            IEnumerator Show(BaseIngredient item, string where)
            {
                var toItem = Quaternion.LookRotation(item.Centre - m_Camera.transform.position).eulerAngles;
                yield return Film(0.8f, Mathf.DeltaAngle(0f, toItem.y), Mathf.DeltaAngle(0f, toItem.x));
                boxes.Add($"| {where} | {item.name} | {SizeOf(item)} | {item.GetComponents<BoxCollider>().Length} |");
                hand.SetPositionAndRotation(item.Centre, Quaternion.identity);
                yield return Film(0.1f);
                var grab = item.GetComponent<XRGrabInteractable>();
                manager.SelectEnter((IXRSelectInteractor)interactor, grab);
                Assert.IsTrue(item.IsHeld, $"{item.name} is in the hand");
                var from = hand.position;
                var to = m_Camera.transform.position + Quaternion.Euler(0f, m_Yaw, 0f) * new Vector3(-0.05f, -0.22f, 0.45f);
                for (var i = 1; i <= 45; i++)
                {
                    hand.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, i / 20f));
                    hand.rotation = Quaternion.Euler(0f, 60f * Mathf.Sin(Mathf.PI * i / 45f), 0f);
                    yield return FilmFrame();
                }

                if (where != "boutique")
                    yield return FilmUntil(() => item.CardReady, "its card");
                yield return Film(0.8f);
                Shoot(folder, $"{++number:00}_{where}_{item.name.ToLowerInvariant().Replace(' ', '_')}");
                manager.SelectExit((IXRSelectInteractor)interactor, grab);
                yield return FilmUntil(() => item.IsHome, $"{item.name} back in its place");
            }

            BaseIngredient[] Now() => Object.FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None).Where(i => i.CanTake).OrderBy(i => i.transform.position.x).ToArray();
            yield return Film(0.5f, 0f, 25f);
            var table = Now();
            Assert.AreEqual(4, table.Length, "four on the table");
            foreach (var item in table)
                yield return Show(item, "boutique");

            Grab(session.Assigned);
            yield return Film(1f, 0f, 10f);
            menu.EnterButton.onClick.Invoke();
            yield return FilmUntil(() => session.Worlds.Current == PerfumeWorldManager.State.InWorld, "the world");
            for (var tone = 0; tone < 3; tone++)
            {
                if (tone > 0)
                    menu.ToneButton(tone).onClick.Invoke();
                yield return Film(2f, 20f, 30f);
                Shoot(folder, $"tone_{tone + 1}_before");
                foreach (var item in Now())
                    yield return Show(item, new[] { "dawn", "midday", "sunset" }[tone]);
            }

            File.WriteAllLines(Path.Combine(folder, "boxes.md"), boxes);
            Assert.AreEqual(13, number, "every ingredient once");
        }

        /// <summary>The size of an item along its own axes, lying as it stands, in millimetres.</summary>
        static string SizeOf(BaseIngredient item)
        {
            var all = item.GetComponents<BoxCollider>();
            var reach = new Bounds(all[0].center, all[0].size);
            foreach (var box in all)
                reach.Encapsulate(new Bounds(box.center, box.size));
            var size = Vector3.Scale(reach.size, item.transform.lossyScale) * 1000f;
            return $"{size.x:0} x {size.y:0} x {size.z:0}";
        }
    }
}
#endif
