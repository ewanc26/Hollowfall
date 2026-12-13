using Hollowfall.Core.Combat;
using Hollowfall.Core.Meshing;

namespace Hollowfall.Core.Models;

/// <summary>A flat colour. Low-poly models use few colours, each named in <see cref="Palette"/>.</summary>
public readonly record struct ModelColor(float R, float G, float B)
{
    public static ModelColor Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

    /// <summary>Lighter (positive) or darker (negative) by a fraction.</summary>
    public ModelColor Shade(float amount) => amount >= 0
        ? new(R + (1 - R) * amount, G + (1 - G) * amount, B + (1 - B) * amount)
        : new(R * (1 + amount), G * (1 + amount), B * (1 + amount));
}

/// <summary>One mesh that moves as a unit (an arm, a head). Vertices are relative to <see cref="Pivot"/>, so rotating the part swings it about its joint.</summary>
public sealed class ModelPart
{
    public string Name { get; }

    /// <summary>The part this one hangs from (a head from its torso), or null for a part attached to the model itself. A child moves, leans and scales with its parent.</summary>
    public string? Parent { get; }

    /// <summary>Where the part's joint is, in the model's own space (y up, feet at 0, facing -Z).</summary>
    public Vec3 Pivot { get; }

    /// <summary>Solid, lit geometry.</summary>
    public MeshBuffer Solid { get; } = new();

    /// <summary>Glowing geometry (eyes, cores, gems, flames): drawn unlit and bright, and used to show telegraphs.</summary>
    public MeshBuffer Glow { get; } = new();

    internal ModelPart(string name, Vec3 pivot, string? parent)
    {
        Name = name;
        Parent = parent;
        Pivot = pivot;
    }

    public int TriangleCount => Solid.TriangleCount + Glow.TriangleCount;
}

/// <summary>A finished model: named parts and anchor points (muzzles, eyes, flame positions).</summary>
public sealed class LowPolyModel
{
    public string Id { get; }
    public IReadOnlyList<ModelPart> Parts { get; }
    public IReadOnlyDictionary<string, Vec3> Anchors { get; }

    /// <summary>Corners of the box around every vertex, in model space.</summary>
    public Vec3 Min { get; }

    public Vec3 Max { get; }

    internal LowPolyModel(string id, List<ModelPart> parts, Dictionary<string, Vec3> anchors)
    {
        Id = id;
        Parts = parts;
        Anchors = anchors;

        double x0 = double.MaxValue, y0 = double.MaxValue, z0 = double.MaxValue, x1 = double.MinValue, y1 = double.MinValue, z1 = double.MinValue;
        foreach (var part in parts)
            foreach (var buffer in new[] { part.Solid, part.Glow })
            {
                var p = buffer.Positions();
                for (int i = 0; i < p.Length; i += 3)
                {
                    double x = p[i] + part.Pivot.X, y = p[i + 1] + part.Pivot.Y, z = p[i + 2] + part.Pivot.Z;
                    x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); z0 = Math.Min(z0, z);
                    x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); z1 = Math.Max(z1, z);
                }
            }
        Min = new Vec3(x0, y0, z0);
        Max = new Vec3(x1, y1, z1);
    }

    public int TriangleCount => Parts.Sum(p => p.TriangleCount);

    public ModelPart Part(string name) => Parts.First(p => p.Name == name);

    public bool HasPart(string name) => Parts.Any(p => p.Name == name);

    public double Height => Max.Y - Min.Y;
    public double Width => Math.Max(Max.X - Min.X, Max.Z - Min.Z);
}

/// <summary>
/// Assembles a model. The rig is written here (its parts, their pivots and parents, and its anchor points); the shapes are the
/// Sculta mesh embedded for the model (see <see cref="MeshFile"/>). Pure data with no engine types, so models are deterministic,
/// testable and can be previewed anywhere.
/// </summary>
public sealed class ModelBuilder
{
    private readonly string _id;
    private readonly List<ModelPart> _parts = [];
    private readonly Dictionary<string, Vec3> _anchors = [];

    public ModelBuilder(string id) => _id = id;

    /// <summary>
    /// Adds a part that rotates about <paramref name="pivot"/>. Its geometry is placed relative to that pivot, so an arm's hand sits
    /// below its shoulder whichever way the arm is posed.
    /// </summary>
    public ModelBuilder Part(string name, Vec3 pivot, string? parent = null)
    {
        if (parent != null && _parts.All(p => p.Name != parent))
            throw new ArgumentException($"part {name} names a parent, {parent}, that has not been added yet", nameof(parent));
        _parts.Add(new ModelPart(name, pivot, parent));
        return this;
    }

    public ModelBuilder Anchor(string name, Vec3 position)
    {
        _anchors[name] = position;
        return this;
    }

    /// <summary>Reads the model's embedded mesh and builds it.</summary>
    public LowPolyModel Build() => Build(MeshFile.Load(_id));

    /// <summary>Gives each piece to its part, and freezes the model. Every part must have some geometry. A builder is built once.</summary>
    public LowPolyModel Build(IReadOnlyList<MeshFile.Piece> pieces)
    {
        foreach (var piece in pieces) AddPiece(piece);
        foreach (var part in _parts)
            if (part.TriangleCount == 0) throw new InvalidOperationException($"{_id}: part {part.Name} has no geometry in its mesh");
        return new LowPolyModel(_id, _parts, _anchors);
    }

    private void AddPiece(MeshFile.Piece piece)
    {
        var part = _parts.FirstOrDefault(p => p.Name == piece.Part)
            ?? throw new InvalidOperationException($"{_id}: the mesh has geometry for {piece.Part}, which the rig does not define");
        var (colour, glow) = Palette.Named(piece.Colour);
        var buffer = glow ? part.Glow : part.Solid;
        var pivot = part.Pivot;

        foreach (var t in piece.Triangles)
        {
            // Vertices are stored relative to the part's pivot.
            var a = t.A - pivot;
            var b = t.B - pivot;
            var c = t.C - pivot;

            // Flat shading: every triangle has its own vertices and the normal of its face (Sculta's winding faces outward).
            var n = Cross(b - a, c - a).Normalized();
            int ia = buffer.AddVertex((float)a.X, (float)a.Y, (float)a.Z, (float)n.X, (float)n.Y, (float)n.Z, colour.R, colour.G, colour.B);
            int ib = buffer.AddVertex((float)b.X, (float)b.Y, (float)b.Z, (float)n.X, (float)n.Y, (float)n.Z, colour.R, colour.G, colour.B);
            int ic = buffer.AddVertex((float)c.X, (float)c.Y, (float)c.Z, (float)n.X, (float)n.Y, (float)n.Z, colour.R, colour.G, colour.B);
            buffer.AddTriangle(ia, ib, ic);
        }
    }

    private static Vec3 Cross(Vec3 a, Vec3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
}
