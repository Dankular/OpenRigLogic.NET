using System.Numerics;

namespace OpenRigLogic;

public readonly record struct VertexLayout(int Position, int TextureCoordinate, int Normal);
public sealed record VertexSkin(int[] Joints, float[] Weights);
public sealed record BlendShapeTarget(int Channel, int[] VertexIndices, Vector3[] Deltas);

/// <summary>Managed copy of one DNA mesh. Faces index into Layouts.</summary>
public sealed record Mesh(Vector3[] Positions, Vector3[] Normals, Vector2[] TextureCoordinates,
    VertexLayout[] Layouts, int[][] Faces, VertexSkin[] Skin, BlendShapeTarget[] BlendShapes);

public sealed unsafe partial class Rig
{
    public Descriptor Descriptor
    {
        get
        {
            var v = stackalloc int[6];
            Native.orl_descriptor(_handle, v);
            return new Descriptor((TranslationUnit)v[0], (RotationUnit)v[1],
                (AxisDirection)v[2], (AxisDirection)v[3], (AxisDirection)v[4], (FaceWinding)v[5]);
        }
    }

    public int JointParent(int joint)
    {
        CheckIndex(joint, NameKind.Joint);
        return Native.orl_joint_parent(_handle, joint);
    }

    public Vector3 NeutralTranslation(int joint) => Neutral(joint, 0);
    public Vector3 NeutralRotation(int joint) => Neutral(joint, 1);

    private Vector3 Neutral(int joint, int which)
    {
        CheckIndex(joint, NameKind.Joint);
        var v = stackalloc float[3];
        Native.orl_neutral_joint(_handle, joint, which, v);
        return new Vector3(v[0], v[1], v[2]);
    }

    private void CheckIndex(int index, NameKind kind)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Native.orl_name_count(_handle, (int)kind));
    }

    public Mesh LoadMesh(int mesh)
    {
        CheckIndex(mesh, NameKind.Mesh);

        var layoutPositions = Layout(mesh, 0);
        var layoutUvs = Layout(mesh, 1);
        var layoutNormals = Layout(mesh, 2);
        var layouts = new VertexLayout[layoutPositions.Length];
        for (var i = 0; i < layouts.Length; i++)
            layouts[i] = new VertexLayout(layoutPositions[i], layoutUvs[i], layoutNormals[i]);

        var faces = new int[Native.orl_face_count(_handle, mesh)][];
        for (var i = 0; i < faces.Length; i++)
        {
            var p = Native.orl_face(_handle, mesh, i, out var n);
            faces[i] = Ints(p, n);
        }

        var skin = new VertexSkin[Native.orl_skin_count(_handle, mesh)];
        for (var i = 0; i < skin.Length; i++)
        {
            var w = Native.orl_skin_weights(_handle, mesh, i, out var wn);
            var j = Native.orl_skin_joints(_handle, mesh, i, out var jn);
            var joints = new int[jn];
            for (var k = 0; k < jn; k++) joints[k] = j[k];
            skin[i] = new VertexSkin(joints, new ReadOnlySpan<float>(w, wn).ToArray());
        }

        var targets = new BlendShapeTarget[Native.orl_target_count(_handle, mesh)];
        for (var i = 0; i < targets.Length; i++)
        {
            var v = Native.orl_target_vertices(_handle, mesh, i, out var vn);
            var x = Native.orl_target_deltas(_handle, mesh, i, 0, out var dn);
            var y = Native.orl_target_deltas(_handle, mesh, i, 1, out _);
            var z = Native.orl_target_deltas(_handle, mesh, i, 2, out _);
            var deltas = new Vector3[dn];
            for (var k = 0; k < dn; k++) deltas[k] = new Vector3(x[k], y[k], z[k]);
            targets[i] = new BlendShapeTarget(Native.orl_target_channel(_handle, mesh, i), Ints(v, vn), deltas);
        }

        var u = Floats(mesh, 6);
        var vs = Floats(mesh, 7);
        var uvs = new Vector2[u.Length];
        for (var i = 0; i < uvs.Length; i++) uvs[i] = new Vector2(u[i], vs[i]);

        return new Mesh(Vectors(mesh, 0), Vectors(mesh, 3), uvs, layouts, faces, skin, targets);
    }

    private float[] Floats(int mesh, int stream)
    {
        var p = Native.orl_mesh_floats(_handle, mesh, stream, out var n);
        return new ReadOnlySpan<float>(p, n).ToArray();
    }

    private Vector3[] Vectors(int mesh, int first)
    {
        var x = Floats(mesh, first);
        var y = Floats(mesh, first + 1);
        var z = Floats(mesh, first + 2);
        var result = new Vector3[x.Length];
        for (var i = 0; i < result.Length; i++) result[i] = new Vector3(x[i], y[i], z[i]);
        return result;
    }

    private int[] Layout(int mesh, int stream)
    {
        var p = Native.orl_mesh_layout(_handle, mesh, stream, out var n);
        return Ints(p, n);
    }

    private static int[] Ints(uint* p, int n)
    {
        var result = new int[n];
        for (var i = 0; i < n; i++) result[i] = checked((int)p[i]);
        return result;
    }
}
