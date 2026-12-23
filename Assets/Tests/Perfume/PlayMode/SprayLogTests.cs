using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume.Tests
{
    /// <summary>Phase 6.1: a spray's row in the session file says how the bottle was pressed.</summary>
    public class SprayLogTests : PerfumeRoomFixture
    {
        /// <summary>The file's rows, split into fields, without the header.</summary>
        string[][] Rows()
        {
            using var reader = new StreamReader(new FileStream(m_Log.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
            return reader.ReadToEnd().Split('\n').Where(l => l.Length > 0).Skip(1).Select(l => l.Split(',')).ToArray();
        }

        [UnityTest]
        public IEnumerator AFreeFingertip_WritesOtherHand_AndNoOtherRowHasADetail([Values] HandSide holding)
        {
            OnRigHand(holding, m_HandA);
            var presser = OnRigHand(OtherSide(holding), m_HandB);
            ParkCap();
            yield return Hold();
            yield return Wait(0.8f);
            Assert.AreEqual(0, Rows().Count(r => r[1] == "spray"), "nothing pressed yet");

            var top = m_Bottle.GetComponentInChildren<PressToSpray>().transform.position + Vector3.up * 0.006f;
            var tip = new GameObject("Test Fingertip").AddComponent<XRPokeInteractor>();
            tip.transform.SetParent(presser.transform, true);
            yield return Press(tip.transform, top + Vector3.up * 0.05f, top - Vector3.up * 0.009f);
            yield return Wait(0.1f);

            var rows = Rows();
            Assert.IsTrue(rows.All(r => r.Length == 5), "five fields in every row");
            var spray = rows.Single(r => r[1] == "spray");
            Assert.AreEqual("Mojave Ghost", spray[2]);
            Assert.AreEqual("other_hand", spray[4]);
            Assert.IsTrue(rows.Where(r => r[1] != "spray").All(r => r[4].Length == 0), "empty in every other row");
            Object.Destroy(tip.gameObject);
        }

        /// <summary>Moves a fingertip down at 0.15 m/s, a little every frame as a tracked hand does.</summary>
        static IEnumerator Press(Transform tip, Vector3 from, Vector3 to)
        {
            tip.position = from;
            yield return null;
            yield return null;
            var seconds = Vector3.Distance(from, to) / 0.15f;
            for (var t = 0f; t < seconds;)
            {
                t = Mathf.Min(seconds, t + Time.unscaledDeltaTime);
                tip.position = Vector3.Lerp(from, to, t / seconds);
                yield return null;
            }
        }
    }
}
