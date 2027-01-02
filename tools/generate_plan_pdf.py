#!/usr/bin/env python3
"""Generate Louvre_VE_Deliverable.pdf directly from plan/louvre_layout.json using headless Chrome."""

import argparse
import html
import json
import os
import subprocess
import tempfile

PREFABS = [
    ("PF_Floor_Courtyard", "Floor", "2.0 x 0.2 x 2.0 m", "Limestone exterior paving slab with joint relief (Cour Napoleon)"),
    ("PF_Floor_Parquet", "Floor", "2.0 x 0.2 x 2.0 m", "Warm oak interior parquet floor (Vestibule, Galerie Daru, Salle des Etats)"),
    ("PF_Ceiling_Tile", "Ceiling", "2.0 x 0.2 x 2.0 m", "Coffered plaster ceiling module at Y = 5.0 m"),
    ("PF_Ceiling_Skylight", "Ceiling", "4.0 x 0.2 x 4.0 m", "Zenithal glazed skylight over the center of the Salle des Etats"),
    ("PF_Wall_Facade", "Wall", "2.0 x 4.0 x 0.4 m", "Exterior limestone palace facade with base plinth, pilasters and cornice"),
    ("PF_Wall_FacadeWindow", "Wall", "2.0 x 4.0 x 0.4 m", "Palace facade with recessed classical mullioned window and sill"),
    ("PF_Wall_Interior", "Wall", "2.0 x 4.0 x 0.3 m", "Museum gallery wall with dark wood baseboard and crown molding"),
    ("PF_Wall_Salon", "Wall", "2.0 x 4.0 x 0.3 m", "Warm ochre-taupe interior wall variant for the Salle des Etats"),
    ("PF_Corner_Pillar", "Structure", "0.6 x 4.0 x 0.6 m", "Corner pier and Galerie Daru colonnade column with plinth and capital"),
    ("PF_Wall_Archway", "Portal", "4.0 x 4.0 x 0.4 m", "Wide interior portal archway (2.6 x 3.2 m clear walk-through opening)"),
    ("PF_Wall_Archway_Narrow", "Portal", "2.0 x 4.0 x 0.4 m", "Narrow interior archway (1.5 x 3.2 m opening) at top of accessible ramp"),
    ("PF_Door_Double", "Portal", "4.0 x 4.0 x 0.4 m", "Monumental open double museum door linking Cour Napoleon and Vestibule"),
    ("PF_Stair_Ramp", "Elevation", "4.0 x 1.0 x 6.0 m", "5 stone steps (0.20 m rise) beside a 14 deg accessible ramp with parapets"),
    ("PF_Pyramid_Face", "Landmark", "Base 12 m x H 8 m", "Glazed triangular pyramid face with symmetrical steel diamond lattice (x4)"),
    ("PF_Basin_Module", "Exterior", "6.0 x 0.3 x 12.0 m", "Reflecting pool with stone curb, water surface and solid perimeter collider"),
    ("PF_Bench", "Furniture", "2.4 x 0.5 x 0.7 m", "Museum gallery bench with leather cushion and dark wood legs"),
    ("PF_ReceptionDesk", "Furniture", "3.6 x 1.05 x 1.0 m", "Vestibule reception counter with upright 'Aile Denon ->' directional sign"),
    ("PF_Pedestal", "Exhibit", "1.2 x 1.1 x 1.2 m", "Tiered marble sculpture plinth with brass plaque (holds stylized sculptures)"),
    ("PF_PaintingFrame", "Exhibit", "Scaled per artwork", "Gilded museum frame with uniform 0.11 m border and UV-mapped canvas"),
]


