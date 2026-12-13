using Hollowfall.Core.Portals;
using Hollowfall.Core.World;

namespace Hollowfall.Core.Dungeon;

/// <summary>
/// A dungeon placed in the world: a stack of <see cref="FloorLayout"/>s under a 96x96
/// footprint, reached by a spiral stair from a small plaza on the surface.
/// <see cref="BlockAt"/> is a pure function of world position, so any chunk can be carved
/// on its own and neighbouring chunks always agree.
/// </summary>
public sealed class DungeonSite
{
    public const int FloorSpacing = 8;

    /// <summary>From this floor down, portals take only on rift plates.</summary>
    public const int RiftPlateFloor = 2;

    public const int FirstFloorY = 38;
    public const int PlazaRadius = 3;

    private static readonly (int Dx, int Dz)[] Ring =
        [(1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1)];

    private readonly record struct Stairwell(int LocalX, int LocalZ, int YBottom, int YTop);

    private readonly List<Stairwell> _stairwells = [];
    private readonly List<FloorLayout> _floors = [];

    public int RegionX { get; }
    public int RegionZ { get; }

    /// <summary>World position of the footprint's minimum corner.</summary>
    public int OriginX { get; }
    public int OriginZ { get; }

    /// <summary>World position of the surface stairwell's centre.</summary>
    public int EntranceX { get; }
    public int EntranceZ { get; }

    /// <summary>Y of the plaza paving: the terrain surface at the entrance.</summary>
    public int SurfaceY { get; }

    /// <summary>How many cords had been cut in the region when these rooms were built.</summary>
    public int CordsCut { get; init; }

    public IReadOnlyList<FloorLayout> Floors => _floors;
    public int FloorCount => _floors.Count;

    public IReadOnlyList<Spawn> Spawns { get; }

    /// <summary>Wall torches for every floor.</summary>
    public IReadOnlyList<TorchSpot> Torches { get; }

    public DungeonSite(long seed, int regionX, int regionZ, int originX, int originZ,
        int entranceLocalX, int entranceLocalZ, int surfaceY, int floorCount)
    {
        RegionX = regionX;
        RegionZ = regionZ;
        OriginX = originX;
        OriginZ = originZ;
        EntranceX = originX + entranceLocalX;
        EntranceZ = originZ + entranceLocalZ;
        SurfaceY = surfaceY;

        int ax = entranceLocalX, az = entranceLocalZ;
        _stairwells.Add(new Stairwell(ax, az, FloorY(0), surfaceY));
        for (int k = 0; k < floorCount; k++)
        {
            bool last = k == floorCount - 1;
            var floor = FloorLayout.Generate(seed, k, ax, az, last);
            _floors.Add(floor);
            if (floor.ExitStairs is { } exit)
            {
                _stairwells.Add(new Stairwell(exit.X, exit.Z, FloorY(k + 1), FloorY(k)));
                (ax, az) = exit;
            }
        }

        Spawns = SpawnPlanner.Plan(this, seed);
        Torches = PropPlacer.Torches(this, seed);
    }

    public static int FloorY(int floor) => FirstFloorY - FloorSpacing * floor;

    /// <summary>The rift doors of a floor as world portal pairs, to be passed through while the body is on that floor.</summary>
    public IReadOnlyList<(Portal A, Portal B)> RiftPassages(int floor) =>
        _floors[floor].RiftDoors.Select(d => (Opening(floor, d.A), Opening(floor, d.B))).ToList();

    private Portal Opening(int floor, RiftDoor d) =>
        PortalSystem.Fixed(OriginX + d.X, FloorY(floor) + 1, OriginZ + d.Z, (d.NormalX, 0, d.NormalZ));

    public int LowestY => FloorY(FloorCount - 1);

    public bool Contains(int wx, int wz) =>
        wx >= OriginX && wx < OriginX + FloorLayout.Size && wz >= OriginZ && wz < OriginZ + FloorLayout.Size;

    /// <summary>The floor whose interior contains this world position, or -1 (surface, rock or outside the footprint).</summary>
    public int FloorIndexAt(double wx, double y, double wz)
    {
        if (!Contains((int)Math.Floor(wx), (int)Math.Floor(wz))) return -1;
        int topOfFloors = FloorY(0) + FloorSpacing - 1;
        int by = (int)Math.Floor(y);
        if (by > topOfFloors || by < LowestY) return -1;
        return (topOfFloors - by) / FloorSpacing;
    }

    public (int X, int Y, int Z) ToWorld(int floor, int localX, int localZ) =>
        (OriginX + localX, FloorY(floor) + 1, OriginZ + localZ);

