using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Ensures the procedural toon forest arena materials and moss texture are freshly
    /// constructed at runtime in both Editor Play Mode and Standalone Player builds.
    /// </summary>
    public class ArenaBootstrap : MonoBehaviour
    {
        void Awake()
        {
            ForestArenaBuilder.BuildArena(transform);
        }
    }
}
