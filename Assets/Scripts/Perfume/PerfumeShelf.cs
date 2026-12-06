using UnityEngine;

namespace Perfume
{
    /// <summary>The perfumes shown on the entrance table, in order. The table lays out one slot per entry.</summary>
    [CreateAssetMenu(menuName = "Perfume Tryout/Perfume Shelf", fileName = "PerfumeShelf")]
    public class PerfumeShelf : ScriptableObject
    {
        public PerfumeProfile[] profiles = new PerfumeProfile[0];
    }
}
