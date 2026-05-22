# IronBelly Technical Test — Philippe Zaarour

This document outlines the issues identified in the M4A1 asset and the fixes applied during the technical test.

---

## Table of Contents

- [Mesh Naming](#mesh-naming)
- [Mesh Optimization](#mesh-optimization)
- [Materials](#materials)
- [Textures](#textures)

---

## Mesh Naming

Several meshes had incorrect names due to typos, unnecessary numbering suffixes, or both.

### Typos

| Original | Fixed |
|---|---|
| `S_FlashLight` | `SM_M4A1_FlashLight` |
| `SM_M$A1_PistolGrip` | `SM_M4A1_PistolGrip` |
| `SM_M4A1_Forgrip` | `SM_M4A1_Foregrip` |

### Unnecessary Numbering

| Original | Fixed |
|---|---|
| `SM_M4A1_Barrel_Short_002` | `SM_M4A1_Barrel_Short` |
| `SM_M4A1_LAM_002` | `SM_M4A1_LAM` |
| `SM_M4A1_Receiver_012` | `SM_M4A1_Receiver` |
| `SM_M4A1_Stock_002` | `SM_M4A1_Stock` |
| `SM_M4A1_Supressor_012` | `SM_M4A1_Supressor` |

### Both Issues

| Original | Fixed |
|---|---|
| `smg_01_trigger001` | `SM_M4A1_Trigger` |

**Fix:** All meshes were renamed to follow consistent naming conventions.

---

## Mesh Optimization

**Problem:** The original mesh had a total of ~1.3 million triangles, which is excessive for real-time use.

**Fix:**
1. Imported the FBX into Blender.
2. Applied a **Decimate modifier** to each part with a `Ratio` of `0.15`.
3. Applied an **Auto Smooth modifier** to correct normals on the optimized meshes.
4. Renamed the meshes and exported the FBX for use in Unity.

**Result:** The optimized mesh comes in at ~199k triangles — **15% of the original** — with a visually indistinguishable result.

---

## Materials

**Problems:**
- All meshes had default materials assigned.
- `SM_M4A1_Holosight` and `SM_M4A1_RiserMount` had transparent materials by default.

**Fix:**
- Created a custom shader that works with the provided textures.
- Created materials for each mesh individually using that shader.
- Note: Some parts share materials, and some mesh names don't directly match texture names, making automation impractical — each part was handled manually.

---

## Textures

**Problems:**
- All textures were exported at **4K resolution**, which is overkill for this asset.
- All MAG textures had data written to the **Alpha channel** instead of the **Blue (B) channel**.

**Fix:**
- Built a **Unity Editor window** to allow swapping texture channels directly within the editor.
  - An alternative Python script approach was considered but ruled out in favor of the editor tool, which keeps the pipeline streamlined and leverages Unity's built-in editor features for future use.
