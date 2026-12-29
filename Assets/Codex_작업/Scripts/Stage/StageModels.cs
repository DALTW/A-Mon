using UnityEngine;
namespace AMon
{
    // Hand v7, table, candle, props and chip meshes converted from the v11 Blender sources.
    [PreferBinarySerialization]
    public sealed class StageModels:ScriptableObject
    {
        public Mesh arm,glove,rim,candle,pillar,thorn,chip,felt,floor,wall,side,ring,flame;
        public string[] bones;
        public int[] parents;
        public Vector3[] restPosition;
        public Quaternion[] restRotation;
    }
}
