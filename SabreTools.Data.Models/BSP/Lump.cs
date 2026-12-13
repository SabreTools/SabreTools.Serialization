#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.BSP
{
    /// <summary>
    /// Represents a common Lump type
    /// </summary>
    /// <see href="https://developer.valvesoftware.com/wiki/BSP_(GoldSrc)"/>
    /// <see href="https://developer.valvesoftware.com/wiki/BSP_(Source)"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(AmbientIndexLump))]
    [JsonDerivedType(typeof(AmbientLightingLump))]
    [JsonDerivedType(typeof(BrushesLump))]
    [JsonDerivedType(typeof(BrushsidesLump))]
    [JsonDerivedType(typeof(BspFacesLump))]
    [JsonDerivedType(typeof(BspLeavesLump))]
    [JsonDerivedType(typeof(BspModelsLump))]
    [JsonDerivedType(typeof(BspNodesLump))]
    [JsonDerivedType(typeof(BspTexinfoLump))]
    [JsonDerivedType(typeof(ClipnodesLump))]
    [JsonDerivedType(typeof(CubemapsLump))]
    [JsonDerivedType(typeof(DispInfosLump))]
    [JsonDerivedType(typeof(DispTrisLump))]
    [JsonDerivedType(typeof(DispVertsLump))]
    [JsonDerivedType(typeof(EdgesLump))]
    [JsonDerivedType(typeof(EntitiesLump))]
    [JsonDerivedType(typeof(LeafBrushesLump))]
    [JsonDerivedType(typeof(LeafFacesLump))]
    [JsonDerivedType(typeof(LightmapLump))]
    [JsonDerivedType(typeof(MarksurfacesLump))]
    [JsonDerivedType(typeof(OcclusionLump))]
    [JsonDerivedType(typeof(OverlaysLump))]
    [JsonDerivedType(typeof(PhysCollideLump))]
    [JsonDerivedType(typeof(PlanesLump))]
    [JsonDerivedType(typeof(SurfedgesLump))]
    [JsonDerivedType(typeof(TexdataLump))]
    [JsonDerivedType(typeof(TexdataStringData))]
    [JsonDerivedType(typeof(TexdataStringTable))]
    [JsonDerivedType(typeof(TextureLump))]
    [JsonDerivedType(typeof(VbspFacesLump))]
    [JsonDerivedType(typeof(VbspLeavesLump))]
    [JsonDerivedType(typeof(VbspModelsLump))]
    [JsonDerivedType(typeof(VbspNodesLump))]
    [JsonDerivedType(typeof(VbspTexinfoLump))]
    [JsonDerivedType(typeof(VerticesLump))]
    [JsonDerivedType(typeof(WorldLightsLump))]
#endif
    public abstract class Lump
    {
        // No shared fields between types
    }
}
