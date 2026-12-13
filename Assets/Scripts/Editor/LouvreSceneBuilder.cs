using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LouvreVE.Editor
{
    public static class LouvreSceneBuilder
    {
        private const string LayoutPath = "plan/louvre_layout.json";
        private const string MaterialsDir = "Assets/Materials";
        private const string PrefabsDir = "Assets/Prefabs";
        private const string ScenesDir = "Assets/Scenes";
        private const string PaintingsDir = "Assets/Textures/Paintings";
        private const string ScenePath = "Assets/Scenes/LouvreMain.unity";

        [Serializable]
        private class LayoutData
        {
            public string projectName;
            public float gridSize;
            public float worldWidth;
            public float worldDepth;
            public SpawnData spawn;
            public ZoneData[] zones;
            public PyramidData pyramid;
            public BasinData[] basins;
            public StairRampData stairRamp;
            public PortalData[] portals;
            public PointData[] columns;
            public FurnitureData[] furniture;
            public TeleportData[] teleports;
            public ArtworkData[] artworks;
        }

        [Serializable] private class SpawnData { public float x, y, z, yaw; }
        [Serializable] private class ZoneData { public string id, name, shortName, type, colorHex; public float xMin, xMax, zMin, zMax, floorY, ceilingY; }
        [Serializable] private class PyramidData { public float centerX, centerZ, baseSize, height; }
        [Serializable] private class BasinData { public string name; public float centerX, centerZ, width, depth; }
        [Serializable] private class StairRampData { public float xStart, xEnd, stairZMin, stairZMax, rampZMin, rampZMax, yStart, yEnd; public int steps; }
        [Serializable] private class PortalData { public string name, kind; public float x, y, z, width, yaw; }
        [Serializable] private class PointData { public float x, y, z; }
        [Serializable] private class FurnitureData { public string prefab, name; public float x, y, z, yaw; }
        [Serializable] private class TeleportData { public int key; public string label; public float x, y, z; }
        [Serializable] private class ArtworkData { public string id, kind, zoneId, title, artist, year, description, textureFile; public float x, y, z, yaw, width, height; }

        [MenuItem("Louvre/1. Build Materials and Prefabs")]
        public static void BuildMaterialsAndPrefabs()
        {
            EnsureFolder(MaterialsDir);
            EnsureFolder(PrefabsDir);

            var mats = CreateMaterials();
            BuildAllPrefabs(mats);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LouvreSceneBuilder] Materials and 17 modular prefabs built in Assets/Materials and Assets/Prefabs.");
        }

        [MenuItem("Louvre/2. Assemble LouvreMain Scene")]
        public static void AssembleScene()
        {
            EnsureFolder(ScenesDir);
            if (!File.Exists(LayoutPath))
            {
                Debug.LogError($"Layout file not found at {LayoutPath}");
                return;
            }

            if (!File.Exists($"{PrefabsDir}/PF_Floor_Courtyard.prefab"))
            {
                BuildMaterialsAndPrefabs();
            }

            var layout = JsonUtility.FromJson<LayoutData>(File.ReadAllText(LayoutPath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ConfigureEnvironmentLighting();

            var envRoot = new GameObject("Environment");
            var floorsRoot = CreateChild(envRoot, "Floors");
            var ceilingsRoot = CreateChild(envRoot, "Ceilings");
            var wallsRoot = CreateChild(envRoot, "Walls");
            var architectureRoot = CreateChild(envRoot, "Architecture");
            var furnitureRoot = CreateChild(envRoot, "Furniture");
            var artworksRoot = CreateChild(envRoot, "Artworks");
            var triggersRoot = CreateChild(envRoot, "ZoneTriggers");
            var teleportsRoot = CreateChild(envRoot, "TeleportAnchors");
            var lightsRoot = CreateChild(envRoot, "Lighting");

            BuildFloorsAndCeilings(layout, floorsRoot, ceilingsRoot);
            BuildPerimeterAndWalls(layout, wallsRoot, architectureRoot);
            BuildCourtyardFeatures(layout, architectureRoot);
            BuildStairAndRamp(layout, architectureRoot);
            BuildColumnsAndFurniture(layout, architectureRoot, furnitureRoot);
            BuildArtworks(layout, artworksRoot);
            var zoneTriggers = BuildZoneTriggers(layout, triggersRoot);
            var teleportAnchors = BuildTeleportAnchors(layout, teleportsRoot);
            BuildLighting(lightsRoot);
            var player = BuildPlayer(layout, teleportAnchors);
            var hud = BuildHUD(layout, player);
            foreach (var zt in zoneTriggers)
            {
                zt.hud = hud;
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildSettingsScene(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[LouvreSceneBuilder] Scene assembled and saved to {ScenePath}");
        }

        private class MaterialSet
        {
            public Material LimestoneCourtyard;
            public Material LimestoneFacade;
            public Material LimestoneTrim;
            public Material ParquetOak;
            public Material WallMuseum;
            public Material WallSalon;
            public Material CeilingPlaster;
            public Material GlassPyramid;
            public Material GlassWindow;
            public Material SteelDark;
            public Material WaterBasin;
            public Material WoodDark;
            public Material LeatherBench;
            public Material MarbleWhite;
            public Material MarblePedestal;
            public Material GoldFrame;
            public Material SignageDark;
        }

        private static MaterialSet CreateMaterials()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = new MaterialSet
            {
                LimestoneCourtyard = SaveLitMat("Mat_Limestone_Courtyard", shader, Hex("#D8CEBC"), 0.0f, 0.15f),
                LimestoneFacade = SaveLitMat("Mat_Limestone_Facade", shader, Hex("#DFD3BE"), 0.0f, 0.12f),
                LimestoneTrim = SaveLitMat("Mat_Limestone_Trim", shader, Hex("#EAE1CF"), 0.0f, 0.18f),
                ParquetOak = SaveLitMat("Mat_Parquet_Oak", shader, Hex("#9C744F"), 0.0f, 0.36f),
                WallMuseum = SaveLitMat("Mat_Wall_Museum", shader, Hex("#EFEAE0"), 0.0f, 0.10f),
                WallSalon = SaveLitMat("Mat_Wall_Salon", shader, Hex("#C7AF92"), 0.0f, 0.10f),
                CeilingPlaster = SaveLitMat("Mat_Ceiling_Plaster", shader, Hex("#F4F2EC"), 0.0f, 0.08f),
                GlassPyramid = SaveGlassMat("Mat_Glass_Pyramid", shader, new Color(0.74f, 0.87f, 0.95f, 0.34f)),
                GlassWindow = SaveLitMat("Mat_Glass_Window", shader, Hex("#253342"), 0.25f, 0.85f),
                SteelDark = SaveLitMat("Mat_Steel_Dark", shader, Hex("#2D3238"), 0.65f, 0.55f),
                WaterBasin = SaveLitMat("Mat_Water_Basin", shader, Hex("#3B6C82"), 0.15f, 0.92f),
                WoodDark = SaveLitMat("Mat_Wood_Dark", shader, Hex("#4F3523"), 0.0f, 0.35f),
                LeatherBench = SaveLitMat("Mat_Leather_Bench", shader, Hex("#3A2B23"), 0.0f, 0.32f),
                MarbleWhite = SaveLitMat("Mat_Marble_White", shader, Hex("#F2EFE8"), 0.0f, 0.45f),
                MarblePedestal = SaveLitMat("Mat_Marble_Pedestal", shader, Hex("#CFC8BC"), 0.0f, 0.35f),
                GoldFrame = SaveLitMat("Mat_Gold_Frame", shader, Hex("#B89342"), 0.72f, 0.62f),
                SignageDark = SaveLitMat("Mat_Signage_Dark", shader, Hex("#23272E"), 0.10f, 0.25f)
            };

            string[] paintings = { "mona_lisa", "wedding_at_cana", "raft_of_the_medusa", "liberty_leading_the_people" };
            foreach (string key in paintings)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PaintingsDir}/{key}.jpg");
                var mat = SaveLitMat($"Mat_Painting_{key}", shader, Color.white, 0.0f, 0.10f);
                if (tex != null)
                {
                    mat.SetTexture("_BaseMap", tex);
                    EditorUtility.SetDirty(mat);
                }
            }

            return m;
        }

        private static void BuildAllPrefabs(MaterialSet m)
        {
            BuildFloorPrefab("PF_Floor_Courtyard", m.LimestoneCourtyard, m.LimestoneTrim, true);
            BuildFloorPrefab("PF_Floor_Parquet", m.ParquetOak, m.WoodDark, false);
            BuildCeilingTilePrefab("PF_Ceiling_Tile", m.CeilingPlaster, m.LimestoneTrim);
            BuildCeilingSkylightPrefab("PF_Ceiling_Skylight", m.CeilingPlaster, m.SteelDark, m.GlassPyramid);
            BuildFacadeWallPrefab("PF_Wall_Facade", m.LimestoneFacade, m.LimestoneTrim);
            BuildFacadeWindowPrefab("PF_Wall_FacadeWindow", m.LimestoneFacade, m.LimestoneTrim, m.GlassWindow);
            BuildInteriorWallPrefab("PF_Wall_Interior", m.WallMuseum, m.LimestoneTrim, m.WoodDark);
            BuildInteriorWallPrefab("PF_Wall_Salon", m.WallSalon, m.LimestoneTrim, m.WoodDark);
            BuildCornerPillarPrefab("PF_Corner_Pillar", m.LimestoneTrim);
            BuildArchwayPrefab("PF_Wall_Archway", 4.0f, 2.6f, m.WallMuseum, m.LimestoneTrim);
            BuildArchwayPrefab("PF_Wall_Archway_Narrow", 2.0f, 1.5f, m.WallMuseum, m.LimestoneTrim);
            BuildDoubleDoorPrefab("PF_Door_Double", m.LimestoneFacade, m.LimestoneTrim, m.WoodDark, m.GlassWindow);
            BuildStairRampPrefab("PF_Stair_Ramp", m.LimestoneTrim, m.LimestoneCourtyard);
            BuildPyramidFacePrefab("PF_Pyramid_Face", m.GlassPyramid, m.SteelDark);
            BuildBasinModulePrefab("PF_Basin_Module", m.LimestoneTrim, m.WaterBasin, m.SteelDark);
            BuildBenchPrefab("PF_Bench", m.LeatherBench, m.WoodDark);
            BuildReceptionDeskPrefab("PF_ReceptionDesk", m.LimestoneTrim, m.WoodDark, m.SignageDark);
            BuildPedestalPrefab("PF_Pedestal", m.MarblePedestal, m.GoldFrame);
            BuildPaintingFramePrefab("PF_PaintingFrame", m.GoldFrame, m.SignageDark);
        }

        private static void BuildFloorPrefab(string name, Material mainMat, Material trimMat, bool exterior)
        {
            var root = new GameObject(name);
            var slab = CreateCube("Slab", root, new Vector3(0f, -0.10f, 0f), new Vector3(2.0f, 0.20f, 2.0f), mainMat, true);
            if (exterior)
            {
                CreateCube("JointNorth", root, new Vector3(0f, -0.002f, 0.985f), new Vector3(1.96f, 0.006f, 0.025f), trimMat, false);
                CreateCube("JointEast", root, new Vector3(0.985f, -0.002f, 0f), new Vector3(0.025f, 0.006f, 1.96f), trimMat, false);
            }
            MarkStatic(root);
            SaveAsPrefab(root, name);
        }

        private static void BuildCeilingTilePrefab(string name, Material plasterMat, Material trimMat)
        {
            var root = new GameObject(name);
            CreateCube("Slab", root, new Vector3(0f, 0.10f, 0f), new Vector3(2.0f, 0.20f, 2.0f), plasterMat, true);
            CreateCube("BeamX", root, new Vector3(0f, -0.025f, 0.94f), new Vector3(2.0f, 0.05f, 0.12f), trimMat, false);
            CreateCube("BeamZ", root, new Vector3(0.94f, -0.025f, 0f), new Vector3(0.12f, 0.05f, 2.0f), trimMat, false);
            MarkStatic(root);
            SaveAsPrefab(root, name);
        }

        private static void BuildCeilingSkylightPrefab(string name, Material frameMat, Material steelMat, Material glassMat)
        {
            var root = new GameObject(name);
            CreateCube("RimN", root, new Vector3(0f, 0.10f, 1.85f), new Vector3(4.0f, 0.24f, 0.30f), frameMat, true);
            CreateCube("RimS", root, new Vector3(0f, 0.10f, -1.85f), new Vector3(4.0f, 0.24f, 0.30f), frameMat, true);
            CreateCube("RimE", root, new Vector3(1.85f, 0.10f, 0f), new Vector3(0.30f, 0.24f, 3.40f), frameMat, true);
            CreateCube("RimW", root, new Vector3(-1.85f, 0.10f, 0f), new Vector3(0.30f, 0.24f, 3.40f), frameMat, true);
            CreateCube("MullionX", root, new Vector3(0f, 0.08f, 0f), new Vector3(3.40f, 0.08f, 0.08f), steelMat, false);
            CreateCube("MullionZ", root, new Vector3(0f, 0.08f, 0f), new Vector3(0.08f, 0.08f, 3.40f), steelMat, false);
            CreateCube("GlassPane", root, new Vector3(0f, 0.15f, 0f), new Vector3(3.40f, 0.04f, 3.40f), glassMat, false);
            MarkStatic(root);
            SaveAsPrefab(root, name);
        }

        private static void BuildFacadeWallPrefab(string name, Material stoneMat, Material trimMat)
        {
            var root = new GameObject(name);
            CreateCube("Body", root, new Vector3(0f, 2.0f, 0f), new Vector3(2.0f, 4.0f, 0.40f), stoneMat, true);
            CreateCube("BasePlinth", root, new Vector3(0f, 0.18f, 0f), new Vector3(2.0f, 0.36f, 0.48f), trimMat, false);
            CreateCube("Cornice", root, new Vector3(0f, 3.88f, 0f), new Vector3(2.0f, 0.24f, 0.54f), trimMat, false);
            CreateCube("PilasterL", root, new Vector3(-0.88f, 2.0f, 0f), new Vector3(0.24f, 3.45f, 0.46f), trimMat, false);
            CreateCube("PilasterR", root, new Vector3(0.88f, 2.0f, 0f), new Vector3(0.24f, 3.45f, 0.46f), trimMat, false);
            MarkStatic(root);
            SaveAsPrefab(root, name);
        }

        private static void BuildFacadeWindowPrefab(string name, Material stoneMat, Material trimMat, Material glassMat)
        {
            var root = new GameObject(name);
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 2.0f, 0f);
            col.size = new Vector3(2.0f, 4.0f, 0.40f);

            CreateCube("PierL", root, new Vector3(-0.76f, 2.0f, 0f), new Vector3(0.48f, 4.0f, 0.40f), stoneMat, false);
            CreateCube("PierR", root, new Vector3(0.76f, 2.0f, 0f), new Vector3(0.48f, 4.0f, 0.40f), stoneMat, false);
            CreateCube("SillWall", root, new Vector3(0f, 0.50f, 0f), new Vector3(1.04f, 1.00f, 0.40f), stoneMat, false);
            CreateCube("HeaderWall", root, new Vector3(0f, 3.55f, 0f), new Vector3(1.04f, 0.90f, 0.40f), stoneMat, false);
            CreateCube("Glass", root, new Vector3(0f, 2.05f, 0f), new Vector3(1.04f, 2.10f, 0.10f), glassMat, false);
            CreateCube("MullionV", root, new Vector3(0f, 2.05f, 0f), new Vector3(0.06f, 2.10f, 0.16f), trimMat, false);
            CreateCube("MullionH", root, new Vector3(0f, 2.05f, 0f), new Vector3(1.04f, 0.06f, 0.16f), trimMat, false);
            CreateCube("WindowSill", root, new Vector3(0f, 1.02f, 0f), new Vector3(1.24f, 0.12f, 0.52f), trimMat, false);
            CreateCube("WindowLintel", root, new Vector3(0f, 3.16f, 0f), new Vector3(1.30f, 0.18f, 0.54f), trimMat, false);
            CreateCube("Cornice", root, new Vector3(0f, 3.88f, 0f), new Vector3(2.0f, 0.24f, 0.54f), trimMat, false);
            MarkStatic(root);
            SaveAsPrefab(root, name);
        }

        private static void BuildInteriorWallPrefab(string name, Material wallMat, Material trimMat, Material woodMat)
        {
            var root = new GameObject(name);
            CreateCube("Body", root, new Vector3(0f, 2.0f, 0f), new Vector3(2.0f, 4.0f, 0.30f), wallMat, true);
            CreateCube("Baseboard", root, new Vector3(0f, 0.09f, 0f), new Vector3(2.0f, 0.18f, 0.34f), woodMat, false);
            CreateCube("Crown", root, new Vector3(0f, 3.92f, 0f), new Vector3(2.0f, 0.16f, 0.36f), trimMat, false);
            MarkStatic(root);
            SaveAsPrefab(root, name);
        }

        private static void BuildCornerPillarPrefab(string name, Material stoneMat)
        {
            var root = new GameObject(name);
            CreateCube("Shaft", root, new Vector3(0f, 2.0f, 0f), new Vector3(0.60f, 4.0f, 0.60f), stoneMat, true);
            CreateCube("Plinth", root, new Vector3(0f, 0.14f, 0f), new Vector3(0.76f, 0.28f, 0.76f), stoneMat, false);
            CreateCube("Capital", root, new Vector3(0f, 3.88f, 0f), new Vector3(0.76f, 0.24f, 0.76f), stoneMat, false);
            MarkStatic(root);
            SaveAsPrefab(root, name);
        }

        private static void BuildArchwayPrefab(string name, float totalWidth, float openingWidth, Material wallMat, Material trimMat)
        {
            var root = new GameObject(name);
            float pierW = (totalWidth - openingWidth) * 0.5f;
            float pierOffset = (openingWidth + pierW) * 0.5f;

            CreateCube("PierL", root, new Vector3(-pierOffset, 2.0f, 0f), new Vector3(pierW, 4.0f, 0.40f), wallMat, true);
            CreateCube("PierR", root, new Vector3(pierOffset, 2.0f, 0f), new Vector3(pierW, 4.0f, 0.40f), wallMat, true);
            CreateCube("Lintel", root, new Vector3(0f, 3.60f, 0f), new Vector3(openingWidth, 0.80f, 0.40f), wallMat, true);
            CreateCube("TrimL", root, new Vector3(-openingWidth * 0.5f - 0.05f, 1.60f, 0f), new Vector3(0.12f, 3.20f, 0.48f), trimMat, false);
            CreateCube("TrimR", root, new Vector3(openingWidth * 0.5f + 0.05f, 1.60f, 0f), new Vector3(0.12f, 3.20f, 0.48f), trimMat, false);
            CreateCube("TrimTop", root, new Vector3(0f, 3.22f, 0f), new Vector3(openingWidth + 0.24f, 0.16f, 0.50f), trimMat, false);
            MarkStatic(root);
            SaveAsPrefab(root, name);
        }

        private static void BuildDoubleDoorPrefab(string name, Material stoneMat, Material trimMat, Material woodMat, Material glassMat)
        {
            var root = new GameObject(name);
            float openingWidth = 2.6f;
            float pierW = 0.70f;
            float pierOffset = 1.65f;

            CreateCube("PierL", root, new Vector3(-pierOffset, 2.0f, 0f), new Vector3(pierW, 4.0f, 0.44f), stoneMat, true);
            CreateCube("PierR", root, new Vector3(pierOffset, 2.0f, 0f), new Vector3(pierW, 4.0f, 0.44f), stoneMat, true);
            CreateCube("Lintel", root, new Vector3(0f, 3.60f, 0f), new Vector3(openingWidth, 0.80f, 0.44f), stoneMat, true);
            CreateCube("Pediment", root, new Vector3(0f, 3.24f, 0f), new Vector3(3.10f, 0.18f, 0.56f), trimMat, false);

            var leafL = new GameObject("DoorLeaf_Left");
            leafL.transform.SetParent(root.transform, false);
            leafL.transform.localPosition = new Vector3(-1.26f, 0f, 0.18f);
            leafL.transform.localRotation = Quaternion.Euler(0f, -82f, 0f);
            CreateCube("Wood", leafL, new Vector3(0.58f, 1.55f, 0f), new Vector3(1.16f, 3.10f, 0.08f), woodMat, true);
            CreateCube("InsetGlass", leafL, new Vector3(0.58f, 1.95f, 0f), new Vector3(0.76f, 1.65f, 0.10f), glassMat, false);

            var leafR = new GameObject("DoorLeaf_Right");
            leafR.transform.SetParent(root.transform, false);
            leafR.transform.localPosition = new Vector3(1.26f, 0f, 0.18f);
            leafR.transform.localRotation = Quaternion.Euler(0f, 82f, 0f);
            CreateCube("Wood", leafR, new Vector3(-0.58f, 1.55f, 0f), new Vector3(1.16f, 3.10f, 0.08f), woodMat, true);
            CreateCube("InsetGlass", leafR, new Vector3(-0.58f, 1.95f, 0f), new Vector3(0.76f, 1.65f, 0.10f), glassMat, false);

            MarkStatic(root);
            SaveAsPrefab(root, name);
        }

        private static void BuildStairRampPrefab(string name, Material stepMat, Material cheekMat)
        {
            var root = new GameObject(name);
            int steps = 5;
            float run = 4.0f;
            float rise = 1.0f;
            float stepRun = run / steps;
            float stepRise = rise / steps;

            for (int i = 0; i < steps; i++)
            {
                float h = (i + 1) * stepRise;
                float xCenter = i * stepRun + stepRun * 0.5f;
                CreateCube($"Step_{i + 1}", root, new Vector3(xCenter, h * 0.5f, 4.0f), new Vector3(stepRun, h, 3.84f), stepMat, true);
            }

            float rampLen = Mathf.Sqrt(run * run + rise * rise);
            float rampAngle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            var ramp = CreateCube("AccessibleRamp", root, new Vector3(run * 0.5f, rise * 0.5f - 0.10f, 1.0f), new Vector3(rampLen, 0.20f, 1.84f), stepMat, true);
            ramp.transform.localRotation = Quaternion.Euler(0f, 0f, rampAngle);

            CreateCube("ParapetSouth", root, new Vector3(run * 0.5f, 0.85f, 0.09f), new Vector3(run, 1.70f, 0.18f), cheekMat, true);
            CreateCube("ParapetDivider", root, new Vector3(run * 0.5f, 0.85f, 2.00f), new Vector3(run, 1.70f, 0.18f), cheekMat, true);
            CreateCube("ParapetNorth", root, new Vector3(run * 0.5f, 0.85f, 5.91f), new Vector3(run, 1.70f, 0.18f), cheekMat, true);

            MarkStatic(root);
            SaveAsPrefab(root, name);
        }

        private static void BuildPyramidFacePrefab(string name, Material glassMat, Material steelMat)
        {
            var root = new GameObject(name);
            var mesh = CreatePyramidTriangleMesh(12.0f, 0.30f, 8.0f);
            string meshAssetPath = $"{PrefabsDir}/Mesh_PyramidFace.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(meshAssetPath);
            }
            AssetDatabase.CreateAsset(mesh, meshAssetPath);

            var glassObj = new GameObject("GlassTriangle");
            glassObj.transform.SetParent(root.transform, false);
            glassObj.AddComponent<MeshFilter>().sharedMesh = mesh;
            glassObj.AddComponent<MeshRenderer>().sharedMaterial = glassMat;
            glassObj.AddComponent<MeshCollider>().sharedMesh = mesh;

            Vector3 apex = new Vector3(0f, 8.0f, 0f);
            Vector3 leftBase = new Vector3(-6.0f, 0.30f, -6.0f);
            Vector3 rightBase = new Vector3(6.0f, 0.30f, -6.0f);

            AddStrut(root, "EdgeRib_L", leftBase, apex, 0.14f, steelMat);
            for (int i = 1; i <= 5; i++)
            {
                float t = i / 6.0f;
                Vector3 a = Vector3.Lerp(leftBase, apex, t);
                Vector3 b = Vector3.Lerp(rightBase, apex, t);
                AddStrut(root, $"HorizRib_{i}", a, b, 0.065f, steelMat);
                Vector3 basePt = Vector3.Lerp(leftBase, rightBase, t);
                Vector3 diagR = Vector3.Lerp(rightBase, apex, 1f - t);
                Vector3 diagL = Vector3.Lerp(leftBase, apex, t);
                AddStrut(root, $"DiagRibA_{i}", basePt, diagR, 0.055f, steelMat);
                AddStrut(root, $"DiagRibB_{i}", basePt, diagL, 0.055f, steelMat);
            }

            MarkStatic(root);
            SaveAsPrefab(root, name);
        }

        private static Mesh CreatePyramidTriangleMesh(float baseSize, float baseY, float apexY)
        {
            float half = baseSize * 0.5f;
            Vector3 v0 = new Vector3(-half, baseY, -half);
            Vector3 v1 = new Vector3(half, baseY, -half);
            Vector3 v2 = new Vector3(0f, apexY, 0f);

            var mesh = new Mesh { name = "PyramidFaceTriangle" };
            mesh.vertices = new[] { v0, v1, v2, v0, v2, v1 };
            mesh.triangles = new[] { 0, 2, 1, 3, 5, 4 };
            mesh.uv = new[]
            {
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 1),
                new Vector2(0, 0), new Vector2(0.5f, 1), new Vector2(1, 0)
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void BuildBasinModulePrefab(string name, Material curbMat, Material waterMat, Material bedMat)
        {
            var root = new GameObject(name);
            var blocker = root.AddComponent<BoxCollider>();
            blocker.center = new Vector3(0f, 0.45f, 0f);
            blocker.size = new Vector3(6.0f, 0.90f, 12.0f);

            CreateCube("CurbN", root, new Vector3(0f, 0.13f, 5.825f), new Vector3(6.0f, 0.26f, 0.35f), curbMat, false);
            CreateCube("CurbS", root, new Vector3(0f, 0.13f, -5.825f), new Vector3(6.0f, 0.26f, 0.35f), curbMat, false);
            CreateCube("CurbE", root, new Vector3(2.825f, 0.13f, 0f), new Vector3(0.35f, 0.26f, 11.30f), curbMat, false);
            CreateCube("CurbW", root, new Vector3(-2.825f, 0.13f, 0f), new Vector3(0.35f, 0.26f, 11.30f), curbMat, false);
            CreateCube("PoolBed", root, new Vector3(0f, 0.04f, 0f), new Vector3(5.30f, 0.08f, 11.30f), bedMat, false);
            CreateCube("WaterSurface", root, new Vector3(0f, 0.18f, 0f), new Vector3(5.30f, 0.04f, 11.30f), waterMat, false);

            MarkStatic(root);
            SaveAsPrefab(root, name);
        }

        private static void BuildBenchPrefab(string name, Material leatherMat, Material woodMat)
        {
            var root = new GameObject(name);
            CreateCube("Seat", root, new Vector3(0f, 0.44f, 0f), new Vector3(2.40f, 0.12f, 0.72f), leatherMat, true);
            CreateCube("LegFL", root, new Vector3(-0.98f, 0.19f, 0.24f), new Vector3(0.10f, 0.38f, 0.10f), woodMat, false);
            CreateCube("LegFR", root, new Vector3(0.98f, 0.19f, 0.24f), new Vector3(0.10f, 0.38f, 0.10f), woodMat, false);
            CreateCube("LegBL", root, new Vector3(-0.98f, 0.19f, -0.24f), new Vector3(0.10f, 0.38f, 0.10f), woodMat, false);
            CreateCube("LegBR", root, new Vector3(0.98f, 0.19f, -0.24f), new Vector3(0.10f, 0.38f, 0.10f), woodMat, false);
            CreateCube("Stretcher", root, new Vector3(0f, 0.18f, 0f), new Vector3(1.90f, 0.06f, 0.08f), woodMat, false);
            MarkStatic(root);
            SaveAsPrefab(root, name);
        }

        private static void BuildReceptionDeskPrefab(string name, Material stoneMat, Material woodMat, Material signMat)
        {
            var root = new GameObject(name);
            CreateCube("Base", root, new Vector3(0f, 0.50f, 0f), new Vector3(3.60f, 1.00f, 0.90f), stoneMat, true);
            CreateCube("CounterTop", root, new Vector3(0f, 1.03f, 0f), new Vector3(3.76f, 0.08f, 1.04f), woodMat, false);
            CreateCube("FrontPanel", root, new Vector3(0f, 0.50f, 0.46f), new Vector3(3.20f, 0.72f, 0.04f), woodMat, false);
            CreateCube("SignPost", root, new Vector3(2.20f, 0.70f, 0f), new Vector3(0.12f, 1.40f, 0.12f), signMat, true);
            CreateCube("SignBoard", root, new Vector3(2.20f, 1.65f, 0f), new Vector3(1.18f, 0.52f, 0.08f), signMat, false);

            var signLabel = new GameObject("SignLabel");
            signLabel.transform.SetParent(root.transform, false);
            signLabel.transform.localPosition = new Vector3(2.20f, 1.65f, 0.046f);
            signLabel.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var tmp = signLabel.AddComponent<TextMeshPro>();
            tmp.text = "Aile Denon ->";
            tmp.fontSize = 1.6f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.95f, 0.92f, 0.84f);
            tmp.rectTransform.sizeDelta = new Vector2(1.10f, 0.44f);

            var signLabelBack = new GameObject("SignLabel_Back");
            signLabelBack.transform.SetParent(root.transform, false);
            signLabelBack.transform.localPosition = new Vector3(2.20f, 1.65f, -0.046f);
            var tmpBack = signLabelBack.AddComponent<TextMeshPro>();
            tmpBack.text = "Aile Denon ->";
            tmpBack.fontSize = 1.6f;
            tmpBack.alignment = TextAlignmentOptions.Center;
            tmpBack.color = new Color(0.95f, 0.92f, 0.84f);
            tmpBack.rectTransform.sizeDelta = new Vector2(1.10f, 0.44f);

            MarkStatic(root);
            SaveAsPrefab(root, name);
        }

        private static void BuildPedestalPrefab(string name, Material marbleMat, Material brassMat)
        {
            var root = new GameObject(name);
            CreateCube("BaseStep", root, new Vector3(0f, 0.09f, 0f), new Vector3(1.36f, 0.18f, 1.36f), marbleMat, true);
            CreateCube("Body", root, new Vector3(0f, 0.58f, 0f), new Vector3(1.10f, 0.80f, 1.10f), marbleMat, true);
            CreateCube("TopCap", root, new Vector3(0f, 1.04f, 0f), new Vector3(1.24f, 0.12f, 1.24f), marbleMat, true);
            CreateCube("Plaque", root, new Vector3(0f, 0.72f, 0.565f), new Vector3(0.42f, 0.18f, 0.02f), brassMat, false);
            SaveAsPrefab(root, name);
        }

        private static void BuildPaintingFramePrefab(string name, Material goldMat, Material backMat)
        {
            var root = new GameObject(name);
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0f, 0.03f);
            col.size = new Vector3(1.16f, 1.16f, 0.14f);

            CreateCube("Backing", root, new Vector3(0f, 0f, -0.02f), new Vector3(1.04f, 1.04f, 0.04f), backMat, false);
            CreateCube("FrameTop", root, new Vector3(0f, 0.54f, 0.02f), new Vector3(1.18f, 0.10f, 0.09f), goldMat, false);
            CreateCube("FrameBottom", root, new Vector3(0f, -0.54f, 0.02f), new Vector3(1.18f, 0.10f, 0.09f), goldMat, false);
            CreateCube("FrameLeft", root, new Vector3(-0.54f, 0f, 0.02f), new Vector3(0.10f, 1.00f, 0.09f), goldMat, false);
            CreateCube("FrameRight", root, new Vector3(0.54f, 0f, 0.02f), new Vector3(0.10f, 1.00f, 0.09f), goldMat, false);

            var canvas = GameObject.CreatePrimitive(PrimitiveType.Quad);
            canvas.name = "Canvas";
            canvas.transform.SetParent(root.transform, false);
            canvas.transform.localPosition = new Vector3(0f, 0f, 0.025f);
            canvas.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            canvas.transform.localScale = new Vector3(1.0f, 1.0f, 1.0f);
            UnityEngine.Object.DestroyImmediate(canvas.GetComponent<Collider>());

            SaveAsPrefab(root, name);
        }

        private static void BuildFloorsAndCeilings(LayoutData layout, GameObject floorsRoot, GameObject ceilingsRoot)
        {
            var courtyardTile = LoadPrefab("PF_Floor_Courtyard");
            var parquetTile = LoadPrefab("PF_Floor_Parquet");
            var ceilingTile = LoadPrefab("PF_Ceiling_Tile");
            var skylightPrefab = LoadPrefab("PF_Ceiling_Skylight");

            foreach (var z in layout.zones)
            {
                var floorPrefab = z.type == "exterior" ? courtyardTile : parquetTile;
                var zoneFloorParent = CreateChild(floorsRoot, $"Floor_{z.id}");
                var zoneCeilParent = z.type == "interior" ? CreateChild(ceilingsRoot, $"Ceiling_{z.id}") : null;

                for (float x = z.xMin; x < z.xMax; x += 2f)
                {
                    for (float zz = z.zMin; zz < z.zMax; zz += 2f)
                    {
                        float cx = x + 1f;
                        float cz = zz + 1f;

                        bool underStairRamp = z.id == "Z2" && cx >= layout.stairRamp.xStart && cx <= layout.stairRamp.xEnd
                            && cz >= layout.stairRamp.rampZMin && cz <= layout.stairRamp.stairZMax;
                        if (!underStairRamp)
                        {
                            PlacePrefab(floorPrefab, zoneFloorParent, new Vector3(cx, z.floorY, cz), 0f);
                        }

                        if (zoneCeilParent != null)
                        {
                            bool isSkylightArea = z.id == "Z4" && cx >= 64f && cx <= 72f && cz >= 14f && cz <= 22f;
                            if (!isSkylightArea)
                            {
                                PlacePrefab(ceilingTile, zoneCeilParent, new Vector3(cx, z.ceilingY, cz), 0f);
                            }
                        }
                    }
                }
            }

            PlacePrefab(skylightPrefab, ceilingsRoot, new Vector3(66f, 5.0f, 16f), 0f);
            PlacePrefab(skylightPrefab, ceilingsRoot, new Vector3(70f, 5.0f, 16f), 0f);
            PlacePrefab(skylightPrefab, ceilingsRoot, new Vector3(66f, 5.0f, 20f), 0f);
            PlacePrefab(skylightPrefab, ceilingsRoot, new Vector3(70f, 5.0f, 20f), 0f);
        }

        private static void BuildPerimeterAndWalls(LayoutData layout, GameObject wallsRoot, GameObject archRoot)
        {
            var facade = LoadPrefab("PF_Wall_Facade");
            var facadeWin = LoadPrefab("PF_Wall_FacadeWindow");
            var interior = LoadPrefab("PF_Wall_Interior");
            var salonWall = LoadPrefab("PF_Wall_Salon");
            var pillar = LoadPrefab("PF_Corner_Pillar");
            var archway = LoadPrefab("PF_Wall_Archway");
            var archwayNarrow = LoadPrefab("PF_Wall_Archway_Narrow");
            var doubleDoor = LoadPrefab("PF_Door_Double");

            var matTrim = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Limestone_Trim.mat");
            var matMuseum = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Wall_Museum.mat");

            // Z1 Cour Napoleon perimeter (8 m tall = two 4 m facade tiers)
            BuildFacadeRunX(wallsRoot, facade, facadeWin, 0f, 36f, 0f, 0f, true);
            BuildFacadeRunX(wallsRoot, facade, facadeWin, 0f, 36f, 36f, 180f, true);
            BuildFacadeRunZ(wallsRoot, facade, facadeWin, 0f, 36f, 0f, 90f, true);

            // East facade at X = 36 (shared with Z2 on Z in [12..24], portal on [16..20])
            for (float z = 0f; z < 36f; z += 2f)
            {
                float cz = z + 1f;
                bool isPortal = z >= 16f && z < 20f;
                bool altWin = ((int)(z / 2f) % 2) == 1;
                if (!isPortal)
                {
                    bool againstVestibule = z >= 12f && z < 24f;
                    var lower = (againstVestibule || !altWin) ? facade : facadeWin;
                    PlacePrefab(lower, wallsRoot, new Vector3(36f, 0f, cz), 90f);
                }
                PlacePrefab(altWin ? facadeWin : facade, wallsRoot, new Vector3(36f, 4f, cz), 90f);
            }
            PlacePrefab(doubleDoor, archRoot, new Vector3(36f, 0f, 18f), 90f);

            // Z2 Vestibule walls (X: 36..48, Z: 12..24, Y: 0..5 m)
            BuildInteriorRunX(wallsRoot, interior, 36f, 48f, 12f, 0f, 0f, matMuseum, true);
            BuildInteriorRunX(wallsRoot, interior, 36f, 48f, 24f, 180f, 0f, matMuseum, true);
            // West frieze inside Z2 above 4m door/wall to meet Y=5 ceiling
            CreateCube("Z2_Frieze_West", wallsRoot, new Vector3(36.22f, 4.5f, 18f), new Vector3(0.16f, 1.0f, 12.0f), matMuseum, false);

            // Boundary X = 48 between Z2 (Z: 12..24) and Z3 (Z: 6..30)
            BuildInteriorRunZ(wallsRoot, interior, 6f, 12f, 48f, 90f, 1f);
            BuildInteriorRunZ(wallsRoot, interior, 24f, 30f, 48f, 90f, 1f);
            // Solid Z2 side walls at X=48 for Z in [12..14] and [20..24] seated flush at Y = 0..5 m
            BuildInteriorRunZ(wallsRoot, interior, 12f, 14f, 48f, 90f, 0f);
            BuildInteriorRunZ(wallsRoot, interior, 20f, 24f, 48f, 90f, 0f);
            CreateCube("Z2_EastFrieze_S", wallsRoot, new Vector3(48f, 4.5f, 13f), new Vector3(0.30f, 1.0f, 2.0f), matMuseum, true);
            CreateCube("Z2_EastFrieze_N", wallsRoot, new Vector3(48f, 4.5f, 22f), new Vector3(0.30f, 1.0f, 4.0f), matMuseum, true);
            CreateCube("Z2_EastRiser_Bridge", wallsRoot, new Vector3(48f, 0.5f, 17f), new Vector3(0.36f, 1.0f, 6.0f), matTrim, false);

            // Portals at X = 48 (top of stairs and top of ramp, at Y = 1.0)
            PlacePrefab(archway, archRoot, new Vector3(48f, 1f, 18f), 90f);
            PlacePrefab(archwayNarrow, archRoot, new Vector3(48f, 1f, 15f), 90f);

            // Z3 Galerie Daru perimeter (X: 48..60, Z: 6..30, Y: 1..5 m)
            BuildInteriorRunX(wallsRoot, interior, 48f, 60f, 6f, 0f, 1f, matMuseum, false);
            BuildInteriorRunX(wallsRoot, interior, 48f, 60f, 30f, 180f, 1f, matMuseum, false);

            // Boundary X = 60 between Z3 (Z: 6..30) and Z4 (Z: 8..28), portal at Z in [16..20]
            BuildInteriorRunZ(wallsRoot, interior, 6f, 8f, 60f, 90f, 1f);
            BuildInteriorRunZ(wallsRoot, salonWall, 8f, 16f, 60f, 90f, 1f);
            BuildInteriorRunZ(wallsRoot, salonWall, 20f, 28f, 60f, 90f, 1f);
            BuildInteriorRunZ(wallsRoot, interior, 28f, 30f, 60f, 90f, 1f);
            PlacePrefab(archway, archRoot, new Vector3(60f, 1f, 18f), 90f);

            // Z4 Salle des Etats perimeter (X: 60..76, Z: 8..28, Y: 1..5 m)
            BuildInteriorRunX(wallsRoot, salonWall, 60f, 76f, 8f, 0f, 1f, matMuseum, false);
            BuildInteriorRunX(wallsRoot, salonWall, 60f, 76f, 28f, 180f, 1f, matMuseum, false);
            BuildInteriorRunZ(wallsRoot, salonWall, 8f, 28f, 76f, 90f, 1f);

            // Corner pillars to cap every wall intersection cleanly (zero gaps / zero Z-fighting)
            Vector3[] courtyardCorners =
            {
                new Vector3(0f, 0f, 0f), new Vector3(36f, 0f, 0f),
                new Vector3(0f, 0f, 36f), new Vector3(36f, 0f, 36f),
                new Vector3(36f, 0f, 12f), new Vector3(36f, 0f, 24f)
            };
            foreach (var c in courtyardCorners)
            {
                PlacePrefab(pillar, archRoot, c, 0f);
                PlacePrefab(pillar, archRoot, c + Vector3.up * 4f, 0f);
            }

            Vector3[] interiorCorners =
            {
                new Vector3(48f, 1f, 6f), new Vector3(60f, 1f, 6f),
                new Vector3(48f, 1f, 30f), new Vector3(60f, 1f, 30f),
                new Vector3(60f, 1f, 8f), new Vector3(60f, 1f, 28f),
                new Vector3(76f, 1f, 8f), new Vector3(76f, 1f, 28f)
            };
            foreach (var c in interiorCorners)
            {
                PlacePrefab(pillar, archRoot, c, 0f);
            }

            // Full-height 5 m corner pillars in Z2 Vestibule (Y: 0..5)
            foreach (float pz in new[] { 12f, 24f })
            {
                var p = PlacePrefab(pillar, archRoot, new Vector3(48f, 0f, pz), 0f);
                p.transform.localScale = new Vector3(1f, 1.25f, 1f);
            }
        }

        private static void BuildCourtyardFeatures(LayoutData layout, GameObject archRoot)
        {
            var pyramidFace = LoadPrefab("PF_Pyramid_Face");
            var basinPrefab = LoadPrefab("PF_Basin_Module");
            var matTrim = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Limestone_Trim.mat");
            var matSteel = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Steel_Dark.mat");

            var pyrRoot = CreateChild(archRoot, "Louvre_Pyramid");
            pyrRoot.transform.position = new Vector3(layout.pyramid.centerX, 0f, layout.pyramid.centerZ);

            // Perimeter stone curb + dark atrium base (slightly above Y=0 to avoid Z-fighting)
            CreateCube("CurbN", pyrRoot, new Vector3(0f, 0.15f, 6.10f), new Vector3(12.60f, 0.30f, 0.40f), matTrim, true);
            CreateCube("CurbS", pyrRoot, new Vector3(0f, 0.15f, -6.10f), new Vector3(12.60f, 0.30f, 0.40f), matTrim, true);
            CreateCube("CurbE", pyrRoot, new Vector3(6.10f, 0.15f, 0f), new Vector3(0.40f, 0.30f, 11.80f), matTrim, true);
            CreateCube("CurbW", pyrRoot, new Vector3(-6.10f, 0.15f, 0f), new Vector3(0.40f, 0.30f, 11.80f), matTrim, true);
            CreateCube("InteriorAtriumFloor", pyrRoot, new Vector3(0f, 0.04f, 0f), new Vector3(11.80f, 0.08f, 11.80f), matSteel, false);

            for (int i = 0; i < 4; i++)
            {
                var face = PlacePrefab(pyramidFace, pyrRoot, pyrRoot.transform.position, i * 90f);
                face.name = $"PF_Pyramid_Face_{i + 1}";
            }

            foreach (var b in layout.basins)
            {
                var inst = PlacePrefab(basinPrefab, archRoot, new Vector3(b.centerX, 0f, b.centerZ), 0f);
                inst.name = b.name;
            }
        }

        private static void BuildStairAndRamp(LayoutData layout, GameObject archRoot)
        {
            var stairPrefab = LoadPrefab("PF_Stair_Ramp");
            var inst = PlacePrefab(stairPrefab, archRoot, new Vector3(layout.stairRamp.xStart, layout.stairRamp.yStart, layout.stairRamp.rampZMin), 0f);
            inst.name = "Denon_Stair_And_Ramp";
        }

        private static void BuildColumnsAndFurniture(LayoutData layout, GameObject archRoot, GameObject furnitureRoot)
        {
            var pillar = LoadPrefab("PF_Corner_Pillar");
            int idx = 1;
            foreach (var c in layout.columns)
            {
                var inst = PlacePrefab(pillar, archRoot, new Vector3(c.x, c.y, c.z), 0f);
                inst.name = $"Gallery_Column_{idx++}";
            }

            foreach (var f in layout.furniture)
            {
                var pf = LoadPrefab(f.prefab);
                if (pf == null) continue;
                var inst = PlacePrefab(pf, furnitureRoot, new Vector3(f.x, f.y, f.z), f.yaw);
                inst.name = f.name;
            }
        }

        private static void BuildArtworks(LayoutData layout, GameObject artworksRoot)
        {
            var pedestalPrefab = LoadPrefab("PF_Pedestal");
            var framePrefab = LoadPrefab("PF_PaintingFrame");
            var matMarble = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Marble_White.mat");
            var matTrim = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Limestone_Trim.mat");
            var matGold = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Gold_Frame.mat");
            var matSign = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Signage_Dark.mat");

            foreach (var art in layout.artworks)
            {
                GameObject poiObj = null;

                if (art.kind == "pyramid")
                {
                    var lectern = new GameObject($"POI_{art.id}_{Sanitize(art.title)}");
                    lectern.transform.SetParent(artworksRoot.transform, false);
                    lectern.transform.position = new Vector3(art.x, art.y, art.z);
                    lectern.transform.rotation = Quaternion.Euler(0f, art.yaw, 0f);
                    CreateCube("Stand", lectern, new Vector3(0f, 0.50f, 0f), new Vector3(0.45f, 1.00f, 0.35f), matTrim, true);
                    var top = CreateCube("PlaquePanel", lectern, new Vector3(0f, 1.06f, 0.04f), new Vector3(0.76f, 0.06f, 0.50f), matSign, true);
                    top.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
                    var badge = CreateCube("GoldRim", lectern, new Vector3(0f, 1.095f, 0.055f), new Vector3(0.68f, 0.02f, 0.42f), matGold, false);
                    badge.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);

                    var hitBox = lectern.AddComponent<BoxCollider>();
                    hitBox.center = new Vector3(0f, 0.75f, 0f);
                    hitBox.size = new Vector3(1.10f, 1.50f, 0.90f);
                    poiObj = lectern;
                }
                else if (art.kind.StartsWith("sculpture_"))
                {
                    var inst = PlacePrefab(pedestalPrefab, artworksRoot, new Vector3(art.x, art.y, art.z), art.yaw);
                    inst.name = $"POI_{art.id}_{Sanitize(art.title)}";
                    BuildStylizedSculpture(inst, art.kind, matMarble, matTrim);
                    poiObj = inst;
                }
                else if (art.kind == "painting")
                {
                    var inst = PlacePrefab(framePrefab, artworksRoot, new Vector3(art.x, art.y, art.z), art.yaw);
                    inst.name = $"POI_{art.id}_{Sanitize(art.title)}";
                    ResizePaintingFrame(inst, art.width, art.height);

                    string matKey = Path.GetFileNameWithoutExtension(art.textureFile);
                    var paintMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_Painting_{matKey}.mat");
                    var canvas = inst.transform.Find("Canvas");
                    if (canvas != null && paintMat != null)
                    {
                        canvas.GetComponent<MeshRenderer>().sharedMaterial = paintMat;
                    }
                    poiObj = inst;
                }

                if (poiObj != null)
                {
                    var comp = poiObj.AddComponent<InteractableArtwork>();
                    comp.artworkId = art.id;
                    comp.title = art.title;
                    comp.artist = art.artist;
                    comp.year = art.year;
                    comp.description = art.description;
                }
            }
        }

        private static void ResizePaintingFrame(GameObject frameRoot, float w, float h)
        {
            const float border = 0.11f;
            var col = frameRoot.GetComponent<BoxCollider>();
            if (col != null) col.size = new Vector3(w + border * 2f, h + border * 2f, 0.14f);

            var backing = frameRoot.transform.Find("Backing");
            if (backing != null) backing.localScale = new Vector3(w + border * 0.8f, h + border * 0.8f, 0.04f);

            var top = frameRoot.transform.Find("FrameTop");
            if (top != null)
            {
                top.localPosition = new Vector3(0f, h * 0.5f + border * 0.5f, 0.02f);
                top.localScale = new Vector3(w + border * 2f, border, 0.09f);
            }

            var bottom = frameRoot.transform.Find("FrameBottom");
            if (bottom != null)
            {
                bottom.localPosition = new Vector3(0f, -(h * 0.5f + border * 0.5f), 0.02f);
                bottom.localScale = new Vector3(w + border * 2f, border, 0.09f);
            }

            var left = frameRoot.transform.Find("FrameLeft");
            if (left != null)
            {
                left.localPosition = new Vector3(-(w * 0.5f + border * 0.5f), 0f, 0.02f);
                left.localScale = new Vector3(border, h, 0.09f);
            }

            var right = frameRoot.transform.Find("FrameRight");
            if (right != null)
            {
                right.localPosition = new Vector3(w * 0.5f + border * 0.5f, 0f, 0.02f);
                right.localScale = new Vector3(border, h, 0.09f);
            }

            var canvas = frameRoot.transform.Find("Canvas");
            if (canvas != null) canvas.localScale = new Vector3(w, h, 1f);
        }

        private static void BuildStylizedSculpture(GameObject pedestal, string kind, Material marbleMat, Material baseMat)
        {
            var group = CreateChild(pedestal, "Sculpture");
            group.transform.localPosition = new Vector3(0f, 1.10f, 0f);

            if (kind == "sculpture_winged")
            {
                // Ship-prow plinth + winged Nike silhouette
                CreateCube("ShipProw", group, new Vector3(0f, 0.22f, 0.10f), new Vector3(0.95f, 0.44f, 1.25f), baseMat, true);
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Torso";
                body.transform.SetParent(group.transform, false);
                body.transform.localPosition = new Vector3(0f, 1.18f, 0f);
                body.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
                body.transform.localScale = new Vector3(0.46f, 0.82f, 0.40f);
                body.GetComponent<Renderer>().sharedMaterial = marbleMat;

                var wingL = CreateCube("WingL", group, new Vector3(-0.46f, 1.56f, -0.34f), new Vector3(0.14f, 1.15f, 0.72f), marbleMat, false);
                wingL.transform.localRotation = Quaternion.Euler(-22f, -24f, 18f);
                var wingR = CreateCube("WingR", group, new Vector3(0.46f, 1.56f, -0.34f), new Vector3(0.14f, 1.15f, 0.72f), marbleMat, false);
                wingR.transform.localRotation = Quaternion.Euler(-22f, 24f, -18f);
            }
            else if (kind == "sculpture_venus")
            {
                var skirt = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                skirt.name = "Drapery";
                skirt.transform.SetParent(group.transform, false);
                skirt.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                skirt.transform.localScale = new Vector3(0.44f, 0.55f, 0.40f);
                skirt.GetComponent<Renderer>().sharedMaterial = marbleMat;

                var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                torso.name = "Torso";
                torso.transform.SetParent(group.transform, false);
                torso.transform.localPosition = new Vector3(0.03f, 1.26f, 0f);
                torso.transform.localRotation = Quaternion.Euler(0f, 0f, -6f);
                torso.transform.localScale = new Vector3(0.36f, 0.42f, 0.30f);
                torso.GetComponent<Renderer>().sharedMaterial = marbleMat;

                var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                head.name = "Head";
                head.transform.SetParent(group.transform, false);
                head.transform.localPosition = new Vector3(0.06f, 1.78f, 0.02f);
                head.transform.localScale = new Vector3(0.24f, 0.28f, 0.24f);
                head.GetComponent<Renderer>().sharedMaterial = marbleMat;
            }
            else
            {
                var figure = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                figure.name = "Figure";
                figure.transform.SetParent(group.transform, false);
                figure.transform.localPosition = new Vector3(0f, 0.92f, 0f);
                figure.transform.localRotation = Quaternion.Euler(0f, 0f, 7f);
                figure.transform.localScale = new Vector3(0.40f, 0.92f, 0.36f);
                figure.GetComponent<Renderer>().sharedMaterial = marbleMat;

                var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                head.name = "Head";
                head.transform.SetParent(group.transform, false);
                head.transform.localPosition = new Vector3(-0.10f, 1.88f, 0f);
                head.transform.localScale = new Vector3(0.24f, 0.28f, 0.24f);
                head.GetComponent<Renderer>().sharedMaterial = marbleMat;

                var arm = CreateCube("RaisedArm", group, new Vector3(0.18f, 1.72f, 0.06f), new Vector3(0.16f, 0.56f, 0.16f), marbleMat, false);
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
            }
        }

        private static ZoneTrigger[] BuildZoneTriggers(LayoutData layout, GameObject root)
        {
            var result = new ZoneTrigger[layout.zones.Length];
            for (int i = 0; i < layout.zones.Length; i++)
            {
                var z = layout.zones[i];
                var go = new GameObject($"ZoneTrigger_{z.id}_{Sanitize(z.shortName)}");
                go.layer = 2; // Ignore Raycast
                go.transform.SetParent(root.transform, false);
                float cx = (z.xMin + z.xMax) * 0.5f;
                float cz = (z.zMin + z.zMax) * 0.5f;
                float cy = (z.floorY + z.ceilingY) * 0.5f;
                go.transform.position = new Vector3(cx, cy, cz);

                var col = go.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(z.xMax - z.xMin - 0.6f, z.ceilingY - z.floorY, z.zMax - z.zMin - 0.6f);

                var trigger = go.AddComponent<ZoneTrigger>();
                trigger.zoneName = z.name;
                result[i] = trigger;
            }
            return result;
        }

        private static TeleportController.TeleportAnchor[] BuildTeleportAnchors(LayoutData layout, GameObject root)
        {
            var result = new TeleportController.TeleportAnchor[layout.teleports.Length];
            for (int i = 0; i < layout.teleports.Length; i++)
            {
                var tp = layout.teleports[i];
                var go = new GameObject($"Teleport_{tp.key}_{Sanitize(tp.label)}");
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(tp.x, tp.y, tp.z);

                string fullZoneName = tp.label;
                if (i < layout.zones.Length) fullZoneName = layout.zones[i].name;
                result[i] = new TeleportController.TeleportAnchor
                {
                    zoneName = fullZoneName,
                    target = go.transform
                };
            }
            return result;
        }

        private static void ConfigureEnvironmentLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.68f, 0.76f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.60f, 0.57f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.34f, 0.30f);
            RenderSettings.fog = false;
        }

        private static void BuildLighting(GameObject lightsRoot)
        {
            var sunGo = new GameObject("Sun_DirectionalLight");
            sunGo.transform.SetParent(lightsRoot.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(46f, -34f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.96f, 0.89f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;

            AddPointLight(lightsRoot, "Light_PyramidGlow", new Vector3(18f, 3.0f, 18f), new Color(1.0f, 0.90f, 0.72f), 14f, 22f);
            AddPointLight(lightsRoot, "Light_Vestibule", new Vector3(42f, 4.3f, 18f), new Color(1.0f, 0.95f, 0.86f), 14f, 18f);
            AddPointLight(lightsRoot, "Light_Gallery_South", new Vector3(54f, 4.4f, 10f), new Color(1.0f, 0.96f, 0.88f), 14f, 18f);
            AddPointLight(lightsRoot, "Light_Gallery_Center", new Vector3(54f, 4.4f, 18f), new Color(1.0f, 0.96f, 0.90f), 14f, 22f);
            AddPointLight(lightsRoot, "Light_Gallery_North", new Vector3(54f, 4.4f, 26f), new Color(1.0f, 0.96f, 0.88f), 14f, 18f);
            AddPointLight(lightsRoot, "Light_Salon_West", new Vector3(65f, 4.3f, 18f), new Color(1.0f, 0.95f, 0.86f), 15f, 20f);
            AddPointLight(lightsRoot, "Light_Salon_East", new Vector3(72f, 4.3f, 18f), new Color(1.0f, 0.96f, 0.88f), 15f, 22f);
        }

        private static void AddPointLight(GameObject parent, string name, Vector3 pos, Color color, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        private static GameObject BuildPlayer(LayoutData layout, TeleportController.TeleportAnchor[] teleportAnchors)
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(layout.spawn.x, layout.spawn.y + 0.05f, layout.spawn.z);
            player.transform.rotation = Quaternion.Euler(0f, layout.spawn.yaw, 0f);

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.80f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.90f, 0f);
            cc.stepOffset = 0.40f;
            cc.slopeLimit = 45f;
            cc.skinWidth = 0.05f;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            camGo.transform.localRotation = Quaternion.identity;
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 180f;
            camGo.AddComponent<AudioListener>();

            var locomotion = player.AddComponent<PlayerLocomotion>();
            locomotion.cameraPivot = camGo.transform;

            var teleport = player.AddComponent<TeleportController>();
            teleport.player = locomotion;
            teleport.anchors = teleportAnchors;

            var audioSource = player.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            var raycaster = player.AddComponent<InteractionRaycaster>();
            raycaster.viewCamera = cam;
            raycaster.locomotion = locomotion;
            raycaster.audioSource = audioSource;
            raycaster.totalArtworks = layout.artworks.Length;

            return player;
        }

        private static HUDController BuildHUD(LayoutData layout, GameObject player)
        {
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("HUD_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            Color cardBg = new Color(0.08f, 0.10f, 0.13f, 0.80f);
            Color goldAccent = new Color(0.86f, 0.72f, 0.36f, 1f);
            Color creamText = new Color(0.96f, 0.94f, 0.89f, 1f);
            Color mutedText = new Color(0.76f, 0.78f, 0.82f, 1f);

            // Top-left: Zone & Inspection counter ("Where am I?")
            var zoneCard = CreateUIPanel("ZoneCard", canvasGo.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -24f), new Vector2(460f, 84f), cardBg);
            CreateUIPanel("ZoneAccent", zoneCard.transform,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(5f, 0f), goldAccent);

            var zoneLabel = CreateTMPText("ZoneLabel", zoneCard.transform,
                layout.zones[0].name, 22, FontStyles.Bold, creamText, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(8f, -10f), new Vector2(-28f, 34f));

            var counterLabel = CreateTMPText("CounterLabel", zoneCard.transform,
                $"0 / {layout.artworks.Length} inspected", 17, FontStyles.Normal, mutedText, TextAlignmentOptions.Left,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(8f, 10f), new Vector2(-28f, 28f));

            // Top-right: 2D Minimap ("Where am I?")
            var mapCard = CreateUIPanel("MinimapCard", canvasGo.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -24f), new Vector2(288f, 166f), cardBg);

            CreateTMPText("MapHeader", mapCard.transform,
                "PLAN DU LOUVRE", 13, FontStyles.Bold, mutedText, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0.7f, 1f), new Vector2(0f, 1f),
                new Vector2(12f, -6f), new Vector2(0f, 22f));

            CreateTMPText("CompassN", mapCard.transform,
                "N", 14, FontStyles.Bold, goldAccent, TextAlignmentOptions.Right,
                new Vector2(0.7f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-12f, -6f), new Vector2(0f, 22f));

            var mapImgObj = new GameObject("MinimapImage");
            mapImgObj.transform.SetParent(mapCard.transform, false);
            var mapRect = mapImgObj.AddComponent<RectTransform>();
            mapRect.anchorMin = new Vector2(0.5f, 0f);
            mapRect.anchorMax = new Vector2(0.5f, 0f);
            mapRect.pivot = new Vector2(0.5f, 0f);
            mapRect.anchoredPosition = new Vector2(0f, 10f);
            mapRect.sizeDelta = new Vector2(264f, 126f);
            var mapRaw = mapImgObj.AddComponent<RawImage>();
            mapRaw.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/minimap_louvre.png");

            var arrowObj = new GameObject("PlayerArrow");
            arrowObj.transform.SetParent(mapRect, false);
            var arrowRect = arrowObj.AddComponent<RectTransform>();
            arrowRect.anchorMin = Vector2.zero;
            arrowRect.anchorMax = Vector2.zero;
            arrowRect.pivot = new Vector2(0.5f, 0.5f);
            arrowRect.sizeDelta = new Vector2(18f, 18f);
            var arrowRaw = arrowObj.AddComponent<RawImage>();
            arrowRaw.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/minimap_arrow.png");

            var minimap = mapCard.AddComponent<MinimapController>();
            minimap.player = player.transform;
            minimap.mapRect = mapRect;
            minimap.playerIcon = arrowRect;
            minimap.worldWidth = layout.worldWidth;
            minimap.worldDepth = layout.worldDepth;

            // Center: Crosshair + Context Prompt ("What can I do?")
            var crosshairObj = new GameObject("Crosshair");
            crosshairObj.transform.SetParent(canvasGo.transform, false);
            var crosshairRect = crosshairObj.AddComponent<RectTransform>();
            crosshairRect.anchorMin = new Vector2(0.5f, 0.5f);
            crosshairRect.anchorMax = new Vector2(0.5f, 0.5f);
            crosshairRect.pivot = new Vector2(0.5f, 0.5f);
            crosshairRect.anchoredPosition = Vector2.zero;
            crosshairRect.sizeDelta = new Vector2(8f, 8f);
            var crosshairImg = crosshairObj.AddComponent<Image>();
            crosshairImg.color = new Color(1f, 1f, 1f, 0.85f);
            crosshairImg.raycastTarget = false;

            var promptPanel = CreateUIPanel("PromptPanel", canvasGo.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(460f, 44f), cardBg);
            var promptLabel = CreateTMPText("PromptLabel", promptPanel.transform,
                "[E] Inspect", 20, FontStyles.Bold, goldAccent, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20f, 0f));

            // Bottom-left: Controls help bar (toggleable with H)
            var controlsPanel = CreateUIPanel("ControlsPanel", canvasGo.transform,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(28f, 22f), new Vector2(820f, 44f), cardBg);
            CreateTMPText("ControlsLabel", controlsPanel.transform,
                "WASD / Arrows: Move  |  Shift: Fast  |  Mouse: Look  |  E: Inspect  |  1-4: Teleport  |  H: Help",
                17, FontStyles.Normal, creamText, TextAlignmentOptions.Left,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(6f, 0f), new Vector2(-24f, 0f));

            // Bottom-center: Pointer-lock hint when cursor is unlocked
            var cursorHintPanel = CreateUIPanel("CursorHintPanel", canvasGo.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 76f), new Vector2(490f, 40f), new Color(0.08f, 0.10f, 0.13f, 0.78f));
            CreateTMPText("CursorHintLabel", cursorHintPanel.transform,
                "Click view to control camera  |  Esc to release cursor",
                17, FontStyles.Normal, mutedText, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-16f, 0f));

            // Center Modal: Inspection Panel
            var inspectPanel = CreateUIPanel("InspectionPanel", canvasGo.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(680f, 340f), new Color(0.06f, 0.08f, 0.11f, 0.97f));
            CreateUIPanel("InspectTopBar", inspectPanel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 5f), goldAccent);

            var inspectTitle = CreateTMPText("InspectTitle", inspectPanel.transform,
                "Artwork Title", 30, FontStyles.Bold, creamText, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(-60f, 44f));

            var inspectMeta = CreateTMPText("InspectMeta", inspectPanel.transform,
                "Artist · Year", 19, FontStyles.Italic, goldAccent, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -74f), new Vector2(-60f, 30f));

            var inspectDesc = CreateTMPText("InspectDescription", inspectPanel.transform,
                "Description", 20, FontStyles.Normal, creamText, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -18f), new Vector2(-60f, -190f));
            inspectDesc.textWrappingMode = TextWrappingModes.Normal;

            var closeBtnObj = CreateUIPanel("CloseButton", inspectPanel.transform,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-30f, 24f), new Vector2(180f, 44f), goldAccent);
            var closeBtn = closeBtnObj.AddComponent<Button>();
            CreateTMPText("CloseBtnLabel", closeBtnObj.transform,
                "Close [E / Esc]", 17, FontStyles.Bold, new Color(0.08f, 0.09f, 0.11f, 1f), TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // Full-screen Fade Overlay for teleportation
            var fadeObj = CreateUIPanel("FadeOverlay", canvasGo.transform,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, Color.black);
            fadeObj.GetComponent<Image>().raycastTarget = false;
            var fadeGroup = fadeObj.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
            fadeGroup.interactable = false;
            fadeGroup.blocksRaycasts = false;

            var locomotion = player.GetComponent<PlayerLocomotion>();
            var raycaster = player.GetComponent<InteractionRaycaster>();
            var teleport = player.GetComponent<TeleportController>();
            teleport.fadeOverlay = fadeGroup;

            var hud = canvasGo.AddComponent<HUDController>();
            hud.locomotion = locomotion;
            hud.raycaster = raycaster;
            hud.teleportController = teleport;
            hud.zoneLabel = zoneLabel;
            hud.crosshairRect = crosshairRect;
            hud.crosshairImage = crosshairImg;
            hud.promptPanel = promptPanel;
            hud.promptLabel = promptLabel;
            hud.counterLabel = counterLabel;
            hud.controlsPanel = controlsPanel;
            hud.cursorHintPanel = cursorHintPanel;
            hud.inspectionPanel = inspectPanel;
            hud.inspectTitleLabel = inspectTitle;
            hud.inspectMetaLabel = inspectMeta;
            hud.inspectDescriptionLabel = inspectDesc;
            hud.closeButton = closeBtn;

            return hud;
        }

        private static GameObject CreateUIPanel(string name, Transform parent,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static TMP_Text CreateTMPText(string name, Transform parent, string text, float fontSize,
            FontStyles style, Color color, TextAlignmentOptions alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void BuildFacadeRunX(GameObject parent, GameObject solid, GameObject win, float x0, float x1, float z, float yaw, bool twoTiers)
        {
            for (float x = x0; x < x1; x += 2f)
            {
                bool alt = ((int)(x / 2f) % 2) == 1;
                PlacePrefab(alt ? win : solid, parent, new Vector3(x + 1f, 0f, z), yaw);
                if (twoTiers)
                    PlacePrefab(alt ? win : solid, parent, new Vector3(x + 1f, 4f, z), yaw);
            }
        }

        private static void BuildFacadeRunZ(GameObject parent, GameObject solid, GameObject win, float z0, float z1, float x, float yaw, bool twoTiers)
        {
            for (float z = z0; z < z1; z += 2f)
            {
                bool alt = ((int)(z / 2f) % 2) == 1;
                PlacePrefab(alt ? win : solid, parent, new Vector3(x, 0f, z + 1f), yaw);
                if (twoTiers)
                    PlacePrefab(alt ? win : solid, parent, new Vector3(x, 4f, z + 1f), yaw);
            }
        }

        private static void BuildInteriorRunX(GameObject parent, GameObject wallPrefab, float x0, float x1, float z, float yaw, float y, Material friezeMat, bool addTopFrieze)
        {
            for (float x = x0; x < x1; x += 2f)
            {
                PlacePrefab(wallPrefab, parent, new Vector3(x + 1f, y, z), yaw);
            }
            if (addTopFrieze)
            {
                float len = x1 - x0;
                CreateCube($"Frieze_{z}", parent, new Vector3((x0 + x1) * 0.5f, y + 4.5f, z), new Vector3(len, 1.0f, 0.30f), friezeMat, true);
            }
        }

        private static void BuildInteriorRunZ(GameObject parent, GameObject wallPrefab, float z0, float z1, float x, float yaw, float y)
        {
            for (float z = z0; z < z1; z += 2f)
            {
                PlacePrefab(wallPrefab, parent, new Vector3(x, y, z + 1f), yaw);
            }
        }

        private static void AddStrut(GameObject parent, string name, Vector3 a, Vector3 b, float thickness, Material mat)
        {
            Vector3 diff = b - a;
            float len = diff.magnitude;
            if (len < 0.001f) return;
            var strut = CreateCube(name, parent, (a + b) * 0.5f, new Vector3(thickness, thickness, len), mat, false);
            strut.transform.localRotation = Quaternion.LookRotation(diff.normalized, Vector3.up);
        }

        private static GameObject CreateCube(string name, GameObject parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            return go;
        }

        private static GameObject CreateChild(GameObject parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        private static GameObject PlacePrefab(GameObject prefab, GameObject parent, Vector3 position, float yaw)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(parent.transform, false);
            inst.transform.position = position;
            inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return inst;
        }

        private static GameObject LoadPrefab(string name)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/{name}.prefab");
        }

        private static void SaveAsPrefab(GameObject root, string name)
        {
            string path = $"{PrefabsDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static Material SaveLitMat(string name, Shader shader, Color color, float metallic, float smoothness)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material SaveGlassMat(string name, Shader shader, Color color)
        {
            var mat = SaveLitMat(name, shader, color, 0.10f, 0.92f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void MarkStatic(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.isStatic = true;
            }
        }

        private static void SetBuildSettingsScene(string path)
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }

        private static string Sanitize(string value)
        {
            return value.Replace(" ", "_").Replace("(", "").Replace(")", "").Replace("'", "").Replace("-", "_");
        }
    }
}
