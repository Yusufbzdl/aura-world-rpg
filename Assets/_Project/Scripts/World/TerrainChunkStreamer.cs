using System.Collections.Generic;
using UnityEngine;

namespace AuraWorld.World
{
    /// <summary>
    /// Sonsuz açık dünya chunk akış sistemi (48m chunk, deterministik seed).
    /// Köy merkezi (52m yarıçap) düzdür; dışında tepeler, stilize ağaçlar, kayalar,
    /// Ay Kristalleri ve yaratıklar dinamik olarak yüklenir/kaldırılır.
    /// </summary>
    public class TerrainChunkStreamer : MonoBehaviour
    {
        public const float ChunkSize = 48f;
        public const int ChunkSubdivs = 12;
        public const int ViewRadius = 2; // 5x5 aktif chunk
        public const float VillageFlatRadius = 52f;

        [Header("References")]
        [SerializeField] private Transform targetTransform;
        [SerializeField] private Material terrainMaterial;

        [Header("Prefabs / Models")]
        [SerializeField] private GameObject treePrefabA;
        [SerializeField] private GameObject treePrefabB;
        [SerializeField] private GameObject boulderPrefab;
        [SerializeField] private GameObject fernPrefab;
        [SerializeField] private GameObject moonCrystalPrefab;
        [SerializeField] private GameObject runeGolemPrefab;
        [SerializeField] private GameObject crystalElementalPrefab;

        private readonly Dictionary<Vector2Int, GameObject> _loadedChunks = new Dictionary<Vector2Int, GameObject>();
        private Vector2Int _lastChunk = new Vector2Int(int.MinValue, int.MinValue);

        public static float GetTerrainHeight(float wx, float wz)
        {
            float dist = Mathf.Sqrt(wx * wx + wz * wz);
            if (dist <= VillageFlatRadius) return 0f;

            float blend = Mathf.Clamp01((dist - VillageFlatRadius) / 28f);
            float n1 = Mathf.PerlinNoise((wx + 1234.5f) * 0.012f, (wz + 4321.1f) * 0.012f) * 2f - 1f;
            float n2 = Mathf.PerlinNoise((wx - 731.2f) * 0.028f, (wz + 912.4f) * 0.028f) * 2f - 1f;
            float raw = n1 * 0.72f + n2 * 0.28f;
            float height = raw * 12f + Mathf.Max(0f, raw) * 10f;
            return height * blend;
        }

        public void Configure(
            Transform target,
            Material terrainMat,
            GameObject treeA,
            GameObject treeB,
            GameObject boulder,
            GameObject fern,
            GameObject crystal,
            GameObject runeGolem,
            GameObject crystalElem)
        {
            targetTransform = target;
            terrainMaterial = terrainMat;
            treePrefabA = treeA;
            treePrefabB = treeB;
            boulderPrefab = boulder;
            fernPrefab = fern;
            moonCrystalPrefab = crystal;
            runeGolemPrefab = runeGolem;
            crystalElementalPrefab = crystalElem;
        }

        private void Start()
        {
            UpdateChunks(immediate: true);
        }

        private void Update()
        {
            UpdateChunks(immediate: false);
        }

        public void UpdateChunks(bool immediate)
        {
            Vector3 refPos = targetTransform != null ? targetTransform.position : Vector3.zero;
            Vector2Int pc = new Vector2Int(
                Mathf.FloorToInt(refPos.x / ChunkSize),
                Mathf.FloorToInt(refPos.z / ChunkSize));

            if (pc == _lastChunk && !immediate) return;
            _lastChunk = pc;

            var toRemove = new List<Vector2Int>();
            foreach (var key in _loadedChunks.Keys)
            {
                if (Mathf.Abs(key.x - pc.x) > ViewRadius + 1 || Mathf.Abs(key.y - pc.y) > ViewRadius + 1)
                {
                    toRemove.Add(key);
                }
            }
            foreach (var key in toRemove)
            {
                if (_loadedChunks[key] != null) Destroy(_loadedChunks[key]);
                _loadedChunks.Remove(key);
            }

            for (int dx = -ViewRadius; dx <= ViewRadius; dx++)
            {
                for (int dz = -ViewRadius; dz <= ViewRadius; dz++)
                {
                    var coord = new Vector2Int(pc.x + dx, pc.y + dz);
                    if (!_loadedChunks.ContainsKey(coord))
                    {
                        CreateChunk(coord);
                    }
                }
            }
        }

