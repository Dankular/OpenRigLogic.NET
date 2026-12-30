using Stride.Core.Mathematics;

namespace OpenRigLogic.Stride;

/// <summary>
/// How DNA joint-local values map to the imported Stride skeleton: an axis permutation with signs,
/// plus a unit scale. Fitted from data, because it depends on how the model was exported and imported.
/// </summary>
public sealed record AxisMapping(int[] Source, float[] Sign, float Scale)
{
    public static AxisMapping Identity { get; } = new(new[] { 0, 1, 2 }, new[] { 1f, 1f, 1f }, 1f);

    public Vector3 Direction(Vector3 v)
    {
        ReadOnlySpan<float> c = stackalloc[] { v.X, v.Y, v.Z };
        return new Vector3(Sign[0] * c[Source[0]], Sign[1] * c[Source[1]], Sign[2] * c[Source[2]]);
    }

    public Vector3 Translation(Vector3 v) => Direction(v) * Scale;

    /// <summary>A mirroring basis flips the sense of rotation, hence the determinant.</summary>
    public Quaternion Rotation(Quaternion q)
    {
        var v = Direction(new Vector3(q.X, q.Y, q.Z)) * Determinant;
        return new Quaternion(v.X, v.Y, v.Z, q.W);
    }

    private float Determinant
    {
        get
        {
            var even = Source[1] == (Source[0] + 1) % 3;
            return (even ? 1f : -1f) * Sign[0] * Sign[1] * Sign[2];
        }
    }

    /// <summary>
    /// Finds the mapping that best turns DNA neutral joint translations into the Stride bind translations.
    /// </summary>
    /// <returns>The mapping and its mean error relative to the mean bone length (0 is a perfect fit).</returns>
    public static (AxisMapping Mapping, float RelativeError) Fit(IReadOnlyList<(Vector3 Dna, Vector3 Stride)> joints)
    {
        if (joints.Count == 0) throw new InvalidOperationException("No joint names match between the DNA and the skeleton.");
        int[][] orders = { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } };
        var length = joints.Average(j => j.Stride.Length());

        AxisMapping best = Identity;
        var bestError = float.MaxValue;
        foreach (var scale in new[] { 1f, 0.01f, 100f })
        foreach (var order in orders)
        for (var signs = 0; signs < 8; signs++)
        {
            var candidate = new AxisMapping(order,
                new[] { (signs & 1) == 0 ? 1f : -1f, (signs & 2) == 0 ? 1f : -1f, (signs & 4) == 0 ? 1f : -1f }, scale);
            var error = joints.Average(j => Vector3.Distance(candidate.Translation(j.Dna), j.Stride));
            if (error < bestError - 1e-7f) (best, bestError) = (candidate, error);
        }
        return (best, length > 0 ? bestError / length : bestError);
    }
}