def build_floorplan_svg(layout):
    scale = 11.2  # 11.2 px per meter -> 76 m = 851.2 px, 36 m = 403.2 px
    pad_l, pad_t, pad_r, pad_b = 58, 44, 40, 62
    w_m = layout["worldWidth"]
    d_m = layout["worldDepth"]
    svg_w = pad_l + w_m * scale + pad_r
    svg_h = pad_t + d_m * scale + pad_b

    def tx(x):
        return pad_l + x * scale

    def ty(z):
        return pad_t + (d_m - z) * scale

    parts = [
        f'<svg viewBox="0 0 {svg_w:.1f} {svg_h:.1f}" width="100%" xmlns="http://www.w3.org/2000/svg" '
        f'style="font-family: Inter, Liberation Sans, Arial, sans-serif; background:#fcfbf8; border:1px solid #d5cec0; border-radius:4px;">'
    ]

    # Arrowhead marker for main route
    parts.append("""
    <defs>
      <marker id="routeArrow" viewBox="0 0 10 10" refX="8" refY="5" markerWidth="6" markerHeight="6" orient="auto-start-reverse">
        <path d="M 0 1 L 10 5 L 0 9 z" fill="#b45309"/>
      </marker>
    </defs>
    """)

    # 2x2 m grid background across bounding box
    parts.append('<g stroke="#ece7dc" stroke-width="0.6">')
    for gx in range(0, int(w_m) + 1, 2):
        x = tx(gx)
        parts.append(f'<line x1="{x:.1f}" y1="{ty(0):.1f}" x2="{x:.1f}" y2="{ty(d_m):.1f}"/>')
    for gz in range(0, int(d_m) + 1, 2):
        y = ty(gz)
        parts.append(f'<line x1="{tx(0):.1f}" y1="{y:.1f}" x2="{tx(w_m):.1f}" y2="{y:.1f}"/>')
    parts.append('</g>')

    # Zones
    zone_colors = {
        "Z1": ("#f2ebdc", "#5b5347"),
        "Z2": ("#e9dfd0", "#5b5347"),
        "Z3": ("#e5d8c5", "#5b5347"),
        "Z4": ("#dfc9b0", "#5b5347"),
    }
    for z in layout["zones"]:
        fill, stroke = zone_colors.get(z["id"], ("#eee", "#444"))
        x0, y0 = tx(z["xMin"]), ty(z["zMax"])
        rw = (z["xMax"] - z["xMin"]) * scale
        rh = (z["zMax"] - z["zMin"]) * scale
        parts.append(f'<rect x="{x0:.1f}" y="{y0:.1f}" width="{rw:.1f}" height="{rh:.1f}" fill="{fill}" stroke="{stroke}" stroke-width="2.4"/>')

    # 2x2 m subtle internal grid inside zones
    parts.append('<g stroke="#c9bfa9" stroke-width="0.45" stroke-dasharray="2,2">')
    for z in layout["zones"]:
        for gx in range(int(z["xMin"]) + 2, int(z["xMax"]), 2):
            parts.append(f'<line x1="{tx(gx):.1f}" y1="{ty(z["zMin"]):.1f}" x2="{tx(gx):.1f}" y2="{ty(z["zMax"]):.1f}"/>')
        for gz in range(int(z["zMin"]) + 2, int(z["zMax"]), 2):
            parts.append(f'<line x1="{tx(z["xMin"]):.1f}" y1="{ty(gz):.1f}" x2="{tx(z["xMax"]):.1f}" y2="{ty(gz):.1f}"/>')
    parts.append('</g>')

    # Basins
    for b in layout["basins"]:
        bx = tx(b["centerX"] - b["width"] / 2)
        by = ty(b["centerZ"] + b["depth"] / 2)
        parts.append(
            f'<rect x="{bx:.1f}" y="{by:.1f}" width="{b["width"]*scale:.1f}" height="{b["depth"]*scale:.1f}" '
            f'fill="#9bc3d6" stroke="#3a6a80" stroke-width="1.4"/>'
        )
        parts.append(
            f'<text x="{tx(b["centerX"]):.1f}" y="{ty(b["centerZ"]):.1f}" text-anchor="middle" dominant-baseline="middle" '
            f'font-size="8.5" fill="#1e3d4c" font-weight="600">Bassin</text>'
        )

    # Pyramid
    p = layout["pyramid"]
    px0, py0 = tx(p["centerX"] - p["baseSize"] / 2), ty(p["centerZ"] + p["baseSize"] / 2)
    ps = p["baseSize"] * scale
    parts.append(f'<rect x="{px0:.1f}" y="{py0:.1f}" width="{ps:.1f}" height="{ps:.1f}" fill="#c6e0ec" fill-opacity="0.78" stroke="#1f3a4a" stroke-width="1.8"/>')
    parts.append(f'<line x1="{px0:.1f}" y1="{py0:.1f}" x2="{px0+ps:.1f}" y2="{py0+ps:.1f}" stroke="#2f5266" stroke-width="1.2"/>')
    parts.append(f'<line x1="{px0+ps:.1f}" y1="{py0:.1f}" x2="{px0:.1f}" y2="{py0+ps:.1f}" stroke="#2f5266" stroke-width="1.2"/>')
    parts.append(
        f'<text x="{tx(p["centerX"]):.1f}" y="{ty(p["centerZ"]) - 6:.1f}" text-anchor="middle" font-size="9.5" '
        f'font-weight="700" fill="#172c38">PYRAMIDE</text>'
        f'<text x="{tx(p["centerX"]):.1f}" y="{ty(p["centerZ"]) + 7:.1f}" text-anchor="middle" font-size="8" '
        f'fill="#2b4b5e">12 x 12 m (H 8 m)</text>'
    )

    # Stair & Ramp
    sr = layout["stairRamp"]
    sx0, sy0 = tx(sr["xStart"]), ty(sr["stairZMax"])
    sw = (sr["xEnd"] - sr["xStart"]) * scale
    sh = (sr["stairZMax"] - sr["stairZMin"]) * scale
    parts.append(f'<rect x="{sx0:.1f}" y="{sy0:.1f}" width="{sw:.1f}" height="{sh:.1f}" fill="#f6f1e6" stroke="#5b5347" stroke-width="1.3"/>')
    for i in range(1, sr["steps"]):
        lx = tx(sr["xStart"] + (sr["xEnd"] - sr["xStart"]) * i / sr["steps"])
        parts.append(f'<line x1="{lx:.1f}" y1="{sy0:.1f}" x2="{lx:.1f}" y2="{sy0+sh:.1f}" stroke="#877c6b" stroke-width="0.9"/>')
    rx0, ry0 = tx(sr["xStart"]), ty(sr["rampZMax"])
    rh = (sr["rampZMax"] - sr["rampZMin"]) * scale
    parts.append(f'<rect x="{rx0:.1f}" y="{ry0:.1f}" width="{sw:.1f}" height="{rh:.1f}" fill="#ece4d4" stroke="#5b5347" stroke-width="1.3"/>')
    parts.append(f'<text x="{rx0+sw/2:.1f}" y="{ry0+rh/2:.1f}" text-anchor="middle" dominant-baseline="middle" font-size="7.5" fill="#443d34">Ramp +1m</text>')

    # Portals (visual opening break)
    for pt in layout["portals"]:
        px = tx(pt["x"]) - 3.5
        py = ty(pt["z"] + pt["width"] / 2)
        parts.append(f'<rect x="{px:.1f}" y="{py:.1f}" width="7" height="{pt["width"]*scale:.1f}" fill="#fffdf7" stroke="#9b7b3e" stroke-width="1.1"/>')

    # Columns in Galerie Daru
    for c in layout["columns"]:
        parts.append(f'<rect x="{tx(c["x"])-3.2:.1f}" y="{ty(c["z"])-3.2:.1f}" width="6.4" height="6.4" fill="#6b6254"/>')

    # Furniture (Reception + Benches)
    for f in layout["furniture"]:
        w_f = 3.6 if f["prefab"] == "PF_ReceptionDesk" else 2.4
        d_f = 1.0 if f["prefab"] == "PF_ReceptionDesk" else 0.72
        parts.append(
            f'<rect x="{tx(f["x"] - w_f/2):.1f}" y="{ty(f["z"] + d_f/2):.1f}" '
            f'width="{w_f*scale:.1f}" height="{d_f*scale:.1f}" fill="#8a6d52" stroke="#473526" stroke-width="0.9"/>'
        )

    # Skylight footprint dashed outline in Z4
    parts.append(
        f'<rect x="{tx(64):.1f}" y="{ty(22):.1f}" width="{8*scale:.1f}" height="{8*scale:.1f}" '
        f'fill="none" stroke="#4c7a96" stroke-width="1.2" stroke-dasharray="4,3"/>'
    )

    # Main walkthrough route (Spawn -> Pyramid -> around East Basin -> Denon -> Stair -> Galerie Daru -> Salle des Etats)
    route_pts = [
        (18, 4), (18, 9.5), (34, 9.5), (34, 18), (42, 18), (49.5, 18),
        (52.2, 24.5), (55.5, 18), (52.2, 11.5), (58, 18), (64, 18), (72, 18)
    ]
    pts_str = " ".join(f"{tx(x):.1f},{ty(z):.1f}" for x, z in route_pts)
    parts.append(
        f'<polyline points="{pts_str}" fill="none" stroke="#b45309" stroke-width="2.0" '
        f'stroke-dasharray="5,3" marker-end="url(#routeArrow)"/>'
    )

    # Spawn marker
    sp = layout["spawn"]
    parts.append(f'<circle cx="{tx(sp["x"]):.1f}" cy="{ty(sp["z"]):.1f}" r="6.5" fill="#15803d" stroke="#ffffff" stroke-width="1.8"/>')
    parts.append(f'<text x="{tx(sp["x"]):.1f}" y="{ty(sp["z"])+16:.1f}" text-anchor="middle" font-size="8.5" font-weight="700" fill="#14532d">SPAWN (18, 4)</text>')

    # Teleport anchors 1-4 (blue squares)
    for tp in layout["teleports"]:
        txp, typ = tx(tp["x"]), ty(tp["z"])
        parts.append(f'<rect x="{txp-6.5:.1f}" y="{typ-6.5:.1f}" width="13" height="13" rx="2.5" fill="#1d4ed8" stroke="#ffffff" stroke-width="1.3"/>')
        parts.append(f'<text x="{txp:.1f}" y="{typ+3:.1f}" text-anchor="middle" font-size="8.5" font-weight="700" fill="#ffffff">{tp["key"]}</text>')

    # 8 POI markers P1-P8 (amber circles)
    for art in layout["artworks"]:
        ax, ay = tx(art["x"]), ty(art["z"])
        parts.append(f'<circle cx="{ax:.1f}" cy="{ay:.1f}" r="8.2" fill="#d97706" stroke="#1f2937" stroke-width="1.3"/>')
        parts.append(f'<text x="{ax:.1f}" y="{ay+3:.1f}" text-anchor="middle" font-size="8" font-weight="700" fill="#ffffff">{art["id"]}</text>')

    # Zone labels
    zone_labels = [
        ("Z1: Cour Napoleon (36x36 m | 1,296 m² | Y=0m)", 18, 33.4),
        ("Z2: Vestibule Denon\n12x12 m | 144 m²", 42.0, 26.2),
        ("Z3: Galerie Daru\n12x24 m | 288 m² | Y=+1m", 54, 28.4),
        ("Z4: Salle des Etats\n16x20 m | 320 m² | Y=+1m", 68, 25.0),
    ]
    for label, lx, lz in zone_labels:
        lines = label.split("\n")
        for idx, line in enumerate(lines):
            fw = "700" if idx == 0 else "500"
            fs = "9.5" if idx == 0 else "8"
            parts.append(f'<text x="{tx(lx):.1f}" y="{ty(lz) + idx*11:.1f}" text-anchor="middle" font-size="{fs}" font-weight="{fw}" fill="#2b2620">{html.escape(line)}</text>')

    # Outer dimension annotations
    parts.append(f'<text x="{tx(38):.1f}" y="{pad_t - 18:.1f}" text-anchor="middle" font-size="10" font-weight="700" fill="#374151">Total Width: 76 m (38 grid modules @ 2 m) — Total Navigable Area: 2,048 m²</text>')
    parts.append(f'<text x="18" y="{ty(18):.1f}" text-anchor="middle" font-size="9.5" font-weight="700" fill="#374151" transform="rotate(-90 18 {ty(18):.1f})">Depth: 36 m (18 modules)</text>')

    # Scale bar (bottom-left: 0 - 10 - 20 m)
    sb_x = pad_l
    sb_y = svg_h - 26
    parts.append(f'<rect x="{sb_x:.1f}" y="{sb_y:.1f}" width="{10*scale:.1f}" height="6" fill="#1f2937"/>')
    parts.append(f'<rect x="{sb_x + 10*scale:.1f}" y="{sb_y:.1f}" width="{10*scale:.1f}" height="6" fill="#ffffff" stroke="#1f2937" stroke-width="1"/>')
    parts.append(f'<text x="{sb_x:.1f}" y="{sb_y+18:.1f}" font-size="8.5" fill="#1f2937">0 m</text>')
    parts.append(f'<text x="{sb_x+10*scale:.1f}" y="{sb_y+18:.1f}" text-anchor="middle" font-size="8.5" fill="#1f2937">10 m</text>')
    parts.append(f'<text x="{sb_x+20*scale:.1f}" y="{sb_y+18:.1f}" text-anchor="middle" font-size="8.5" fill="#1f2937">20 m (Scale 1 Unity unit = 1 m | Grid = 2x2 m)</text>')

    # North Arrow (bottom-right)
    nx, ny = svg_w - 46, svg_h - 32
    parts.append(f'<polygon points="{nx},{ny-16} {nx-7},{ny+6} {nx},{ny+1} {nx+7},{ny+6}" fill="#1f2937"/>')
    parts.append(f'<text x="{nx}" y="{ny+18}" text-anchor="middle" font-size="9.5" font-weight="700" fill="#1f2937">N (+Z)</text>')

    parts.append("</svg>")
    return "\n".join(parts)


