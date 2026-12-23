using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Perfume
{
    /// <summary>
    /// Connects the bottles to the visit. Only the bottle of the assigned world can be picked up; the others
    /// are on display. Picking it up offers to enter its world (the menu's Enter button calls
    /// <see cref="Enter"/>); inside, the side panel picks the top, heart or base tone
    /// (<see cref="ChooseLayer"/>) and the back button returns to the boutique (<see cref="Leave"/>).
    /// Putting the bottle down in a world rests it on the rock in front of the visitor, and the world stays;
    /// once the boutique is showing again the bottle floats to its place on the table. Lives in Core; the
    /// showroom hands over its bottles each time it loads.
    /// </summary>
    public class PerfumeSession : MonoBehaviour
    {
        [SerializeField] PerfumeWorldManager m_Worlds;
        [SerializeField, Tooltip("Socket on the worlds' rock, in front of the start point, where the bottle rests; live only inside a world.")]
        XRSocketInteractor m_WorldReturn;

        MoodController m_Mood;
        PerfumeBottle m_Assigned;
        PerfumeBottle m_Active;
        float m_HoldSeconds;
        int m_Layer = -1;
        bool m_Entered;
        Coroutine m_BackToTable;
        // This visit only: PerfumeSession lives in Core, and Core is loaded anew for every visitor (SessionManager.Finish).
        readonly HashSet<string> m_PickedIngredients = new HashSet<string>();
        // The pieces of each ingredient picked up in this visit (the naseberry's two halves); reset with Core, like the above.
        readonly Dictionary<string, HashSet<string>> m_PickedParts = new Dictionary<string, HashSet<string>>();
        // Follow-up cards (the naseberry's look-around card) already shown, or given up, in this visit.
        readonly HashSet<string> m_FollowUpsDone = new HashSet<string>();
        // Ingredients that have opened in this visit (the magnolia): open for the rest of it.
        readonly HashSet<string> m_Bloomed = new HashSet<string>();
        // Responses that end when their tone is left (the magnolia's) and have ended: not again in this visit.
        readonly HashSet<string> m_ResponsesEnded = new HashSet<string>();

        /// <summary>Scene path of the world this visit leads to; set before the showroom loads.</summary>
        public string AssignedWorld { get; set; }
        /// <summary>The bottle of the assigned world. It lives in Core, so it survives every scene change.</summary>
        public PerfumeBottle Assigned => m_Assigned;
        /// <summary>The assigned bottle while it is away from its riser, else null.</summary>
        public PerfumeBottle Active => m_Active;
        public int Layer => m_Layer;
        /// <summary>The visitor pressed Enter for the active bottle and has not gone back yet.</summary>
        public bool Entered => m_Entered;
        /// <summary>The visit is over: the bottle leads nowhere any more.</summary>
        public bool Ended { get; private set; }
        public PerfumeWorldManager Worlds => m_Worlds;
        public XRSocketInteractor WorldReturn => m_WorldReturn;

        /// <summary>(event, bottle, layer, hold seconds) for grab, release, enter, tone_change, rest, leave, return and spray. The layer is -1 in the boutique.</summary>
        public event Action<string, PerfumeBottle, int, float> Logged;

        /// <summary>A puff of spray left a bottle's nozzle (its forward is the spray direction); the test paper listens.</summary>
        public event Action<PerfumeBottle, Transform> Sprayed;

        /// <summary>An ingredient was picked up (its name, e.g. "Cedar", and where: "boutique" or "world"), every time; the session file logs it as grab.</summary>
        public event Action<string, string> IngredientGrabbed;

        /// <summary>Base ingredients picked up at least once in this visit; picking one up again adds nothing. Not saved.</summary>
        public HashSet<string> PickedIngredients => m_PickedIngredients;

        /// <summary>True once <paramref name="ingredient"/> has been picked up in this visit.</summary>
        public bool HasPicked(string ingredient) => m_PickedIngredients.Contains(ingredient);

        /// <summary>True once the response of <paramref name="ingredient"/> has ended for this visit.</summary>
        public bool ResponseEnded(string ingredient) => m_ResponsesEnded.Contains(ingredient);

        /// <summary>The response of <paramref name="ingredient"/> is over for this visit.</summary>
        public void MarkResponseEnded(string ingredient) => m_ResponsesEnded.Add(ingredient);

        /// <summary>True once <paramref name="ingredient"/> has begun to open in this visit (it then stays open).</summary>
        public bool HasBloomed(string ingredient) => m_Bloomed.Contains(ingredient);

        /// <summary><paramref name="ingredient"/> begins to open: open for the rest of the visit.</summary>
        public void MarkBloomed(string ingredient) => m_Bloomed.Add(ingredient);

        /// <summary>True once the follow-up card of <paramref name="ingredient"/> has had its one showing in this visit.</summary>
        public bool FollowUpDone(string ingredient) => m_FollowUpsDone.Contains(ingredient);

        /// <summary>The follow-up card of <paramref name="ingredient"/> has been shown (or given up): never again in this visit.</summary>
        public void MarkFollowUpDone(string ingredient) => m_FollowUpsDone.Add(ingredient);

        /// <summary>True once the piece <paramref name="part"/> of <paramref name="ingredient"/> has been picked up in this visit.</summary>
        public bool HasPickedPart(string ingredient, string part) =>
            m_PickedParts.TryGetValue(ingredient, out var parts) && parts.Contains(part ?? ingredient);

        /// <summary>
        /// A hand picked up <paramref name="part"/> (an object of its own; null: the ingredient is one object) of
        /// <paramref name="ingredient"/>. Each piece counts once in this visit. The ingredient enters
        /// <see cref="PickedIngredients"/> once all <paramref name="partCount"/> pieces have been picked up. Every
        /// pick-up is logged. Returns true the first time this piece is picked up in this visit.
        /// </summary>
        public bool OnIngredientPicked(string ingredient, string part = null, int partCount = 1)
        {
            if (!m_PickedParts.TryGetValue(ingredient, out var parts))
                m_PickedParts[ingredient] = parts = new HashSet<string>();
            var first = parts.Add(part ?? ingredient);
            if (parts.Count >= Mathf.Max(1, partCount))
                m_PickedIngredients.Add(ingredient);
            IngredientGrabbed?.Invoke(ingredient, "world");
            return first;
        }

        /// <summary>An ingredient was picked up from the boutique table: logged, but not in this visit's record, so it still glows and responds in the world.</summary>
        public void OnBoutiqueIngredientPicked(string ingredient) => IngredientGrabbed?.Invoke(ingredient, "boutique");

        void OnEnable() => m_Worlds.ShowroomLoaded += OnShowroomLoaded;

        void OnDisable() => m_Worlds.ShowroomLoaded -= OnShowroomLoaded;

        void Start() => SetWorldReturn(false);

        void OnShowroomLoaded(Showroom room)
        {
            m_Mood = room.Mood;
            foreach (var bottle in room.Bottles)
            {
                var assigned = bottle.Profile != null && bottle.Profile.HasWorld && bottle.Profile.worldScenePath == AssignedWorld;
                if (assigned && m_Assigned != null)
                {
                    m_Assigned.Replace(bottle);
                    continue;
                }

                bottle.Bind(this, displayOnly: !assigned);
                if (!assigned)
                    continue;
                m_Assigned = bottle;
                bottle.MoveTo(gameObject.scene);
            }

            if (m_Assigned == null)
                Debug.LogError($"[Perfume] No bottle in the showroom leads to '{AssignedWorld}': the profile's World Scene Path and the world registry must match.");
        }

        public void OnGrabbed(PerfumeBottle bottle)
        {
            if (bottle != m_Assigned)
                return;

            if (m_Active == null)
            {
                m_Active = bottle;
                m_HoldSeconds = 0f;
                m_Layer = -1;
            }

            Logged?.Invoke("grab", bottle, m_Layer, m_HoldSeconds);
        }

        /// <summary>The hand let go. Inside a world the bottle floats to the rock; outside, to the table.</summary>
        public void OnReleased(PerfumeBottle bottle)
        {
            if (bottle == m_Active && bottle != null)
                Logged?.Invoke("release", bottle, m_Layer, m_HoldSeconds);
        }

        /// <summary>The bottle is seated: on the world's rock (the world stays) or on its table place.</summary>
        public void OnReturnedHome(PerfumeBottle bottle)
        {
            if (bottle != m_Active || bottle.IsHeld)
                return;

            if (m_Entered)
                Logged?.Invoke("rest", bottle, m_Layer, m_HoldSeconds);
            else if (bottle.IsHome)
                ClearActive();
        }

        /// <summary>Enter button: steps into the held bottle's world, starting on the top tone.</summary>
        public void Enter()
        {
            if (m_Active == null || m_Entered || Ended || m_Worlds.Current != PerfumeWorldManager.State.Entrance)
                return;

            if (m_BackToTable != null)
            {
                StopCoroutine(m_BackToTable);
                m_BackToTable = null;
            }

            // The boutique's ingredients stand in their places again before the room fades.
            foreach (var ingredient in FindObjectsByType<BaseIngredient>(FindObjectsSortMode.None))
            {
                if (ingredient.InBoutique)
                    ingredient.PutBack();
            }

            m_Entered = true;
            Logged?.Invoke("enter", m_Active, 0, m_HoldSeconds);
            m_Layer = -1;
            ShowLayer(0);
            m_Worlds.Enter(m_Active.Profile);
            m_WorldReturn.attachTransform.localPosition = m_Active.AttachOffset;
            SetWorldReturn(true);
            m_Active.SetAwaySocket(m_WorldReturn);
            m_Worlds.ShowDisplayBottles(false);
        }

        /// <summary>Side panel: shows the top (0), heart (1) or base (2) tone.</summary>
        public void ChooseLayer(int layer)
        {
            if (!m_Entered || Ended || layer < 0 || layer > 2 || layer == m_Layer)
                return;
            ShowLayer(layer);
        }

        /// <summary>
        /// Side panel's back button (and the time limit): returns to the entrance. Every hand lets go and the bottle, cap
        /// and test strip are reset (<see cref="ResetForReturn"/>); the bottle floats to its table spot once the showroom is in.
        /// </summary>
        public void Leave()
        {
            if (!m_Entered || Ended)
                return;

            m_Entered = false;
            Logged?.Invoke("leave", m_Active, m_Layer, m_HoldSeconds);
            m_Layer = -1;
            ResetForReturn();
            m_Worlds.Exit(last: Ended);
            m_BackToTable = StartCoroutine(BackToTable(m_Active));
        }

        /// <summary>
        /// The return (2026-12-21), the same in every world, on every return (the back button and the time limit): every
        /// hand lets go of whatever it holds (bottle, cap, test strip, ingredients; sockets keep theirs), the bottle is reset
        /// (cap on, spray state, glow; <see cref="PerfumeBottle.ResetForReturn"/>), and the test strip is back on its stone.
        /// The bottle floats to the table once the showroom is in (<see cref="BackToTable"/>).
        /// </summary>
        void ResetForReturn()
        {
            ReleaseHands();
            if (m_Assigned != null)
                m_Assigned.ResetForReturn();
            foreach (var paper in FindObjectsByType<TestPaper>(FindObjectsSortMode.None))
                paper.ResetToRest();
        }

        static readonly List<UnityEngine.XR.Interaction.Toolkit.Interactors.IXRInteractor> s_Interactors =
            new List<UnityEngine.XR.Interaction.Toolkit.Interactors.IXRInteractor>();

        /// <summary>Cancels every selection made by a hand (or a controller); sockets keep what they hold.</summary>
        static void ReleaseHands()
        {
            foreach (var manager in FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>(FindObjectsSortMode.None))
            {
                manager.GetRegisteredInteractors(s_Interactors);
                foreach (var interactor in s_Interactors)
                {
                    if (interactor is IXRSelectInteractor select && !(interactor is XRSocketInteractor) && select.hasSelection)
                        manager.CancelInteractorSelection(select);
                }
            }

            s_Interactors.Clear();
        }

        /// <summary>The visit is over; called while the visitor leaves the world.</summary>
        public void End() => Ended = true;

        /// <summary>Waits for the entrance, then sends a bottle left on the rock back to the table.</summary>
        IEnumerator BackToTable(PerfumeBottle bottle)
        {
            if (bottle == null)
            {
                m_BackToTable = null;
                yield break;
            }

            while (m_Worlds.Current != PerfumeWorldManager.State.Entrance)
                yield return null;

            // Picked up again during the dissolve: let go once more, so the bottle always goes to its spot, cap on.
            if (bottle.IsHeld)
            {
                ReleaseHands();
                bottle.ResetForReturn();
            }

            m_BackToTable = null;
            SetWorldReturn(false);
            if (bottle.IsHome)
            {
                if (bottle == m_Active)
                    ClearActive();
            }
            else if (!bottle.IsHeld)
            {
                bottle.ReturnToTable();
                // If the float did not end on the riser (a hand took it on the way, say), it goes once more.
                while (bottle.IsReturning)
                    yield return null;
                yield return null;
                if (!bottle.IsHome && !bottle.IsHeld)
                    bottle.ReturnToTable();
            }
            else
            {
                bottle.SetAwaySocket(null);
            }
        }

        void ClearActive()
        {
            Logged?.Invoke("return", m_Active, m_Layer, m_HoldSeconds);
            m_Active = null;
            m_Layer = -1;
            m_HoldSeconds = 0f;
        }

        public void OnSprayed(PerfumeBottle bottle, Transform nozzle)
        {
            if (m_Worlds.Rig != null)
                m_Worlds.Rig.Puff(nozzle.position + nozzle.forward * 0.12f, nozzle.forward);
            else if (m_Mood != null)
                m_Mood.Pulse(bottle.Profile.Layer(0).secondaryColor);
            Logged?.Invoke("spray", bottle, m_Layer, m_HoldSeconds);
            Sprayed?.Invoke(bottle, nozzle);
        }

        void Update()
        {
            if (m_Active != null && m_Active.IsHeld)
                m_HoldSeconds += Time.deltaTime;
        }

        void ShowLayer(int layer)
        {
            var changed = m_Layer >= 0;
            m_Layer = layer;
            m_Worlds.SetLayer(layer);
            if (changed)
                Logged?.Invoke("tone_change", m_Active, layer, m_HoldSeconds);
        }

        void SetWorldReturn(bool live) => m_WorldReturn.socketActive = live;
    }
}