    /// <summary>
    /// Where a player arriving on <paramref name="floor"/> stands: the middle of a floor cell in the entrance room, 3 to 8 cells from the
    /// stairs, so they are not dropped on the stairs or inside a pillar. Falls back to the stairs cell when the room has no such cell.
    /// </summary>
    public (double X, double Y, double Z) ArrivalFeet(int floor)
    {
        var layout = _floors[floor];
        for (int r = 3; r <= 8; r++)
            for (int dx = -r; dx <= r; dx++)
                for (int dz = -r; dz <= r; dz++)
                {
                    int x = layout.EntranceX + dx, z = layout.EntranceZ + dz;
                    if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r || layout.CellAt(x, z) != CellKind.Floor || layout.RoomIdAt(x, z) != layout.EntranceRoom.Id) continue;
                    var (wx, wy, wz) = ToWorld(floor, x, z);
                    return (wx + 0.5, wy, wz + 0.5);
                }
        return (EntranceX + 0.5, FloorY(floor) + 1, EntranceZ + 0.5);
    }

    /// <summary>The world cell a body standing on a layout cell has its feet in, which is higher on a gap hallway or a tunnel.</summary>
    public (int X, int Y, int Z) ToWorldStanding(int floor, int localX, int localZ) =>
        (OriginX + localX, FloorY(floor) + 1 + _floors[floor].HeightAt(localX, localZ), OriginZ + localZ);

    /// <summary>The block the dungeon puts at a world position, or null to leave the terrain as it is.</summary>
    public BlockType? BlockAt(int wx, int y, int wz)
    {
        if (!Contains(wx, wz)) return null;
        int lx = wx - OriginX, lz = wz - OriginZ;

        foreach (var s in _stairwells)
        {
            int dx = lx - s.LocalX, dz = lz - s.LocalZ;
            if (Math.Abs(dx) <= 1 && Math.Abs(dz) <= 1 && y > s.YBottom && y <= s.YTop)
                return Shaft(dx, dz, y, s.YBottom, s.YTop);
        }

        int topOfFloors = FloorY(0) + FloorSpacing - 1;
        if (y > topOfFloors)
            return PlazaAt(lx - (EntranceX - OriginX), lz - (EntranceZ - OriginZ), y);

        if (y < LowestY) return null;
        int k = (topOfFloors - y) / FloorSpacing;
        int yo = y - FloorY(k);
        return FloorBlock(_floors[k], lx, lz, yo);
    }

    private static BlockType? FloorBlock(FloorLayout floor, int lx, int lz, int yo)
    {
        if (yo == FloorSpacing - 1) return null; // rock between this ceiling and the floor above

        switch (floor.CellAt(lx, lz))
        {
            case CellKind.Rock:
                if (!floor.IsWallCell(lx, lz)) return null;
                if (floor.IsPlate(lx, lz, yo)) return BlockType.RiftPlate;
                return floor.Floor >= RiftPlateFloor ? BlockType.Obsidian : BlockType.StoneBrick;
            case CellKind.Floor:
                // Gap hallways and shaft tunnels stand on a solid platform up to their height.
                return yo <= floor.HeightAt(lx, lz) ? BlockType.BrickFloor : yo == 6 ? BlockType.StoneBrick : BlockType.Air;
            case CellKind.Pit:
                return yo == 0 ? BlockType.BrickFloor : yo == 6 ? BlockType.StoneBrick : BlockType.Air;
            case CellKind.PitSpikes:
                return yo == 0 ? BlockType.Spikes : yo == 6 ? BlockType.StoneBrick : BlockType.Air;
            case CellKind.PitWater:
                return yo == 0 ? BlockType.BrickFloor : yo == 6 ? BlockType.StoneBrick : yo <= 2 ? BlockType.Water : BlockType.Air;
            case CellKind.Pillar:
                return yo == 0 ? BlockType.BrickFloor : yo == 6 ? BlockType.StoneBrick : BlockType.Pillar;
            case CellKind.Door:
                return yo == 0 ? BlockType.BrickFloor : yo <= 2 ? BlockType.Door : BlockType.StoneBrick;
            default: // SecretDoor
                return yo == 0 ? BlockType.BrickFloor : yo <= 2 ? BlockType.SecretDoor : BlockType.StoneBrick;
        }
    }

    /// <summary>
    /// A spiral stair in a 3x3 shaft. Step n sits at <c>yBottom + 1 + n</c> on ring cell n mod 8,
    /// so one turn climbs exactly one floor. The top layer is floor except the ring cell after
    /// the last step and the centre column stays, and the other seven ring cells are open.
    /// </summary>
    private static BlockType Shaft(int dx, int dz, int y, int yBottom, int yTop)
    {
        if (dx == 0 && dz == 0) return y == yTop ? BlockType.BrickFloor : BlockType.Pillar;

        int c = Array.IndexOf(Ring, (dx, dz));
        int lastStep = yTop - yBottom - 2;
        if (y == yTop) return c == (lastStep + 1) % 8 ? BlockType.BrickFloor : BlockType.Air;

        int n = y - yBottom - 1;
        return n % 8 == c ? BlockType.Stairs : BlockType.Air;
    }

    private BlockType? PlazaAt(int dx, int dz, int y)
    {
        if (Math.Abs(dx) > PlazaRadius || Math.Abs(dz) > PlazaRadius) return null;
        if (y < SurfaceY) return BlockType.Stone;
        if (y == SurfaceY) return BlockType.BrickFloor;
        if (y > SurfaceY + 7) return null;
        bool corner = Math.Abs(dx) == PlazaRadius && Math.Abs(dz) == PlazaRadius;
        return corner && y <= SurfaceY + 3 ? BlockType.Pillar : BlockType.Air;
    }

    /// <summary>Stamps the dungeon onto a freshly generated terrain chunk.</summary>
    public void Apply(Chunk chunk)
    {
        for (int lx = 0; lx < Chunk.Size; lx++)
            for (int lz = 0; lz < Chunk.Size; lz++)
            {
                int wx = chunk.WorldMinX + lx, wz = chunk.WorldMinZ + lz;
                if (!Contains(wx, wz)) continue;
                for (int y = 0; y < Chunk.Height; y++)
                    if (BlockAt(wx, y, wz) is { } b) chunk[lx, y, lz] = b;
            }
    }
}
