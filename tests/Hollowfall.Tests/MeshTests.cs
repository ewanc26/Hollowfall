using Hollowfall.Core.Combat;
using Hollowfall.Core.Models;

namespace Hollowfall.Tests;

/// <summary>The reader for the Sculta meshes, and the committed meshes themselves.</summary>
public class MeshFileTests
{
    [Fact]
    public void ObjectsAreReadAsPartAndPaletteName()
    {
        // OBJ indices are global across the file, so the second object's face refers to its own vertices (4, 5, 6).
        var pieces = MeshFile.Parse("o arm_l__rust\nv 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\no head__eye_amber\nv 0 0 1\nv 1 0 1\nv 0 1 1\nf 4 5 6\n");
        Assert.Equal(2, pieces.Count);
        Assert.Equal("arm_l", pieces[0].Part);
        Assert.Equal("rust", pieces[0].Colour);
        Assert.Equal("head", pieces[1].Part);
        Assert.Equal("eye_amber", pieces[1].Colour);
        Assert.Equal(new Vec3(0, 0, 1), pieces[1].Triangles[0].A);
    }

    [Fact]
    public void QuadsAreFannedIntoTwoTriangles()
    {
        var pieces = MeshFile.Parse("o p__bone\nv 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\nf 1 2 3 4\n");
        Assert.Equal(2, pieces[0].Triangles.Count);
        Assert.Equal(new Vec3(0, 0, 0), pieces[0].Triangles[0].A);
        Assert.Equal(new Vec3(1, 1, 0), pieces[0].Triangles[1].B);
    }

    [Fact]
    public void NegativeIndicesCountBackFromTheLastVertex()
    {
        var pieces = MeshFile.Parse("o p__bone\nv 0 0 0\nv 1 0 0\nv 0 1 0\nf -3 -2 -1\n");
        Assert.Equal(new Vec3(0, 0, 0), pieces[0].Triangles[0].A);
        Assert.Equal(new Vec3(0, 1, 0), pieces[0].Triangles[0].C);
    }

    [Fact]
    public void FacesMayCarryTextureAndNormalIndices()
    {
        var pieces = MeshFile.Parse("o p__bone\nv 0 0 0\nv 1 0 0\nv 0 1 0\nvn 0 0 1\nf 1/1/1 2/2/1 3/3/1\n");
        Assert.Equal(new Vec3(1, 0, 0), pieces[0].Triangles[0].B);
    }

    [Fact]
    public void AnObjectNotNamedPartAndColourIsRejected()
    {
        Assert.Throws<FormatException>(() => MeshFile.Parse("o torso\nv 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n"));
    }

    [Fact]
    public void EveryCommittedPartIsClosedAndFacesOutward()
    {
        foreach (var model in ModelCatalog.All)
            // Sculta writes one object per colour, so a part's closed shell is all of its objects together.
            foreach (var group in MeshFile.Load(model.Id).GroupBy(p => p.Part))
            {
                var edges = new Dictionary<(Vec3, Vec3), int>();
                double volume = 0;
                foreach (var t in group.SelectMany(p => p.Triangles))
                {
                    // The signed volume of a closed mesh is positive when its faces point outward.
                    volume += t.A.Dot(Cross(t.B, t.C)) / 6;
                    foreach (var edge in new[] { (t.A, t.B), (t.B, t.C), (t.C, t.A) })
                        edges[edge] = edges.GetValueOrDefault(edge) + 1;
                }
                string where = $"{model.Id} {group.Key}";
                foreach (var (from, to) in edges.Keys)
                {
                    // Each edge is used once in each direction: no hole, and no face doubled up.
                    Assert.True(edges[(from, to)] == 1, $"{where}: an edge is used {edges[(from, to)]} times");
                    Assert.True(edges.GetValueOrDefault((to, from)) == 1, $"{where}: an edge has no partner (the mesh is open)");
                }
                Assert.True(volume > 0, $"{where}: volume {volume} (its faces point inward)");
            }
    }

