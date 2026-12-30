using Stride.Engine;

namespace OpenRigLogic.Stride;

/// <summary>Sends DNA blend shape channel weights to the morph targets of a Stride model, matched by name.</summary>
public sealed class MorphPoser
{
    private readonly ModelComponent _model;
    private readonly (int Channel, int Slot)[] _links;
    private readonly List<string> _unmatched = new();

    /// <param name="rename">Turns a DNA channel name into the model's target name, when the two differ.</param>
    public MorphPoser(ModelComponent model, Rig rig, Func<string, string>? rename = null)
    {
        _model = model;
        var names = rig.Names(NameKind.BlendShape);
        var links = new List<(int, int)>();
        for (var channel = 0; channel < names.Count; channel++)
        {
            var target = rename?.Invoke(names[channel]) ?? names[channel];
            var slot = string.IsNullOrWhiteSpace(target) ? -1 : model.FindMorphTarget(target);
            if (slot >= 0) links.Add((channel, slot));
            else _unmatched.Add(names[channel]);
        }
        _links = links.ToArray();
    }

    public int MatchedShapes => _links.Length;

    /// <summary>DNA channels with no morph target of that name on the model.</summary>
    public IReadOnlyList<string> Unmatched => _unmatched;

    /// <param name="weights"><see cref="RigInstance.BlendShapeOutputs"/>.</param>
    public void Apply(ReadOnlySpan<float> weights)
    {
        foreach (var (channel, slot) in _links)
            if (channel < weights.Length && float.IsFinite(weights[channel]))
                _model.SetMorphWeight(slot, weights[channel]);
    }
}
