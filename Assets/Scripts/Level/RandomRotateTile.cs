using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "2D/Tiles/Random Rotate Tile")]
public class RandomRotateTile : TileBase {
    [SerializeField] Sprite[] _sprites;
    [SerializeField] bool _randomRotation = true;
    [SerializeField] bool _randomFlip = true;
    [SerializeField] int _seed;
    [SerializeField] Color _color = Color.white;
    [SerializeField] Tile.ColliderType _colliderType = Tile.ColliderType.None;

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData) {
        if (_sprites == null || _sprites.Length == 0) return;
        uint h = Hash(position);
        tileData.sprite = _sprites[h % (uint)_sprites.Length];
        int turns = _randomRotation ? (int)((h >> 8) % 4) : 0;
        bool flip = _randomFlip && ((h >> 12) & 1) == 1;
        tileData.transform = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, turns * 90f), new Vector3(flip ? -1f : 1f, 1f, 1f));
        tileData.flags = TileFlags.LockTransform | TileFlags.LockColor;
        tileData.color = _color;
        tileData.colliderType = _colliderType;
    }

    uint Hash(Vector3Int p) {
        unchecked {
            uint h = (uint)(p.x * 73856093) ^ (uint)(p.y * 19349663) ^ (uint)(_seed * 83492791);
            h ^= h >> 13;
            h *= 0x5bd1e995;
            h ^= h >> 15;
            return h;
        }
    }
}
