# Le Louvre — Interactive Virtual Environment

**Space:** Musée du Louvre, Paris (Cour Napoléon & Pyramide, Pavillon Denon Vestibule, Galerie des Sculptures / Galerie Daru, Salon des Peintures / Salle des États) — `2,048 m²` built at `1 Unity unit = 1 m` on a `2 × 2 m` modular grid.  
**Authors:** Evan Gendrot & Amaury Dubuc--Tabouy (`@AmauryDubuc`)  
**Course:** Programming of User Interfaces (UPM — ETSIINF, 2026–2027)

---

## Unity Version & Target Configuration

- **Engine:** Unity `6000.3.30f1` (Unity 6.3 LTS)
- **Render Pipeline:** Universal Render Pipeline (URP) configured in **Forward** rendering mode (Forward+ disabled for WebGL compatibility)
- **Target Platform:** WebGL (`Gzip` compression with **Decompression Fallback** enabled for static hosting on GitHub Pages)
- **Main Scene:** `Assets/Scenes/LouvreMain.unity`
- **Input Package:** New Input System (`UnityEngine.InputSystem`, project-wide `InputSystem_Actions`)

---

## Locomotion Technique & Justification

Primary navigation is continuous first-person walking (`CharacterController` + New Input System): the space is compact (2,048 m², main route of about 90 m), and visitors on a keyboard and mouse already know this control scheme. Walking keeps **spatial coherence** between rooms, and the absence of camera head-bob limits visual-vestibular mismatch (**cybersickness**). An optional secondary teleportation mode (`1`–`4`) jumps between four fixed points of interest using a `0.25 s` **Fade Out-In** transition that avoids optical flow (**vection**) and preserves the user's current heading (**frame of reference**).

---

## Interaction Verb (`Inspect`)

The environment focuses on a single interaction verb, **`Inspect`**, applied to 8 artworks and landmarks distributed across the courtyard and galleries. Aiming at an artwork within `4.5 m` triggers a camera raycast that highlights the object via `MaterialPropertyBlock` and displays a contextual prompt; pressing `E` (or left-clicking while the cursor is locked) opens an information panel with a subtle audio chime and updates the inspection counter. `E`, `Esc` or the `Close` button closes it.

---

## User Interface Elements

Built with TextMeshPro on a responsive Canvas (`Scale With Screen Size`, `1920 × 1080`, `Match = 0.5`):

- **Where am I?**
  - **Zone Indicator (top-left):** Displays the active room or outdoor zone name, updated automatically through `ZoneTrigger` colliders and teleportation events.
  - **2D Minimap (top-right):** Shows the scaled Louvre floor plan (generated from `plan/louvre_layout.json`) with a real-time player position and heading arrow (`North` oriented up).
- **What can I do?**
  - **Dynamic Reticle (center):** Subtle white dot at rest that expands and turns gold when aiming at an inspectable object.
  - **Contextual Action Prompt (below center):** Displays `[E] Inspect - <Artwork Title>` (with an `(Inspected)` marker once visited).
  - **Inspection Panel & Progress Counter:** Modal card showing title, artist, date, short context, and a clickable `Close [E / Esc]` button; persistent `X / 8 inspected` counter in the top-left card.
  - **Controls Bar & Cursor Hint (bottom):** Discreet control summary toggleable with `H`, plus a pointer-lock reminder when the cursor is unlocked.

---

## Controls

| Input | Action |
| :--- | :--- |
| `W A S D` / `Arrow Keys` | Walk (camera-based movement) |
| `Left Shift` | Walk faster |
| `Left Click` (in viewport) | Lock mouse cursor for camera rotation |
| `Mouse Move` | Look around (while cursor is locked) |
| `Esc` | Release mouse cursor / close inspection panel |
| `E` | Open / close the `Inspect` panel on the targeted artwork |
| `Left Click` on target (cursor locked) | Open the `Inspect` panel |
| `1` – `4` | Fade Out-In teleport to Cour Napoléon (`1`), Vestibule Denon (`2`), Galerie des Sculptures (`3`), Salon des Peintures (`4`) |
| `H` | Show / hide the controls help bar |

---

## Project Structure

- `Assets/Prefabs/` — 19 custom modular structural, architectural, and furniture prefabs (`2 × 2 m` grid) + saved pyramid face mesh (`Mesh_PyramidFace.asset`).
- `Assets/Scenes/LouvreMain.unity` — Main playable scene assembled from `plan/louvre_layout.json`.
- `Assets/Scripts/` — 7 runtime `MonoBehaviour` scripts (`PlayerLocomotion`, `TeleportController`, `InteractableArtwork`, `InteractionRaycaster`, `ZoneTrigger`, `HUDController`, `MinimapController`) + `Editor/LouvreSceneBuilder.cs`.
- `Assets/Materials/` & `Assets/Textures/` — URP Lit materials, 4 resized public-domain painting textures, and minimap textures.
- `plan/louvre_layout.json` — Shared layout data driving both Unity scene assembly and the 2D floorplan PDF.
- `deliverables/Louvre_VE_Deliverable.pdf` — Scaled 2D floor plan, prefab catalogue, and deliverable links.

---

## Credits & Third-Party Asset Licenses

All 19 structural, architectural, and furniture prefabs (floors, facades, windows, interior walls, pillars, archways, double door, staircase/ramp, glass pyramid, reflecting basins, benches, reception desk, pedestals, stylized sculptures, and painting frames) were created in-house using Unity primitives and URP Lit materials.

External assets used:

- **Paintings (faithful reproductions, Public Domain — Wikimedia Commons, resized ≤ 1024 px):**
  - *Mona Lisa* (Leonardo da Vinci, c. 1503–1519) — `File:Mona Lisa, by Leonardo da Vinci, from C2RMF retouched.jpg` (Public Domain)
  - *The Wedding at Cana* (Paolo Veronese, 1563) — `File:Paolo Veronese 008.jpg` (Public Domain)
  - *The Raft of the Medusa* (Théodore Géricault, 1818–1819) — `File:JEAN LOUIS THÉODORE GÉRICAULT - La Balsa de la Medusa (Museo del Louvre, 1818-19).jpg` (Public Domain)
  - *Liberty Leading the People* (Eugène Delacroix, 1830) — `File:Eugène Delacroix - Le 28 Juillet. La Liberté guidant le peuple.jpg` (Public Domain)
- **Typography:** LiberationSans SDF font bundled with Unity TextMeshPro Essential Resources (SIL Open Font License 1.1).

---

## Generative AI Usage

Generative AI tooling (**Antigravity** using **Gemini**, connected to the Unity Editor through the official **Unity CLI / Unity MCP** pipeline) was used as a development assistant for:
- Structuring and verifying the C# runtime scripts (`UnityEngine.InputSystem`, `CharacterController`, raycast inspection, and TextMeshPro HUD).
- Writing the Editor scene-assembly script (`LouvreSceneBuilder.cs`) to place modular prefabs from `plan/louvre_layout.json` and run automated collider/raycast checks.
- Generating the Python SVG-to-PDF floorplan script (`tools/generate_plan_pdf.py`) and reviewing English documentation clarity.

**Claude** (Anthropic) was used to draft code comments and Inspector tooltips, run an automated check of the published WebGL build, and review this README and the PDF legend.

All architectural layout decisions, visual verification in Unity 6, WebGL testing, and final curation were performed by the authors.

---

## Deliverable Links

- **Playable WebGL Build (GitHub Pages):** https://evkune.github.io/louvre-virtual-environment/
- **Source Code Repository (GitHub):** https://github.com/Evkune/louvre-virtual-environment
