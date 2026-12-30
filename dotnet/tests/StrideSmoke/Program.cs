using OpenRigLogic;
using OpenRigLogic.Stride;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Rendering;

static void Check(bool ok, string what)
{
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {what}");
    if (!ok) Environment.ExitCode = 1;
}
static bool Near(Vector3 a, Vector3 b) => Vector3.Distance(a, b) < 1e-4f;
static Vector3 Rotate(Vector3 v, Quaternion q) { Vector3.Transform(ref v, ref q, out Vector3 r); return r; }

// Composition order must match Stride's own vector rotation.
var first = Quaternion.RotationX(0.7f);
var second = Quaternion.RotationY(1.1f);
var probe = new Vector3(0.3f, -0.5f, 0.8f);
Check(Near(Rotate(probe, SkeletonPoser.Then(first, second)), Rotate(Rotate(probe, first), second)), "rotation order");

// Mapping fit: DNA in centimetres with Y and Z swapped.
var dna = new[] { new Vector3(1, 2, 3), new Vector3(-4, 5, 7), new Vector3(2, -8, 1) };
var (mapping, error) = AxisMapping.Fit(dna.Select(v => (v, new Vector3(v.X, v.Z, -v.Y) * 0.01f)).ToList());
Check(error < 1e-4f && mapping.Scale == 0.01f && Near(mapping.Translation(new Vector3(0, 100, 0)), new Vector3(0, 0, -1)), "axis fit");
// A proper change of basis must agree with rotating then converting.
var turn = Quaternion.RotationZ(0.9f);
Check(Near(Rotate(mapping.Direction(probe), mapping.Rotation(turn)), mapping.Direction(Rotate(probe, turn))), "rotation basis change");

// End to end with the synthetic DNA on a two-node Stride skeleton.
var skeleton = new SkeletonUpdater(new Skeleton
{
    Nodes = new[]
    {
        new ModelNodeDefinition { Name = "root", ParentIndex = -1, Transform = { Rotation = Quaternion.Identity, Scale = Vector3.One } },
        new ModelNodeDefinition { Name = "jaw", ParentIndex = 0, Transform = { Position = new Vector3(0.01f, 0.02f, 0.03f), Rotation = Quaternion.Identity, Scale = Vector3.One } },
    }
});
using var rig = Rig.Load(args[0], quaternionJoints: true);
using var face = rig.CreateInstance();
// The only joint is its own parent in the test DNA, so give the mapping explicitly.
var poser = new SkeletonPoser(skeleton, rig, new AxisMapping(new[] { 0, 1, 2 }, new[] { 1f, 1f, 1f }, 0.01f));
face.RawControls[0] = 1f;
face.Calculate();
poser.Apply(face.JointOutputs);
var jaw = skeleton.NodeTransformations[1].Transform;
Check(poser.MatchedJoints == 1 && Near(jaw.Position, new Vector3(0.035f, 0.02f, 0.03f)), "jaw node moved by the DNA delta");
Check(Near(jaw.Scale, Vector3.One), "scale unchanged");

// Blend shape weights must land on the model's morph target of the same (or renamed) name.
var mesh = new Stride.Rendering.Mesh
{
    MorphTargets = MeshMorphData.Create(3, new[] { "other", "jaw_shape" },
        new[] { MeshMorphEntry.Create(2, 1, new Vector3(0, 0.5f, 0), Vector3.Zero, Vector3.Zero) }),
};
var component = new ModelComponent { Model = new Model { mesh } };
var morphs = new MorphPoser(component, rig);
face.RawControls[0] = 0.5f;
face.Calculate();
morphs.Apply(face.BlendShapeOutputs);
var slot = component.FindMorphTarget("jaw_shape");
Check(morphs.MatchedShapes == 1 && MathF.Abs(component.GetMorphWeight(slot) - 0.5f) < 1e-5f, "morph weight set from the DNA channel");
Check(component.GetMorphWeight(component.FindMorphTarget("other")) == 0, "unrelated morph target untouched");
var renamed = new MorphPoser(component, rig, _ => "other");
renamed.Apply(face.BlendShapeOutputs);
Check(renamed.MatchedShapes == 1 && component.GetMorphWeight(component.FindMorphTarget("other")) == 0.5f, "renamed channel");
Check(new MorphPoser(component, rig, _ => "absent").Unmatched.Count == 1, "unmatched channel reported");
