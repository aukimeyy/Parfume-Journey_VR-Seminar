#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Perfume;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Performance.Tests
{
    public partial class WorldReview
    {
        /// <summary>Every page of the post-survey as the visitor sees it in the boutique, the second row answered.</summary>
        [UnityTest, Explicit("Writes pictures; run by name"), Timeout(1800000)]
        public IEnumerator Capture_Survey()
        {
            var folder = Setting("PERFUME_REVIEW_DIR", "Docs/review/latest");
            Directory.CreateDirectory(folder);
            yield return Begin();
            var session = Object.FindFirstObjectByType<PerfumeSession>();
            Assert.IsTrue(m_Visit.Begin("T01", 2, out var message), message);
            yield return WaitFor(() => session.Worlds.Current == PerfumeWorldManager.State.Entrance, "the showroom");
            m_Frame = new Texture2D(k_Width, k_Height, TextureFormat.RGBA32, false);
            var survey = Object.FindFirstObjectByType<PostSurveyPanel>(FindObjectsInactive.Include);
            survey.Open();
            yield return Seconds(0.5f);
            Capture();
            Shoot(folder, "survey_0_intro");
            survey.GetComponentsInChildren<Button>(true).Single(b => b.name == "Start Button").onClick.Invoke();
            for (var page = 0; page < PostSurveyItems.Pages.Count; page++)
            {
                survey.Choose(1, 2);
                yield return Seconds(0.5f);
                Capture();
                Shoot(folder, $"survey_{page + 1}");
                for (var row = 0; row < PostSurveyItems.Pages[page].Count; row++)
                    survey.Choose(row, 0);
                survey.Next();
            }
        }
    }
}
#endif
