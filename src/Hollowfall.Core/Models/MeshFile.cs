using System.Globalization;
using Hollowfall.Core.Combat;

namespace Hollowfall.Core.Models;

/// <summary>
/// The shapes of the models, exported by Sculta from <c>tools/models</c> into <c>Models/Meshes</c> and embedded in this assembly.
/// One OBJ file per model, in the game's own axes (y up, feet on y = 0, facing -Z). Each object is named <c>part__colour</c>: the
/// rig part it belongs to and a palette name (see <see cref="Palette"/>).
/// </summary>
public static class MeshFile
{
    public readonly record struct Triangle(Vec3 A, Vec3 B, Vec3 C);

    /// <summary>One Sculta object: the triangles of one palette colour on one rig part.</summary>
    public sealed record Piece(string Part, string Colour, IReadOnlyList<Triangle> Triangles);

    public static IReadOnlyList<Piece> Load(string modelId)
    {
        using var stream = typeof(MeshFile).Assembly.GetManifestResourceStream($"Meshes/{modelId}.obj")
            ?? throw new InvalidOperationException($"no mesh is embedded for the model {modelId}");
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    /// <summary>Reads Wavefront OBJ text. Faces may be quads or larger polygons (they are fanned into triangles).</summary>
    public static IReadOnlyList<Piece> Parse(string text)
    {
        var vertices = new List<Vec3>();
        var pieces = new List<Piece>();
        string? name = null;
        var triangles = new List<Triangle>();

        void Close()
        {
            if (name == null) return;
            int sep = name.IndexOf("__", StringComparison.Ordinal);
            if (sep <= 0 || sep + 2 >= name.Length) throw new FormatException($"object '{name}' should be named part__colour");
            pieces.Add(new Piece(name[..sep], name[(sep + 2)..], triangles.ToList()));
            triangles.Clear();
        }

        foreach (string raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            switch (parts[0])
            {
                case "o":
                    Close();
                    name = parts[1];
                    break;
                case "v":
                    vertices.Add(new Vec3(
                        double.Parse(parts[1], CultureInfo.InvariantCulture),
                        double.Parse(parts[2], CultureInfo.InvariantCulture),
                        double.Parse(parts[3], CultureInfo.InvariantCulture)));
                    break;
                case "f":
                    var corners = new List<Vec3>();
                    for (int i = 1; i < parts.Length; i++)
                    {
                        int index = int.Parse(parts[i].Split('/')[0], CultureInfo.InvariantCulture);
                        corners.Add(vertices[index > 0 ? index - 1 : vertices.Count + index]);
                    }
                    for (int i = 1; i + 1 < corners.Count; i++)
                        triangles.Add(new Triangle(corners[0], corners[i], corners[i + 1]));
                    break;
            }
        }
        Close();
        return pieces;
    }
}
