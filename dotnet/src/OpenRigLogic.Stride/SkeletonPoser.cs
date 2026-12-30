using Stride.Core.Mathematics;
using Stride.Rendering;

namespace OpenRigLogic.Stride;

/// <summary>Writes RigLogic joint deltas onto a Stride skeleton, matching joints to nodes by name.</summary>
public sealed class SkeletonPoser
{
    private readonly SkeletonUpdater _skeleton;
    private readonly List<(int Joint, int Node)> _links = new();

    public AxisMapping Mapping { get; }
    public float FitError { get; }
    public int MatchedJoints => _links.Count;

    public SkeletonPoser(SkeletonUpdater skeleton, Rig rig, AxisMapping? mapping = null)
    {
        if (rig.JointStride != 10)
            throw new ArgumentException("Load the rig with quaternionJoints: true.", nameof(rig));
        _skeleton = skeleton;

        var nodes = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < skeleton.Nodes.Length; i++) nodes.TryAdd(skeleton.Nodes[i].Name, i);
        var joints = rig.Names(NameKind.Joint);
        for (var j = 0; j < joints.Count; j++)
            if (nodes.TryGetValue(joints[j], out var node)) _links.Add((j, node));

        // Root joints often carry the importer's own conversion, so leave them out of the fit.
        var samples = _links
            .Where(link => rig.JointParent(link.Joint) != link.Joint)
            .Select(link => (ToStride(rig.NeutralTranslation(link.Joint)), skeleton.Nodes[link.Node].Transform.Position))
            .Where(pair => pair.Item1.LengthSquared() > 1e-8f)
            .ToList();
        if (mapping is null)
            (Mapping, FitError) = AxisMapping.Fit(samples);
        else
            Mapping = mapping;
        if (_links.Count == 0)
            throw new InvalidOperationException("No joint names match between the DNA and the skeleton.");
    }

    private static Vector3 ToStride(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    /// <param name="jointOutputs">10 values per joint, as returned in quaternion mode.</param>
    public void Apply(ReadOnlySpan<float> jointOutputs)
    {
        foreach (var (joint, node) in _links)
        {
            var d = jointOutputs.Slice(joint * 10, 10);
            var bind = _skeleton.Nodes[node].Transform;
            ref var transform = ref _skeleton.NodeTransformations[node].Transform;

            transform.Position = bind.Position + Mapping.Translation(new Vector3(d[0], d[1], d[2]));
            // Same order as examples/Advanced.cpp: bind * delta (delta applied first).
            transform.Rotation = Then(Mapping.Rotation(new Quaternion(d[3], d[4], d[5], d[6])), bind.Rotation);
            // Scale follows the axis permutation only; mirroring an axis does not negate its scale.
            ReadOnlySpan<float> s = d.Slice(7, 3);
            transform.Scale = bind.Scale + new Vector3(s[Mapping.Source[0]], s[Mapping.Source[1]], s[Mapping.Source[2]]);
        }
    }

    /// <summary>The rotation that applies <paramref name="first"/>, then <paramref name="second"/> (Hamilton second*first).</summary>
    public static Quaternion Then(Quaternion first, Quaternion second) => new(
        second.W * first.X + second.X * first.W + second.Y * first.Z - second.Z * first.Y,
        second.W * first.Y + second.Y * first.W + second.Z * first.X - second.X * first.Z,
        second.W * first.Z + second.Z * first.W + second.X * first.Y - second.Y * first.X,
        second.W * first.W - second.X * first.X - second.Y * first.Y - second.Z * first.Z);
}
