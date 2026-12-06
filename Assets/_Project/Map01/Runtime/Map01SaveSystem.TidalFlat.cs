using UnityEngine;

namespace ShadowVale.Map01
{
    public sealed partial class Map01SaveSystem
    {
        // One signed centimetre offset per metre of the authored playable area.
        public const int TerrainGridWidth = 221;
        public const int TerrainGridHeight = 201;
        [SerializeField] private TextAsset tidalElevationOffsets;

        private void RestoreTerrainElevation(CheckpointData data)
        {
            if (data.tidalTerrain || tidalElevationOffsets == null)
                return;
            byte[] offsets = tidalElevationOffsets.bytes;
            if (offsets.Length != TerrainGridWidth * TerrainGridHeight * 2)
                return;

            Vector3 Remap(Vector3 p)
            {
                float x = p.x + 110, z = p.z + 100;
                if (x < 0 || x > TerrainGridWidth - 1 || z < 0 || z > TerrainGridHeight - 1)
                    return p;
                int i = Mathf.Min(Mathf.FloorToInt(x), TerrainGridWidth - 2);
                int j = Mathf.Min(Mathf.FloorToInt(z), TerrainGridHeight - 2);
                float At(int column, int row)
                {
                    int index = (row * TerrainGridWidth + column) * 2;
                    return (short)(offsets[index] | (offsets[index + 1] << 8)) * .01f;
                }
                float south = Mathf.Lerp(At(i, j), At(i + 1, j), x - i);
                float north = Mathf.Lerp(At(i, j + 1), At(i + 1, j + 1), x - i);
                p.y += Mathf.Lerp(south, north, z - j);
                return p;
            }

            data.player = Remap(data.player);
            data.hung = Remap(data.hung);
            if (data.enemies != null)
            {
                foreach (var guard in data.enemies)
                {
                    if (guard == null)
                        continue;
                    guard.position = Remap(guard.position);
                    guard.destination = Remap(guard.destination);
                    guard.investigate = Remap(guard.investigate);
                    guard.returnPoint = Remap(guard.returnPoint);
                    guard.pendingFootstep = Remap(guard.pendingFootstep);
                    guard.knownPlayer = Remap(guard.knownPlayer);
                    guard.heardShotPosition = Remap(guard.heardShotPosition);
                }
            }
            if (data.dropped != null)
                foreach (var pile in data.dropped)
                    if (pile != null)
                        pile.position = Remap(pile.position);
            var body = data.c3?.bodyAt;
            if (body != null && body.Length >= 3)
                body[1] = Remap(new Vector3(body[0], body[1], body[2])).y;
            data.tidalTerrain = true;
        }
    }
}