def build_html(layout, webgl_url, repo_url):
    svg = build_floorplan_svg(layout)

    poi_rows = []
    for art in layout["artworks"]:
        poi_rows.append(
            f"<tr><td><strong>{html.escape(art['id'])}</strong></td>"
            f"<td>{html.escape(art['title'])}</td>"
            f"<td>{html.escape(art['artist'])} ({html.escape(art['year'])})</td>"
            f"<td>{html.escape(art['zoneId'])}</td>"
            f"<td>({art['x']:.1f}, {art['y']:.1f}, {art['z']:.1f})</td></tr>"
        )

    tp_rows = []
    for tp in layout["teleports"]:
        tp_rows.append(
            f"<tr><td><strong>Key [{tp['key']}]</strong></td>"
            f"<td>{html.escape(tp['label'])}</td>"
            f"<td>({tp['x']:.1f}, {tp['y']:.1f}, {tp['z']:.1f})</td></tr>"
        )

    prefab_rows = []
    for name, cat, dims, desc in PREFABS:
        prefab_rows.append(
            f"<tr><td><code>{html.escape(name)}</code></td>"
            f"<td>{html.escape(cat)}</td>"
            f"<td>{html.escape(dims)}</td>"
            f"<td>{html.escape(desc)}</td></tr>"
        )

    return f"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>Le Louvre - Interactive Virtual Environment Deliverable</title>
