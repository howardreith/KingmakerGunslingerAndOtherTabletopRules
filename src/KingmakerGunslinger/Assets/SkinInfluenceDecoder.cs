using System;
using System.IO;

namespace KingmakerGunslinger.Assets
{
    /// <summary>The four bone influences of one vertex, as the mesh payload stores them.</summary>
    internal struct SkinInfluences
    {
        internal int Index0, Index1, Index2, Index3;
        internal float Weight0, Weight1, Weight2, Weight3;
    }

    /// <summary>
    /// Reads the bone-weight rows of a mesh payload: four times one bone index and one weight per vertex. Free of the engine, so
    /// the domain tests decode the shipped meshes through this very code.
    /// </summary>
    internal static class SkinInfluenceDecoder
    {
        /// <summary>
        /// Reads one vertex and moves the offset past it. The result starts empty for every vertex and is handed out only when
        /// all four slots were read, so no slot can carry a value over from the vertex before.
        /// </summary>
        internal static SkinInfluences Read(byte[] blob, ref int offset, int boneCount)
        {
            var row = new SkinInfluences();
            float total = 0f;
            ReadSlot(blob, ref offset, boneCount, ref total, out row.Index0, out row.Weight0);
            ReadSlot(blob, ref offset, boneCount, ref total, out row.Index1, out row.Weight1);
            ReadSlot(blob, ref offset, boneCount, ref total, out row.Index2, out row.Weight2);
            ReadSlot(blob, ref offset, boneCount, ref total, out row.Index3, out row.Weight3);
            if (Math.Abs(total - 1f) > 0.001f)
                throw new InvalidDataException(
                    "A vertex weight sums to " + total + ".");
            return row;
        }

        private static void ReadSlot(byte[] blob, ref int offset, int boneCount,
            ref float total, out int index, out float weight)
        {
            index = BitConverter.ToInt32(blob, offset);
            weight = BitConverter.ToSingle(blob, offset + 4);
            offset += 8;
            total += weight;
            if (weight <= 0f) return;
            if (index < 0 || index >= boneCount)
                throw new InvalidDataException(
                    "A vertex weight indexes bone " + index +
                    " of " + boneCount + ".");
        }
    }
}
