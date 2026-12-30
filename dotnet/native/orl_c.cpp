// C ABI over OpenRigLogic, consumed by OpenRigLogic.Net through P/Invoke.
#include <riglogic/RigLogic.h>

#include <cstdint>
#include <exception>
#include <memory>
#include <string>

#ifdef _WIN32
#define ORL_API extern "C" __declspec(dllexport)
#else
#define ORL_API extern "C" __attribute__((visibility("default")))
#endif

namespace {
thread_local std::string lastError;
void fail(const char* message) { lastError = message ? message : "unknown error"; }
}

struct orl_rig {
    rl4::ScopedPtr<rl4::FileStream> stream;
    rl4::ScopedPtr<rl4::BinaryStreamReader> reader;  // kept for names
    rl4::ScopedPtr<rl4::RigLogic> logic;
};

struct orl_instance {
    orl_rig* rig;
    rl4::ScopedPtr<rl4::RigInstance> instance;
};

ORL_API const char* orl_last_error() { return lastError.c_str(); }

ORL_API orl_rig* orl_rig_load(const char* path, int32_t quaternions) {
    try {
        std::unique_ptr<orl_rig> rig(new orl_rig());
        rig->stream = rl4::makeScoped<rl4::FileStream>(path, rl4::FileStream::AccessMode::Read,
                                                       rl4::FileStream::OpenMode::Binary);
        rig->reader = rl4::makeScoped<rl4::BinaryStreamReader>(rig->stream.get());
        rig->reader->read();
        if (!rl4::Status::isOk()) {
            fail(rl4::Status::get().message);
            return nullptr;
        }
        rl4::Configuration config;
        if (quaternions != 0) config.rotationType = rl4::RotationType::Quaternions;
        rig->logic = rl4::makeScoped<rl4::RigLogic>(rig->reader.get(), config);
        if (!rig->logic) {
            fail("RigLogic creation failed");
            return nullptr;
        }
        return rig.release();
    } catch (const std::exception& e) {
        fail(e.what());
        return nullptr;
    }
}

ORL_API void orl_rig_free(orl_rig* rig) { delete rig; }

ORL_API orl_instance* orl_instance_create(orl_rig* rig) {
    try {
        std::unique_ptr<orl_instance> i(new orl_instance());
        i->rig = rig;
        i->instance = rl4::makeScoped<rl4::RigInstance>(rig->logic.get());
        return i.release();
    } catch (const std::exception& e) {
        fail(e.what());
        return nullptr;
    }
}

ORL_API void orl_instance_free(orl_instance* i) { delete i; }

// kind: 0 raw control, 1 GUI control, 2 joint, 3 blend shape channel, 4 animated map
ORL_API int32_t orl_name_count(orl_rig* r, int32_t kind) {
    switch (kind) {
        case 0: return r->reader->getRawControlCount();
        case 1: return r->reader->getGUIControlCount();
        case 2: return r->reader->getJointCount();
        case 3: return r->reader->getBlendShapeChannelCount();
        case 4: return r->reader->getAnimatedMapCount();
        case 5: return r->reader->getMeshCount();
        default: return 0;
    }
}

ORL_API const char* orl_name(orl_rig* r, int32_t kind, int32_t index) {
    if (index < 0 || index >= orl_name_count(r, kind)) return nullptr;
    const auto n = static_cast<std::uint16_t>(index);
    switch (kind) {
        case 0: return r->reader->getRawControlName(n).c_str();
        case 1: return r->reader->getGUIControlName(n).c_str();
        case 2: return r->reader->getJointName(n).c_str();
        case 3: return r->reader->getBlendShapeChannelName(n).c_str();
        case 4: return r->reader->getAnimatedMapName(n).c_str();
        default: return r->reader->getMeshName(n).c_str();
    }
}

ORL_API int32_t orl_lod_count(orl_rig* r) { return r->logic->getLODCount(); }
ORL_API void orl_set_lod(orl_instance* i, int32_t lod) { i->instance->setLOD(static_cast<std::uint16_t>(lod)); }

// Views into native buffers. They stay valid until the instance (or rig) is freed.
#define ORL_VIEW(name, type, owner, expr)                 \
    ORL_API const float* name(type* owner, int32_t* count) { \
        const auto view = expr;                           \
        *count = static_cast<int32_t>(view.size());       \
        return view.data();                               \
    }

ORL_VIEW(orl_neutral_joints, orl_rig, r, r->logic->getNeutralJointValues())
ORL_VIEW(orl_joint_outputs, orl_instance, i, i->instance->getJointOutputs())
ORL_VIEW(orl_blendshape_outputs, orl_instance, i, i->instance->getBlendShapeOutputs())
ORL_VIEW(orl_animatedmap_outputs, orl_instance, i, i->instance->getAnimatedMapOutputs())

ORL_API float* orl_raw_controls(orl_instance* i, int32_t* count) {
    auto view = i->instance->getRawControlValues();
    *count = static_cast<int32_t>(view.size());
    return view.data();
}

ORL_API float* orl_gui_controls(orl_instance* i, int32_t* count) {
    auto view = i->instance->getGUIControlValues();
    *count = static_cast<int32_t>(view.size());
    return view.data();
}

