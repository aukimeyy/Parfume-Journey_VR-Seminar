using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perfume
{
    /// <summary>
    /// The root of the showroom scene: its room, table, lights, labels and bottles. Core loads it next to the
    /// rig and fades it in and out. It starts faded out, because it also loads behind a world when the visitor
    /// goes back. Pressing Play in this scene alone opens Core, which brings the showroom back.
    /// </summary>
    public class Showroom : MonoBehaviour
    {
        public const string ScenePath = "Assets/Scenes/PerfumeRoom.unity";

        [SerializeField, Tooltip("Roots whose labels and cards fade with the room.")] Transform[] m_Roots;
        [SerializeField] Light[] m_Lights;
        [SerializeField] MoodController m_Mood;
        [SerializeField] PerfumeBottle[] m_Bottles;

        readonly List<CanvasGroup> m_Canvases = new List<CanvasGroup>();
        float[] m_LightIntensity;

        public MoodController Mood => m_Mood;
        public PerfumeBottle[] Bottles => m_Bottles;

        void Awake()
        {
            if (SessionManager.Instance == null)
            {
                SceneManager.LoadScene(SessionManager.ScenePath);
                return;
            }

            foreach (var root in m_Roots)
            {
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                {
                    if (!canvas.TryGetComponent<CanvasGroup>(out var group))
                        group = canvas.gameObject.AddComponent<CanvasGroup>();
                    m_Canvases.Add(group);
                }
            }

            m_LightIntensity = new float[m_Lights.Length];
            for (var i = 0; i < m_Lights.Length; i++)
                m_LightIntensity[i] = m_Lights[i].intensity;
            SetVisible(0f);
        }

        /// <summary>Fades the lights and labels (0 gone, 1 there); the surfaces dissolve in their shaders.</summary>
        public void SetVisible(float visible)
        {
            for (var i = 0; i < m_Lights.Length; i++)
                m_Lights[i].intensity = m_LightIntensity[i] * visible;
            foreach (var group in m_Canvases)
                group.alpha = visible;
        }

        public void ShowBottles(bool shown)
        {
            foreach (var bottle in m_Bottles)
            {
                if (bottle != null)
                    bottle.SetShown(shown);
            }
        }
    }
}
