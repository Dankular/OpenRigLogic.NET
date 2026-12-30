// Writes a tiny synthetic rig: one control "jaw_open" moves joint "jaw" by 2.5 on X.
#include <riglogic/RigLogic.h>
#include <cstdint>
#include <vector>

int main(int argc, char** argv) {
    if (argc != 2) return 2;
    auto stream = rl4::makeScoped<rl4::FileStream>(argv[1], rl4::FileStream::AccessMode::Write,
                                                   rl4::FileStream::OpenMode::Binary);
    auto w = rl4::makeScoped<dna::BinaryStreamWriter>(stream.get());
    const std::uint16_t zero[] = {0};
    const std::uint16_t one[] = {1};
    const dna::Vector3 origin[] = {{0.0f, 0.0f, 0.0f}};
    const float values[] = {2.5f};

    w->setName("test");
    w->setLODCount(1);
    w->setRawControlName(0, "jaw_open");
    w->setJointName(0, "jaw");
    w->setJointIndices(0, zero, 1);
    w->setLODJointMapping(0, 0);
    w->setJointHierarchy(zero, 1);
    w->setNeutralJointTranslations(origin, 1);
    w->setNeutralJointRotations(origin, 1);
    w->setJointRowCount(9);
    w->setJointColumnCount(1);
    w->setJointGroupLODs(0, one, 1);
    w->setJointGroupInputIndices(0, zero, 1);
    w->setJointGroupOutputIndices(0, zero, 1);
    w->setJointGroupValues(0, values, 1);
    w->setJointGroupJointIndices(0, zero, 1);
    w->setNeutralJointTranslations(std::vector<dna::Vector3>{{1.0f, 2.0f, 3.0f}}.data(), 1);
    w->setBlendShapeChannelName(0, "jaw_shape");
    const std::uint16_t lodCounts[] = {1};
    w->setBlendShapeChannelLODs(lodCounts, 1);
    w->setBlendShapeChannelInputIndices(zero, 1);
    w->setBlendShapeChannelOutputIndices(zero, 1);

    w->setMeshName(0, "head");
    const dna::Position positions[] = {{0, 0, 0}, {1, 0, 0}, {0, 1, 0}};
    const dna::Normal normals[] = {{0, 0, 1}, {0, 0, 1}, {0, 0, 1}};
    const dna::TextureCoordinate uvs[] = {{0, 0}, {1, 0}, {0, 1}};
    const dna::VertexLayout layouts[] = {{0, 0, 0}, {1, 1, 1}, {2, 2, 2}};
    const std::uint32_t face[] = {0, 1, 2};
    w->setVertexPositions(0, positions, 3);
    w->setVertexNormals(0, normals, 3);
    w->setVertexTextureCoordinates(0, uvs, 3);
    w->setVertexLayouts(0, layouts, 3);
    w->setFaceVertexLayoutIndices(0, 0, face, 3);
    w->setMaximumInfluencePerVertex(0, 1);
    const float full[] = {1.0f};
    for (std::uint32_t v = 0; v < 3; ++v) {
        w->setSkinWeightsValues(0, v, full, 1);
        w->setSkinWeightsJointIndices(0, v, zero, 1);
    }
    const dna::Delta delta[] = {{0.0f, 0.5f, 0.0f}};
    const std::uint32_t moved[] = {2};
    w->setBlendShapeChannelIndex(0, 0, 0);
    w->setBlendShapeTargetDeltas(0, 0, delta, 1);
    w->setBlendShapeTargetVertexIndices(0, 0, moved, 1);
    w->write();
    return rl4::Status::isOk() ? 0 : 1;
}
