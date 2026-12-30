# OpenRigLogic.Net

C# binding for the RigLogic runtime in this repository, plus a Stride joint driver.

| Project | Target | Purpose |
|---|---|---|
| `native/` | C++ | Small C ABI (`openriglogic_c`) over RigLogic and the DNA reader |
| `src/OpenRigLogic.Net` | .NET 8 | P/Invoke wrapper |
| `src/OpenRigLogic.Stride` | .NET 10, Stride 4.5.12-beta | Drives a Stride skeleton and morph targets from a DNA file |

## Features

**Evaluation**
- Load a `.dna` file; one `Rig` shared by many `RigInstance`s
- Raw and GUI controls, GUI-to-raw mapping, LOD selection
- Joint, blend shape and animated map outputs
- Joint outputs as Euler (9 values per joint) or quaternion (`Rig.Load(path, quaternionJoints: true)`, 10 per joint)

**DNA data**
- Control, joint, blend shape, animated map and mesh names
- Joint hierarchy and neutral transforms
- Descriptor: units, axis directions, face winding
- Meshes: positions, normals, UVs, faces, skin weights, blend shape deltas

**Stride**
- `RigDriver`: a script for an entity with a skinned model. Set `DnaPath` and control values in Game Studio.
- `SkeletonPoser`: matches joints to skeleton nodes by name and applies deltas over the bind pose
- `AxisMapping.Fit`: works out the axis order, signs and unit scale by comparing DNA neutral joints with the imported skeleton, and reports the fit error

## Build and test (Linux)

Needs CMake, a C++ compiler and the .NET 8 and 10 SDKs.

    ./build.sh

## Use

    using var rig = Rig.Load("head.dna");
    using var face = rig.CreateInstance();
    var jaw = rig.Names(NameKind.RawControl).ToList().IndexOf("<control name from your DNA>");
    face.RawControls[jaw] = 1f;
    face.Calculate();
    ReadOnlySpan<float> joints = face.JointOutputs;
    ReadOnlySpan<float> shapes = face.BlendShapeOutputs;

In a Stride game, reference `OpenRigLogic.Stride`, add `RigDriver` to the character entity and ship
the native `openriglogic_c` library beside the executable.

## Status and limits

- Tested on Linux x64 with a synthetic one-joint DNA and a two-node skeleton. Not tested with a real MetaHuman DNA file.
- `RigDriver` has not been run inside a Stride game. An `AnimationComponent` animating the same joints may overwrite its values.
- Blend shape weights drive Stride morph targets by name (added in Stride by PR #3569, not in stable 4.4.5). Set `RigDriver.ShapeNames` where names differ. Tested headlessly; not rendered, and not checked against names from a real MetaHuman export.
- The model must already contain the morph targets; they are not built from the DNA.
- Animated map (wrinkle map) outputs are not applied to materials.
- Windows and macOS builds are untested.
- No DNA writing.
