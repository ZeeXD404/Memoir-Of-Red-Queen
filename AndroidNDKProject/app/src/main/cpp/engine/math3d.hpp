#pragma once

#include <algorithm>
#include <cmath>
#include <cstdint>

namespace rq {

constexpr float kPi = 3.14159265358979323846f;
constexpr float kDegToRad = kPi / 180.0f;
constexpr float kRadToDeg = 180.0f / kPi;

struct Vec2 {
    float x = 0.0f;
    float y = 0.0f;
};

struct Vec3 {
    float x = 0.0f;
    float y = 0.0f;
    float z = 0.0f;

    Vec3 operator+(const Vec3& o) const { return {x + o.x, y + o.y, z + o.z}; }
    Vec3 operator-(const Vec3& o) const { return {x - o.x, y - o.y, z - o.z}; }
    Vec3 operator*(float s) const { return {x * s, y * s, z * s}; }
    Vec3& operator+=(const Vec3& o) { x += o.x; y += o.y; z += o.z; return *this; }
};

struct Vec4 {
    float x = 0.0f;
    float y = 0.0f;
    float z = 0.0f;
    float w = 0.0f;
};

struct Quat {
    float x = 0.0f;
    float y = 0.0f;
    float z = 0.0f;
    float w = 1.0f;
};

inline float dot(const Vec3& a, const Vec3& b) {
    return a.x * b.x + a.y * b.y + a.z * b.z;
}

inline Vec3 cross(const Vec3& a, const Vec3& b) {
    return {
        a.y * b.z - a.z * b.y,
        a.z * b.x - a.x * b.z,
        a.x * b.y - a.y * b.x
    };
}

inline float length_sq(const Vec3& v) {
    return dot(v, v);
}

inline float length(const Vec3& v) {
    return std::sqrt(length_sq(v));
}

inline float distance(const Vec3& a, const Vec3& b) {
    return length(a - b);
}

inline Vec3 normalize(const Vec3& v) {
    float len = length(v);
    if (len < 1e-6f) return {0.0f, 0.0f, 1.0f};
    return {v.x / len, v.y / len, v.z / len};
}

struct Mat4 {
    // Column-major OpenGL layout: m[col * 4 + row]
    float m[16] = {
        1, 0, 0, 0,
        0, 1, 0, 0,
        0, 0, 1, 0,
        0, 0, 0, 1
    };

    static Mat4 identity() { return Mat4{}; }

    static Mat4 translate(const Vec3& t) {
        Mat4 r;
        r.m[12] = t.x;
        r.m[13] = t.y;
        r.m[14] = t.z;
        return r;
    }

    static Mat4 scale(const Vec3& s) {
        Mat4 r;
        r.m[0] = s.x;
        r.m[5] = s.y;
        r.m[10] = s.z;
        return r;
    }

    static Mat4 rotate_x(float rad) {
        Mat4 r;
        float c = std::cos(rad), s = std::sin(rad);
        r.m[5] = c;  r.m[6] = s;
        r.m[9] = -s; r.m[10] = c;
        return r;
    }

    static Mat4 rotate_y(float rad) {
        Mat4 r;
        float c = std::cos(rad), s = std::sin(rad);
        r.m[0] = c;  r.m[2] = -s;
        r.m[8] = s;  r.m[10] = c;
        return r;
    }

    static Mat4 rotate_z(float rad) {
        Mat4 r;
        float c = std::cos(rad), s = std::sin(rad);
        r.m[0] = c;  r.m[1] = s;
        r.m[4] = -s; r.m[5] = c;
        return r;
    }

    static Mat4 from_quat(const Quat& q) {
        float x = q.x, y = q.y, z = q.z, w = q.w;
        float n = std::sqrt(x * x + y * y + z * z + w * w);
        if (n > 1e-6f) {
            x /= n; y /= n; z /= n; w /= n;
        }
        Mat4 r;
        r.m[0] = 1.0f - 2.0f * (y * y + z * z);
        r.m[1] = 2.0f * (x * y + z * w);
        r.m[2] = 2.0f * (x * z - y * w);
        r.m[4] = 2.0f * (x * y - z * w);
        r.m[5] = 1.0f - 2.0f * (x * x + z * z);
        r.m[6] = 2.0f * (y * z + x * w);
        r.m[8] = 2.0f * (x * z + y * w);
        r.m[9] = 2.0f * (y * z - x * w);
        r.m[10] = 1.0f - 2.0f * (x * x + y * y);
        return r;
    }

