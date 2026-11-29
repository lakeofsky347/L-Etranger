"""Outstander V4 — Concept-art-crisp precision hard-surface Blender generator.

Builds 4 hero vehicles (Algiers_CargoSteamer_Tripo, Algiers_BelcourtTram_Tripo,
Algiers_HarborCrane_Tripo, Algiers_ColonialBus_Tripo) into Assets/_Project/Models/TripoHero/
and 2 Mediterranean street/architectural dressing assets (Algiers_StreetBenchPlanter,
Algiers_RearTownhouseFacade) into Assets/_Project/Models/Scenes/.

All meshes are authored in Unity metres (X right, Y up, Z forward, bottom-center pivot Y=0),
exported with clean planar box-projected UVs, 0 inverted normals, 0 zero-area faces, and
100% canonical Mat_*/Accent_* material slots.
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from scene_common import (
    CANONICAL_MATERIALS,
    FacetedBuilder,
    arch_profile,
    chamfered_rectangle,
    get_material,
    rectangular_ring,
    reset_scene,
    u2b,
)

PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
TRIPO_OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "_Project", "Models", "TripoHero")
SCENES_OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "_Project", "Models", "Scenes")
os.makedirs(TRIPO_OUT_DIR, exist_ok=True)
os.makedirs(SCENES_OUT_DIR, exist_ok=True)

# Canonical material shortcuts
IRON = "Mat_WroughtIron"
GUNMETAL = "Mat_Gunmetal"
TERRA_DARK = "Mat_TerracottaDark"
CORAL = "Mat_CoralTerracotta"
PLASTER = "Mat_WarmPlaster"
SAFFRON = "Mat_SaffronWall"
OCHRE = "Mat_WarmOchre"
CREAM = "Mat_CreamStone"
WOOD = "Mat_MahoganyWood"
BRASS = "Mat_BrassGold"
GLASS = "Mat_DeepOcean"
GLOW = "Accent_WindowGlow"
TRAM_RED = "Accent_TramRed"
TRAM_GOLD = "Accent_TramGold"
COBALT = "Mat_CobaltShutter"
TEAL = "Mat_TurquoiseShutter"
EMERALD = "Mat_PalmEmerald"
TRUNK = "Mat_PalmTrunk"


def _signed_volume_of_component(faces):
    """Compute signed volume of a triangulated face component in Blender space."""
    vol = 0.0
    for f in faces:
        verts = f.verts
        if len(verts) < 3:
            continue
        v0 = verts[0].co
        for i in range(1, len(verts) - 1):
            vol += v0.dot(verts[i].co.cross(verts[i + 1].co)) / 6.0
    return vol


def _connected_face_components(bm):
    """Partition bmesh faces into edge-connected shells."""
    visited = set()
    components = []
    for f in bm.faces:
        if f in visited:
            continue
        comp = []
        stack = [f]
        visited.add(f)
        while stack:
            cur = stack.pop()
            comp.append(cur)
            for e in cur.edges:
                for nf in e.link_faces:
                    if nf not in visited:
                        visited.add(nf)
                        stack.append(nf)
        components.append(comp)
    return components


def apply_box_planar_uvs(bm, uv_scale=0.5):
    """Assign distortion-free world-space planar UV coordinates per face."""
    uv_layer = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        if az >= ax and az >= ay:
            # Top / bottom face -> project XY
            sign = 1.0 if n.z >= 0.0 else -1.0
            for loop in f.loops:
                co = loop.vert.co
                loop[uv_layer].uv = (co.x * uv_scale * sign, co.y * uv_scale)
        elif ax >= ay and ax >= az:
            # Side X face -> project YZ
            sign = 1.0 if n.x >= 0.0 else -1.0
            for loop in f.loops:
                co = loop.vert.co
                loop[uv_layer].uv = (co.y * uv_scale * sign, co.z * uv_scale)
        else:
            # Front / back Y face -> project XZ
            sign = 1.0 if n.y >= 0.0 else -1.0
            for loop in f.loops:
                co = loop.vert.co
                loop[uv_layer].uv = (co.x * uv_scale * sign, co.z * uv_scale)


class PrecisionBuilder(FacetedBuilder):
    """Hard-surface precision builder with UV projection, normal audit, and exact bounds."""

    def __init__(self, name, uv_scale=0.5):
        super().__init__(name)
        self.uv_scale = uv_scale

    def wheel(self, cx, cy, cz, radius, width, tire_mat=IRON, rim_mat=CREAM, hub_mat=BRASS, sides=16, side_sign=1):
        """Chunky stylized vehicle wheel aligned along Unity X axle."""
        hw = width * 0.5
        bev = min(width * 0.14, radius * 0.14)
        # Main tire drum (slightly chamfered tread)
        self.turn(
            [
                (radius * 0.88, -hw),
                (radius, -hw + bev),
                (radius, hw - bev),
                (radius * 0.88, hw),
            ],
            tire_mat,
            center=(cx, cy, cz),
            sides=sides,
            axis="x",
        )
        # Rim dish on outer side (and inner side for clean silhouette)
        rim_r = radius * 0.62
        out_x = side_sign * (hw + 0.008)
        in_x = side_sign * (hw - 0.025)
        x0, x1 = sorted((in_x, out_x))
        self.turn(
            [(rim_r, x0), (rim_r * 0.94, x1)],
            rim_mat,
            center=(cx, cy, cz),
            sides=sides,
            axis="x",
        )
        # Hubcap dome on outer side
        hub_r = radius * 0.28
        hx0, hx1 = sorted((side_sign * (hw + 0.005), side_sign * (hw + 0.045)))
        self.turn(
            [(hub_r, hx0), (hub_r * 0.72, hx1)],
            hub_mat,
            center=(cx, cy, cz),
            sides=max(10, sides // 2),
            axis="x",
        )

    def recessed_window_z(
        self,
        cx,
        cy,
        z_wall,
        w,
        h,
        frame_mat,
        glass_mat=GLASS,
        facing=1,
        frame_t=0.045,
        frame_proj=0.045,
        recess=0.018,
        mullion_h=0,
        mullion_v=0,
    ):
        """Crisp framed recessed window on a +/-Z facing wall (glass sits proud of solid backing wall, frame projects further)."""
        hw, hh = w * 0.5, h * 0.5
        z_back = z_wall - facing * 0.010
        z_glass = z_wall + facing * 0.018
        z_out = z_glass + facing * max(0.030, frame_proj)
        zf0, zf1 = sorted((z_back, z_out))
        # Outer 4 frame bars forming a genuine recessed pocket around the glass
        self.box(cx - hw, cx + hw, cy - hh, cy - hh + frame_t, zf0, zf1, frame_mat)
        self.box(cx - hw, cx + hw, cy + hh - frame_t, cy + hh, zf0, zf1, frame_mat)
        self.box(cx - hw, cx - hw + frame_t, cy - hh + frame_t, cy + hh - frame_t, zf0, zf1, frame_mat)
        self.box(cx + hw - frame_t, cx + hw, cy - hh + frame_t, cy + hh - frame_t, zf0, zf1, frame_mat)
        # Visible recessed glass pane (proud of backing wall, recessed behind outer frame!)
        zg0, zg1 = sorted((z_wall + facing * 0.004, z_glass))
        self.box(
            cx - hw + frame_t * 0.85,
            cx + hw - frame_t * 0.85,
            cy - hh + frame_t * 0.85,
            cy + hh - frame_t * 0.85,
            zg0,
            zg1,
            glass_mat,
        )
        # Optional mullions sitting cleanly between glass and outer frame lip
        zm0, zm1 = sorted((z_glass - facing * 0.004, z_glass + facing * (frame_proj * 0.72)))
        if mullion_h > 0:
            for k in range(1, mullion_h + 1):
                my = cy - hh + h * (k / (mullion_h + 1))
                self.box(cx - hw + frame_t * 0.85, cx + hw - frame_t * 0.85, my - 0.016, my + 0.016, zm0, zm1, frame_mat)
        if mullion_v > 0:
            for k in range(1, mullion_v + 1):
                mx = cx - hw + w * (k / (mullion_v + 1))
                self.box(mx - 0.016, mx + 0.016, cy - hh + frame_t * 0.85, cy + hh - frame_t * 0.85, zm0, zm1, frame_mat)

    def recessed_window_x(
        self,
        x_wall,
        cy,
        cz,
        w_z,
        h,
        frame_mat,
        glass_mat=GLASS,
        facing=1,
        frame_t=0.042,
        frame_proj=0.042,
        recess=0.018,
        transom_frac=None,
        mullion_v=0,
    ):
        """Crisp framed recessed window on a +/-X facing wall (glass proud of solid wall, frame projects further)."""
        hw, hh = w_z * 0.5, h * 0.5
        x_back = x_wall - facing * 0.010
        x_glass = x_wall + facing * 0.018
        x_out = x_glass + facing * max(0.030, frame_proj)
        xf0, xf1 = sorted((x_back, x_out))
        self.box(xf0, xf1, cy - hh, cy - hh + frame_t, cz - hw, cz + hw, frame_mat)
        self.box(xf0, xf1, cy + hh - frame_t, cy + hh, cz - hw, cz + hw, frame_mat)
        self.box(xf0, xf1, cy - hh + frame_t, cy + hh - frame_t, cz - hw, cz - hw + frame_t, frame_mat)
        self.box(xf0, xf1, cy - hh + frame_t, cy + hh - frame_t, cz + hw - frame_t, cz + hw, frame_mat)
        xg0, xg1 = sorted((x_wall + facing * 0.004, x_glass))
        self.box(
            xg0,
            xg1,
            cy - hh + frame_t * 0.85,
            cy + hh - frame_t * 0.85,
            cz - hw + frame_t * 0.85,
            cz + hw - frame_t * 0.85,
            glass_mat,
        )
        xm0, xm1 = sorted((x_glass - facing * 0.004, x_glass + facing * (frame_proj * 0.72)))
        if transom_frac is not None:
            ty = cy - hh + h * transom_frac
            self.box(xm0, xm1, ty - 0.016, ty + 0.016, cz - hw + frame_t * 0.85, cz + hw - frame_t * 0.85, frame_mat)
        if mullion_v > 0:
            for k in range(1, mullion_v + 1):
                mz = cz - hw + w_z * (k / (mullion_v + 1))
                self.box(xm0, xm1, cy - hh + frame_t * 0.85, cy + hh - frame_t * 0.85, mz - 0.015, mz + 0.015, frame_mat)

    def ellipsoid_blob(self, cx, cy, cz, rx, ry, rz, material, rings=5, segs=10):
        """Closed faceted organic ellipsoid (used for sculpted Mediterranean foliage)."""
        loft_rings = []
        # Small polar rings (never zero radius, so zero degenerate faces)
        eps = 0.08
        for i in range(rings + 1):
            phi = -math.pi * 0.5 + math.pi * (i / rings)
            cp = max(eps, math.cos(phi))
            sp = math.sin(phi)
            ring = []
            for j in range(segs):
                th = math.tau * j / segs
                ring.append((cx + rx * cp * math.cos(th), cy + ry * sp, cz + rz * cp * math.sin(th)))
            loft_rings.append(ring)
        self.loft(loft_rings, material)

    def finalize_and_export(self, out_dir, target_dims=None, smooth=False):
        """Triangulate, audit normals, enforce exact bounds if given, apply UVs, export FBX."""
        reset_scene()
        bmesh.ops.triangulate(self.mesh, faces=list(self.mesh.faces), quad_method="SHORT_EDGE")
        # Remove any tiny/zero-area triangles
        bad = [f for f in self.mesh.faces if f.calc_area() < 1e-7]
        if bad:
            bmesh.ops.delete(self.mesh, geom=bad, context="FACES")

        # Orient every edge-connected closed shell consistently outward
        bmesh.ops.recalc_face_normals(self.mesh, faces=list(self.mesh.faces))
        for comp in _connected_face_components(self.mesh):
            if _signed_volume_of_component(comp) < 0.0:
                bmesh.ops.reverse_faces(self.mesh, faces=comp)

        # Normalize to exact target dimensions if requested (preserve center X/Z and bottom Y=0)
        if target_dims is not None:
            tw, td, th = target_dims
            # In Blender space (via u2b): X = -UnityX (W), Y = -UnityZ (D), Z = UnityY (H)
            xs = [v.co.x for v in self.mesh.verts]
            ys = [v.co.y for v in self.mesh.verts]
            zs = [v.co.z for v in self.mesh.verts]
            min_x, max_x = min(xs), max(xs)
            min_y, max_y = min(ys), max(ys)
            min_z, max_z = min(zs), max(zs)
            cx = 0.5 * (min_x + max_x)
            cy = 0.5 * (min_y + max_y)
            cz = min_z
            sx = tw / max(max_x - min_x, 1e-6)
            sy = td / max(max_y - min_y, 1e-6)
            sz = th / max(max_z - min_z, 1e-6)
            for v in self.mesh.verts:
                v.co.x = (v.co.x - cx) * sx
                v.co.y = (v.co.y - cy) * sy
                v.co.z = (v.co.z - cz) * sz
            self.mesh.normal_update()

        # Generate clean world-scale planar UVs
        apply_box_planar_uvs(self.mesh, uv_scale=self.uv_scale)

        mesh = bpy.data.meshes.new(self.name)
        self.mesh.to_mesh(mesh)
        self.mesh.free()

        for mname in self.materials:
            assert mname in CANONICAL_MATERIALS, f"Non-canonical material {mname}"
            mesh.materials.append(get_material(mname))
        mesh.polygons.foreach_set("use_smooth", [smooth] * len(mesh.polygons))
        mesh.update()

        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(obj)
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)

        path = os.path.join(out_dir, self.name + ".fbx")
        status = bpy.ops.export_scene.fbx(
            filepath=path,
            use_selection=True,
            object_types={"MESH"},
            axis_forward="-Z",
            axis_up="Y",
            bake_space_transform=True,
            apply_scale_options="FBX_SCALE_ALL",
            mesh_smooth_type="FACE",
            use_mesh_modifiers=False,
            add_leaf_bones=False,
            embed_textures=False,
        )
        if status != {"FINISHED"}:
            raise RuntimeError(f"Failed to export {path}: {status}")
        return path


# =============================================================================
# 1. ALGIERS CARGO STEAMER (6.20m x 24.00m x 8.80m, +Z = bow)
# =============================================================================
def _steamer_hull_ring(y, z_stern, z_bow, half_beam, bow_sharp=0.14, stern_round=0.42):
    """Build a symmetrical closed ship waterline ring in Unity (x, y, z) space."""
    # Station Z positions along hull from stern (-Z) to bow (+Z)
    # 16 points CCW when viewed from +Y looking down (matches rectangular_ring winding!)
    L = z_bow - z_stern

    def z_at(t):
        return z_stern + L * t

    # Beam profile from stern (t=0) to bow (t=1)
    # t_stations from stern tip to bow tip
    stations = [
        (0.00, stern_round * 0.22),
        (0.04, stern_round * 0.66),
        (0.11, 0.86),
        (0.22, 0.98),
        (0.40, 1.00),
        (0.60, 1.00),
        (0.76, 0.94),
        (0.87, 0.72),
        (0.95, 0.36),
        (1.00, bow_sharp),
    ]
    # Build CCW outline: start at stern-left (-x), go to stern-right (+x), forward along +x to bow-right,
    # wrap around bow to bow-left, back along -x to stern-left.
    # Wait: check rectangular_ring winding in scene_common.py:
    # [(x-w/2, z-d/2), (x+w/2, z-d/2), (x+w/2, z+d/2), (x-w/2, z+d/2)]
    # That goes: (-X,-Z) -> (+X,-Z) -> (+X,+Z) -> (-X,+Z)!
    pts = []
    # Starboard (+X) from stern to bow
    for t, frac in stations:
        pts.append((half_beam * frac, y, z_at(t)))
    # Port (-X) from bow back to stern
    for t, frac in reversed(stations):
        pts.append((-half_beam * frac, y, z_at(t)))
    return pts


def build_cargo_steamer(out_dir):
    b = PrecisionBuilder("Algiers_CargoSteamer_Tripo", uv_scale=0.35)

    # --- 1. STREAMLINED STEEL HULL WITH RAZOR-STRAIGHT WATERLINE AT Y = 1.75m ---
    # Lower anti-fouling red-oxide hull (Y = 0.00 .. 1.75m) + upper slate hull (Y = 1.75 .. 3.45m)
    hull_levels = [
        # (y, z_stern, z_bow, half_beam, bow_sharp, stern_round)
        (0.00, -9.80, 10.60, 2.05, 0.04, 0.34),
        (0.45, -10.10, 10.95, 2.68, 0.04, 0.42),
        (1.15, -10.65, 11.28, 2.94, 0.05, 0.50),
        (1.75, -11.15, 11.55, 3.04, 0.05, 0.56),  # EXACT horizontal waterline seam
        (2.55, -11.65, 11.82, 3.09, 0.05, 0.62),
        (3.45, -12.00, 12.00, 3.10, 0.06, 0.68),  # Main deck sheer
    ]
    rings = [_steamer_hull_ring(*lvl) for lvl in hull_levels]
    # Bands: bottom cap, 0->1, 1->2, 2->3 (all TERRA_DARK), 3->4, 4->5 (IRON), top cap (WOOD deck)
    hull_mats = [TERRA_DARK, TERRA_DARK, TERRA_DARK, TERRA_DARK, IRON, IRON, WOOD]
    b.loft(rings, hull_mats)

    # Cream inner gunwale / bulwark trim along well decks (Z = -9.4 .. +8.8)
    for sx in (-1, 1):
        x_in, x_out = sorted((sx * 2.84, sx * 3.09))
        b.box(x_in, x_out, 3.42, 3.74, -9.2, 8.6, IRON)
        b.box(sx * 2.86 - 0.06, sx * 2.86 + 0.06, 3.72, 3.82, -9.2, 8.6, PLASTER)

    # Raised Bow Forecastle (Z = +8.6 .. +12.0, Y = 3.45 .. 4.18m)
    fc_levels = [
        (3.42, 8.55, 11.88, 2.94, 0.10, 1.00),
        (4.12, 8.65, 12.00, 2.82, 0.10, 0.96),
    ]
    b.loft([_steamer_hull_ring(*lvl) for lvl in fc_levels], [IRON, IRON, PLASTER])
    # Bow breakwater & bollards + port/starboard hawse anchors
    b.box(-1.60, 1.60, 4.10, 4.35, 9.25, 9.52, PLASTER)
    for sx in (-1, 1):
        # Windlass / capstan bollard
        b.turn([(0.22, 4.10), (0.20, 4.50), (0.24, 4.54)], IRON, (sx * 0.72, 0, 10.25), sides=8)
        # Anchor pocket & fluke on bow cheek
        ax = sx * 1.48
        b.box(ax - 0.16, ax + 0.16, 2.90, 3.55, 10.75, 11.15, IRON, bevel=0.03)
        b.rod((ax, 3.40, 10.95), (ax + sx * 0.10, 2.85, 11.00), 0.075, IRON, sides=6)
        b.rod((ax + sx * 0.10, 2.95, 10.78), (ax + sx * 0.10, 2.95, 11.22), 0.070, IRON, sides=6)

    # Raised Stern Poop & Aft Deckhouse (Z = -12.0 .. -9.2, Y = 3.42 .. 4.22m)
    poop_levels = [
        (3.42, -11.92, -9.15, 2.86, 0.95, 0.68),
        (3.88, -11.98, -9.20, 2.78, 0.92, 0.66),
    ]
    b.loft([_steamer_hull_ring(*lvl) for lvl in poop_levels], [IRON, IRON, PLASTER])
    b.box(-1.65, 1.65, 3.85, 4.35, -11.25, -9.55, PLASTER, bevel=0.04)
    for xw in (-0.85, 0.85):
        b.recessed_window_z(xw, 4.12, -9.55, 0.42, 0.28, IRON, GLASS, facing=1, frame_t=0.03, frame_proj=0.02, recess=0.03)

    # --- 2. STERN RUDDER & 4-BLADE BRASS PROPELLER ---
    # Skeg / sternpost connecting keel to rudder
    b.box(-0.22, 0.22, 0.05, 1.85, -10.85, -9.65, TERRA_DARK)
    # Rudder blade behind propeller
    b.extrude_yz(
        [(0.18, -10.70), (0.18, -11.55), (1.35, -11.65), (1.68, -11.20), (1.68, -10.70)],
        -0.11,
        0.11,
        TERRA_DARK,
    )
    # Propeller shaft & 4-blade brass propeller at Z = -10.35, Y = 0.86
    b.turn([(0.16, -10.52), (0.18, -9.70)], BRASS, (0.0, 0.86, 0.0), sides=10, axis="z")
    b.turn([(0.22, -10.58), (0.16, -10.35), (0.06, -10.66)], BRASS, (0.0, 0.86, 0.0), sides=10, axis="z")
    for k in range(4):
        ang = math.radians(45 + 90 * k)
        dx, dy = math.cos(ang), math.sin(ang)
        b.rod((0.0, 0.86, -10.46), (dx * 0.62, 0.86 + dy * 0.62, -10.44), 0.13, BRASS, tip=0.16, sides=6)

    # --- 3. TWO RAISED WOODEN CARGO HATCHES (FORE & AFT WELL DECKS) ---
    for z0, z1 in ((3.65, 5.45), (6.75, 8.20), (-8.35, -6.95), (-5.55, -3.75)):
        # Steel hatch coaming
        b.box(-1.68, 1.68, 3.45, 3.86, z0, z1, IRON, bevel=0.03)
        # Slatted timber hatch cover (slightly pitched)
        b.box(-1.58, 1.58, 3.84, 4.10, z0 + 0.08, z1 - 0.08, WOOD, bevel=0.04)
        # Cross battens
        for frac in (0.25, 0.50, 0.75):
            zb = z0 + (z1 - z0) * frac
            b.box(-1.62, 1.62, 4.06, 4.15, zb - 0.05, zb + 0.05, IRON)

    # --- 4. TWO-TIER MIDSHIP BRIDGE SUPERSTRUCTURE ---
    # Tier 1: Main midship deckhouse (Z = -3.35 .. +2.75, Y = 3.45 .. 4.92m)
    b.box(-2.48, 2.48, 3.45, 3.62, -3.40, 2.80, IRON)
    b.box(-2.45, 2.45, 3.60, 4.86, -3.35, 2.75, PLASTER, bevel=0.05)
    # Overhanging boat/bridge deck slab
    b.box(-2.85, 2.85, 4.82, 4.98, -3.55, 2.95, PLASTER, bevel=0.04)
    # Side portholes / cabin windows on Tier 1
    for sx in (-1, 1):
        for zw in (-2.55, -1.65, -0.75, 0.15, 1.05, 1.95):
            b.recessed_window_x(sx * 2.45, 4.24, zw, 0.48, 0.42, IRON, GLASS, facing=sx, frame_t=0.035, frame_proj=0.025, recess=0.04)
    for xw in (-1.55, -0.55, 0.55, 1.55):
        b.recessed_window_z(xw, 4.24, 2.75, 0.50, 0.44, IRON, GLASS, facing=1, frame_t=0.035, frame_proj=0.025, recess=0.04)

    # Tier 2: Bridge & Mahogany Wheelhouse (Z = -0.35 .. +2.55, Y = 4.96 .. 6.32m)
    # Lower cream bridge wall + bridge wings extending to hull beam
    b.box(-2.90, 2.90, 4.96, 5.56, 0.85, 2.60, PLASTER, bevel=0.04)
    b.box(-2.22, 2.22, 4.96, 5.75, -0.45, 2.55, PLASTER, bevel=0.04)
    # Mahogany upper wheelhouse & roof visor (signature brown wheelhouse in turnaround!)
    b.box(-2.15, 2.15, 5.72, 6.26, -0.38, 2.48, WOOD, bevel=0.04)
    b.box(-2.30, 2.30, 6.22, 6.38, -0.48, 2.66, WOOD, bevel=0.04)
    # Wheelhouse bridge windows (front & sides)
    for xw in (-1.45, -0.72, 0.0, 0.72, 1.45):
        b.recessed_window_z(xw, 5.92, 2.48, 0.46, 0.36, WOOD, GLASS, facing=1, frame_t=0.03, frame_proj=0.025, recess=0.04)
    for sx in (-1, 1):
        for zw in (0.25, 1.05, 1.85):
            b.recessed_window_x(sx * 2.15, 5.92, zw, 0.48, 0.36, WOOD, GLASS, facing=sx, frame_t=0.03, frame_proj=0.025, recess=0.04)
    # Aft engine casing behind wheelhouse
    b.box(-1.55, 1.55, 4.96, 5.62, -2.90, -0.42, PLASTER, bevel=0.04)
    # Twin gooseneck ventilator cowls behind funnel
    for sx in (-0.95, 0.95):
        b.turn([(0.20, 5.60), (0.18, 6.28)], IRON, (sx, 0, -2.55), sides=10)
        b.turn([(0.26, -2.55), (0.30, -2.30)], IRON, (sx, 6.28, 0.0), sides=10, axis="z")

    # --- 5. TALL ANGLED CYLINDRICAL FUNNEL (OCHRE + BLACK TOP BAND) ---
    # Raked aft ~6 degrees (from Z=-1.10 at base Y=5.55 to Z=-1.42 at top Y=8.00)
    funnel_stations = [
        (5.52, -1.06, 0.78, 0.96),
        (7.15, -1.30, 0.72, 0.90),  # Crisp color seam to black top band
        (7.98, -1.42, 0.70, 0.87),
    ]
    f_rings = []
    for fy, fz, rx, rz in funnel_stations:
        ring = []
        for i in range(16):
            ang = math.tau * i / 16
            ring.append((rx * math.cos(ang), fy, fz + rz * math.sin(ang)))
        f_rings.append(ring)
    b.loft(f_rings, [OCHRE, OCHRE, IRON, IRON])
    # Funnel brass steam whistle pipe along forward edge
    b.rod((0.0, 5.62, -0.08), (0.0, 7.65, -0.42), 0.055, BRASS, sides=8)

    # --- 6. TWO LIFEBOATS ON CURVED IRON DAVITS (PORT & STARBOARD) ---
    for sx in (-1, 1):
        bx = sx * 2.74
        # Double-ended boat hull lofted along Z
        boat_z = [(-2.65, 0.14), (-2.15, 0.42), (-1.45, 0.46), (-0.75, 0.42), (-0.25, 0.14)]
        boat_rings = []
        for bz, bw in boat_z:
            boat_rings.append([
                (bx - bw * 0.55, 5.02, bz),
                (bx + bw * 0.55, 5.02, bz),
                (bx + bw, 5.38, bz),
                (bx - bw, 5.38, bz),
            ])
        b.loft(boat_rings, PLASTER)
        # Mahogany canvas cover / gunwale cap
        b.box(bx - 0.36, bx + 0.36, 5.36, 5.52, -2.35, -0.55, WOOD, bevel=0.04)
        # Twin curved iron davit arms
        for dz in (-2.42, -0.48):
            b.rod((sx * 2.48, 4.92, dz), (sx * 2.86, 5.68, dz), 0.055, IRON, sides=6)
            b.rod((sx * 2.86, 5.68, dz), (bx, 5.56, dz), 0.045, IRON, sides=6)

    # --- 7. TWO CLEAN FORE & AFT CARGO MASTS + TWIN DIAGONAL BOOMS ---
    for mz in (6.10, -6.25):
        # Mast winch house base
        b.box(-0.78, 0.78, 3.45, 4.02, mz - 0.65, mz + 0.65, IRON, bevel=0.04)
        # Tall tapered steel mast reaching EXACT Y = 8.80m
        b.turn([(0.20, 3.98), (0.16, 6.95), (0.09, 8.80)], IRON, (0.0, 0.0, mz), sides=10)
        # Crosstree platform at Y = 6.90m
        b.box(-0.92, 0.92, 6.82, 6.98, mz - 0.24, mz + 0.24, IRON, bevel=0.02)
        # Twin diagonal cargo derrick booms spreading fore & aft (iconic Y-frame!)
        for dz_dir in (-1, 1):
            base_pt = (0.0, 4.05, mz + dz_dir * 0.22)
            tip_pt = (0.0, 6.45, mz + dz_dir * 2.48)
            b.rod(base_pt, tip_pt, 0.095, IRON, tip=0.065, sides=8)
            # Topping-lift stay from mast crosstree to boom tip
            b.rod((0.0, 6.92, mz), tip_pt, 0.032, IRON, sides=6)
            # Hanging cargo cable & hook drop from boom tip
            b.rod(tip_pt, (0.0, 4.85, mz + dz_dir * 2.48), 0.026, IRON, sides=6)
            b.turn([(0.08, 4.75), (0.05, 4.92)], BRASS, (0.0, 0.0, mz + dz_dir * 2.48), sides=6)

    return b.finalize_and_export(out_dir, target_dims=(6.20, 24.00, 8.80))


# =============================================================================
# 2. ALGIERS BELCOURT TRAM (2.25m x 6.80m x 3.850m, +Z = front)
# =============================================================================
def build_belcourt_tram(out_dir):
    b = PrecisionBuilder("Algiers_BelcourtTram_Tripo", uv_scale=0.65)

    # --- 1. DUAL 4-WHEEL RAIL BOGIES & UNDERFRAME (Y = 0.00 .. 0.72m) ---
    for bz in (-1.52, 1.52):
        # Side bogie equalizer beams & spring packs
        for sx in (-1, 1):
            bx = sx * 0.88
            b.box(bx - 0.07, bx + 0.07, 0.24, 0.42, bz - 0.72, bz + 0.72, IRON, bevel=0.015)
            b.box(bx - 0.11, bx + 0.11, 0.20, 0.46, bz - 0.18, bz + 0.18, GUNMETAL, bevel=0.02)
            # 2 flanged steel rail wheels per side (radius 0.30m -> bottom at exact Y=0.00m)
            for wz in (bz - 0.48, bz + 0.48):
                b.turn(
                    [(0.28, -0.055), (0.30, -0.04), (0.30, 0.04), (0.28, 0.055)],
                    IRON,
                    (sx * 0.76, 0.30, wz),
                    sides=16,
                    axis="x",
                )
                b.turn([(0.19, -0.065), (0.19, 0.065)], GUNMETAL, (sx * 0.76, 0.30, wz), sides=12, axis="x")
                # Axlebox cap
                b.box(bx - 0.11, bx + 0.11, 0.23, 0.37, wz - 0.09, wz + 0.09, IRON, bevel=0.015)
        # Steel cross axles
        for wz in (bz - 0.48, bz + 0.48):
            b.rod((-0.82, 0.30, wz), (0.82, 0.30, wz), 0.055, IRON, sides=8)
        # Bogie bolster
        b.box(-0.82, 0.82, 0.40, 0.66, bz - 0.26, bz + 0.26, IRON)

    # Central underbody traction motor / resistor box & chassis sill
    b.box(-0.72, 0.72, 0.34, 0.68, -0.62, 0.62, IRON, bevel=0.03)
    b.box(-1.02, 1.02, 0.60, 0.72, -3.14, 3.14, IRON)

    # Front & Rear Cowcatcher Bumpers / Couplers extending to EXACT Z = +/-3.40m
    for sz in (-1, 1):
        z_in, z_out = sorted((sz * 3.12, sz * 3.40))
        b.box(-0.88, 0.88, 0.34, 0.44, sz * 3.12 if sz > 0 else sz * 3.24, sz * 3.24 if sz > 0 else sz * 3.12, IRON)
        # Center coupler bar reaching exact +/-3.40m
        b.box(-0.16, 0.16, 0.35, 0.43, z_in, z_out, IRON, bevel=0.01)
        b.box(-0.24, 0.24, 0.33, 0.45, sz * 3.35 if sz > 0 else sz * 3.40, sz * 3.40 if sz > 0 else sz * 3.35, IRON)
        # Sloped lower cowcatcher apron skirt
        b.loft(
            [
                rectangular_ring(1.98, 0.36, 0.42, 0, sz * 3.04, corner=0.14),
                rectangular_ring(2.14, 0.44, 0.70, 0, sz * 3.00, corner=0.18),
            ],
            TRAM_RED,
        )

    # --- 2. MAIN CAR BODY: LOWER CRIMSON + GOLD BELT + CREAM WINDOW BAND ---
    # Central passenger saloon (Z = -2.35 .. +2.35)
    # Lower crimson apron (Y = 0.70 .. 1.54m)
    b.box(-1.10, 1.10, 0.70, 1.54, -2.35, 2.35, TRAM_RED)
    # Lower horizontal gold pinstripe (Y = 1.12 .. 1.17m)
    b.box(-1.125, 1.125, 1.12, 1.17, -2.36, 2.36, TRAM_GOLD)
    # Razor-straight main gold waist belt stripe (Y = 1.54 .. 1.62m)
    b.box(-1.125, 1.125, 1.54, 1.62, -2.36, 2.36, TRAM_GOLD)

    # Upper cream window wall (Y = 1.62 .. 2.52m, Z = -2.35 .. +2.35)
    b.box(-1.08, 1.08, 1.62, 2.52, -2.35, 2.35, CREAM)
    # 6 Cleanly Recessed Framed Windows per side along the main saloon!
    win_centers = [-1.92, -1.152, -0.384, 0.384, 1.152, 1.92]
    for sx in (-1, 1):
        for wz in win_centers:
            b.recessed_window_x(
                sx * 1.08,
                2.08,
                wz,
                0.64,
                0.72,
                TRAM_GOLD,
                GLASS,
                facing=sx,
                frame_t=0.042,
                frame_proj=0.030,
                recess=0.045,
                transom_frac=0.72,
            )

    # --- 3. SYMMETRICAL END VESTIBULES, OPEN BOARDING STEPS & DOORS ---
    # Each end (Z = +/-2.35 .. +/-3.22m):
    # - Rounded/chamfered front & rear dashboards (Z = +/-2.96 .. +/-3.22m)
    # - Open boarding steps on one diagonal side, paneled red door on the opposite side (matches turnaround!)
    for sz in (-1, 1):
        z0, z1 = sorted((sz * 2.35, sz * 2.98))
        # Vestibule floor & ceiling header
        b.box(-1.04, 1.04, 0.68, 0.76, z0, z1, IRON)
        b.box(-1.08, 1.08, 2.38, 2.52, z0, z1, CREAM)

        open_side = sz   # +Z front has open step on +X; -Z rear has open step on -X (authentic streetcar!)
        door_side = -sz

        # Open boarding side: 2 recessed steel step treads + twin vertical brass grab poles
        sx = open_side
        b.box(min(sx * 0.76, sx * 1.12), max(sx * 0.76, sx * 1.12), 0.34, 0.41, z0 + 0.04, z1 - 0.04, GUNMETAL)
        b.box(min(sx * 0.76, sx * 1.06), max(sx * 0.76, sx * 1.06), 0.52, 0.59, z0 + 0.04, z1 - 0.04, GUNMETAL)
        for zp in (z0 + 0.05, z1 - 0.05):
            b.rod((sx * 1.06, 0.58, zp), (sx * 1.06, 1.62, zp), 0.022, BRASS, sides=6)
            b.box(min(sx * 0.96, sx * 1.08), max(sx * 0.96, sx * 1.08), 1.60, 2.42, zp - 0.035, zp + 0.035, CREAM)

        # Closed paneled door side: crimson door panel + 2 tall framed window panes + steps underneath
        dx = door_side
        b.box(min(dx * 0.76, dx * 1.12), max(dx * 0.76, dx * 1.12), 0.34, 0.41, z0 + 0.04, z1 - 0.04, GUNMETAL)
        b.box(min(dx * 0.76, dx * 1.06), max(dx * 0.76, dx * 1.06), 0.52, 0.59, z0 + 0.04, z1 - 0.04, GUNMETAL)
        b.box(min(dx * 0.94, dx * 1.09), max(dx * 0.94, dx * 1.09), 0.74, 2.40, z0 + 0.02, z1 - 0.02, TRAM_RED)
        b.recessed_window_x(
            dx * 1.09,
            1.96,
            0.5 * (z0 + z1),
            0.46,
            0.76,
            CREAM,
            GLASS,
            facing=dx,
            frame_t=0.038,
            frame_proj=0.022,
            recess=0.035,
            mullion_v=1,
        )

        # Rounded End Cab Nose (Z = +/-2.96 .. +/-3.22m)
        zc_in = sz * 2.94
        zc_out = sz * 3.22
        # Lower crimson apron (chamfered)
        nose_lo = [
            rectangular_ring(2.14, 0.34, 0.70, 0, sz * 3.04, corner=0.22),
            rectangular_ring(2.20, 0.36, 1.54, 0, sz * 3.04, corner=0.24),
        ]
        b.loft(nose_lo, TRAM_RED)
        # Gold waist belt wrapping end cab
        b.loft(
            [
                rectangular_ring(2.24, 0.39, 1.54, 0, sz * 3.04, corner=0.24),
                rectangular_ring(2.24, 0.39, 1.62, 0, sz * 3.04, corner=0.24),
            ],
            TRAM_GOLD,
        )
        # Cream upper windshield face
        b.loft(
            [
                rectangular_ring(2.16, 0.34, 1.62, 0, sz * 3.04, corner=0.22),
                rectangular_ring(2.14, 0.34, 2.52, 0, sz * 3.04, corner=0.22),
            ],
            CREAM,
        )
        # 3 Front / Rear Windshield Bays (center + left/right)
        for wx, ww in ((-0.60, 0.44), (0.0, 0.56), (0.60, 0.44)):
            b.recessed_window_z(
                wx,
                2.08,
                zc_out,
                ww,
                0.68,
                TRAM_GOLD,
                GLASS,
                facing=sz,
                frame_t=0.036,
                frame_proj=0.026,
                recess=0.042,
            )
        # Small corner wraparound side windows on the end cab
        for sx2 in (-1, 1):
            b.recessed_window_x(
                sx2 * 1.07,
                2.08,
                sz * 3.07,
                0.18,
                0.64,
                TRAM_GOLD,
                GLASS,
                facing=sx2,
                frame_t=0.026,
                frame_proj=0.022,
                recess=0.012,
            )
        # Brass guard handrail across lower windshield on rear (or both ends)
        b.rod((-0.82, 1.72, sz * 3.25), (0.82, 1.72, sz * 3.25), 0.018, BRASS, sides=6)
        for rx in (-0.72, 0.0, 0.72):
            b.rod((rx, 1.58, sz * 3.24), (rx, 1.72, sz * 3.25), 0.015, BRASS, sides=6)

        # Center Brass Headlamp (+Z glowing golden lens, -Z glowing beacon)
        b.turn(
            [(0.145, sz * 3.18), (0.135, sz * 3.28), (0.115, sz * 3.31)],
            BRASS,
            (0.0, 1.15, 0.0),
            sides=12,
            axis="z",
        )
        b.turn(
            [(0.102, sz * 3.28), (0.095, sz * 3.33)],
            GLOW if sz > 0 else TRAM_RED,
            (0.0, 1.15, 0.0),
            sides=12,
            axis="z",
        )

    # --- 4. SOFTLY ARCHED ROOF, CORNICE & DESTINATION BOARDS (Y = 2.52 .. 2.94m) ---
    roof_rings = [
        rectangular_ring(2.22, 6.46, 2.50, 0, 0, corner=0.26),
        rectangular_ring(2.25, 6.50, 2.57, 0, 0, corner=0.26),
        rectangular_ring(2.14, 6.38, 2.66, 0, 0, corner=0.25),
        rectangular_ring(1.80, 6.08, 2.80, 0, 0, corner=0.22),
        rectangular_ring(1.22, 5.64, 2.91, 0, 0, corner=0.18),
    ]
    b.loft(roof_rings, [IRON, IRON, PLASTER, PLASTER, PLASTER, PLASTER])

    # Front & rear destination headboard boxes & arched roof brow fins
    for sz in (-1, 1):
        zb0, zb1 = sorted((sz * 2.80, sz * 3.06))
        b.box(-0.52, 0.52, 2.74, 3.05, zb0, zb1, IRON, bevel=0.02)
        b.box(-0.46, 0.46, 2.78, 3.01, sz * 3.04 if sz > 0 else sz * 3.09, sz * 3.09 if sz > 0 else sz * 3.04, CREAM)

    # --- 5. CRISP GEOMETRIC STEEL DIAMOND PANTOGRAPH (EXACT TOP Y = 3.850m!) ---
    # Base frame & 4 brass roof insulators (Y = 2.88 .. 3.04m)
    b.box(-0.48, 0.48, 2.90, 2.97, -0.44, 0.44, IRON, bevel=0.01)
    for sx in (-0.38, 0.38):
        for sz in (-0.34, 0.34):
            b.turn([(0.042, 2.86), (0.032, 3.00)], BRASS, (sx, 0.0, sz), sides=8)
    # Lower pivot cross-shafts
    for sz in (-0.28, 0.28):
        b.rod((-0.44, 3.02, sz), (0.44, 3.02, sz), 0.022, IRON, sides=6)

    # Diamond articulated arms:
    # Base pivots at (sx*0.40, 3.02, sz*0.26)
    # Mid elbows at   (sx*0.44, 3.43, sz*0.76)
    # Top knuckles at (sx*0.36, 3.79, sz*0.04)
    y_base = 3.02
    y_mid = 3.43
    y_top = 3.79
    for sx in (-1, 1):
        for sz in (-1, 1):
            p_base = (sx * 0.40, y_base, sz * 0.26)
            p_mid = (sx * 0.44, y_mid, sz * 0.76)
            p_top = (sx * 0.36, y_top, sz * 0.04)
            b.rod(p_base, p_mid, 0.020, IRON, sides=6)
            b.rod(p_mid, p_top, 0.018, IRON, sides=6)
        # Diagonal X-bracing between left and right upper/lower arms for authentic rigidity
        b.rod((-0.44, y_mid, 0.76), (0.44, y_mid, 0.76), 0.014, IRON, sides=6)
        b.rod((-0.44, y_mid, -0.76), (0.44, y_mid, -0.76), 0.014, IRON, sides=6)
    # Cross-X diagonals on front/rear face (matching front view in turnaround!)
    b.rod((-0.40, y_base, 0.26), (0.36, y_top, 0.04), 0.013, IRON, sides=6)
    b.rod((0.40, y_base, 0.26), (-0.36, y_top, 0.04), 0.013, IRON, sides=6)

    # Overhead Collector Contact Pan — TOP SURFACE AT EXACT Y = 3.850m!
    # Twin parallel collector strips + curved horn tips
    for sz in (-0.075, 0.075):
        b.box(-0.50, 0.50, 3.815, 3.850, sz - 0.022, sz + 0.022, IRON)
    # End yoke connecting twin collector strips & down-sloped collector horns
    for sx in (-1, 1):
        b.box(sx * 0.48 - 0.02, sx * 0.48 + 0.02, 3.78, 3.845, -0.095, 0.095, IRON)
        b.rod((sx * 0.50, 3.830, 0.0), (sx * 0.64, 3.735, 0.0), 0.016, IRON, sides=6)
    # Knuckle cradle linking arms to contact pan
    for sx in (-0.36, 0.36):
        b.box(sx - 0.03, sx + 0.03, 3.77, 3.83, -0.09, 0.09, IRON)

    return b.finalize_and_export(out_dir, target_dims=(2.25, 6.80, 3.850))


# =============================================================================
# 3. ALGIERS HARBOR CRANE (4.40m x 7.20m x 10.60m, +Z = jib boom forward)
# =============================================================================
def build_harbor_crane(out_dir):
    b = PrecisionBuilder("Algiers_HarborCrane_Tripo", uv_scale=0.45)

    # Gantry centered at Z_c = -0.85 so rear counterweight reaches -3.60m and jib tip reaches +3.60m!
    zc = -0.85

    # --- 1. FOUR-LEG ARCHED GANTRY PORTAL (Y = 0.00 .. 4.40m) ---
    leg_x = 1.72
    leg_z = 1.62
    # 4 Flared Stone Footings (Y = 0.00 .. 0.44m, outer X reaches +/-2.20m)
    for sx in (-1, 1):
        for sz in (-1, 1):
            fx = sx * leg_x
            fz = zc + sz * leg_z
            b.loft(
                [
                    rectangular_ring(0.96, 0.96, 0.00, fx, fz, corner=0.06),
                    rectangular_ring(0.92, 0.92, 0.24, fx, fz, corner=0.06),
                    rectangular_ring(0.72, 0.72, 0.44, fx, fz, corner=0.05),
                ],
                CREAM,
            )

    # 4 Solid Corner Steel Piers (ZERO coplanar overlap with arch spandrels!)
    for sx in (-1, 1):
        for sz in (-1, 1):
            px0, px1 = sx * leg_x - 0.32, sx * leg_x + 0.32
            pz0, pz1 = zc + sz * leg_z - 0.32, zc + sz * leg_z + 0.32
            b.box(px0, px1, 0.42, 4.16, pz0, pz1, IRON)

    # Front & Back Arch Spandrels cleanly spanning BETWEEN the corner piers (X in [-1.40, +1.40], inset 0.04m in Z)
    arch_inner = arch_profile(0.0, 0.42, 1.90, 1.38, 1.48, segments=12)
    arch_outer = arch_profile(0.0, 0.42, 1.90, 1.54, 1.64, segments=12)
    for sz in (-1, 1):
        fz0 = zc + sz * leg_z - 0.26
        fz1 = zc + sz * leg_z + 0.26
        b.arch_spandrel(arch_inner, -1.40, 1.40, 4.16, fz0, fz1, IRON)
        # Raised riveted arch flange rim projecting cleanly proud of corner piers (0.34 > 0.32 -> zero coplanar overlap!)
        b.arch_band(arch_inner, arch_outer, zc + sz * leg_z - 0.34, zc + sz * leg_z + 0.34, IRON)

    # Left & Right Arch Spandrels cleanly spanning BETWEEN front/back corner piers (Z in [zc-1.30, zc+1.30], inset 0.04m in X)
    side_inner = arch_profile(zc, 0.42, 1.90, 1.28, 1.48, segments=12)
    side_outer = arch_profile(zc, 0.42, 1.90, 1.42, 1.62, segments=12)
    for sx in (-1, 1):
        x0 = sx * leg_x - 0.26
        x1 = sx * leg_x + 0.26
        for i in range(len(side_inner) - 1):
            pz0, py0 = side_inner[i]
            pz1, py1 = side_inner[i + 1]
            if pz1 <= pz0 + 1e-5:
                continue
            b.extrude_yz([(py0, pz0), (py1, pz1), (4.16, pz1), (4.16, pz0)], x0, x1, IRON)
        # Raised arch flange rim on side faces (proud of corner piers at +/-0.34, curved crown only above spring)
        for i in range(1, len(side_inner) - 2):
            pz0, py0 = side_inner[i]
            pz1, py1 = side_inner[i + 1]
            oz0, oy0 = side_outer[i]
            oz1, oy1 = side_outer[i + 1]
            b.extrude_yz([(py0, pz0), (py1, pz1), (oy1, oz1), (oy0, oz0)], sx * leg_x - 0.34, sx * leg_x + 0.34, IRON)
        # Horizontal lower tie-rod between front & back legs (seen in turnaround side views!)
        b.rod((sx * leg_x, 0.72, zc - 1.32), (sx * leg_x, 0.72, zc + 1.32), 0.085, IRON, sides=8)

    # Corner angled bevel gussets on upper portal shoulders & crown plate
    b.box(-2.08, 2.08, 4.10, 4.40, zc - 1.98, zc + 1.98, IRON, bevel=0.05)

    # --- 2. CIRCULAR TURNTABLE SLEWING RING (Y = 4.40 .. 4.88m) ---
    b.turn(
        [
            (1.62, 4.40),
            (1.62, 4.58),
            (1.42, 4.62),
            (1.42, 4.84),
            (1.56, 4.88),
        ],
        [IRON, IRON, GUNMETAL, GUNMETAL, IRON, IRON],
        center=(0.0, 0.0, zc),
        sides=20,
        axis="y",
    )

    # --- 3. MACHINERY DECK & TERRACOTTA TRIM BAND (Y = 4.88 .. 5.26m) ---
    # Extends rearward to Z = -3.60m for counterweight shelf!
    b.box(-1.62, 1.62, 4.88, 5.26, -3.60, zc + 1.68, TERRA_DARK, bevel=0.04)

    # --- 4. OCTAGONAL / CHAMFERED OPERATOR CAB (Y = 5.26 .. 7.82m) ---
    cab_rings = [
        rectangular_ring(3.04, 3.04, 5.26, 0.0, zc + 0.08, corner=0.52),
        rectangular_ring(3.04, 3.04, 7.12, 0.0, zc + 0.08, corner=0.52),
        rectangular_ring(3.16, 3.16, 7.22, 0.0, zc + 0.08, corner=0.54),
        rectangular_ring(2.05, 2.05, 7.78, 0.0, zc + 0.08, corner=0.34),
    ]
    b.loft(cab_rings, [IRON, IRON, TERRA_DARK, IRON, IRON])

    # Crisp horizontal terracotta trim bands at cab base & cornice
    b.loft(
        [
            rectangular_ring(3.12, 3.12, 5.26, 0.0, zc + 0.08, corner=0.53),
            rectangular_ring(3.12, 3.12, 5.56, 0.0, zc + 0.08, corner=0.53),
        ],
        TERRA_DARK,
    )

    # Recessed framed operator windows on sides & front-corner faces
    for sx in (-1, 1):
        # Main side window
        b.recessed_window_x(
            sx * 1.52,
            6.38,
            zc + 0.22,
            0.74,
            0.76,
            TERRA_DARK,
            GLASS,
            facing=sx,
            frame_t=0.055,
            frame_proj=0.045,
            recess=0.055,
        )
        # Forward observation tall window near front edge of cab
        b.recessed_window_x(
            sx * 1.52,
            6.26,
            zc + 1.00,
            0.46,
            1.02,
            TERRA_DARK,
            GLASS,
            facing=sx,
            frame_t=0.050,
            frame_proj=0.045,
            recess=0.055,
            transom_frac=0.48,
        )

    # Top A-frame / roof cable sheave bracket (Y = 7.76 .. 8.42m)
    b.box(-0.36, 0.36, 7.76, 8.18, zc - 0.35, zc + 0.55, TERRA_DARK, bevel=0.03)
    b.turn([(0.34, -0.20), (0.34, 0.20)], BRASS, (0.0, 8.12, zc + 0.12), sides=14, axis="x")

    # --- 5. REAR STACKED CONCRETE COUNTERWEIGHTS (Z = -3.54 .. -2.50m) ---
    for i in range(3):
        y0 = 5.26 + i * 0.49
        y1 = y0 + 0.44
        b.box(-1.26, 1.26, y0, y1, -3.54, -2.50, CREAM, bevel=0.05)
        if i < 2:
            b.box(-1.18, 1.18, y1, y1 + 0.05, -3.48, -2.56, IRON)

    # --- 6. BOLD 3D ANGLED LATTICE STEEL JIB BOOM (+Z FORWARD) ---
    # Two lower chords & two upper chords forming a crisp tapered 3D box truss
    # Base lugs on front of cab at Z = +0.20m -> Tip pulley axle at (0, 10.05, +3.05)
    p_tip_y = 10.05
    p_tip_z = 3.05

    # 4 corner lines: lower-left, lower-right, upper-left, upper-right
    chords = [
        # (start_xyz, end_xyz)
        ((-0.44, 5.42, zc + 1.02), (-0.24, p_tip_y - 0.16, p_tip_z)),
        ((0.44, 5.42, zc + 1.02), (0.24, p_tip_y - 0.16, p_tip_z)),
        ((-0.40, 6.62, zc + 1.02), (-0.24, p_tip_y + 0.20, p_tip_z - 0.22)),
        ((0.40, 6.62, zc + 1.02), (0.24, p_tip_y + 0.20, p_tip_z - 0.22)),
    ]
    for p0, p1 in chords:
        b.rod(p0, p1, 0.088, IRON, tip=0.072, sides=6)

    # Anchor lugs at cab face
    for sx in (-0.42, 0.42):
        b.box(sx - 0.12, sx + 0.12, 5.26, 6.76, zc + 0.88, zc + 1.24, TERRA_DARK, bevel=0.02)

    # Helper to interpolate along chord k
    def c_pt(k, t):
        a, c = chords[k]
        return (a[0] + (c[0] - a[0]) * t, a[1] + (c[1] - a[1]) * t, a[2] + (c[2] - a[2]) * t)

    # Crisp 3D Warren lattice diagonal struts & cross battens across 5 truss bays
    n_bays = 5
    for i in range(n_bays + 1):
        t = i / n_bays
        # Crossbars connecting left-right & top-bottom at station t
        b.rod(c_pt(0, t), c_pt(1, t), 0.055, IRON, sides=6)
        b.rod(c_pt(2, t), c_pt(3, t), 0.055, IRON, sides=6)
        b.rod(c_pt(0, t), c_pt(2, t), 0.055, IRON, sides=6)
        b.rod(c_pt(1, t), c_pt(3, t), 0.055, IRON, sides=6)
        if i < n_bays:
            t_next = (i + 1) / n_bays
            # Alternating side Warren diagonals (left & right faces)
            if i % 2 == 0:
                b.rod(c_pt(0, t), c_pt(2, t_next), 0.052, IRON, sides=6)
                b.rod(c_pt(1, t), c_pt(3, t_next), 0.052, IRON, sides=6)
            else:
                b.rod(c_pt(2, t), c_pt(0, t_next), 0.052, IRON, sides=6)
                b.rod(c_pt(3, t), c_pt(1, t_next), 0.052, IRON, sides=6)
            # Top & bottom cross-diagonals
            b.rod(c_pt(0, t), c_pt(1, t_next), 0.044, IRON, sides=6)
            b.rod(c_pt(2, t), c_pt(3, t_next), 0.044, IRON, sides=6)

    # Twin tension guy cables from cab roof sheave to jib head
    for sx in (-0.18, 0.18):
        b.rod((sx, 8.26, zc + 0.16), (sx, p_tip_y + 0.34, p_tip_z - 0.12), 0.042, IRON, sides=6)

    # --- 7. BRASS PULLEY SHEAVE & HANGING CARGO HOOK (EXACT TOP Y=10.60, Z=+3.60) ---
    # Pulley cheek plates
    for sx in (-0.28, 0.28):
        b.turn([(0.44, -0.05), (0.44, 0.05)], IRON, (sx, p_tip_y, p_tip_z), sides=14, axis="x")
    # Main Brass Pulley Sheave (radius 0.55m -> Y_top = 10.60m, Z_max = +3.60m!)
    b.turn(
        [
            (0.55, -0.18),
            (0.55, -0.10),
            (0.45, -0.04),
            (0.45, 0.04),
            (0.55, 0.10),
            (0.55, 0.18),
        ],
        BRASS,
        center=(0.0, p_tip_y, p_tip_z),
        sides=20,
        axis="x",
    )
    # Axle pin
    b.rod((-0.36, p_tip_y, p_tip_z), (0.36, p_tip_y, p_tip_z), 0.085, GUNMETAL, sides=8)

    # Twin vertical hoist cables dropping from sheave to heavy hook block
    z_drop = p_tip_z + 0.24
    b.rod((0.0, p_tip_y - 0.20, p_tip_z + 0.44), (0.0, 6.82, z_drop + 0.10), 0.036, IRON, sides=6)
    b.rod((0.0, p_tip_y - 0.44, p_tip_z - 0.02), (0.0, 6.82, z_drop - 0.10), 0.036, IRON, sides=6)

    # Heavy Weighted Pulley Hook Block (Y = 6.22 .. 7.05m)
    b.loft(
        [
            rectangular_ring(0.32, 0.42, 6.22, 0.0, z_drop, corner=0.06),
            rectangular_ring(0.38, 0.62, 6.72, 0.0, z_drop, corner=0.08),
            rectangular_ring(0.28, 0.36, 7.06, 0.0, z_drop, corner=0.05),
        ],
        IRON,
    )
    b.turn([(0.16, -0.22), (0.16, 0.22)], BRASS, (0.0, 6.66, z_drop), sides=10, axis="x")

    # Heavy Sculpted Brass Cargo Hook (Y = 5.52 .. 6.24m)
    hook_pts = [
        (0.0, 6.24, z_drop),
        (0.0, 5.98, z_drop),
        (0.0, 5.74, z_drop - 0.16),
        (0.0, 5.54, z_drop - 0.02),
        (0.0, 5.58, z_drop + 0.22),
        (0.0, 5.78, z_drop + 0.26),
    ]
    for a, c in zip(hook_pts, hook_pts[1:]):
        b.rod(a, c, 0.068, BRASS, tip=0.058, sides=8)

    return b.finalize_and_export(out_dir, target_dims=(4.40, 7.20, 10.60))


# =============================================================================
# 4. ALGIERS COLONIAL BUS (2.45m x 8.20m x 3.15m, +Z = front radiator nose)
# =============================================================================
def build_colonial_bus(out_dir):
    b = PrecisionBuilder("Algiers_ColonialBus_Tripo", uv_scale=0.60)

    # --- 1. CHASSIS & 4 CHUNKY WHEELS WITH CREAM HUBCAPS (Y = 0.00 .. 0.96m) ---
    # Undercarriage chassis frame & axles
    b.box(-0.78, 0.78, 0.42, 0.62, -3.70, 3.65, IRON)
    for az in (-2.05, 2.72):
        b.rod((-0.96, 0.48, az), (0.96, 0.48, az), 0.075, IRON, sides=8)

    # Front wheels (Z = +2.72, radius = 0.48m -> touches exact Y = 0.00m)
    for sx in (-1, 1):
        b.wheel(sx * 0.98, 0.48, 2.72, radius=0.48, width=0.30, tire_mat=IRON, rim_mat=CREAM, hub_mat=BRASS, sides=16, side_sign=sx)
    # Rear wheels (Z = -2.05, chunky wider dual-wheel profile, radius = 0.48m -> touches exact Y = 0.00m)
    for sx in (-1, 1):
        b.wheel(sx * 0.96, 0.48, -2.05, radius=0.48, width=0.38, tire_mat=IRON, rim_mat=CREAM, hub_mat=BRASS, sides=16, side_sign=sx)

    # --- 2. ROUNDED OCHRE SNOUT HOOD, FENDERS, RADIATOR GRILLE & HEADLAMPS ---
    # Tapered ochre engine hood (Z = +2.05 .. +3.84m, Y = 0.64 .. 1.68m)
    # Loft from firewall (Z=+2.05) forward to radiator (Z=+3.84)
    hood_stations = [
        # (z, hw_bot, hw_top, y_bot, y_shoulder, y_crown)
        (2.02, 0.84, 0.72, 0.62, 1.52, 1.66),
        (2.90, 0.76, 0.64, 0.64, 1.48, 1.61),
        (3.76, 0.62, 0.50, 0.66, 1.42, 1.54),
        (3.86, 0.56, 0.44, 0.68, 1.38, 1.48),
    ]
    hood_rings = []
    for hz, hwb, hwt, yb, ys, yc in hood_stations:
        # CCW profile in XY looking from +Z
        hood_rings.append([
            (-hwb, yb, hz),
            (hwb, yb, hz),
            (hwt, ys, hz),
            (hwt * 0.45, yc, hz),
            (-hwt * 0.45, yc, hz),
            (-hwt, ys, hz),
        ])
    b.loft(hood_rings, OCHRE)

    # Sculpted Front Wheel Fenders (built strictly from convex quad arch strips — zero concave artifacts!)
    for sx in (-1, 1):
        x0, x1 = sorted((sx * 0.58, sx * 1.19))
        # Sweeping 8-segment arch over front wheel centered at (Y=0.48, Z=2.72)
        f_inner = []
        f_outer = []
        for i in range(9):
            ang = math.radians(172 - i * 19.5)  # from rear skirt (172 deg) over crown (90 deg) to front nose (16 deg)
            cz_p = 2.72 + math.cos(ang) * 0.62
            cy_p = 0.48 + math.sin(ang) * 0.56
            oz_p = 2.72 + math.cos(ang) * 0.78
            oy_p = 0.48 + math.sin(ang) * 0.72
            f_inner.append((max(0.56, cy_p), cz_p))
            f_outer.append((max(0.64, oy_p), oz_p))
        for i in range(len(f_inner) - 1):
            y0, z0 = f_inner[i]
            y1, z1 = f_inner[i + 1]
            oy0, oz0 = f_outer[i]
            oy1, oz1 = f_outer[i + 1]
            b.extrude_yz([(y0, z0), (y1, z1), (oy1, oz1), (oy0, oz0)], x0, x1, OCHRE)
        # Rear fender tail blending smoothly into running board
        b.box(x0, x1, 0.56, 0.72, 1.72, 2.15, OCHRE, bevel=0.02)
        # Running board step into front cabin
        b.box(min(sx * 0.78, sx * 1.18), max(sx * 0.78, sx * 1.18), 0.52, 0.60, 1.25, 2.02, IRON)

    # Vertical Brass Radiator Grille (Z = +3.82 .. +3.96m)
    grille_arch = arch_profile(0.0, 0.68, 1.24, 0.42, 0.28, segments=10)
    grille_outer = arch_profile(0.0, 0.65, 1.24, 0.49, 0.34, segments=10)
    b.extrude_xy(grille_arch, 3.80, 3.89, IRON)
    b.arch_band(grille_arch, grille_outer, 3.82, 3.94, BRASS)
    b.box(-0.49, 0.49, 0.63, 0.70, 3.82, 3.94, BRASS)
    # 7 Crisp vertical brass grille bars
    for i in range(-3, 4):
        gx = i * 0.115
        top_y = 1.24 + 0.26 * math.sqrt(max(0.0, 1.0 - (gx / 0.42) ** 2))
        b.box(gx - 0.018, gx + 0.018, 0.68, top_y, 3.87, 3.93, BRASS)

    # Twin Round Glowing Headlamps mounted beside radiator grille
    for sx in (-1, 1):
        hx = sx * 0.74
        b.rod((sx * 0.56, 1.04, 3.62), (hx, 1.10, 3.66), 0.036, IRON, sides=6)
        b.turn([(0.135, 3.54), (0.165, 3.74), (0.155, 3.80)], BRASS, (hx, 1.14, 0.0), sides=12, axis="z")
        b.turn([(0.130, 3.78), (0.120, 3.83)], GLOW, (hx, 1.14, 0.0), sides=12, axis="z")

    # Curved Front & Rear Brass Bumpers extending to EXACT Z = +/-4.10m
    b.box(-1.14, 1.14, 0.54, 0.68, 3.96, 4.10, BRASS, bevel=0.03)
    b.box(-1.14, 1.14, 0.54, 0.68, -4.10, -3.96, BRASS, bevel=0.03)
    # Bumper mounting irons
    for sx in (-0.64, 0.64):
        b.box(sx - 0.05, sx + 0.05, 0.56, 0.64, 3.65, 3.98, IRON)
        b.box(sx - 0.05, sx + 0.05, 0.56, 0.64, -3.98, -3.65, IRON)

    # --- 3. LOWER OCHRE CABIN BODY & WHEEL ARCHES (Z = -3.94 .. +2.10m, Y = 0.60 .. 1.62m) ---
    # Split lower body cleanly around rear wheel wells (Z = -2.62 .. -1.48) so tires sit in clean arches!
    b.box(-1.18, 1.18, 0.60, 1.62, -1.48, 2.10, OCHRE, bevel=0.04)
    b.box(-1.18, 1.18, 0.60, 1.62, -3.94, -2.62, OCHRE, bevel=0.04)
    # Upper section above rear wheel well
    b.box(-1.18, 1.18, 1.06, 1.62, -2.66, -1.44, OCHRE)
    # Inner wheelhouse tub behind rear tires
    b.box(-0.74, 0.74, 0.60, 1.10, -2.66, -1.44, IRON)
    # Flared rear wheel arch eyebrow lip
    for sx in (-1, 1):
        arch_r = arch_profile(-2.05, 0.62, 0.50, 0.58, 0.58, segments=10)
        arch_o = arch_profile(-2.05, 0.62, 0.50, 0.66, 0.66, segments=10)
        # Build clean wheel eyebrow arch on +/-X side
        x0, x1 = sorted((sx * 1.14, sx * 1.22))
        for i in range(len(arch_r) - 1):
            z0, y0 = arch_r[i]
            z1, y1 = arch_r[i + 1]
            zo0, yo0 = arch_o[i]
            zo1, yo1 = arch_o[i + 1]
            if y0 < 0.62 and y1 < 0.62:
                continue
            b.extrude_yz([(y0, z0), (y1, z1), (yo1, zo1), (yo0, zo0)], x0, x1, OCHRE)

    # Crisp thin beltline molding strip separating Ochre lower & Cream upper (Y = 1.58 .. 1.64m)
    b.box(-1.20, 1.20, 1.58, 1.64, -3.96, 2.12, CREAM)

    # Passenger door seam trim (right side +X, Z = +1.00 .. +1.86)
    b.box(1.16, 1.21, 0.62, 1.58, 0.98, 1.03, BRASS)
    b.box(1.16, 1.21, 0.62, 1.58, 1.83, 1.88, BRASS)

    # Rear red tail lights on rear lower corners
    for sx in (-0.90, 0.90):
        b.box(sx - 0.08, sx + 0.08, 0.88, 1.14, -4.00, -3.92, TRAM_RED, bevel=0.02)

    # --- 4. CREAM UPPER CABIN, 4 SIDE WINDOWS PER FLANK & SPLIT WINDSHIELD ---
    # Softly tumbled-in cream upper body & gently arched roof crown (Y = 1.64 .. 2.74m)
    cabin_rings = [
        rectangular_ring(2.36, 6.04, 1.64, 0.0, -0.92, corner=0.18),
        rectangular_ring(2.30, 5.96, 2.46, 0.0, -0.92, corner=0.20),
        rectangular_ring(2.10, 5.76, 2.64, 0.0, -0.96, corner=0.22),
        rectangular_ring(1.66, 5.36, 2.74, 0.0, -0.98, corner=0.20),
    ]
    b.loft(cabin_rings, CREAM)

    # 4 Recessed Side Windows per flank (1 front entry/cab bay + 3 wide passenger windows!)
    side_wins = [
        # (cz, width_z, mullion_v)
        (1.42, 0.86, 1),   # Front door / cab window
        (0.18, 1.22, 0),   # Passenger bay 1
        (-1.24, 1.22, 0),  # Passenger bay 2
        (-2.66, 1.22, 0),  # Passenger bay 3
    ]
    for sx in (-1, 1):
        for wz, ww, mv in side_wins:
            b.recessed_window_x(
                sx * 1.16,
                2.06,
                wz,
                ww,
                0.66,
                CREAM,
                GLASS,
                facing=sx,
                frame_t=0.045,
                frame_proj=0.028,
                recess=0.055,
                transom_frac=0.72,
                mullion_v=mv,
            )

    # Split Front Windshield (Z = +2.10m cleanly proud of tumbled cabin face, twin panes separated by central pillar)
    for sx in (-1, 1):
        b.recessed_window_z(
            sx * 0.46,
            2.08,
            2.10,
            0.80,
            0.64,
            CREAM,
            GLASS,
            facing=1,
            frame_t=0.045,
            frame_proj=0.034,
            recess=0.018,
        )

    # Rear Cabin Window (Z = -3.94m cleanly proud of rear face)
    b.recessed_window_z(
        0.0,
        2.08,
        -3.94,
        1.14,
        0.58,
        CREAM,
        GLASS,
        facing=-1,
        frame_t=0.045,
        frame_proj=0.032,
        recess=0.018,
    )

    # Side-view mirrors on slender arms (outer tips define exact W = 2.45m -> X = +/-1.225m!)
    for sx in (-1, 1):
        b.rod((sx * 1.14, 1.80, 1.98), (sx * 1.20, 1.88, 2.02), 0.018, IRON, sides=6)
        b.box(min(sx * 1.17, sx * 1.225), max(sx * 1.17, sx * 1.225), 1.82, 2.00, 1.96, 2.06, BRASS, bevel=0.012)

    # --- 5. IRON ROOF LUGGAGE RACK, STRAPPED SPARE TIRE & REAR LADDER (Y = 2.74 .. 3.15m) ---
    # Luggage rack perimeter rail (Z = -3.35 .. +1.05, X = +/-0.88)
    rx, rz0, rz1 = 0.88, -3.35, 1.05
    y_rk_lo, y_rk_hi = 2.74, 2.94
    b.rod((-rx, y_rk_hi, rz0), (-rx, y_rk_hi, rz1), 0.028, IRON, sides=6)
    b.rod((rx, y_rk_hi, rz0), (rx, y_rk_hi, rz1), 0.028, IRON, sides=6)
    b.rod((-rx, y_rk_hi, rz0), (rx, y_rk_hi, rz0), 0.028, IRON, sides=6)
    b.rod((-rx, y_rk_hi, rz1), (rx, y_rk_hi, rz1), 0.028, IRON, sides=6)
    # Stanchions & cross slats
    for zs in (-3.35, -2.25, -1.15, -0.05, 1.05):
        for sx in (-rx, rx):
            b.rod((sx, 2.66, zs), (sx, y_rk_hi, zs), 0.024, IRON, sides=6)
        b.rod((-rx, y_rk_lo + 0.02, zs), (rx, y_rk_lo + 0.02, zs), 0.022, IRON, sides=6)

    # Strapped Spare Tire lying flat on rear roof rack (Z = -2.18, Y = 2.77 .. 3.13m)
    b.turn(
        [
            (0.42, 2.77),
            (0.48, 2.82),
            (0.48, 3.07),
            (0.42, 3.12),
        ],
        IRON,
        center=(0.0, 0.0, -2.18),
        sides=16,
        axis="y",
    )
    b.turn([(0.28, 2.82), (0.28, 3.09)], CREAM, center=(0.0, 0.0, -2.18), sides=12, axis="y")
    # Twin mahogany/leather tie-down straps reaching EXACT Y = 3.15m!
    for sx in (-0.18, 0.18):
        b.box(sx - 0.045, sx + 0.045, 2.75, 3.15, -2.70, -1.66, WOOD, bevel=0.012)

    # Rear Boarding Ladder curving up onto the roof rack (Z = -3.98 .. -4.08m)
    for sx in (-0.56, 0.56):
        b.rod((sx, 0.66, -4.02), (sx, 2.52, -4.02), 0.026, IRON, sides=6)
        b.rod((sx, 2.52, -4.02), (sx, 2.88, -3.72), 0.026, IRON, sides=6)
        b.rod((sx, 2.88, -3.72), (sx, y_rk_hi, rz0), 0.026, IRON, sides=6)
    for yr in (0.95, 1.32, 1.69, 2.06, 2.43):
        b.rod((-0.56, yr, -4.02), (0.56, yr, -4.02), 0.020, IRON, sides=6)

    return b.finalize_and_export(out_dir, target_dims=(2.45, 8.20, 3.15))


# =============================================================================
# 5. ALGIERS STREET BENCH + PLANTER (2.60m x 0.85m x 1.15m, faces +Z)
# =============================================================================
def build_street_bench_planter(out_dir):
    b = PrecisionBuilder("Algiers_StreetBenchPlanter", uv_scale=1.0)

    # --- 1. 1940s MEDITERRANEAN SLATTED TIMBER & WROUGHT-IRON BENCH (X = -1.30 .. +0.46m) ---
    # 3 sculpted wrought-iron frame legs (left, center, right)
    leg_xs = (-1.18, -0.42, 0.34)
    for lx in leg_xs:
        # Splayed front & back iron legs touching exact Y = 0.00m
        b.rod((lx, 0.00, 0.36), (lx, 0.43, 0.24), 0.028, IRON, sides=6)
        b.rod((lx, 0.00, -0.34), (lx, 0.43, -0.22), 0.028, IRON, sides=6)
        # Foot pads
        b.box(lx - 0.04, lx + 0.04, 0.00, 0.03, 0.31, 0.41, IRON)
        b.box(lx - 0.04, lx + 0.04, 0.00, 0.03, -0.39, -0.29, IRON)
        # Lower stretcher brace
        b.rod((lx, 0.19, -0.28), (lx, 0.19, 0.30), 0.018, IRON, sides=6)
        # Seat cradle bar (slight ergonomic dip)
        b.rod((lx, 0.43, 0.26), (lx, 0.41, -0.22), 0.026, IRON, sides=6)
        # Reclined backrest upright sitting cleanly BEHIND backrest slats (Y = 0.41 .. 0.90m)
        b.rod((lx, 0.41, -0.24), (lx, 0.90, -0.41), 0.024, IRON, sides=6)
        # Curved armrest scroll on outer frames only (open iron brace — no solid puck!)
        if lx != -0.42:
            b.rod((lx, 0.43, 0.25), (lx, 0.64, 0.24), 0.022, IRON, sides=6)
            b.rod((lx, 0.64, 0.24), (lx, 0.64, -0.31), 0.024, IRON, sides=6)
            # Graceful open curved iron brace under armrest
            b.rod((lx, 0.44, 0.16), (lx, 0.58, 0.06), 0.016, IRON, sides=6)
            b.rod((lx, 0.58, 0.06), (lx, 0.64, -0.06), 0.016, IRON, sides=6)

    # Under-seat longitudinal iron tie bar
    b.rod((-1.18, 0.30, 0.02), (0.34, 0.30, 0.02), 0.018, IRON, sides=6)

    # 5 Clean Beveled Mahogany Seat Slats (X = -1.30 .. +0.46m)
    seat_slats = [
        (0.445, 0.24),
        (0.440, 0.13),
        (0.435, 0.02),
        (0.430, -0.09),
        (0.425, -0.20),
    ]
    for sy, sz in seat_slats:
        b.box(-1.30, 0.46, sy - 0.018, sy + 0.018, sz - 0.042, sz + 0.042, WOOD, bevel=0.008)
        for lx in leg_xs:
            b.box(lx - 0.012, lx + 0.012, sy + 0.015, sy + 0.024, sz - 0.012, sz + 0.012, BRASS)

    # 4 Reclined Mahogany Backrest Slats (matching backrest rake)
    for k in range(4):
        t = 0.26 + k * 0.23
        by = 0.41 + (0.90 - 0.41) * t
        bz = -0.22 + (-0.38 - (-0.22)) * t
        # Tilt slat cleanly in YZ plane
        dy, dz = 0.042, 0.014
        ny, nz = 0.014, 0.020
        profile = [
            (by - dy - ny, bz + dz - nz),
            (by + dy - ny, bz - dz - nz),
            (by + dy + ny, bz - dz + nz),
            (by - dy + ny, bz + dz + nz),
        ]
        b.extrude_yz(profile, -1.30, 0.46, WOOD)

    # --- 2. SCULPTED TERRACOTTA PLANTER POT + ROUNDED EMERALD SHRUB (X = +0.58 .. +1.30m) ---
    px, pz = 0.94, 0.02
    # Turned Mediterranean terracotta urn (Y = 0.00 .. 0.56m)
    urn_profile = [
        (0.24, 0.00),
        (0.26, 0.05),
        (0.24, 0.09),
        (0.32, 0.34),
        (0.33, 0.44),
        (0.36, 0.49),
        (0.36, 0.55),
        (0.32, 0.56),
        (0.29, 0.50),
    ]
    urn_mats = [CORAL, CORAL, CORAL, CORAL, TERRA_DARK, CORAL, CORAL, CORAL, CORAL, TRUNK]
    b.turn(urn_profile, urn_mats, center=(px, 0.0, pz), sides=16, axis="y")

    # Soil mound inside rim
    b.turn([(0.29, 0.48), (0.25, 0.54), (0.10, 0.56)], TRUNK, center=(px, 0.0, pz), sides=12, axis="y")

    # Multi-stem woody olive/oleander trunk (Y = 0.50 .. 0.84m)
    b.rod((px, 0.50, pz), (px - 0.05, 0.82, pz + 0.03), 0.042, TRUNK, tip=0.026, sides=6)
    b.rod((px + 0.03, 0.52, pz - 0.02), (px + 0.08, 0.80, pz - 0.05), 0.036, TRUNK, tip=0.022, sides=6)
    b.rod((px - 0.02, 0.54, pz - 0.03), (px + 0.01, 0.86, pz + 0.06), 0.032, TRUNK, tip=0.020, sides=6)

    # Tidy Rounded Sculpted Emerald Olive/Oleander Shrub Canopy (reaching exact Y=1.15m, X=+1.30m!)
    b.ellipsoid_blob(px, 0.88, pz, 0.30, 0.25, 0.30, EMERALD, rings=5, segs=12)
    b.ellipsoid_blob(px + 0.14, 0.84, pz + 0.08, 0.22, 0.20, 0.22, EMERALD, rings=4, segs=10)
    b.ellipsoid_blob(px - 0.14, 0.82, pz - 0.07, 0.22, 0.20, 0.22, EMERALD, rings=4, segs=10)
    b.ellipsoid_blob(px - 0.06, 0.90, pz + 0.15, 0.20, 0.19, 0.20, EMERALD, rings=4, segs=10)
    b.ellipsoid_blob(px + 0.04, 0.97, pz - 0.04, 0.22, 0.18, 0.22, EMERALD, rings=4, segs=10)

    return b.finalize_and_export(out_dir, target_dims=(2.60, 0.85, 1.15))


# =============================================================================
# 6. ALGIERS REAR TOWNHOUSE FACADE (14.00m x 1.20m x 9.60m, faces +Z)
# =============================================================================
def _add_shuttered_window(b, cx, y_bot, w, h, z_wall, shutter_mat, juliet=False):
    """Recessed Mediterranean window with cream sill/lintel, ochre reveal, dark glass & open shutters."""
    hw = w * 0.5
    y_top = y_bot + h
    cy = 0.5 * (y_bot + y_top)

    # Molded cream stone sill & lintel
    b.box(cx - hw - 0.16, cx + hw + 0.16, y_bot - 0.12, y_bot + 0.02, z_wall - 0.06, z_wall + 0.18, CREAM, bevel=0.02)
    b.box(cx - hw - 0.14, cx + hw + 0.14, y_top - 0.02, y_top + 0.14, z_wall - 0.06, z_wall + 0.16, CREAM, bevel=0.02)
    # Side masonry trim jambs
    b.box(cx - hw - 0.10, cx - hw + 0.02, y_bot, y_top, z_wall - 0.04, z_wall + 0.08, CREAM)
    b.box(cx + hw - 0.02, cx + hw + 0.10, y_bot, y_top, z_wall - 0.04, z_wall + 0.08, CREAM)

    # Recessed framed glass pane with mullions
    b.recessed_window_z(
        cx,
        cy,
        z_wall + 0.02,
        w,
        h,
        OCHRE,
        GLASS,
        facing=1,
        frame_t=0.055,
        frame_proj=0.025,
        recess=0.14,
        mullion_h=1,
        mullion_v=1,
    )

    # Open angled louvered wooden shutters flanking the window
    sh_w = hw * 0.88
    for sx in (-1, 1):
        hinge_x = cx + sx * (hw + 0.03)
        outer_x = hinge_x + sx * sh_w
        panel_xz = [
            (hinge_x, z_wall + 0.06),
            (outer_x, z_wall + 0.17),
            (outer_x - sx * 0.02, z_wall + 0.22),
            (hinge_x - sx * 0.02, z_wall + 0.11),
        ]
        b.extrude_xz(panel_xz, y_bot + 0.04, y_top - 0.04, shutter_mat)

    # Optional wrought-iron Juliet guard railing on upper-story French windows
    if juliet:
        rz = z_wall + 0.24
        y_rail = y_bot + 0.82
        b.rod((cx - hw - 0.06, y_rail, rz), (cx + hw + 0.06, y_rail, rz), 0.024, IRON, sides=6)
        b.rod((cx - hw - 0.06, y_bot + 0.10, rz), (cx + hw + 0.06, y_bot + 0.10, rz), 0.018, IRON, sides=6)
        for sx in (-1, 1):
            rx = cx + sx * (hw + 0.06)
            b.rod((rx, y_rail, z_wall), (rx, y_rail, rz), 0.022, IRON, sides=6)
            b.rod((rx, y_bot + 0.10, z_wall), (rx, y_bot + 0.10, rz), 0.018, IRON, sides=6)
        n_bars = 7
        for i in range(n_bars):
            bx = (cx - hw - 0.02) + (w + 0.04) * (i / (n_bars - 1))
            b.rod((bx, y_bot + 0.02, rz), (bx, y_rail, rz), 0.012, IRON, sides=4)


def build_rear_townhouse_facade(out_dir):
    b = PrecisionBuilder("Algiers_RearTownhouseFacade", uv_scale=0.35)

    # 4 articulated colonial bays across W = 14.00m (-7.00 .. +7.00m)
    # Back masonry wall at Z = -0.60m, main front wall face at Z = +0.34m, cornice projects to +0.60m!
    z_back = -0.60
    z_wall = 0.34
    bay_edges = (-7.00, -3.50, 0.00, 3.50, 7.00)
    bay_mats = (PLASTER, SAFFRON, PLASTER, SAFFRON)
    bay_shutters_g = (COBALT, TEAL, TEAL, COBALT)
    bay_shutters_u = (TEAL, COBALT, COBALT, TEAL)

    # Continuous cream stone base plinth course split cleanly around Bay 1 service doorway (cx = -1.75)
    b.box(-7.00, -2.41, 0.00, 0.88, z_back, z_wall + 0.08, CREAM)
    b.box(-1.09, 7.00, 0.00, 0.88, z_back, z_wall + 0.08, CREAM)
    b.box(-2.41, -1.09, 0.00, 0.88, z_back, z_wall, SAFFRON)

    # Alternating plaster bays (Ground floor Y=0.88..4.36 & Upper story Y=4.60..8.12)
    for idx in range(4):
        x0, x1 = bay_edges[idx], bay_edges[idx + 1]
        cx = 0.5 * (x0 + x1)
        wall_mat = bay_mats[idx]

        # Solid bay wall mass
        b.box(x0, x1, 0.88, 8.12, z_back, z_wall, wall_mat)

        # Subtle bay dividing pilaster seam
        if idx > 0:
            b.box(x0 - 0.12, x0 + 0.12, 0.88, 8.12, z_wall - 0.02, z_wall + 0.06, CREAM)

        # Ground floor: Bay 1 has recessed wooden service door; Bays 0, 2, 3 have shuttered windows
        if idx == 1:
            # Cream stone doorstep & 3-piece masonry surround (jambs + lintel, leaving center open for wooden door!)
            b.box(cx - 0.88, cx + 0.88, 0.00, 0.16, z_wall - 0.02, z_wall + 0.24, CREAM, bevel=0.02)
            b.box(cx - 0.82, cx - 0.64, 0.16, 2.98, z_wall - 0.04, z_wall + 0.12, CREAM)
            b.box(cx + 0.64, cx + 0.82, 0.16, 2.98, z_wall - 0.04, z_wall + 0.12, CREAM)
            b.box(cx - 0.86, cx + 0.86, 2.86, 3.04, z_wall - 0.04, z_wall + 0.16, CREAM, bevel=0.02)
            # Visible recessed mahogany panelled service door (proud of backing wall, recessed behind stone jambs!)
            b.box(cx - 0.65, cx + 0.65, 0.16, 2.40, z_wall + 0.005, z_wall + 0.045, WOOD)
            # Raised door panels & brass knob
            for py in (0.70, 1.72):
                b.box(cx - 0.46, cx + 0.46, py - 0.34, py + 0.34, z_wall + 0.040, z_wall + 0.082, WOOD, bevel=0.012)
            b.turn([(0.042, z_wall + 0.05), (0.048, z_wall + 0.13)], BRASS, (cx + 0.46, 1.18, 0.0), sides=8, axis="z")
            # Small transom window above door
            b.recessed_window_z(cx, 2.64, z_wall + 0.01, 1.24, 0.42, OCHRE, GLASS, facing=1, frame_t=0.04, frame_proj=0.045, recess=0.02, mullion_v=2)
        else:
            _add_shuttered_window(b, cx, 1.48, 1.32, 2.02, z_wall, bay_shutters_g[idx], juliet=False)

        # Second story: Tall shuttered French windows w/ wrought-iron Juliet guards
        _add_shuttered_window(b, cx, 5.06, 1.36, 2.34, z_wall, bay_shutters_u[idx], juliet=True)

        # Rooftop parapet bay (Y = 8.44 .. 8.98m)
        b.box(x0, x1, 8.44, 8.96, z_back, z_wall + 0.04, wall_mat)

    # Mid-story cream stone stringcourse belt (Y = 4.34 .. 4.62m)
    b.box(-7.00, 7.00, 4.34, 4.62, z_back, z_wall + 0.15, CREAM, bevel=0.025)

    # Upper projecting cream stone cornice (Y = 8.08 .. 8.46m, front reaches EXACT Z = +0.60m!)
    b.box(-7.00, 7.00, 8.08, 8.26, z_back, z_wall + 0.16, CREAM, bevel=0.02)
    b.box(-7.00, 7.00, 8.24, 8.46, z_back, 0.60, CREAM, bevel=0.03)

    # Rooftop parapet stone coping cap (Y = 8.94 .. 9.08m)
    b.box(-7.00, 7.00, 8.94, 9.08, z_back, z_wall + 0.12, CREAM, bevel=0.02)

    # Vertical iron rainwater downpipes at X = -3.50 and +3.50
    for dx in (-3.50, 3.50):
        b.rod((dx, 0.12, z_wall + 0.10), (dx, 8.12, z_wall + 0.10), 0.048, IRON, sides=8)
        for yr in (1.6, 3.8, 6.2, 7.8):
            b.box(dx - 0.07, dx + 0.07, yr - 0.03, yr + 0.03, z_wall, z_wall + 0.15, IRON)

    # 3 Rooftop Terracotta Chimneys rising to EXACT Y = 9.60m!
    for ch_x in (-5.05, -0.35, 4.95):
        # Terracotta brick chimney stack
        b.box(ch_x - 0.44, ch_x + 0.44, 8.92, 9.36, -0.44, 0.14, CORAL, bevel=0.025)
        # Overhanging dark terracotta cap
        b.box(ch_x - 0.52, ch_x + 0.52, 9.34, 9.44, -0.50, 0.20, TERRA_DARK, bevel=0.02)
        # Twin round terracotta flue pots reaching EXACT Y = 9.60m
        for sx in (-0.20, 0.20):
            b.turn(
                [(0.11, 9.42), (0.095, 9.56), (0.115, 9.60)],
                CORAL,
                center=(ch_x + sx, 0.0, -0.15),
                sides=10,
                axis="y",
            )

    return b.finalize_and_export(out_dir, target_dims=(14.00, 1.20, 9.60))


# =============================================================================
# VERIFICATION AUDIT (RE-IMPORT ALL 7 FBXS IN BLENDER)
# =============================================================================
def verify_fbx(path, expected_dims, expect_smooth=None):
    """Re-import an FBX in Blender and check bounds, normals, zero-area faces, UVs, and materials."""
    if not os.path.isfile(path):
        raise FileNotFoundError(f"Missing FBX: {path}")
    reset_scene()
    bpy.ops.import_scene.fbx(filepath=path)
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    assert len(meshes) == 1, f"{os.path.basename(path)}: expected 1 mesh, got {len(meshes)}"
    obj = meshes[0]

    # World bounds (Blender X=W, Y=D, Z=H)
    bb = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    mn = Vector((min(v.x for v in bb), min(v.y for v in bb), min(v.z for v in bb)))
    mx = Vector((max(v.x for v in bb), max(v.y for v in bb), max(v.z for v in bb)))
    dims = mx - mn
    ew, ed, eh = expected_dims
    tol = 0.01  # ±1%
    for axis_name, got, exp in (("W/X", dims.x, ew), ("D/Y", dims.y, ed), ("H/Z", dims.z, eh)):
        err = abs(got - exp) / max(exp, 1e-6)
        assert err <= tol, f"{os.path.basename(path)} {axis_name}: got {got:.4f}, expected {exp:.4f} (err={err*100:.2f}%)"
    assert abs(mn.z) <= 0.015, f"{os.path.basename(path)}: bottom Z={mn.z:.4f} != 0"

    # Mesh topology audit via bmesh
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.transform(obj.matrix_world)
    zero_area = sum(1 for f in bm.faces if f.calc_area() < 1e-7)
    inverted_shells = 0
    for comp in _connected_face_components(bm):
        # Only closed manifold shells have meaningful signed volume
        is_closed = all(len(e.link_faces) == 2 for f in comp for e in f.edges)
        if is_closed and _signed_volume_of_component(comp) < -1e-6:
            inverted_shells += 1
    bm.free()

    assert zero_area == 0, f"{os.path.basename(path)}: {zero_area} zero-area faces!"
    assert inverted_shells == 0, f"{os.path.basename(path)}: {inverted_shells} inverted shells!"

    uv_count = len(obj.data.uv_layers)
    assert uv_count >= 1, f"{os.path.basename(path)}: missing UV layer!"

    mats = [m.name for m in obj.data.materials if m is not None]
    assert len(mats) >= 1, f"{os.path.basename(path)}: no materials!"
    non_canon = [m for m in mats if m not in CANONICAL_MATERIALS]
    assert not non_canon, f"{os.path.basename(path)}: non-canonical materials {non_canon}!"

    smooth_count = sum(1 for p in obj.data.polygons if p.use_smooth)
    total_polys = len(obj.data.polygons)
    if expect_smooth is True:
        assert smooth_count == total_polys, f"{os.path.basename(path)}: expected smooth shading ({smooth_count}/{total_polys})"

    fsize = os.path.getsize(path)
    print(
        f"[VERIFY OK] {os.path.basename(path):34s} | {fsize:7d}B | tris={total_polys:5d} | "
        f"dims=({dims.x:.3f}, {dims.y:.3f}, {dims.z:.3f}) | minZ={mn.z:.4f} | "
        f"inv={inverted_shells} | zeroA={zero_area} | uvs={uv_count} | smooth={smooth_count}/{total_polys} | mats={mats}"
    )


def build_all():
    outputs = [
        (build_cargo_steamer(TRIPO_OUT_DIR), (6.20, 24.00, 8.80), False),
        (build_belcourt_tram(TRIPO_OUT_DIR), (2.25, 6.80, 3.850), False),
        (build_harbor_crane(TRIPO_OUT_DIR), (4.40, 7.20, 10.60), False),
        (build_colonial_bus(TRIPO_OUT_DIR), (2.45, 8.20, 3.15), False),
        (build_street_bench_planter(SCENES_OUT_DIR), (2.60, 0.85, 1.15), False),
        (build_rear_townhouse_facade(SCENES_OUT_DIR), (14.00, 1.20, 9.60), False),
    ]
    print("\n=== V4 PRECISION HARD-SURFACE FBX RE-IMPORT VERIFICATION ===")
    for path, dims, exp_smooth in outputs:
        verify_fbx(path, dims, expect_smooth=exp_smooth)

    chair_path = os.path.join(TRIPO_OUT_DIR, "Vigil_RushChair_Tripo.fbx")
    if os.path.isfile(chair_path):
        verify_fbx(chair_path, (0.48, 0.48, 0.94), expect_smooth=None)


if __name__ == "__main__":
    build_all()
