using Stride.Core;
using Stride.Engine;

namespace OpenRigLogic.Stride;

/// <summary>
/// Drives the joints of this entity's model from a DNA file. Blend shapes are not applied:
/// read them from <see cref="BlendShapeOutputs"/> if your renderer can use them.
/// </summary>
[DataContract("RigDriver")]
public sealed class RigDriver : SyncScript
{
    private Rig? _rig;
    private RigInstance? _instance;
    private SkeletonPoser? _poser;
    private Dictionary<string, int> _controls = new();

    /// <summary>Path to the .dna file, relative to the game's working directory or absolute.</summary>
    public string DnaPath { get; set; } = "";

    /// <summary>Raw control values by name, editable in Game Studio.</summary>
    public Dictionary<string, float> Controls { get; } = new();

    [DataMemberIgnore]
    public ReadOnlySpan<float> BlendShapeOutputs => _instance is null ? default : _instance.BlendShapeOutputs;

    public override void Start()
    {
        var model = Entity.Get<ModelComponent>()
            ?? throw new InvalidOperationException("RigDriver needs a ModelComponent on the same entity.");
        var skeleton = model.Skeleton
            ?? throw new InvalidOperationException("The model has no skeleton.");

        _rig = Rig.Load(DnaPath, quaternionJoints: true);
        _instance = _rig.CreateInstance();
        _poser = new SkeletonPoser(skeleton, _rig);
        var names = _rig.Names(NameKind.RawControl);
        _controls = Enumerable.Range(0, names.Count).ToDictionary(i => names[i], i => i);

        Log.Info($"RigDriver: {_poser.MatchedJoints} joints matched, axis fit error {_poser.FitError:P1}.");
        if (_poser.FitError > 0.05f)
            Log.Warning("RigDriver: the skeleton does not line up well with this DNA; check the import.");
    }

    public override void Update()
    {
        if (_instance is null || _poser is null) return;
        var raw = _instance.RawControls;
        foreach (var (name, value) in Controls)
            if (_controls.TryGetValue(name, out var index))
                raw[index] = value;
        _instance.Calculate();
        _poser.Apply(_instance.JointOutputs);
    }

    public override void Cancel()
    {
        _instance?.Dispose();
        _rig?.Dispose();
        _instance = null;
        _rig = null;
    }
}
