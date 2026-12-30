# OpenRigLogic.Net

C# binding for the RigLogic runtime in this repository: a small C ABI (`native/`) plus a P/Invoke library (`src/OpenRigLogic.Net`).

## Build and test (Linux)

Needs CMake, a C++ compiler and the .NET 8 SDK.

    ./build.sh

## Use

    using var rig = Rig.Load("head.dna");
    using var face = rig.CreateInstance();
    var jaw = rig.Names(NameKind.RawControl).ToList().IndexOf("<control name from your DNA>");
    face.RawControls[jaw] = 1f;
    face.Calculate();
    ReadOnlySpan<float> joints = face.JointOutputs;
    ReadOnlySpan<float> shapes = face.BlendShapeOutputs;

Geometry for building engine meshes:

    var mesh = rig.LoadMesh(0);   // positions, normals, UVs, faces, skin, blend shapes
    var d = rig.Descriptor;       // units, axes and winding, for conversion

The native library `openriglogic_c` must be on the loader path.

## Status

- Tested on Linux x64 with a synthetic one-joint DNA only. Not tested with a real MetaHuman DNA file.
- Windows and macOS builds are untested.
- Covers runtime evaluation, names, LOD and neutral joint values. Also skeleton, meshes, skin weights and blend shape deltas. No DNA writing.
- No Stride integration yet.