<meta name="author" content="Evan Gendrot, Amaury Dubuc--Tabouy">
<style>
  @page {{ size: A4; margin: 14mm 15mm; }}
  body {{ font-family: "Liberation Sans", Arial, Helvetica, sans-serif; color: #1f2937; font-size: 10.2pt; line-height: 1.42; margin: 0; }}
  h1 {{ font-size: 19pt; margin: 0 0 4px 0; color: #111827; letter-spacing: -0.3px; }}
  h2 {{ font-size: 13pt; margin: 14px 0 8px 0; padding-bottom: 4px; border-bottom: 1.8px solid #b45309; color: #111827; }}
  h3 {{ font-size: 10.8pt; margin: 10px 0 5px 0; color: #374151; }}
  .subtitle {{ color: #4b5563; font-size: 9.8pt; margin-bottom: 12px; }}
  .meta-bar {{ display: flex; justify-content: space-between; background: #f5f2eb; border-left: 4px solid #b45309; padding: 8px 12px; margin-bottom: 12px; font-size: 9.2pt; }}
  .legend {{ display: flex; flex-wrap: wrap; gap: 14px; font-size: 8.8pt; margin: 8px 0 12px 0; color: #374151; }}
  .legend span {{ display: inline-flex; align-items: center; gap: 5px; }}
  .dot {{ width: 10px; height: 10px; border-radius: 50%; display: inline-block; }}
  .sq {{ width: 10px; height: 10px; border-radius: 2px; display: inline-block; }}
  table {{ width: 100%; border-collapse: collapse; font-size: 8.8pt; margin-top: 6px; }}
  th, td {{ border: 1px solid #d8d2c5; padding: 4.5px 7px; text-align: left; vertical-align: top; }}
  th {{ background: #f3efe6; color: #1f2937; font-weight: 700; }}
  code {{ font-family: "Liberation Mono", monospace; font-size: 8.3pt; background: #f3f4f6; padding: 1px 4px; border-radius: 3px; }}
  .page-break {{ page-break-before: always; }}
  .link-card {{ border: 1.5px solid #b45309; background: #fcfaf5; border-radius: 6px; padding: 14px 16px; margin: 14px 0; }}
  .link-card h3 {{ margin: 0 0 6px 0; color: #92400e; font-size: 11.5pt; }}
  .link-card a {{ font-family: "Liberation Mono", monospace; font-size: 10.5pt; color: #1d4ed8; word-break: break-all; text-decoration: none; }}
  .note {{ font-size: 9pt; color: #4b5563; background: #f3f4f6; padding: 9px 12px; border-radius: 4px; margin-top: 12px; }}
</style>
</head>
<body>

  <!-- PAGE 1: Scaled 2D Floor Plan & Zoning -->
  <h1>Le Louvre — Interactive Virtual Environment</h1>
  <div class="subtitle">Programming of User Interfaces (UPM — ETSIINF) &middot; Unity 6.3 LTS (URP Forward / WebGL)</div>
  <div class="meta-bar">
    <div><strong>Authors:</strong> Evan Gendrot &amp; Amaury Dubuc--Tabouy (@AmauryDubuc)</div>
    <div><strong>Scale:</strong> 1 Unity unit = 1 m &middot; Grid: 2 &times; 2 m &middot; Area: 2,048 m&sup2;</div>
  </div>

  <h2>1. Scaled 2D Floor Plan, Zoning &amp; Primary Route</h2>
  {svg}
  <div class="legend">
    <span><i class="dot" style="background:#15803d;"></i> Player Spawn</span>
    <span><i class="dot" style="background:#d97706;"></i> Inspectable POIs (P1–P8)</span>
    <span><i class="sq" style="background:#1d4ed8;"></i> Teleport Anchors (Keys 1–4)</span>
    <span><i class="sq" style="background:#fffdf7;border:1px solid #9b7b3e;"></i> Portals (PF_Door_Double, PF_Wall_Archway, PF_Wall_Archway_Narrow)</span>
    <span><i class="sq" style="background:#6b6254;border-radius:0;"></i> Columns (PF_Corner_Pillar)</span>
    <span><i class="sq" style="background:#8a6d52;border:1px solid #473526;"></i> Furniture (PF_Bench, PF_ReceptionDesk)</span>
    <span><i class="sq" style="background:#9bc3d6;border:1px solid #3a6a80;"></i> Basins (PF_Basin_Module)</span>
    <span><i class="sq" style="background:#f6f1e6;border:1px solid #5b5347;"></i> Stairs and ramp (PF_Stair_Ramp)</span>
    <span><i style="display:inline-block;width:16px;border-top:2px dashed #b45309;"></i> Primary Walkthrough Route (~90 m, 2–4 min with inspections)</span>
    <span><i style="display:inline-block;width:12px;height:10px;border:1.2px dashed #4c7a96;"></i> Zenithal Skylight (PF_Ceiling_Skylight, Z4)</span>
  </div>

  <h3>Zones Summary</h3>
  <table>
    <thead><tr><th>ID</th><th>Zone Name</th><th>Dimensions</th><th>Area</th><th>Elevation Y</th><th>Architectural Role</th></tr></thead>
    <tbody>
      <tr><td><strong>Z1</strong></td><td>Cour Napoleon - Parvis &amp; Pyramide</td><td>36 &times; 36 m</td><td>1,296 m&sup2;</td><td>0.0 m</td><td>Exterior courtyard framed by 8 m facades, two reflecting basins, and the 12 &times; 12 &times; 8 m glass Pyramid.</td></tr>
      <tr><td><strong>Z2</strong></td><td>Vestibule - Pavillon Denon</td><td>12 &times; 12 m</td><td>144 m&sup2;</td><td>0.0 &rarr; +1.0 m</td><td>Interior transition hall with reception desk, directional signage, 5-step monumental staircase and 14&deg; accessible ramp.</td></tr>
      <tr><td><strong>Z3</strong></td><td>Galerie des Sculptures (Galerie Daru)</td><td>12 &times; 24 m</td><td>288 m&sup2;</td><td>+1.0 m</td><td>Colonnaded sculpture gallery aligned axially with the staircase and Winged Victory of Samothrace.</td></tr>
      <tr><td><strong>Z4</strong></td><td>Salon des Peintures (Salle des Etats)</td><td>16 &times; 20 m</td><td>320 m&sup2;</td><td>+1.0 m</td><td>Main painting hall with central benches, zenithal skylight, and four framed Louvre masterpieces.</td></tr>
    </tbody>
  </table>

  <!-- PAGE 2: Points of Interest & Teleportation Anchors -->
  <div class="page-break"></div>
  <h2>2. Points of Interest (<code>Inspect</code>) &amp; Teleportation Anchors</h2>
  <p style="margin:4px 0 8px 0;">All 8 interactive artworks are placed directly from <code>plan/louvre_layout.json</code> and respond to the single interaction verb <code>Inspect</code> (camera raycast &le; 4.5 m, <code>MaterialPropertyBlock</code> highlight, contextual prompt, audio chime, and toggleable inspection card).</p>

  <h3>Interactive Artworks &amp; Landmarks (P1–P8)</h3>
  <table>
    <thead><tr><th>ID</th><th>Title</th><th>Artist &amp; Year</th><th>Zone</th><th>World Position (X, Y, Z)</th></tr></thead>
    <tbody>
      {''.join(poi_rows)}
    </tbody>
  </table>

  <h3>Optional Fixed Teleportation Anchors (Keys 1–4, Fade Out-In 0.25 s)</h3>
  <table>
    <thead><tr><th>Shortcut</th><th>Target Zone</th><th>World Position (X, Y, Z)</th></tr></thead>
    <tbody>
      {''.join(tp_rows)}
    </tbody>
  </table>

  <h3>Locomotion &amp; UI Architecture Summary</h3>
  <div class="note">
    <strong>Locomotion:</strong> Camera-based first-person walking (<code>CharacterController</code> + New Input System, WASD/Arrows + Mouse, no head-bob) preserves spatial coherence and minimizes cybersickness; fixed POI teleportation (<code>1</code>–<code>4</code>) masks transitions with a 0.25 s Fade Out-In while preserving heading (frame of reference).<br><br>
    <strong>HUD (TextMeshPro, Scale With Screen Size 1920&times;1080):</strong> Answers <em>"Where am I?"</em> via live zone triggers and a 2D oriented minimap, and <em>"What can I do?"</em> via a reactive reticle, contextual <code>[E] Inspect</code> prompt, persistent <code>X / 8 inspected</code> counter, and toggleable <code>[H]</code> controls bar.
  </div>

  <!-- PAGE 3: Modular Prefab Catalogue -->
  <div class="page-break"></div>
  <h2>3. Custom Modular Prefab Catalogue (<code>Assets/Prefabs/</code>)</h2>
  <p style="margin:4px 0 8px 0;">All 19 structural, architectural, and furniture prefabs are built in-house from Unity primitives on the strict <code>2 &times; 2 m</code> modular grid with aligned pivots, clean colliders, and URP Forward Lit materials (plus <code>Mesh_PyramidFace.asset</code> for the glazed pyramid triangles).</p>
  <table>
    <thead><tr><th>Prefab Name</th><th>Category</th><th>Dimensions</th><th>Role &amp; Placement</th></tr></thead>
    <tbody>
      {''.join(prefab_rows)}
    </tbody>
  </table>

  <!-- PAGE 4: Deliverable Links -->
  <div class="page-break"></div>
  <h2>4. Deliverable Links &amp; Access Information</h2>
  <p>Both links below provide direct access to the playable browser build (Unity 6.3 WebGL, URP Forward, Decompression Fallback enabled) and the complete Unity source repository.</p>

  <div class="link-card">
    <h3>Playable WebGL Build (GitHub Pages)</h3>
    <a href="{html.escape(webgl_url)}">{html.escape(webgl_url)}</a>
  </div>

  <div class="link-card">
    <h3>Source Code Repository (GitHub)</h3>
    <a href="{html.escape(repo_url)}">{html.escape(repo_url)}</a>
  </div>

  <h3>Quick Verification Checklist for Evaluators</h3>
  <ul>
    <li>Click inside the WebGL canvas once loaded to enable mouse look (press <code>Esc</code> at any time to release the cursor).</li>
    <li>Walk with <code>WASD</code> or <code>Arrow Keys</code> (<code>Shift</code> to walk faster) from Cour Napoleon through the Denon double doors, up the staircase or accessible ramp into Galerie Daru and Salle des Etats.</li>
    <li>Press <code>1</code>–<code>4</code> to test Fade Out-In teleportation between the four zones while keeping your heading.</li>
    <li>Aim at any of the 8 artworks (<code>P1</code>–<code>P8</code>) and press <code>E</code> (or left-click) to open/close the inspection panel and observe the HUD counter update.</li>
  </ul>

  <div class="note">
    <strong>Project Metadata:</strong> Unity <code>6000.3.30f1</code> (URP Forward) &middot; Main Scene: <code>Assets/Scenes/LouvreMain.unity</code> &middot; Single source of truth: <code>plan/louvre_layout.json</code>.
  </div>
</body>
</html>
"""


def main():
    parser = argparse.ArgumentParser(description="Generate Louvre_VE_Deliverable.pdf from plan/louvre_layout.json")
    parser.add_argument("--webgl-url", default="https://evkune.github.io/louvre-virtual-environment/", help="Playable WebGL GitHub Pages URL")
    parser.add_argument("--repo-url", default="https://github.com/Evkune/louvre-virtual-environment", help="GitHub repository URL")
    parser.add_argument("--output", default="deliverables/Louvre_VE_Deliverable.pdf", help="Output PDF path relative to project root")
    args = parser.parse_args()

    repo_root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    layout_path = os.path.join(repo_root, "plan", "louvre_layout.json")
    out_pdf = os.path.join(repo_root, args.output)
    os.makedirs(os.path.dirname(out_pdf), exist_ok=True)

    with open(layout_path, "r", encoding="utf-8") as f:
        layout = json.load(f)

    html_doc = build_html(layout, args.webgl_url, args.repo_url)

    with tempfile.NamedTemporaryFile("w", suffix=".html", delete=False, encoding="utf-8") as tmp:
        tmp.write(html_doc)
        tmp_html = tmp.name

    try:
        cmd = [
            "google-chrome",
            "--headless",
            "--disable-gpu",
            "--no-sandbox",
            "--no-pdf-header-footer",
            f"--print-to-pdf={out_pdf}",
            f"file://{tmp_html}",
        ]
        subprocess.run(cmd, check=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
        size_kb = os.path.getsize(out_pdf) // 1024
        print(f"Generated {out_pdf} ({size_kb} KB)")
    finally:
        os.unlink(tmp_html)


if __name__ == "__main__":
    main()