    private static Vec3 Cross(Vec3 a, Vec3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
}

/// <summary>How a rig takes its shapes: pivots, glow, normals, and the mistakes it refuses.</summary>
public class ModelBuilderTests
{
    private static readonly Vec3 A = new(0, 0, 0), B = new(1, 0, 0), C = new(0, 1, 0);

    private static MeshFile.Triangle Tri(Vec3 a, Vec3 b, Vec3 c) => new(a, b, c);

    private static MeshFile.Piece Piece(string part, string colour, params MeshFile.Triangle[] triangles) =>
        new(part, colour, triangles);

    [Fact]
    public void GeometryIsStoredRelativeToThePivot()
    {
        // The triangle sits 0.5 below a pivot at y = 3, so its stored vertices are 0.5 below the joint.
        var model = new ModelBuilder("t").Part("arm", new Vec3(2, 3, 0))
            .Build([Piece("arm", "rust", Tri(new Vec3(2, 2.5, 0), new Vec3(3, 2.5, 0), new Vec3(2, 3.5, 0)))]);
        var arm = model.Part("arm");
        Assert.Equal(new Vec3(2, 3, 0), arm.Pivot);
        var p = arm.Solid.Positions();
        Assert.Equal(-0.5, p[1], 5);
        Assert.Equal(0.5, p[7], 5);
        // The model's bounds still report the shape in model space.
        Assert.Equal(2.5, model.Min.Y, 5);
        Assert.Equal(3.5, model.Max.Y, 5);
    }

    [Fact]
    public void GlowPiecesGoToTheGlowBuffer()
    {
        var model = new ModelBuilder("t").Part("orb", default)
            .Build([Piece("orb", "rust", Tri(A, B, C)), Piece("orb", "ember", Tri(A, B, C))]);
        Assert.Equal(1, model.Parts[0].Solid.TriangleCount);
        Assert.Equal(1, model.Parts[0].Glow.TriangleCount);
    }

    [Fact]
    public void EveryTriangleHasItsOwnFlatNormalAndItsPaletteColour()
    {
        var model = new ModelBuilder("t").Part("p", default).Build([Piece("p", "rust", Tri(A, B, C))]);
        var solid = model.Parts[0].Solid;
        var normals = solid.Normals();
        var colours = solid.Colors();
        var (rust, _) = Palette.Named("rust");
        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(0, normals[i * 3], 5);
            Assert.Equal(0, normals[i * 3 + 1], 5);
            Assert.Equal(1, normals[i * 3 + 2], 5);
            Assert.Equal(rust.R, colours[i * 4], 5);
        }
        Assert.Equal(3, solid.VertexCount);
    }

    [Fact]
    public void AnUnknownPaletteNameIsRefused()
    {
        Assert.Throws<ArgumentException>(() => new ModelBuilder("t").Part("p", default).Build([Piece("p", "mauve", Tri(A, B, C))]));
    }

    [Fact]
    public void APieceForAPartTheRigLacksIsRefused()
    {
        Assert.Throws<InvalidOperationException>(() => new ModelBuilder("t").Part("p", default).Build([Piece("q", "rust", Tri(A, B, C))]));
    }

    [Fact]
    public void APartWithoutGeometryIsRefused()
    {
        Assert.Throws<InvalidOperationException>(() => new ModelBuilder("t").Part("p", default).Part("q", default).Build([Piece("p", "rust", Tri(A, B, C))]));
    }

    [Fact]
    public void AnchorsAreKeptAsGiven()
    {
        var model = new ModelBuilder("t").Part("p", default).Anchor("eye", new Vec3(0, 1, -0.2)).Build([Piece("p", "rust", Tri(A, B, C))]);
        Assert.Equal(new Vec3(0, 1, -0.2), model.Anchors["eye"]);
    }
}
