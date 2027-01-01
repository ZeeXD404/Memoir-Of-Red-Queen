#include "asset_loader.hpp"
#include "world_lab.hpp"

#define STB_IMAGE_IMPLEMENTATION
#define STBI_ONLY_JPEG
#define STBI_ONLY_PNG
#define STBI_NO_STDIO
#include "../third_party/stb_image.h"

#include <algorithm>
#include <cctype>
#include <cmath>
#include <cstdlib>
#include <cstring>

namespace rq {

namespace {

uint16_t read_u16(const uint8_t* p) {
    return static_cast<uint16_t>(p[0]) | (static_cast<uint16_t>(p[1]) << 8);
}

uint32_t read_u32(const uint8_t* p) {
    return static_cast<uint32_t>(p[0]) |
           (static_cast<uint32_t>(p[1]) << 8) |
           (static_cast<uint32_t>(p[2]) << 16) |
           (static_cast<uint32_t>(p[3]) << 24);
}

// Lightweight self-contained glTF 2.0 JSON parser (supports objects, arrays, strings, numbers)
struct JsonVal {
    enum Type { Null, Bool, Number, String, Array, Object } type = Null;
    double num = 0.0;
    std::string str;
    std::vector<JsonVal> arr;
    std::vector<std::pair<std::string, JsonVal>> obj;

    const JsonVal* get(const char* key) const {
        if (type != Object) return nullptr;
        for (const auto& kv : obj) {
            if (kv.first == key) return &kv.second;
        }
        return nullptr;
    }

    int as_int(int def = 0) const {
        return type == Number ? static_cast<int>(num) : def;
    }

    float as_float(float def = 0.0f) const {
        return type == Number ? static_cast<float>(num) : def;
    }
};

struct JsonParser {
    const char* p;
    const char* end;

    void skip_ws() {
        while (p < end && std::isspace(static_cast<unsigned char>(*p))) ++p;
    }

    std::string parse_string() {
        std::string out;
        if (p < end && *p == '"') ++p;
        while (p < end && *p != '"') {
            if (*p == '\\' && p + 1 < end) {
                ++p;
                switch (*p) {
                    case '"': out.push_back('"'); break;
                    case '\\': out.push_back('\\'); break;
                    case '/': out.push_back('/'); break;
                    case 'n': out.push_back('\n'); break;
                    case 't': out.push_back('\t'); break;
                    default: out.push_back(*p); break;
                }
            } else {
                out.push_back(*p);
            }
            ++p;
        }
        if (p < end && *p == '"') ++p;
        return out;
    }

