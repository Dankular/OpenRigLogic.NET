using System.Runtime.InteropServices;

namespace OpenRigLogic;

internal static unsafe class Native
{
    private const string Lib = "openriglogic_c";

    [DllImport(Lib)] public static extern nint orl_last_error();
    [DllImport(Lib)] public static extern nint orl_rig_load([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int quaternions);
    [DllImport(Lib)] public static extern void orl_rig_free(nint rig);
    [DllImport(Lib)] public static extern nint orl_instance_create(RigHandle rig);
    [DllImport(Lib)] public static extern void orl_instance_free(nint instance);
    [DllImport(Lib)] public static extern int orl_name_count(RigHandle rig, int kind);
    [DllImport(Lib)] public static extern nint orl_name(RigHandle rig, int kind, int index);
    [DllImport(Lib)] public static extern int orl_lod_count(RigHandle rig);
    [DllImport(Lib)] public static extern void orl_set_lod(InstanceHandle i, int lod);
    [DllImport(Lib)] public static extern float* orl_neutral_joints(RigHandle rig, out int count);
    [DllImport(Lib)] public static extern float* orl_joint_outputs(InstanceHandle i, out int count);
    [DllImport(Lib)] public static extern float* orl_blendshape_outputs(InstanceHandle i, out int count);
    [DllImport(Lib)] public static extern float* orl_animatedmap_outputs(InstanceHandle i, out int count);
    [DllImport(Lib)] public static extern float* orl_raw_controls(InstanceHandle i, out int count);
    [DllImport(Lib)] public static extern float* orl_gui_controls(InstanceHandle i, out int count);
    [DllImport(Lib)] public static extern void orl_map_gui_to_raw(InstanceHandle i);
    [DllImport(Lib)] public static extern void orl_calculate(InstanceHandle i);

    [DllImport(Lib)] public static extern void orl_descriptor(RigHandle r, int* output);
    [DllImport(Lib)] public static extern int orl_joint_parent(RigHandle r, int joint);
    [DllImport(Lib)] public static extern void orl_neutral_joint(RigHandle r, int joint, int which, float* output);
    [DllImport(Lib)] public static extern float* orl_mesh_floats(RigHandle r, int mesh, int stream, out int count);
    [DllImport(Lib)] public static extern uint* orl_mesh_layout(RigHandle r, int mesh, int stream, out int count);
    [DllImport(Lib)] public static extern int orl_face_count(RigHandle r, int mesh);
    [DllImport(Lib)] public static extern uint* orl_face(RigHandle r, int mesh, int face, out int count);
    [DllImport(Lib)] public static extern int orl_skin_count(RigHandle r, int mesh);
    [DllImport(Lib)] public static extern float* orl_skin_weights(RigHandle r, int mesh, int vertex, out int count);
    [DllImport(Lib)] public static extern ushort* orl_skin_joints(RigHandle r, int mesh, int vertex, out int count);
    [DllImport(Lib)] public static extern int orl_target_count(RigHandle r, int mesh);
    [DllImport(Lib)] public static extern int orl_target_channel(RigHandle r, int mesh, int target);
    [DllImport(Lib)] public static extern float* orl_target_deltas(RigHandle r, int mesh, int target, int axis, out int count);
    [DllImport(Lib)] public static extern uint* orl_target_vertices(RigHandle r, int mesh, int target, out int count);

    public static string LastError() => Marshal.PtrToStringUTF8(orl_last_error()) ?? "unknown error";
}

internal sealed class RigHandle : SafeHandle
{
    public RigHandle(nint h) : base(0, true) => SetHandle(h);
    public override bool IsInvalid => handle == 0;
    protected override bool ReleaseHandle() { Native.orl_rig_free(handle); return true; }
}

internal sealed class InstanceHandle : SafeHandle
{
    private readonly RigHandle _rig;

    // Holds a reference on the rig so it cannot be freed before its instances.
    public InstanceHandle(nint h, RigHandle rig) : base(0, true)
    {
        _rig = rig;
        SetHandle(h);
    }

    public override bool IsInvalid => handle == 0;

    protected override bool ReleaseHandle()
    {
        Native.orl_instance_free(handle);
        _rig.DangerousRelease();
        return true;
    }
}