    static Mat4 perspective(float fovYDeg, float aspect, float zNear, float zFar) {
        Mat4 r{};
        for (float& v : r.m) v = 0.0f;
        float f = 1.0f / std::tan(fovYDeg * kDegToRad * 0.5f);
        r.m[0] = f / std::max(aspect, 0.01f);
        r.m[5] = f;
        r.m[10] = (zFar + zNear) / (zNear - zFar);
        r.m[11] = -1.0f;
        r.m[14] = (2.0f * zFar * zNear) / (zNear - zFar);
        return r;
    }

    static Mat4 ortho(float left, float right, float bottom, float top, float zNear, float zFar) {
        Mat4 r;
        r.m[0] = 2.0f / (right - left);
        r.m[5] = 2.0f / (top - bottom);
        r.m[10] = -2.0f / (zFar - zNear);
        r.m[12] = -(right + left) / (right - left);
        r.m[13] = -(top + bottom) / (top - bottom);
        r.m[14] = -(zFar + zNear) / (zFar - zNear);
        return r;
    }

    static Mat4 look_at(const Vec3& eye, const Vec3& target, const Vec3& up) {
        Vec3 f = normalize(target - eye);
        Vec3 s = normalize(cross(f, up));
        Vec3 u = cross(s, f);
        Mat4 r;
        r.m[0] = s.x;  r.m[4] = s.y;  r.m[8] = s.z;
        r.m[1] = u.x;  r.m[5] = u.y;  r.m[9] = u.z;
        r.m[2] = -f.x; r.m[6] = -f.y; r.m[10] = -f.z;
        r.m[12] = -dot(s, eye);
        r.m[13] = -dot(u, eye);
        r.m[14] = dot(f, eye);
        return r;
    }
};

inline Mat4 operator*(const Mat4& a, const Mat4& b) {
    Mat4 r{};
    for (int col = 0; col < 4; ++col) {
        for (int row = 0; row < 4; ++row) {
            r.m[col * 4 + row] =
                a.m[0 * 4 + row] * b.m[col * 4 + 0] +
                a.m[1 * 4 + row] * b.m[col * 4 + 1] +
                a.m[2 * 4 + row] * b.m[col * 4 + 2] +
                a.m[3 * 4 + row] * b.m[col * 4 + 3];
        }
    }
    return r;
}

inline Vec3 transform_point(const Mat4& m, const Vec3& p) {
    float x = m.m[0] * p.x + m.m[4] * p.y + m.m[8] * p.z + m.m[12];
    float y = m.m[1] * p.x + m.m[5] * p.y + m.m[9] * p.z + m.m[13];
    float z = m.m[2] * p.x + m.m[6] * p.y + m.m[10] * p.z + m.m[14];
    return {x, y, z};
}

struct AABB {
    Vec3 min;
    Vec3 max;

    bool overlaps_xz_circle(float cx, float cz, float radius, float footY, float headY) const {
        if (headY <= min.y || footY >= max.y) return false;
        float closestX = std::clamp(cx, min.x, max.x);
        float closestZ = std::clamp(cz, min.z, max.z);
        float dx = cx - closestX;
        float dz = cz - closestZ;
        return (dx * dx + dz * dz) < (radius * radius);
    }

    bool ray_intersect(const Vec3& origin, const Vec3& dir, float maxDist, float& outT) const {
        float tmin = 0.0f;
        float tmax = maxDist;
        const float o[3] = {origin.x, origin.y, origin.z};
        const float d[3] = {dir.x, dir.y, dir.z};
        const float bmin[3] = {min.x, min.y, min.z};
        const float bmax[3] = {max.x, max.y, max.z};
        for (int i = 0; i < 3; ++i) {
            if (std::fabs(d[i]) < 1e-6f) {
                if (o[i] < bmin[i] || o[i] > bmax[i]) return false;
            } else {
                float inv = 1.0f / d[i];
                float t1 = (bmin[i] - o[i]) * inv;
                float t2 = (bmax[i] - o[i]) * inv;
                if (t1 > t2) std::swap(t1, t2);
                tmin = std::max(tmin, t1);
                tmax = std::min(tmax, t2);
                if (tmin > tmax) return false;
            }
        }
        outT = tmin;
        return true;
    }
};

} // namespace rq
