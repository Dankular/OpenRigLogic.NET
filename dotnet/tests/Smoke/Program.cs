using OpenRigLogic;

static void Check(bool ok, string what)
{
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {what}");
    if (!ok) Environment.ExitCode = 1;
}

var rig = Rig.Load(args[0]);
Check(rig.Names(NameKind.RawControl).SequenceEqual(new[] { "jaw_open" }), "control name");
Check(rig.Names(NameKind.Joint).SequenceEqual(new[] { "jaw" }), "joint name");

var face = rig.CreateInstance();
foreach (var v in new[] { 0f, 0.5f, 1f })
{
    face.RawControls[0] = v;
    face.Calculate();
    var x = face.JointOutputs[0];
    Check(Math.Abs(x - 2.5f * v) < 0.01f, $"jaw_open={v} -> jaw tx={x}");
}

Check(face.BlendShapeOutputs.Length == 1 && Math.Abs(face.BlendShapeOutputs[0] - 1f) < 0.01f, "blend shape weight");
Check(face.JointOutputs.Length == 9, "9 outputs per joint");

using (var quatRig = Rig.Load(args[0], quaternionJoints: true))
using (var quatFace = quatRig.CreateInstance())
{
    quatFace.RawControls[0] = 1f;
    quatFace.Calculate();
    var q = quatFace.JointOutputs;
    Check(quatRig.JointStride == 10 && q.Length == 10, "10 outputs per joint in quaternion mode");
    Check(Math.Abs(q[0] - 2.5f) < 0.01f && Math.Abs(q[6] - 1f) < 0.01f, "quaternion mode: translation and identity rotation");
}

Check(rig.JointParent(0) == 0, "joint parent");
Check(rig.NeutralTranslation(0) == new System.Numerics.Vector3(1, 2, 3), "neutral translation");
Check(rig.Names(NameKind.Mesh).SequenceEqual(new[] { "head" }), "mesh name");
var mesh = rig.LoadMesh(0);
Check(mesh.Positions.Length == 3 && mesh.Positions[1].X == 1, "positions");
Check(mesh.Normals.Length == 3 && mesh.TextureCoordinates.Length == 3, "normals and uvs");
Check(mesh.Layouts.Length == 3 && mesh.Faces.Length == 1 && mesh.Faces[0].SequenceEqual(new[] { 0, 1, 2 }), "faces");
Check(mesh.Skin.Length == 3 && mesh.Skin[2].Joints[0] == 0 && mesh.Skin[2].Weights[0] == 1f, "skin weights");
var t = mesh.BlendShapes.Single();
Check(t.Channel == 0 && t.VertexIndices[0] == 2 && t.Deltas[0].Y == 0.5f, "blend shape deltas");
Console.WriteLine(rig.Descriptor);

rig.Dispose(); // instance keeps the native rig alive
face.Calculate();
Check(Math.Abs(face.JointOutputs[0] - 2.5f) < 0.01f, "instance usable after rig dispose");
face.Dispose();

try { Rig.Load("/no/such.dna"); Check(false, "missing file throws"); }
catch (InvalidDataException e) { Check(true, $"missing file throws: {e.Message}"); }
