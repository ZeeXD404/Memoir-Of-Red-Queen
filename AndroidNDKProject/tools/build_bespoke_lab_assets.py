#!/usr/bin/env python3
"""
Builds bespoke high-detail multi-part 3D laboratory props in glTF 2.0 binary (.glb) format
with analytical smooth normals, UVs, and cleanly grouped triangles.
"""
import json
import math
import os
import struct


class MeshBuilder:
    def __init__(self):
        self.pos = []
        self.norm = []
        self.uv = []
        self.idx = []

    def add_vertex(self, p, n, u, v):
        i = len(self.pos)
        self.pos.append((float(p[0]), float(p[1]), float(p[2])))
        ln = math.sqrt(n[0] * n[0] + n[1] * n[1] + n[2] * n[2]) or 1.0
        self.norm.append((float(n[0] / ln), float(n[1] / ln), float(n[2] / ln)))
        self.uv.append((float(u), float(v)))
        return i

    def add_quad(self, p0, p1, p2, p3, n, uv_scale=1.0):
        w = math.dist(p0, p1) * uv_scale
        h = math.dist(p1, p2) * uv_scale
        b = len(self.pos)
        self.add_vertex(p0, n, 0.0, 0.0)
        self.add_vertex(p1, n, w, 0.0)
        self.add_vertex(p2, n, w, h)
        self.add_vertex(p3, n, 0.0, h)
        self.idx.extend([b, b + 1, b + 2, b, b + 2, b + 3])

    def add_box(self, x0, y0, z0, x1, y1, z1, uv_scale=0.8):
        self.add_quad((x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1), (0, 0, 1), uv_scale)
        self.add_quad((x1, y0, z0), (x0, y0, z0), (x0, y1, z0), (x1, y1, z0), (0, 0, -1), uv_scale)
        self.add_quad((x1, y0, z1), (x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (1, 0, 0), uv_scale)
        self.add_quad((x0, y0, z0), (x0, y0, z1), (x0, y1, z1), (x0, y1, z0), (-1, 0, 0), uv_scale)
        self.add_quad((x0, y1, z1), (x1, y1, z1), (x1, y1, z0), (x0, y1, z0), (0, 1, 0), uv_scale)
        self.add_quad((x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1), (0, -1, 0), uv_scale)

    def add_lathe(self, profile, cx=0.0, cy=0.0, cz=0.0, segs=24, axis='y'):
        """
        profile: list of (radius, axial_offset) bottom->top.
        Smooth radial normals averaged per ring segment.
        """
        rings = len(profile)
        if rings < 2:
            return
        # Compute per-ring 2D normals in (r, y) plane
        ring_norms = []
        for i in range(rings):
            r0, y0 = profile[max(0, i - 1)]
            r1, y1 = profile[min(rings - 1, i + 1)]
            dr = r1 - r0
            dy = y1 - y0
            nr = dy
            ny = -dr
            ln = math.hypot(nr, ny) or 1.0
            ring_norms.append((nr / ln, ny / ln))

        base = len(self.pos)
        for ri, (rad, h) in enumerate(profile):
            nr, nh = ring_norms[ri]
            v = ri / float(rings - 1)
            for si in range(segs + 1):
                ang = (2.0 * math.pi * si) / segs
                ca, sa = math.cos(ang), math.sin(ang)
                u = si / float(segs)
                if axis == 'y':
                    px, py, pz = cx + rad * ca, cy + h, cz + rad * sa
                    nx, ny, nz = nr * ca, nh, nr * sa
                elif axis == 'z':
                    px, py, pz = cx + rad * ca, cy + rad * sa, cz + h
                    nx, ny, nz = nr * ca, nr * sa, nh
                else:
                    px, py, pz = cx + h, cy + rad * ca, cz + rad * sa
                    nx, ny, nz = nh, nr * ca, nr * sa
                self.add_vertex((px, py, pz), (nx, ny, nz), u, v)

        stride = segs + 1
        for ri in range(rings - 1):
            for si in range(segs):
                a = base + ri * stride + si
                b = a + 1
                c = a + stride
                d = c + 1
                self.idx.extend([a, c, b, b, c, d])

    def add_cylinder(self, cx, y0, cz, r, h, segs=20, axis='y'):
        if axis == 'y':
            self.add_lathe([(0.0001, 0.0), (r, 0.0), (r, h), (0.0001, h)], cx, y0, cz, segs, 'y')
        elif axis == 'z':
            self.add_lathe([(0.0001, 0.0), (r, 0.0), (r, h), (0.0001, h)], cx, y0, cz, segs, 'z')
        else:
            self.add_lathe([(0.0001, 0.0), (r, 0.0), (r, h), (0.0001, h)], cx, y0, cz, segs, 'x')

    def add_torus_arc(self, cx, cy, cz, major_r, minor_r, seg_u=24, seg_v=10, arc_rad=math.pi):
        base = len(self.pos)
        for iu in range(seg_u + 1):
            u_ang = (arc_rad * iu) / seg_u
            cu, su = math.cos(u_ang), math.sin(u_ang)
            for iv in range(seg_v + 1):
                v_ang = (2.0 * math.pi * iv) / seg_v
                cv, sv = math.cos(v_ang), math.sin(v_ang)
                rad = major_r + minor_r * cv
                px = cx + rad * cu
                py = cy + rad * su
                pz = cz + minor_r * sv
                nx = cv * cu
                ny = cv * su
                nz = sv
                self.add_vertex((px, py, pz), (nx, ny, nz), iu / float(seg_u), iv / float(seg_v))
        stride = seg_v + 1
        for iu in range(seg_u):
            for iv in range(seg_v):
                a = base + iu * stride + iv
                b = a + 1
                c = a + stride
                d = c + 1
                self.idx.extend([a, b, c, b, d, c])

    def export_glb(self, out_path, name="RedQueenProp"):
        vcount = len(self.pos)
        icount = len(self.idx)
        assert vcount > 0 and icount > 0

        minp = [min(p[k] for p in self.pos) for k in range(3)]
        maxp = [max(p[k] for p in self.pos) for k in range(3)]

        bin_chunks = bytearray()
        # 0: POSITION (float32 VEC3)
        pos_off = 0
        for p in self.pos:
            bin_chunks.extend(struct.pack("<fff", *p))
        pos_len = len(bin_chunks) - pos_off

        # 1: NORMAL (float32 VEC3)
        norm_off = len(bin_chunks)
        for n in self.norm:
            bin_chunks.extend(struct.pack("<fff", *n))
        norm_len = len(bin_chunks) - norm_off

        # 2: TEXCOORD_0 (float32 VEC2)
        uv_off = len(bin_chunks)
        for uv in self.uv:
            bin_chunks.extend(struct.pack("<ff", *uv))
        uv_len = len(bin_chunks) - uv_off

        # 3: indices (uint16 or uint32)
        idx_off = len(bin_chunks)
        use_u32 = vcount > 65535
        comp_type = 5125 if use_u32 else 5123
        fmt = "<I" if use_u32 else "<H"
        for ix in self.idx:
            bin_chunks.extend(struct.pack(fmt, ix))
        idx_len = len(bin_chunks) - idx_off

        while len(bin_chunks) % 4 != 0:
            bin_chunks.append(0)

        gltf = {
            "asset": {"version": "2.0", "generator": "MemoirOfRedQueen-AssetGen"},
            "scene": 0,
            "scenes": [{"nodes": [0]}],
            "nodes": [{"name": name, "mesh": 0}],
            "meshes": [{
                "name": name,
                "primitives": [{
                    "attributes": {"POSITION": 0, "NORMAL": 1, "TEXCOORD_0": 2},
                    "indices": 3
                }]
            }],
            "buffers": [{"byteLength": len(bin_chunks)}],
            "bufferViews": [
                {"buffer": 0, "byteOffset": pos_off, "byteLength": pos_len, "target": 34962},
                {"buffer": 0, "byteOffset": norm_off, "byteLength": norm_len, "target": 34962},
                {"buffer": 0, "byteOffset": uv_off, "byteLength": uv_len, "target": 34962},
                {"buffer": 0, "byteOffset": idx_off, "byteLength": idx_len, "target": 34963},
            ],
            "accessors": [
                {"bufferView": 0, "componentType": 5126, "count": vcount, "type": "VEC3", "min": minp, "max": maxp},
                {"bufferView": 1, "componentType": 5126, "count": vcount, "type": "VEC3"},
                {"bufferView": 2, "componentType": 5126, "count": vcount, "type": "VEC2"},
                {"bufferView": 3, "componentType": comp_type, "count": icount, "type": "SCALAR"},
            ]
        }

        jbytes = json.dumps(gltf, separators=(",", ":")).encode("utf-8")
        while len(jbytes) % 4 != 0:
            jbytes += b" "

        total_len = 12 + 8 + len(jbytes) + 8 + len(bin_chunks)
        os.makedirs(os.path.dirname(out_path), exist_ok=True)
        with open(out_path, "wb") as f:
            f.write(struct.pack("<III", 0x46546C67, 2, total_len))
            f.write(struct.pack("<II", len(jbytes), 0x4E4F534A))
            f.write(jbytes)
            f.write(struct.pack("<II", len(bin_chunks), 0x004E4942))
            f.write(bin_chunks)
        print(f"Exported {out_path}: {vcount} verts, {icount // 3} tris")


def build_cryo_capsule(out_dir):
    m = MeshBuilder()
    # Heavy base plinth + upper bed deck
    m.add_box(-1.08, 0.0, -0.58, 1.08, 0.14, 0.58)
    m.add_box(-0.96, 0.52, -0.46, 0.96, 0.72, 0.46)
    # 4 hydraulic support cylinders
    for sx in (-0.82, 0.82):
        for sz in (-0.36, 0.36):
            m.add_cylinder(sx, 0.14, sz, 0.065, 0.38, segs=16)
            m.add_cylinder(sx, 0.18, sz, 0.09, 0.08, segs=16)
    # Headboard sensor housing + side cryo manifold pipes
    m.add_box(-1.04, 0.72, -0.44, -0.74, 1.18, 0.44)
    m.add_cylinder(-0.98, 0.25, -0.50, 0.035, 1.96, segs=12, axis='x')
    m.add_cylinder(-0.98, 0.38, 0.50, 0.035, 1.96, segs=12, axis='x')
    # Curved containment frame arches over patient slab
    for ax in (-0.55, 0.0, 0.55):
        # Arch rotates into YZ plane by swapping coordinates or building ring along Z
        base = len(m.pos)
        seg_u, seg_v = 18, 8
        for iu in range(seg_u + 1):
            ua = math.pi * iu / seg_u
            cu, su = math.cos(ua), math.sin(ua)
            for iv in range(seg_v + 1):
                va = 2.0 * math.pi * iv / seg_v
                cv, sv = math.cos(va), math.sin(va)
                rad = 0.46 + 0.028 * cv
                px = ax + 0.028 * sv
                py = 0.72 + rad * su
                pz = rad * cu
                m.add_vertex((px, py, pz), (sv, cv * su, cv * cu), iu / float(seg_u), iv / float(seg_v))
        stride = seg_v + 1
        for iu in range(seg_u):
            for iv in range(seg_v):
                a = base + iu * stride + iv
                b, c, d = a + 1, a + stride, a + stride + 1
                m.idx.extend([a, c, b, b, c, d])
    m.export_glb(os.path.join(out_dir, "prop_cryo_capsule.glb"), "CryoContainmentPod")


def build_redqueen_console(out_dir):
    m = MeshBuilder()
    # Desk pedestal legs + beveled workstation surface
    m.add_box(-0.56, 0.0, -0.88, -0.42, 0.84, 0.88)
    m.add_box(0.32, 0.0, -0.88, 0.48, 0.84, -0.68)
    m.add_box(0.32, 0.0, 0.68, 0.48, 0.84, 0.88)
    m.add_box(-0.60, 0.84, -0.96, 0.54, 0.92, 0.96)
    # Curved triple-bezel monitor frame & stand neck
    m.add_box(-0.34, 0.92, -0.10, -0.22, 1.18, 0.10)
    m.add_box(-0.28, 1.06, -0.58, -0.20, 1.62, 0.58)
    # Side angled wing bezels
    m.add_box(-0.24, 1.08, -0.90, -0.16, 1.56, -0.58)
    m.add_box(-0.24, 1.08, 0.58, -0.16, 1.56, 0.90)
    # Dual heavy vertical cable conduits up ceiling
    m.add_cylinder(-0.52, 0.92, -0.78, 0.045, 2.25, segs=12)
    m.add_cylinder(-0.52, 0.92, 0.78, 0.045, 2.25, segs=12)
    # Keyboard tray + mouse pad
    m.add_box(-0.08, 0.92, -0.34, 0.18, 0.96, 0.24)
    m.export_glb(os.path.join(out_dir, "prop_redqueen_console.glb"), "RedQueenConsole")


def build_compounding_rig(out_dir):
    m = MeshBuilder()
    # Heavy stainless lab table
    for lx in (-0.55, 0.55):
        for lz in (-0.98, 0.98):
            m.add_cylinder(lx, 0.0, lz, 0.04, 0.88, segs=12)
    m.add_box(-0.64, 0.88, -1.08, 0.64, 0.95, 1.08)
    # Central centrifuge drum + lid
    m.add_lathe([
        (0.001, 0.0), (0.24, 0.0), (0.25, 0.26), (0.22, 0.34), (0.08, 0.37), (0.001, 0.37)
    ], cx=-0.10, cy=0.95, cz=0.0, segs=24)
    # Lathed round-bottom distillation flask + neck
    m.add_lathe([
        (0.001, 0.0), (0.08, 0.0), (0.14, 0.10), (0.13, 0.20),
        (0.045, 0.28), (0.045, 0.42), (0.058, 0.43), (0.001, 0.43)
    ], cx=0.14, cy=0.95, cz=-0.52, segs=20)
    # Erlenmeyer reagent flask
    m.add_lathe([
        (0.001, 0.0), (0.12, 0.0), (0.11, 0.04), (0.038, 0.26),
        (0.038, 0.35), (0.048, 0.36), (0.001, 0.36)
    ], cx=0.18, cy=0.95, cz=0.52, segs=20)
    # Support retort stand rod & clamp arm
    m.add_cylinder(-0.28, 0.95, -0.52, 0.015, 0.62, segs=10)
    m.add_box(-0.28, 1.30, -0.54, 0.14, 1.33, -0.50)
    m.export_glb(os.path.join(out_dir, "prop_compounding_rig.glb"), "ArrheniusRig")


def build_industrial_lamp(out_dir):
    m = MeshBuilder()
    # Canopy + downrod + flared spun shade
    m.add_lathe([
        (0.001, 0.0), (0.09, 0.0), (0.05, -0.05), (0.018, -0.06),
        (0.018, -0.42), (0.08, -0.46), (0.28, -0.62), (0.26, -0.63),
        (0.07, -0.48), (0.001, -0.48)
    ], cx=0.0, cy=0.0, cz=0.0, segs=24)
    # Exposed bulb
    m.add_lathe([
        (0.001, -0.50), (0.045, -0.53), (0.052, -0.59), (0.032, -0.64), (0.001, -0.65)
    ], cx=0.0, cy=0.0, cz=0.0, segs=16)
    m.export_glb(os.path.join(out_dir, "prop_industrial_lamp.glb"), "IndustrialLamp")


def build_reagent_vial(out_dir):
    m = MeshBuilder()
    m.add_lathe([
        (0.001, 0.0), (0.075, 0.0), (0.08, 0.02), (0.08, 0.19),
        (0.04, 0.24), (0.04, 0.30), (0.048, 0.31), (0.048, 0.36), (0.001, 0.36)
    ], cx=0.0, cy=0.0, cz=0.0, segs=20)
    m.export_glb(os.path.join(out_dir, "prop_reagent_vial.glb"), "ReagentVial")


def build_breaker_cabinet(out_dir):
    m = MeshBuilder()
    m.add_box(-0.14, 0.0, -0.46, 0.14, 1.15, 0.46)
    m.add_box(-0.18, 0.06, -0.40, -0.14, 1.09, 0.40) # Raised door face
    # Heavy cranked throw lever
    m.add_box(-0.26, 0.56, 0.26, -0.18, 0.62, 0.48)
    m.add_cylinder(-0.26, 0.54, 0.48, 0.03, 0.18, segs=12)
    # Top & bottom steel electrical conduits
    m.add_cylinder(0.0, 1.15, -0.22, 0.035, 1.05, segs=12)
    m.add_cylinder(0.0, 1.15, 0.22, 0.035, 1.05, segs=12)
    m.export_glb(os.path.join(out_dir, "prop_breaker_cabinet.glb"), "BreakerCabinet")


def build_armored_door(out_dir):
    # Normalized hinge at (0,0,0), span X=[0..1], Y=[0..1], thickness Z=[-0.5..0.5]
    # Note: world_lab scales by (1.56, 2.32, 0.08), so Z thickness in local units is +/-0.5
    m = MeshBuilder()
    # Left & right vertical stiles + top/bottom/mid rails around recessed vision window
    m.add_box(0.0, 0.0, -0.48, 0.22, 1.0, 0.48)
    m.add_box(0.78, 0.0, -0.48, 1.0, 1.0, 0.48)
    m.add_box(0.22, 0.0, -0.48, 0.78, 0.46, 0.48)   # Lower kick panel
    m.add_box(0.22, 0.86, -0.48, 0.78, 1.0, 0.48)   # Upper rail
    # Central steel spine + window mullion bars
    m.add_box(0.46, 0.46, -0.42, 0.54, 0.86, 0.42)
    m.add_box(0.22, 0.44, -0.62, 0.78, 0.48, 0.62)  # Window sill lip
    m.add_box(0.22, 0.84, -0.62, 0.78, 0.88, 0.62)  # Window top molding
    # Hinge barrels at X=0
    m.add_cylinder(0.0, 0.14, 0.0, 0.025, 0.09, segs=10)
    m.add_cylinder(0.0, 0.80, 0.0, 0.025, 0.09, segs=10)
    # Lever handles front & back at X=0.88, Y=0.45
    m.add_box(0.84, 0.42, -0.78, 0.93, 0.49, 0.78)
    m.add_box(0.75, 0.445, -1.15, 0.91, 0.47, -0.78)
    m.add_box(0.75, 0.445, 0.78, 0.91, 0.47, 1.15)
    m.export_glb(os.path.join(out_dir, "prop_armored_door.glb"), "ArmoredLabDoor")


def main():
    out_dir = "AndroidNDKProject/app/src/main/assets/Props"
    build_cryo_capsule(out_dir)
    build_redqueen_console(out_dir)
    build_compounding_rig(out_dir)
    build_industrial_lamp(out_dir)
    build_reagent_vial(out_dir)
    build_breaker_cabinet(out_dir)
    build_armored_door(out_dir)


if __name__ == "__main__":
    main()