ORL_API void orl_map_gui_to_raw(orl_instance* i) { i->rig->logic->mapGUIToRawControls(i->instance.get()); }
ORL_API void orl_calculate(orl_instance* i) { i->rig->logic->calculate(i->instance.get()); }

// ---- Skeleton and geometry. Callers must pass indices within the reported counts.
#define ORL_ARRAY(name, T, params, expr)        \
    ORL_API const T* name params {              \
        const auto view = expr;                 \
        *count = static_cast<int32_t>(view.size()); \
        return view.data();                     \
    }

// out: translation unit, rotation unit, x axis, y axis, z axis, face winding
ORL_API void orl_descriptor(orl_rig* r, int32_t* out) {
    const auto cs = r->reader->getCoordinateSystem();
    out[0] = static_cast<int32_t>(r->reader->getTranslationUnit());
    out[1] = static_cast<int32_t>(r->reader->getRotationUnit());
    out[2] = static_cast<int32_t>(cs.x);
    out[3] = static_cast<int32_t>(cs.y);
    out[4] = static_cast<int32_t>(cs.z);
    out[5] = static_cast<int32_t>(r->reader->getFaceWindingOrder());
}

ORL_API int32_t orl_joint_parent(orl_rig* r, int32_t joint) {
    return r->reader->getJointParentIndex(static_cast<uint16_t>(joint));
}

// which: 0 translation, 1 rotation
ORL_API void orl_neutral_joint(orl_rig* r, int32_t joint, int32_t which, float* out) {
    const auto j = static_cast<uint16_t>(joint);
    const auto v = which == 0 ? r->reader->getNeutralJointTranslation(j) : r->reader->getNeutralJointRotation(j);
    out[0] = v.x; out[1] = v.y; out[2] = v.z;
}

#define MESH static_cast<uint16_t>(mesh)
#define TGT static_cast<uint16_t>(target)

// stream: 0-2 position xyz, 3-5 normal xyz, 6-7 uv
ORL_ARRAY(orl_mesh_floats, float, (orl_rig* r, int32_t mesh, int32_t stream, int32_t* count),
          stream == 0 ? r->reader->getVertexPositionXs(MESH) :
          stream == 1 ? r->reader->getVertexPositionYs(MESH) :
          stream == 2 ? r->reader->getVertexPositionZs(MESH) :
          stream == 3 ? r->reader->getVertexNormalXs(MESH) :
          stream == 4 ? r->reader->getVertexNormalYs(MESH) :
          stream == 5 ? r->reader->getVertexNormalZs(MESH) :
          stream == 6 ? r->reader->getVertexTextureCoordinateUs(MESH) :
                        r->reader->getVertexTextureCoordinateVs(MESH))

// stream: 0 position, 1 uv, 2 normal index for each vertex layout
ORL_ARRAY(orl_mesh_layout, uint32_t, (orl_rig* r, int32_t mesh, int32_t stream, int32_t* count),
          stream == 0 ? r->reader->getVertexLayoutPositionIndices(MESH) :
          stream == 1 ? r->reader->getVertexLayoutTextureCoordinateIndices(MESH) :
                        r->reader->getVertexLayoutNormalIndices(MESH))

ORL_API int32_t orl_face_count(orl_rig* r, int32_t mesh) { return static_cast<int32_t>(r->reader->getFaceCount(MESH)); }
ORL_ARRAY(orl_face, uint32_t, (orl_rig* r, int32_t mesh, int32_t face, int32_t* count),
          r->reader->getFaceVertexLayoutIndices(MESH, static_cast<uint32_t>(face)))

ORL_API int32_t orl_skin_count(orl_rig* r, int32_t mesh) { return static_cast<int32_t>(r->reader->getSkinWeightsCount(MESH)); }
ORL_ARRAY(orl_skin_weights, float, (orl_rig* r, int32_t mesh, int32_t vertex, int32_t* count),
          r->reader->getSkinWeightsValues(MESH, static_cast<uint32_t>(vertex)))
ORL_ARRAY(orl_skin_joints, uint16_t, (orl_rig* r, int32_t mesh, int32_t vertex, int32_t* count),
          r->reader->getSkinWeightsJointIndices(MESH, static_cast<uint32_t>(vertex)))

ORL_API int32_t orl_target_count(orl_rig* r, int32_t mesh) { return r->reader->getBlendShapeTargetCount(MESH); }
ORL_API int32_t orl_target_channel(orl_rig* r, int32_t mesh, int32_t target) {
    return r->reader->getBlendShapeChannelIndex(MESH, TGT);
}
// axis: 0 x, 1 y, 2 z
ORL_ARRAY(orl_target_deltas, float, (orl_rig* r, int32_t mesh, int32_t target, int32_t axis, int32_t* count),
          axis == 0 ? r->reader->getBlendShapeTargetDeltaXs(MESH, TGT) :
          axis == 1 ? r->reader->getBlendShapeTargetDeltaYs(MESH, TGT) :
                      r->reader->getBlendShapeTargetDeltaZs(MESH, TGT))
ORL_ARRAY(orl_target_vertices, uint32_t, (orl_rig* r, int32_t mesh, int32_t target, int32_t* count),
          r->reader->getBlendShapeTargetVertexIndices(MESH, TGT))
