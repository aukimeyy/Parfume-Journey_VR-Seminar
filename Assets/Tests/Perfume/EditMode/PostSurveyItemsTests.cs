using System.Linq;
using NUnit.Framework;

namespace Perfume.Tests
{
    /// <summary>The post-survey's question list: codes the analysis relies on, and the scales.</summary>
    public class PostSurveyItemsTests
    {
        [Test]
        public void Codes_AreUniqueAndComplete()
        {
            var codes = PostSurveyItems.All.Select(i => i.Code).ToList();
            CollectionAssert.AllItemsAreUnique(codes);
            var expected = new[]
            {
                "pi_1", "pi_2", "pi_3", "fit", "ing_like", "pleasure", "wtb_1", "wtb_2", "wtb_3", "att_1", "att_2", "att_3",
                "ipq_g1", "ipq_sp", "ipq_inv", "ipq_real", "vrsq_post_1", "vrsq_post_2", "vrsq_post_3", "vrsq_post_4",
                "vrsq_post_5", "vrsq_post_6", "vrsq_post_7", "vrsq_post_8", "vrsq_post_9", "nausea_post",
            };
            CollectionAssert.AreEqual(expected, codes);
        }

        [Test]
        public void RatingItems_RunFrom1To7_SymptomsFrom0To3()
        {
            foreach (var item in PostSurveyItems.All)
            {
                var symptom = item.Code.StartsWith("vrsq") || item.Code.StartsWith("nausea");
                Assert.AreEqual(symptom ? 4 : 7, item.Options.Length, item.Code);
                Assert.AreEqual(symptom ? 0 : 1, item.Value(0), item.Code);
                Assert.AreEqual(symptom ? 3 : 7, item.Value(item.Options.Length - 1), item.Code);
                Assert.LessOrEqual(item.Options.Length, PostSurveyItems.MaxOptions, item.Code);
                Assert.IsNotEmpty(item.Question, item.Code);
                if (!symptom)
                {
                    Assert.IsNotEmpty(item.LowLabel, item.Code);
                    Assert.IsNotEmpty(item.HighLabel, item.Code);
                }
            }
        }
    }
}