    JsonVal parse_value() {
        skip_ws();
        JsonVal v;
        if (p >= end) return v;
        char c = *p;
        if (c == '"') {
            v.type = JsonVal::String;
            v.str = parse_string();
            return v;
        }
        if (c == '{') {
            v.type = JsonVal::Object;
            ++p;
            skip_ws();
            if (p < end && *p == '}') { ++p; return v; }
            while (p < end) {
                skip_ws();
                std::string k = parse_string();
                skip_ws();
                if (p < end && *p == ':') ++p;
                JsonVal val = parse_value();
                v.obj.emplace_back(std::move(k), std::move(val));
                skip_ws();
                if (p < end && *p == ',') { ++p; continue; }
                if (p < end && *p == '}') { ++p; break; }
                break;
            }
            return v;
        }
        if (c == '[') {
            v.type = JsonVal::Array;
            ++p;
            skip_ws();
            if (p < end && *p == ']') { ++p; return v; }
            while (p < end) {
                v.arr.push_back(parse_value());
                skip_ws();
                if (p < end && *p == ',') { ++p; continue; }
                if (p < end && *p == ']') { ++p; break; }
                break;
            }
            return v;
        }
        if (c == 't' && end - p >= 4 && std::memcmp(p, "true", 4) == 0) {
            v.type = JsonVal::Bool;
            v.num = 1.0;
            p += 4;
            return v;
        }
        if (c == 'f' && end - p >= 5 && std::memcmp(p, "false", 5) == 0) {
            v.type = JsonVal::Bool;
            v.num = 0.0;
            p += 5;
            return v;
        }
        if (c == 'n' && end - p >= 4 && std::memcmp(p, "null", 4) == 0) {
            p += 4;
            return v;
        }
        char* endPtr = nullptr;
        double d = std::strtod(p, &endPtr);
        if (endPtr != p) {
            v.type = JsonVal::Number;
            v.num = d;
            p = endPtr;
        } else {
            ++p;
        }
        return v;
    }
};

struct AccessorSlice {
    const uint8_t* ptr = nullptr;
    size_t count = 0;
    size_t stride = 0;
    int componentType = 0;
};

AccessorSlice get_accessor_slice(
    const JsonVal& root,
    int accessorIdx,
    const uint8_t* binData,
    size_t binLen,
    size_t elementBytes)
{
    AccessorSlice s;
    const JsonVal* accs = root.get("accessors");
    const JsonVal* bvs = root.get("bufferViews");
    if (!accs || !bvs || accessorIdx < 0 || accessorIdx >= static_cast<int>(accs->arr.size())) {
        return s;
    }
    const JsonVal& acc = accs->arr[accessorIdx];
    int bvIdx = acc.get("bufferView") ? acc.get("bufferView")->as_int(-1) : -1;
    if (bvIdx < 0 || bvIdx >= static_cast<int>(bvs->arr.size())) return s;

    const JsonVal& bv = bvs->arr[bvIdx];
    size_t bvOffset = bv.get("byteOffset") ? static_cast<size_t>(bv.get("byteOffset")->as_int(0)) : 0;
    size_t accOffset = acc.get("byteOffset") ? static_cast<size_t>(acc.get("byteOffset")->as_int(0)) : 0;
    size_t totalOffset = bvOffset + accOffset;
    size_t count = static_cast<size_t>(acc.get("count")->as_int(0));
    size_t stride = bv.get("byteStride") ? static_cast<size_t>(bv.get("byteStride")->as_int(static_cast<int>(elementBytes))) : elementBytes;

    if (totalOffset + (count > 0 ? (count - 1) * stride + elementBytes : 0) > binLen) {
        return s;
    }

    s.ptr = binData + totalOffset;
    s.count = count;
    s.stride = stride;
    s.componentType = acc.get("componentType") ? acc.get("componentType")->as_int(0) : 0;
    return s;
}

} // namespace

ImageData decode_image_memory(const uint8_t* data, size_t size, int targetChannels) {
    ImageData out;
    if (!data || size == 0) return out;
    int w = 0, h = 0, c = 0;
    stbi_uc* decoded = stbi_load_from_memory(data, static_cast<int>(size), &w, &h, &c, targetChannels);
    if (!decoded || w <= 0 || h <= 0) {
        if (decoded) stbi_image_free(decoded);
        return out;
    }
    out.width = w;
    out.height = h;
    out.channels = targetChannels;
    size_t total = static_cast<size_t>(w) * static_cast<size_t>(h) * static_cast<size_t>(targetChannels);
    out.pixels.assign(decoded, decoded + total);
    stbi_image_free(decoded);
    return out;
}

WavData parse_wav_memory(const uint8_t* data, size_t size) {
    WavData out;
    if (!data || size < 44) return out;
    if (std::memcmp(data, "RIFF", 4) != 0 || std::memcmp(data + 8, "WAVE", 4) != 0) return out;

    size_t pos = 12;
    bool gotFmt = false;
    while (pos + 8 <= size) {
        uint32_t chunkSize = read_u32(data + pos + 4);
        if (std::memcmp(data + pos, "fmt ", 4) == 0 && pos + 8 + chunkSize <= size && chunkSize >= 16) {
            uint16_t formatTag = read_u16(data + pos + 8);
            out.channels = read_u16(data + pos + 10);
            out.sampleRate = read_u32(data + pos + 12);
            out.bitsPerSample = read_u16(data + pos + 22);
            gotFmt = (formatTag == 1 && out.bitsPerSample == 16);
        } else if (std::memcmp(data + pos, "data", 4) == 0 && gotFmt && pos + 8 + chunkSize <= size) {
            size_t count = chunkSize / sizeof(int16_t);
            out.samples.resize(count);
            std::memcpy(out.samples.data(), data + pos + 8, count * sizeof(int16_t));
            break;
        }
        pos += 8 + chunkSize + (chunkSize & 1u);
    }
    return out;
}

SkinnedMeshData load_glb_from_memory(const uint8_t* data, size_t size) {
    SkinnedMeshData out;
    if (!data || size < 28) return out;
    uint32_t magic = read_u32(data);
    uint32_t version = read_u32(data + 4);
    if (magic != 0x46546C67u || version != 2) return out;

    uint32_t jsonLen = read_u32(data + 12);
    uint32_t jsonType = read_u32(data + 16);
    if (jsonType != 0x4E4F534Au || 20 + jsonLen + 8 > size) return out;

    const char* jsonStart = reinterpret_cast<const char*>(data + 20);
    JsonParser jp{jsonStart, jsonStart + jsonLen};
    JsonVal root = jp.parse_value();

    size_t binHeader = 20 + jsonLen;
    uint32_t binLen = read_u32(data + binHeader);
    uint32_t binType = read_u32(data + binHeader + 4);
    if (binType != 0x004E4942u || binHeader + 8 + binLen > size) return out;
    const uint8_t* binData = data + binHeader + 8;

    const JsonVal* meshes = root.get("meshes");
    if (!meshes || meshes->arr.empty()) return out;
    const JsonVal* prims = meshes->arr[0].get("primitives");
    if (!prims || prims->arr.empty()) return out;
    const JsonVal& prim = prims->arr[0];
    const JsonVal* attrs = prim.get("attributes");
    if (!attrs) return out;

    const JsonVal* posA = attrs->get("POSITION");
    if (!posA) return out;
    AccessorSlice posS = get_accessor_slice(root, posA->as_int(-1), binData, binLen, 12);
    if (!posS.ptr || posS.count == 0) return out;

    const JsonVal* normA = attrs->get("NORMAL");
    AccessorSlice normS = normA ? get_accessor_slice(root, normA->as_int(-1), binData, binLen, 12) : AccessorSlice{};

    const JsonVal* uvA = attrs->get("TEXCOORD_0");
    AccessorSlice uvS = uvA ? get_accessor_slice(root, uvA->as_int(-1), binData, binLen, 8) : AccessorSlice{};

    const JsonVal* jntA = attrs->get("JOINTS_0");
    AccessorSlice jntS{};
    if (jntA) {
        const JsonVal* accs = root.get("accessors");
        int comp = accs->arr[jntA->as_int()].get("componentType")->as_int(5121);
        jntS = get_accessor_slice(root, jntA->as_int(-1), binData, binLen, comp == 5123 ? 8 : 4);
    }

    const JsonVal* wgtA = attrs->get("WEIGHTS_0");
    AccessorSlice wgtS = wgtA ? get_accessor_slice(root, wgtA->as_int(-1), binData, binLen, 16) : AccessorSlice{};

    out.vertices.resize(posS.count);
    out.minY = 1e6f;
    out.maxY = -1e6f;
    for (size_t i = 0; i < posS.count; ++i) {
        SkinnedVertex& v = out.vertices[i];
        std::memcpy(&v.px, posS.ptr + i * posS.stride, 12);
        out.minY = std::min(out.minY, v.py);
        out.maxY = std::max(out.maxY, v.py);

        if (normS.ptr && i < normS.count) {
            std::memcpy(&v.nx, normS.ptr + i * normS.stride, 12);
        } else {
            v.nx = 0.0f; v.ny = 1.0f; v.nz = 0.0f;
        }
        if (uvS.ptr && i < uvS.count) {
            std::memcpy(&v.u, uvS.ptr + i * uvS.stride, 8);
        } else {
            v.u = 0.0f; v.v = 0.0f;
        }
        if (jntS.ptr && i < jntS.count) {
            if (jntS.componentType == 5123) {
                const uint16_t* jp16 = reinterpret_cast<const uint16_t*>(jntS.ptr + i * jntS.stride);
                v.j0 = static_cast<uint8_t>(jp16[0]);
                v.j1 = static_cast<uint8_t>(jp16[1]);
                v.j2 = static_cast<uint8_t>(jp16[2]);
                v.j3 = static_cast<uint8_t>(jp16[3]);
            } else {
                std::memcpy(&v.j0, jntS.ptr + i * jntS.stride, 4);
            }
        } else {
            v.j0 = v.j1 = v.j2 = v.j3 = 0;
        }
        if (wgtS.ptr && i < wgtS.count) {
            std::memcpy(&v.w0, wgtS.ptr + i * wgtS.stride, 16);
        } else {
            v.w0 = 1.0f; v.w1 = v.w2 = v.w3 = 0.0f;
        }
    }

    if (const JsonVal* idxA = prim.get("indices")) {
        const JsonVal* accs = root.get("accessors");
        int comp = accs->arr[idxA->as_int()].get("componentType")->as_int(5123);
        size_t elemSz = (comp == 5125) ? 4 : 2;
        AccessorSlice idxS = get_accessor_slice(root, idxA->as_int(-1), binData, binLen, elemSz);
        out.indices.resize(idxS.count);
        for (size_t i = 0; i < idxS.count; ++i) {
            if (elemSz == 4) {
                out.indices[i] = read_u32(idxS.ptr + i * idxS.stride);
            } else {
                out.indices[i] = read_u16(idxS.ptr + i * idxS.stride);
            }
        }
    }

    // Parse node hierarchy
    if (const JsonVal* nodes = root.get("nodes")) {
        out.nodes.resize(nodes->arr.size());
        for (size_t ni = 0; ni < nodes->arr.size(); ++ni) {
            const JsonVal& jn = nodes->arr[ni];
            GlbNode& n = out.nodes[ni];
            if (const JsonVal* nm = jn.get("name")) n.name = nm->str;
            if (const JsonVal* tr = jn.get("translation"); tr && tr->arr.size() == 3) {
                n.translation = {tr->arr[0].as_float(), tr->arr[1].as_float(), tr->arr[2].as_float()};
            }
            if (const JsonVal* rt = jn.get("rotation"); rt && rt->arr.size() == 4) {
                n.rotation = {rt->arr[0].as_float(), rt->arr[1].as_float(), rt->arr[2].as_float(), rt->arr[3].as_float()};
            }
            if (const JsonVal* sc = jn.get("scale"); sc && sc->arr.size() == 3) {
                n.scale = {sc->arr[0].as_float(1), sc->arr[1].as_float(1), sc->arr[2].as_float(1)};
            }
            n.localBind = Mat4::translate(n.translation) * Mat4::from_quat(n.rotation) * Mat4::scale(n.scale);
            if (const JsonVal* ch = jn.get("children")) {
                for (const auto& c : ch->arr) {
                    int ci = c.as_int(-1);
                    if (ci >= 0 && ci < static_cast<int>(nodes->arr.size())) {
                        n.children.push_back(ci);
                        out.nodes[ci].parent = static_cast<int>(ni);
                    }
                }
            }
        }
    }

    // Parse skin joints & inverseBindMatrices
    if (const JsonVal* skins = root.get("skins"); skins && !skins->arr.empty()) {
        const JsonVal& sk = skins->arr[0];
        if (const JsonVal* jnts = sk.get("joints")) {
            for (size_t ji = 0; ji < jnts->arr.size(); ++ji) {
                int nodeIdx = jnts->arr[ji].as_int(-1);
                out.jointNodeIndices.push_back(nodeIdx);
                if (nodeIdx >= 0 && nodeIdx < static_cast<int>(out.nodes.size())) {
                    const std::string& nm = out.nodes[nodeIdx].name;
                    auto has = [&](const char* sub) { return nm.find(sub) != std::string::npos; };
                    int jid = static_cast<int>(ji);
                    if (has("Hips")) out.rig.hips = jid;
                    else if (has("Spine2")) out.rig.spine2 = jid;
                    else if (has("Spine1")) out.rig.spine1 = jid;
                    else if (has("Spine")) out.rig.spine = jid;
                    else if (has("Neck")) out.rig.neck = jid;
                    else if (has("Head") && !has("End")) out.rig.head = jid;
                    else if (has("LeftShoulder")) out.rig.leftShoulder = jid;
                    else if (has("LeftArm")) out.rig.leftArm = jid;
                    else if (has("LeftForeArm")) out.rig.leftForeArm = jid;
                    else if (has("RightShoulder")) out.rig.rightShoulder = jid;
                    else if (has("RightArm")) out.rig.rightArm = jid;
                    else if (has("RightForeArm")) out.rig.rightForeArm = jid;
                    else if (has("LeftUpLeg")) out.rig.leftUpLeg = jid;
                    else if (has("LeftLeg")) out.rig.leftLeg = jid;
                    else if (has("LeftFoot")) out.rig.leftFoot = jid;
                    else if (has("RightUpLeg")) out.rig.rightUpLeg = jid;
                    else if (has("RightLeg")) out.rig.rightLeg = jid;
                    else if (has("RightFoot")) out.rig.rightFoot = jid;
                }
            }
        }
        if (const JsonVal* ibm = sk.get("inverseBindMatrices")) {
            AccessorSlice ibmS = get_accessor_slice(root, ibm->as_int(-1), binData, binLen, 64);
            out.inverseBindMatrices.resize(ibmS.count);
            for (size_t i = 0; i < ibmS.count; ++i) {
                std::memcpy(out.inverseBindMatrices[i].m, ibmS.ptr + i * ibmS.stride, 64);
            }
        }
    }

    // Extract embedded baseColorTexture & normalTexture if present
    const JsonVal* imgs = root.get("images");
    const JsonVal* bvs = root.get("bufferViews");
    auto load_embedded_img = [&](int imgIdx) -> ImageData {
        if (!imgs || !bvs || imgIdx < 0 || imgIdx >= static_cast<int>(imgs->arr.size())) return {};
        const JsonVal* bvRef = imgs->arr[imgIdx].get("bufferView");
        if (!bvRef) return {};
        int bvIdx = bvRef->as_int(-1);
        if (bvIdx < 0 || bvIdx >= static_cast<int>(bvs->arr.size())) return {};
        size_t off = bvs->arr[bvIdx].get("byteOffset") ? static_cast<size_t>(bvs->arr[bvIdx].get("byteOffset")->as_int(0)) : 0;
        size_t len = bvs->arr[bvIdx].get("byteLength") ? static_cast<size_t>(bvs->arr[bvIdx].get("byteLength")->as_int(0)) : 0;
        if (off + len > binLen) return {};
        return decode_image_memory(binData + off, len, 4);
    };

    const JsonVal* texs = root.get("textures");
    const JsonVal* mats = root.get("materials");
    if (mats && !mats->arr.empty() && texs && imgs) {
        const JsonVal& m = mats->arr[0];
        if (const JsonVal* pbr = m.get("pbrMetallicRoughness")) {
            if (const JsonVal* bc = pbr->get("baseColorTexture"); bc && bc->get("index")) {
                int ti = bc->get("index")->as_int(-1);
                if (ti >= 0 && ti < static_cast<int>(texs->arr.size())) {
                    int ii = texs->arr[ti].get("source") ? texs->arr[ti].get("source")->as_int(-1) : -1;
                    out.diffuseTexture = load_embedded_img(ii);
                }
            }
        }
        if (const JsonVal* nt = m.get("normalTexture"); nt && nt->get("index")) {
            int ti = nt->get("index")->as_int(-1);
            if (ti >= 0 && ti < static_cast<int>(texs->arr.size())) {
                int ii = texs->arr[ti].get("source") ? texs->arr[ti].get("source")->as_int(-1) : -1;
                out.normalTexture = load_embedded_img(ii);
            }
        }
    }

    return out;
}

bool load_static_glb_from_memory(const uint8_t* data, size_t size, StaticMeshBatch& outBatch) {
    SkinnedMeshData tmp = load_glb_from_memory(data, size);
    if (!tmp.valid()) return false;
    outBatch.vertices.resize(tmp.vertices.size());
    for (size_t i = 0; i < tmp.vertices.size(); ++i) {
        const auto& s = tmp.vertices[i];
        outBatch.vertices[i] = {s.px, s.py, s.pz, s.nx, s.ny, s.nz, s.u, s.v};
    }
    outBatch.indices = std::move(tmp.indices);
    return true;
}

void compute_sintya_joint_matrices(
    const SkinnedMeshData& mesh,
    int32_t fsmState,
    float animTime,
    float agitation,
    float walkSpeed,
    std::vector<Mat4>& outJoints)
{
    size_t jointCount = mesh.jointNodeIndices.size();
    outJoints.assign(jointCount, Mat4::identity());
    if (mesh.nodes.empty() || jointCount == 0) return;

    std::vector<Mat4> localMats(mesh.nodes.size());
    for (size_t i = 0; i < mesh.nodes.size(); ++i) {
        localMats[i] = mesh.nodes[i].localBind;
    }

    auto apply_rot = [&](int jointIdx, const Mat4& rot) {
        if (jointIdx < 0 || jointIdx >= static_cast<int>(jointCount)) return;
        int nodeIdx = mesh.jointNodeIndices[jointIdx];
        if (nodeIdx >= 0 && nodeIdx < static_cast<int>(localMats.size())) {
            localMats[nodeIdx] = localMats[nodeIdx] * rot;
        }
    };

    const float strideFreq = (walkSpeed > 3.2f) ? 9.2f : 5.0f;
    const float strideAmp = std::clamp(walkSpeed / 4.2f, 0.0f, 1.0f);
    const float gait = std::sin(animTime * strideFreq);
    const float gaitCos = std::cos(animTime * strideFreq);
    const float breathe = std::sin(animTime * 1.75f);
    const float microTwitch = (agitation > 0.35f)
        ? (std::sin(animTime * 19.3f) * std::cos(animTime * 11.7f) * 0.065f * agitation)
        : 0.0f;

    // Natural hip vertical bob & counter-pelvic yaw during locomotion
    if (strideAmp > 0.05f && mesh.rig.hips >= 0) {
        float bob = std::fabs(gait) * -0.042f * strideAmp;
        apply_rot(mesh.rig.hips, Mat4::translate({0.0f, bob, 0.0f}) * Mat4::rotate_y(gait * 0.09f * strideAmp));
    }

    // Counter-twist torso shoulders + subtle breathing heave
    float torsoTwist = -gait * 0.11f * strideAmp;
    apply_rot(mesh.rig.spine1, Mat4::rotate_x(breathe * 0.025f) * Mat4::rotate_y(torsoTwist * 0.5f));
    apply_rot(mesh.rig.spine2, Mat4::rotate_x(breathe * 0.03f) * Mat4::rotate_y(torsoTwist * 0.5f));

    // Shoulder collar drop + natural arm relaxation out of T-pose
    apply_rot(mesh.rig.leftShoulder, Mat4::rotate_z(0.10f));
    apply_rot(mesh.rig.rightShoulder, Mat4::rotate_z(-0.10f));

    float armDown = 1.12f;
    float lArmSwing = gait * 0.46f * strideAmp;
    float rArmSwing = -gait * 0.46f * strideAmp;

    if (fsmState == 8 /* Attacking */) {
        apply_rot(mesh.rig.spine, Mat4::rotate_x(0.36f));
        apply_rot(mesh.rig.leftArm, Mat4::rotate_z(armDown - 0.45f) * Mat4::rotate_x(-1.25f));
        apply_rot(mesh.rig.rightArm, Mat4::rotate_z(-armDown + 0.45f) * Mat4::rotate_x(-1.25f));
        apply_rot(mesh.rig.leftForeArm, Mat4::rotate_x(-0.35f));
        apply_rot(mesh.rig.rightForeArm, Mat4::rotate_x(-0.35f));
    } else if (fsmState == 0 /* Dormant */ || fsmState == 1 /* Resting */) {
        apply_rot(mesh.rig.spine, Mat4::rotate_x(0.28f + breathe * 0.02f));
        apply_rot(mesh.rig.neck, Mat4::rotate_x(0.24f));
        apply_rot(mesh.rig.head, Mat4::rotate_x(0.32f));
        apply_rot(mesh.rig.leftArm, Mat4::rotate_z(armDown + 0.06f) * Mat4::rotate_x(-0.18f));
        apply_rot(mesh.rig.rightArm, Mat4::rotate_z(-armDown - 0.06f) * Mat4::rotate_x(-0.18f));
        apply_rot(mesh.rig.leftForeArm, Mat4::rotate_x(-0.28f));
        apply_rot(mesh.rig.rightForeArm, Mat4::rotate_x(-0.28f));
    } else {
        float pursueLean = (fsmState == 7 /* Pursuing */ || fsmState == 6 /* Aggressive */) ? 0.16f : 0.04f;
        apply_rot(mesh.rig.spine, Mat4::rotate_x(pursueLean));
        apply_rot(mesh.rig.leftArm, Mat4::rotate_z(armDown) * Mat4::rotate_x(lArmSwing - pursueLean * 0.5f));
        apply_rot(mesh.rig.rightArm, Mat4::rotate_z(-armDown) * Mat4::rotate_x(rArmSwing - pursueLean * 0.5f));
        apply_rot(mesh.rig.leftForeArm, Mat4::rotate_x(-0.26f - std::max(0.0f, -lArmSwing) * 0.35f));
        apply_rot(mesh.rig.rightForeArm, Mat4::rotate_x(-0.26f - std::max(0.0f, -rArmSwing) * 0.35f));
    }

    // Eerie cervical cant + subtle horror twitch
    const float headCant = (fsmState == 2 || fsmState == 6 || agitation > 0.40f)
        ? (0.36f + microTwitch)
        : (std::sin(animTime * 1.15f) * 0.055f + microTwitch * 0.4f);
    apply_rot(mesh.rig.neck, Mat4::rotate_z(headCant * 0.35f));
    apply_rot(mesh.rig.head, Mat4::rotate_z(headCant * 0.65f));

    // Biomechanical leg + knee + ankle gait cycle
    if (strideAmp > 0.05f) {
        float lHip = -gait * 0.54f * strideAmp;
        float rHip = gait * 0.54f * strideAmp;
        float lKnee = std::max(0.05f, gaitCos * 0.68f * strideAmp);
        float rKnee = std::max(0.05f, -gaitCos * 0.68f * strideAmp);
        apply_rot(mesh.rig.leftUpLeg, Mat4::rotate_x(lHip));
        apply_rot(mesh.rig.rightUpLeg, Mat4::rotate_x(rHip));
        apply_rot(mesh.rig.leftLeg, Mat4::rotate_x(lKnee));
        apply_rot(mesh.rig.rightLeg, Mat4::rotate_x(rKnee));
        apply_rot(mesh.rig.leftFoot, Mat4::rotate_x(-lKnee * 0.35f));
        apply_rot(mesh.rig.rightFoot, Mat4::rotate_x(-rKnee * 0.35f));
    }

    // Compute world transforms recursively with memoization
    std::vector<Mat4> globalMats(mesh.nodes.size(), Mat4::identity());
    std::vector<bool> computed(mesh.nodes.size(), false);
    auto eval_global = [&](auto& self, int idx) -> const Mat4& {
        if (computed[idx]) return globalMats[idx];
        int p = mesh.nodes[idx].parent;
        if (p >= 0) {
            globalMats[idx] = self(self, p) * localMats[idx];
        } else {
            globalMats[idx] = localMats[idx];
        }
        computed[idx] = true;
        return globalMats[idx];
    };

    for (size_t ji = 0; ji < jointCount; ++ji) {
        int nodeIdx = mesh.jointNodeIndices[ji];
        if (nodeIdx >= 0 && nodeIdx < static_cast<int>(mesh.nodes.size())) {
            const Mat4& g = eval_global(eval_global, nodeIdx);
            if (ji < mesh.inverseBindMatrices.size()) {
                outJoints[ji] = g * mesh.inverseBindMatrices[ji];
            } else {
                outJoints[ji] = g;
            }
        }
    }
}

} // namespace rq
