using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace YunaLegend.City.Runtime
{
    /// <summary>Editor-baked lighting bindings for the existing procedural scenery.</summary>
    public sealed class CityLightingPilotData : ScriptableObject
    {
        [Serializable]
        public sealed class Surface
        {
            public string Path;
            public Mesh Mesh;
            public int LightmapIndex;
            public Vector4 ScaleOffset;
        }

        public Texture2D[] Lightmaps;
        public Surface[] Surfaces;
        public string[] LightPaths;
        public LightProbes ProbeAsset;
    }
}
