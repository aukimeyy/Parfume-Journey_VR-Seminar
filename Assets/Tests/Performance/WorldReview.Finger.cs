#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Perfume;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;

namespace Performance.Tests
{
    public partial class WorldReview
    {
        const float k_FingerWidth = 0.014f, k_FingerLength = 0.06f;

        TrackedHand m_RigHand;
        Transform m_Finger;
        float m_TouchedAt = float.NegativeInfinity;

        /// <summary>
        /// The stand-in hand becomes the rig's own right hand, as in the PlayMode tests: what it holds then finds that hand's
        /// one-hand press and fingertip. The hand's mesh has no joints to follow without a headset, so it stays hidden, and
        /// its own reach and ray are off.
        /// </summary>
        void UseRightHand()
        {
            var modality = Object.FindFirstObjectByType<XRInputModalityManager>(FindObjectsInactive.Include);
            Assert.IsNotNull(modality, "the rig has no input modality manager");
            modality.enabled = false;
            var root = modality.rightHand;
            root.SetActive(true);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
            foreach (var reach in root.GetComponentsInChildren<NearFarInteractor>(true))
                reach.gameObject.SetActive(false);
            // Without a headset they would report the hand as lost one frame later.
            foreach (var driver in root.GetComponentsInChildren<Behaviour>(true).Where(b => b.GetType().Name == "XRHandTrackingEvents" || b.GetType().Name == "TrackedPoseDriver"))
                driver.enabled = false;
            m_RigHand = root.GetComponent<TrackedHand>();
            Assert.IsNotNull(m_RigHand, "the rig's right hand has no TrackedHand");
            m_RigHand.OnTrackingChanged(true);
            m_Hand.SetParent(root.transform, true);
        }

        /// <summary>
        /// Films the index finger of the hand that holds the bottle: it comes down onto the nozzle, rests, presses 12 mm and
        /// comes up again. Only the finger's place is made up; the app's own <see cref="OneHandPress"/> decides that it is a press.
        /// </summary>
        IEnumerator PressTheNozzle(PerfumeBottle bottle, Action atThePuff)
        {
            var press = m_RigHand.GetComponentInChildren<OneHandPress>(true);
            Assert.IsNotNull(press, "the rig's hand has a one-hand press");
            var palm = new GameObject("Review Palm").transform;
            palm.SetParent(m_Hand, false);
            palm.position = bottle.transform.position + m_Hand.rotation * new Vector3(0.05f, 0.04f, 0f);
            var rest = palm.InverseTransformPoint(bottle.NozzleTop + Vector3.up * 0.008f);
            var sprays = press.Sprays;

            IEnumerator Move(float from, float to, float seconds)
            {
                var frames = Mathf.RoundToInt(seconds * k_Fps);
                for (var i = 1; i <= frames; i++)
                {
                    var tip = palm.TransformPoint(rest + Vector3.up * Mathf.Lerp(from, to, (float)i / frames));
                    press.SetFinger(tip, new Pose(palm.position, palm.rotation), 0.2f);
                    ShowFinger(tip, Vector3.down, m_Hand.rotation * new Vector3(-0.6f, -0.3f, 0.7f));
                    yield return FilmFrame();
                }
            }

            yield return Move(0.03f, 0f, 0.3f);
            yield return Move(0f, 0f, 0.5f);
            yield return Move(0f, -0.012f, 0.3f);
            yield return Move(-0.012f, -0.012f, 0.1f);
            Assert.AreEqual(sprays + 1, press.Sprays, $"one press, one puff (waits for {press.WaitsFor}, refused: {press.LastRefusal})");
            Assert.AreEqual(SprayMethod.OneHand, bottle.LastSprayMethod);
            atThePuff();
            yield return Move(-0.012f, 0.03f, 0.3f);
            press.LoseFinger();
            HideFinger();
            Object.Destroy(palm.gameObject);
        }

        /// <summary>Films a fingertip that touches a button and leaves it: the rig's own finger point, so the button lights up, goes down and clicks by itself.</summary>
        IEnumerator Touch(Button button)
        {
            var tip = m_RigHand.GetComponentInChildren<XRPokeInteractor>(true).transform;
            var into = button.transform.forward;
            var rect = (RectTransform)button.transform;
            var middle = rect.TransformPoint(rect.rect.center);
            var pointing = into * 0.75f + button.transform.up * 0.6f - button.transform.right * 0.25f;

            IEnumerator Move(float from, float to, float seconds)
            {
                var frames = Mathf.RoundToInt(seconds * k_Fps);
                for (var i = 1; i <= frames; i++)
                {
                    var at = middle - into * Mathf.Lerp(from, to, (float)i / frames);
                    tip.SetPositionAndRotation(at, Quaternion.LookRotation(into));
                    ShowFinger(at, into, pointing);
                    yield return FilmFrame();
                }
            }

            // A button refuses a press too soon after the last one, in real time; the film may render faster than that.
            while (Time.unscaledTime - m_TouchedAt < FingerButton.BlockSeconds)
                yield return FilmFrame();

            yield return Move(0.08f, 0.03f, 0.2f);
            // Slowly: the finger moves only a few millimetres between two frames of the film.
            yield return Move(0.03f, -0.003f, 0.35f);
            m_TouchedAt = Time.unscaledTime;
            yield return Move(-0.003f, -0.003f, 0.1f);
            yield return Move(-0.003f, 0.08f, 0.2f);
            HideFinger();
        }

        /// <summary>A button of the menu pressed without filming a finger, with its own click and look.</summary>
        static void Click(Button button)
        {
            Assert.IsTrue(button.isActiveAndEnabled && button.IsInteractable(), $"'{button.name}' can be pressed");
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        }

        /// <summary>A plain finger in place of the hidden hand: its tip touches <paramref name="contact"/>, pressing along <paramref name="press"/>.</summary>
        void ShowFinger(Vector3 contact, Vector3 press, Vector3 pointing)
        {
            if (m_Finger == null)
            {
                m_Finger = GameObject.CreatePrimitive(PrimitiveType.Capsule).transform;
                m_Finger.name = "Review Finger";
                Object.DestroyImmediate(m_Finger.GetComponent<Collider>());
                m_Finger.SetParent(m_Hand, false);
                m_Finger.localScale = new Vector3(k_FingerWidth, k_FingerLength * 0.5f, k_FingerWidth);
                var look = m_Finger.GetComponent<Renderer>();
                look.shadowCastingMode = ShadowCastingMode.Off;
                look.material.color = new Color(0.8f, 0.62f, 0.52f);
            }

            var along = pointing.normalized;
            m_Finger.gameObject.SetActive(true);
            m_Finger.SetPositionAndRotation(contact - press * (k_FingerWidth * 0.5f) - along * ((k_FingerLength - k_FingerWidth) * 0.5f), Quaternion.FromToRotation(Vector3.up, along));
        }

        void HideFinger()
        {
            if (m_Finger != null)
                m_Finger.gameObject.SetActive(false);
        }
    }
}
#endif
