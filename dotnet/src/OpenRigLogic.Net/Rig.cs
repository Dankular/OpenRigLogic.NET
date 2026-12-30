using System.Runtime.InteropServices;

namespace OpenRigLogic;

public enum NameKind { RawControl, GuiControl, Joint, BlendShape, AnimatedMap, Mesh }

public enum TranslationUnit { Centimetres, Metres }
public enum RotationUnit { Degrees, Radians }
public enum AxisDirection { Left, Right, Up, Down, Front, Back }
public enum FaceWinding { CounterClockwise, Clockwise }

/// <summary>Conventions the DNA file was authored in. Convert to your engine's from these.</summary>
public record Descriptor(TranslationUnit Translation, RotationUnit Rotation,
    AxisDirection X, AxisDirection Y, AxisDirection Z, FaceWinding Winding);

/// <summary>A loaded DNA file. Share one Rig between all characters that use it.</summary>
public sealed partial class Rig : IDisposable
{
    private readonly RigHandle _handle;

    private Rig(RigHandle handle) => _handle = handle;

    /// <param name="path">DNA file.</param>
    /// <param name="quaternionJoints">
    /// False: 9 values per joint (translation, Euler rotation, scale).
    /// True: 10 values per joint (translation, quaternion xyzw, scale).
    /// </param>
    public static Rig Load(string path, bool quaternionJoints = false)
    {
        var h = Native.orl_rig_load(path, quaternionJoints ? 1 : 0);
        if (h == 0) throw new InvalidDataException($"Could not load '{path}': {Native.LastError()}");
        return new Rig(new RigHandle(h)) { JointStride = quaternionJoints ? 10 : 9 };
    }

    /// <summary>Values per joint in <see cref="RigInstance.JointOutputs"/>.</summary>
    public int JointStride { get; private init; }

    public int LodCount => Native.orl_lod_count(_handle);

    public IReadOnlyList<string> Names(NameKind kind)
    {
        var names = new string[Native.orl_name_count(_handle, (int)kind)];
        for (var i = 0; i < names.Length; i++)
            names[i] = Marshal.PtrToStringUTF8(Native.orl_name(_handle, (int)kind, i)) ?? "";
        return names;
    }

    /// <summary>Returns a copy of the neutral joint values.</summary>
    public unsafe float[] NeutralJointValues()
    {
        var p = Native.orl_neutral_joints(_handle, out var n);
        return new ReadOnlySpan<float>(p, n).ToArray();
    }

    public RigInstance CreateInstance()
    {
        var added = false;
        _handle.DangerousAddRef(ref added);
        var h = Native.orl_instance_create(_handle);
        if (h == 0)
        {
            _handle.DangerousRelease();
            throw new InvalidOperationException(Native.LastError());
        }
        return new RigInstance(new InstanceHandle(h, _handle), LodCount);
    }

    public void Dispose() => _handle.Dispose();
}

/// <summary>
/// Per-character state. Not thread safe. The spans point into native memory:
/// do not use them after Dispose.
/// </summary>
public sealed unsafe class RigInstance : IDisposable
{
    private readonly InstanceHandle _handle;
    private readonly int _lodCount;

    internal RigInstance(InstanceHandle handle, int lodCount) => (_handle, _lodCount) = (handle, lodCount);

    public Span<float> RawControls
    {
        get { var p = Native.orl_raw_controls(_handle, out var n); return new Span<float>(p, n); }
    }

    public Span<float> GuiControls
    {
        get { var p = Native.orl_gui_controls(_handle, out var n); return new Span<float>(p, n); }
    }

    public ReadOnlySpan<float> JointOutputs
    {
        get { var p = Native.orl_joint_outputs(_handle, out var n); return new ReadOnlySpan<float>(p, n); }
    }

    public ReadOnlySpan<float> BlendShapeOutputs
    {
        get { var p = Native.orl_blendshape_outputs(_handle, out var n); return new ReadOnlySpan<float>(p, n); }
    }

    public ReadOnlySpan<float> AnimatedMapOutputs
    {
        get { var p = Native.orl_animatedmap_outputs(_handle, out var n); return new ReadOnlySpan<float>(p, n); }
    }

    public void SetLod(int lod)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(lod);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(lod, _lodCount);
        Native.orl_set_lod(_handle, lod);
    }

    public void MapGuiToRaw() => Native.orl_map_gui_to_raw(_handle);
    public void Calculate() => Native.orl_calculate(_handle);
    public void Dispose() => _handle.Dispose();
}