        private void CreateChunk(Vector2Int coord)
        {
            var chunkGo = new GameObject($"Chunk_{coord.x}_{coord.y}");
            chunkGo.transform.SetParent(transform, false);
            float ox = coord.x * ChunkSize;
            float oz = coord.y * ChunkSize;
            chunkGo.transform.position = new Vector3(ox, 0f, oz);
            _loadedChunks[coord] = chunkGo;

            var mesh = BuildChunkMesh(ox, oz);
            var mf = chunkGo.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = chunkGo.AddComponent<MeshRenderer>();
            if (terrainMaterial != null) mr.sharedMaterial = terrainMaterial;
            var mc = chunkGo.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;

            PopulateProps(chunkGo.transform, coord, ox, oz);
        }

        private static Mesh BuildChunkMesh(float ox, float oz)
        {
            int vertSide = ChunkSubdivs + 1;
            var verts = new Vector3[vertSide * vertSide];
            var uvs = new Vector2[verts.Length];
            var tris = new int[ChunkSubdivs * ChunkSubdivs * 6];
            float step = ChunkSize / ChunkSubdivs;

            for (int z = 0; z < vertSide; z++)
            {
                for (int x = 0; x < vertSide; x++)
                {
                    int idx = z * vertSide + x;
                    float lx = x * step;
                    float lz = z * step;
                    float wy = GetTerrainHeight(ox + lx, oz + lz);
                    verts[idx] = new Vector3(lx, wy, lz);
                    uvs[idx] = new Vector2((float)x / ChunkSubdivs, (float)z / ChunkSubdivs);
                }
            }

            int t = 0;
            for (int z = 0; z < ChunkSubdivs; z++)
            {
                for (int x = 0; x < ChunkSubdivs; x++)
                {
                    int i00 = z * vertSide + x;
                    int i10 = i00 + 1;
                    int i01 = i00 + vertSide;
                    int i11 = i01 + 1;

                    // Clockwise winding for Unity +Y up normals
                    tris[t++] = i00;
                    tris[t++] = i01;
                    tris[t++] = i11;
                    tris[t++] = i00;
                    tris[t++] = i11;
                    tris[t++] = i10;
                }
            }

            var mesh = new Mesh { name = $"TerrainChunk_{ox}_{oz}" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void PopulateProps(Transform parent, Vector2Int coord, float ox, float oz)
        {
            int seed = (coord.x * 73856093) ^ (coord.y * 19349663) ^ 202604;
            var rng = new System.Random(seed);

            // Trees (4-6 per chunk outside village center)
            int treeCount = rng.Next(4, 7);
            for (int i = 0; i < treeCount; i++)
            {
                float lx = (float)(3.0 + rng.NextDouble() * (ChunkSize - 6.0));
                float lz = (float)(3.0 + rng.NextDouble() * (ChunkSize - 6.0));
                float wx = ox + lx, wz = oz + lz;
                if (wx * wx + wz * wz < 58f * 58f) continue;

                var prefab = rng.NextDouble() < 0.5 ? treePrefabA : treePrefabB;
                if (prefab == null) continue;
                var go = Instantiate(prefab, parent);
                go.transform.localPosition = new Vector3(lx, GetTerrainHeight(wx, wz) - 0.1f, lz);
                go.transform.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                go.transform.localScale = Vector3.one * (float)(0.95 + rng.NextDouble() * 0.55);
            }

            // Boulders
            int rockCount = rng.Next(1, 3);
            for (int i = 0; i < rockCount; i++)
            {
                float lx = (float)(4.0 + rng.NextDouble() * (ChunkSize - 8.0));
                float lz = (float)(4.0 + rng.NextDouble() * (ChunkSize - 8.0));
                float wx = ox + lx, wz = oz + lz;
                if (wx * wx + wz * wz < 60f * 60f || boulderPrefab == null) continue;

                var go = Instantiate(boulderPrefab, parent);
                go.transform.localPosition = new Vector3(lx, GetTerrainHeight(wx, wz) - 0.12f, lz);
                go.transform.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                go.transform.localScale = Vector3.one * (float)(0.7 + rng.NextDouble() * 0.65);
            }

            // Moon Crystal collectible
            if (moonCrystalPrefab != null && rng.NextDouble() < 0.5)
            {
                float lx = (float)(6.0 + rng.NextDouble() * (ChunkSize - 12.0));
                float lz = (float)(6.0 + rng.NextDouble() * (ChunkSize - 12.0));
                float wx = ox + lx, wz = oz + lz;
                if (wx * wx + wz * wz >= 56f * 56f)
                {
                    var go = Instantiate(moonCrystalPrefab, parent);
                    go.transform.localPosition = new Vector3(lx, GetTerrainHeight(wx, wz), lz);
                    var bob = go.AddComponent<SimpleRotateBob>();
                    bob.rotationDegreesPerSecond = new Vector3(0f, 38f, 0f);
                    bob.bobAmplitude = 0.12f;
                    go.AddComponent<CollectibleNode>();
                }
            }

            // Ferns
            if (fernPrefab != null)
            {
                int ferns = rng.Next(2, 5);
                for (int i = 0; i < ferns; i++)
                {
                    float lx = (float)(2.0 + rng.NextDouble() * (ChunkSize - 4.0));
                    float lz = (float)(2.0 + rng.NextDouble() * (ChunkSize - 4.0));
                    float wx = ox + lx, wz = oz + lz;
                    if (wx * wx + wz * wz < 54f * 54f) continue;

                    var go = Instantiate(fernPrefab, parent);
                    go.transform.localPosition = new Vector3(lx, GetTerrainHeight(wx, wz), lz);
                    go.transform.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                }
            }

            // Roaming creature visual + live AI spawn
            if (rng.NextDouble() < 0.55)
            {
                float lx = (float)(10.0 + rng.NextDouble() * (ChunkSize - 20.0));
                float lz = (float)(10.0 + rng.NextDouble() * (ChunkSize - 20.0));
                float wx = ox + lx, wz = oz + lz;
                if (wx * wx + wz * wz >= 66f * 66f)
                {
                    bool isGolem = rng.NextDouble() < 0.5;
                    var prefab = isGolem ? runeGolemPrefab : crystalElementalPrefab;
                    if (prefab != null)
                    {
                        var go = Instantiate(prefab, parent);
                        go.transform.localPosition = new Vector3(lx, GetTerrainHeight(wx, wz), lz);
                        go.transform.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                        var ai = go.AddComponent<AuraWorld.Dungeon.EnemyAI>();
                        int lvl = Mathf.Clamp(1 + (int)((Mathf.Sqrt(wx * wx + wz * wz) - VillageFlatRadius) / 40f), 1, 15);
                        bool elite = isGolem && rng.NextDouble() < 0.32;
                        ai.Setup(
                            elite ? "Rün Golemi [Elit]" : (isGolem ? "Rün Golemi" : "Kristal Elemental"),
                            isGolem ? AuraWorld.Data.MonsterKind.RuneGolem : AuraWorld.Data.MonsterKind.CrystalElemental,
                            lvl,
                            elite);
                    }
                }
            }
        }
    }
}
