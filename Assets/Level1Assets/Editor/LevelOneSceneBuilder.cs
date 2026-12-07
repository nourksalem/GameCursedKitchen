using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CursedKitchen.EditorTools
{
    /// <summary>
    /// Builds the playable Level One ("The Restaurant") and the Level 2 hand-off scene from the Mina asset pack.
    /// Menu: Tools > Cursed Kitchen > Build Level One (scenes, HUD, build settings).
    /// Re-running it regenerates both scenes from scratch, so scene layout lives in one readable place (this file).
    /// </summary>
    public static class LevelOneSceneBuilder
    {
        const string PackRoot = "Assets/MinaLevelOne";
        const string Generated = PackRoot + "/Generated";
        const string Root = "Assets/CursedKitchen";
        public const string LevelScenePath = Root + "/Scenes/LevelOne.unity";
        public const string PantryScenePath = Root + "/Scenes/Level2_Pantry.unity";
        static readonly string[] SortingOrder = { "Background", "Default", "Platforms", "Props", "Hazards", "Player", "Effects" };

        // ---- Level layout (world units, 100 px = 1 unit). Floor top is y = -4. ----
        const float FloorTop = -4f;
        const float MinaScale = 0.85f;
        const float LevelLeft = -15f, LevelRight = 45f; //walls; the level is two background widths long

        static int groundLayer = 3;
        static ManifestInfo manifest;
        static Dictionary<string, Sprite> props, ui, mina, effects;
        static Font font;

        [MenuItem("Tools/Cursed Kitchen/Build Level One (scenes, HUD, build settings)", false, 0)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildAll();
            EditorSceneManager.OpenScene(LevelScenePath);
            EditorUtility.DisplayDialog("The Cursed Kitchen", "Level One and the pantry hand-off scene were built.\n\nOpen " + LevelScenePath + " and press Play.", "OK");
        }

        public static void BuildAll()
        {
            EnsurePackAssets();
            EnsureLayers();
            ConfigureImports();
            LoadArt();
            PhysicsMaterial2D noFriction = MakePhysicsMaterial("MinaNoFriction", 0f);
            PhysicsMaterial2D rough = MakePhysicsMaterial("Rough Material", 0.6f);
            GameObject audioPrefab = MakeAudioManagerPrefab();
            Directory.CreateDirectory(Root + "/Scenes");
            BuildLevelOne(noFriction, rough, audioPrefab);
            BuildPantry(audioPrefab);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(LevelScenePath, true),
                new EditorBuildSettingsScene(PantryScenePath, true)
            };
            PlayerSettings.productName = "The Cursed Kitchen";
            PlayerSettings.companyName = "Group 16";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.runInBackground = true;
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            AssetDatabase.SaveAssets();
            Debug.Log("CURSED_KITCHEN_BUILD_OK: " + LevelScenePath + " and " + PantryScenePath);
        }

        // ------------------------------------------------------------------ project setup
        static void EnsurePackAssets()
        {
            if (File.Exists(Generated + "/Animations/Mina.controller") && File.Exists(Generated + "/Prefabs/Puddle.prefab")) return;
            if (AssetDatabase.IsValidFolder(Generated))
                throw new InvalidOperationException(Generated + " exists but is incomplete. Delete it and build again.");
            MinaLevelOne.Editor.MinaAssetBuilder.SuppressDialogs = true;
            MinaLevelOne.Editor.MinaAssetBuilder.Build(); //the pack's own slicing / clip / controller / prefab tool
            MinaLevelOne.Editor.MinaAssetBuilder.SuppressDialogs = false;
            if (!File.Exists(Generated + "/Animations/Mina.controller")) throw new InvalidOperationException("Mina asset build failed.");
        }

        static void EnsureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            groundLayer = -1;
            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == "Ground") groundLayer = i;
            if (groundLayer < 0)
            {
                foreach (int i in new[] { 3, 6, 7, 8, 9, 10 })
                    if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue)) { groundLayer = i; break; }
                layers.GetArrayElementAtIndex(groundLayer).stringValue = "Ground"; //Lab 2: a Ground layer for solid surfaces
            }

            SerializedProperty sorting = tagManager.FindProperty("m_SortingLayers");
            var existing = new Dictionary<string, long>();
            for (int i = 0; i < sorting.arraySize; i++)
            {
                SerializedProperty e = sorting.GetArrayElementAtIndex(i);
                existing[e.FindPropertyRelative("name").stringValue] = e.FindPropertyRelative("uniqueID").longValue;
            }
            var names = SortingOrder.Concat(existing.Keys.Where(k => !SortingOrder.Contains(k))).ToList();
            sorting.arraySize = names.Count;
            var random = new System.Random(16);
            for (int i = 0; i < names.Count; i++)
            {
                SerializedProperty e = sorting.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("name").stringValue = names[i];
                long id = names[i] == "Default" ? 0 : existing.TryGetValue(names[i], out long found) ? found : random.Next(100000, int.MaxValue);
                e.FindPropertyRelative("uniqueID").longValue = id;
                e.FindPropertyRelative("locked").boolValue = false;
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ConfigureImports()
        {
            foreach (string name in new[] { "Moonberry", "MoonberryGlow" })
            {
                string path = Root + "/Art/" + name + ".png";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.filterMode = name == "Moonberry" ? FilterMode.Point : FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                bool music = path.EndsWith("RestaurantAmbience.wav");
                settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        static void LoadArt()
        {
            manifest = JsonUtility.FromJson<ManifestInfo>(File.ReadAllText(PackRoot + "/ASSET_MANIFEST.json"));
            props = Sheet("Props");
            ui = Sheet("UI");
            mina = Sheet("Mina");
            effects = Sheet("Effects");
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        static Dictionary<string, Sprite> Sheet(string sheet)
        {
            return AssetDatabase.LoadAllAssetsAtPath(PackRoot + "/Art/" + sheet + ".png").OfType<Sprite>().ToDictionary(s => s.name);
        }

        static PhysicsMaterial2D MakePhysicsMaterial(string name, float friction)
        {
            string path = Root + "/Physics/" + name + ".physicsMaterial2D";
            Directory.CreateDirectory(Root + "/Physics");
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (material == null)
            {
                material = new PhysicsMaterial2D(name);
                AssetDatabase.CreateAsset(material, path);
            }
            material.friction = friction;
            material.bounciness = 0f;
            EditorUtility.SetDirty(material);
            return material;
        }

        static AudioClip Clip(string name) { return AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/" + name + ".wav"); }
        static Sprite Art(string name) { return AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/" + name + ".png"); }
        static GameObject PackPrefab(string name) { return AssetDatabase.LoadAssetAtPath<GameObject>(Generated + "/Prefabs/" + name + ".prefab"); }

        static GameObject MakeAudioManagerPrefab()
        {
            Directory.CreateDirectory(Root + "/Prefabs");
            var go = new GameObject("Level1AudioManager");
            var manager = go.AddComponent<Level1AudioManager>();
            manager.musicSource = go.AddComponent<AudioSource>();
            manager.musicSource.playOnAwake = false;
            manager.musicSource.loop = true;
            manager.musicSource.volume = 0.35f;
            manager.sfxSource = go.AddComponent<AudioSource>();
            manager.sfxSource.playOnAwake = false;
            manager.levelMusic = Clip("RestaurantAmbience");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, Root + "/Prefabs/Level1AudioManager.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        // ------------------------------------------------------------------ sprite placement helpers
        /// <summary>Visible (non-transparent) rectangle of a sliced sprite, in its local units, from ASSET_MANIFEST.json.</summary>
        static Rect VisibleLocal(Sprite sprite, string sheet)
        {
            SheetInfo info = sheet == "Props" ? manifest.sheets.Props : sheet == "UI" ? manifest.sheets.UI : sheet == "Mina" ? manifest.sheets.Mina : manifest.sheets.Effects;
            SpriteInfo s = info.sprites.First(x => x.name == sprite.name);
            int[] vb = s.visible_bounds;
            float ppu = sprite.pixelsPerUnit;
            float bx = vb[0], by = info.height - (vb[1] + vb[3]);
            float px = sprite.rect.x + sprite.pivot.x, py = sprite.rect.y + sprite.pivot.y;
            return new Rect((bx - px) / ppu, (by - py) / ppu, vb[2] / ppu, vb[3] / ppu);
        }

        /// <summary>Places a sprite so its visible artwork is 'width' wide (and 'height' tall, or proportional) with its
        /// bottom-centre at (centerX, bottomY). Returns the visible world rectangle through 'world'.</summary>
        static GameObject Place(string name, Sprite sprite, string sheet, float centerX, float bottomY, float width, float height,
                                string sortingLayer, int order, Transform parent, out Rect world)
        {
            Rect local = VisibleLocal(sprite, sheet);
            float sx = width / local.width;
            float sy = height > 0f ? height / local.height : sx;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(sx, sy, 1f);
            go.transform.position = new Vector3(centerX - sx * local.center.x, bottomY - sy * local.yMin, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = order;
            world = new Rect(centerX - width / 2f, bottomY, width, local.height * sy);
            return go;
        }

        /// <summary>Adds a BoxCollider2D covering a world-space rectangle (object must be unrotated).</summary>
        static BoxCollider2D AddBox(GameObject go, Rect world, bool trigger, PhysicsMaterial2D material = null)
        {
            var box = go.AddComponent<BoxCollider2D>();
            Vector3 s = go.transform.lossyScale;
            Vector3 p = go.transform.position;
            box.size = new Vector2(world.width / Mathf.Abs(s.x), world.height / Mathf.Abs(s.y));
            box.offset = new Vector2((world.center.x - p.x) / s.x, (world.center.y - p.y) / s.y);
            box.isTrigger = trigger;
            box.sharedMaterial = material;
            return box;
        }

        static GameObject Zone(string name, Rect world, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(world.center.x, world.center.y, 0f);
            AddBox(go, world, true);
            return go;
        }

        static GameObject Level1Checkpoint(string name, float x, float y, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, 0f);
            var circle = go.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.55f;
            circle.offset = new Vector2(0f, 0.6f);
            go.AddComponent<Level1Checkpoint>();
            return go;
        }

        static GameObject Solid(GameObject go, Rect world, PhysicsMaterial2D material)
        {
            go.layer = groundLayer;
            AddBox(go, world, false, material);
            return go;
        }

        /// <summary>A floating stone ledge (pack StoneStep, proportional) whose top surface is at 'top'.</summary>
        static Rect Ledge(string name, float centerX, float top, float width, Transform parent, PhysicsMaterial2D material)
        {
            Sprite sprite = props["StoneStep"];
            Rect local = VisibleLocal(sprite, "Props");
            float height = width * local.height / local.width;
            GameObject go = Place(name, sprite, "Props", centerX, top - height, width, -1f, "Platforms", 2, parent, out Rect world);
            Solid(go, world, material);
            return world;
        }

        /// <summary>Scales and positions a pack Puddle instance so its visible art covers 'width' on a surface.</summary>
        static void PuddleVisual(GameObject puddle, float centerX, float surfaceY, float width)
        {
            Rect local = VisibleLocal(effects["Puddle_00"], "Effects");
            float scale = (width + 0.2f) / local.width;
            puddle.transform.localScale = Vector3.one * scale;
            puddle.transform.position = new Vector3(centerX - scale * local.center.x, surfaceY - 0.08f - scale * local.yMin, 0f);
            puddle.GetComponent<SpriteRenderer>().sortingLayerName = "Hazards";
        }

        static void AddPuddleGlow(Transform parent, float centerX, float surfaceY, float width)
        {
            var glow = new GameObject("Puddle Glow");
            glow.transform.SetParent(parent, false);
            var renderer = glow.AddComponent<SpriteRenderer>();
            renderer.sprite = Art("MoonberryGlow");
            renderer.color = new Color(0.8f, 0.3f, 1f, 0.7f);
            renderer.sortingLayerName = "Hazards";
            renderer.sortingOrder = -1;
            Vector3 parentScale = parent.lossyScale;
            glow.transform.localScale = new Vector3((width + 1.2f) / 1.28f / parentScale.x, 1.3f / 1.28f / parentScale.y, 1f);
            glow.transform.position = new Vector3(centerX, surfaceY + 0.15f, 0f);
            var pulse = glow.AddComponent<Bobbing>();
            pulse.amplitude = 0f;
            pulse.pulse = 0.05f;
            pulse.speed = 3f;
            pulse.glow = renderer;
            pulse.glowMinAlpha = 0.35f;
            pulse.glowMaxAlpha = 0.8f;
        }

        /// <summary>An always-active cursed puddle from xMin to xMax: one trigger + SpillHazard, pack Puddle art tiled across it.</summary>
        static GameObject CursedPuddle(string name, float xMin, float xMax, float surfaceY, Transform parent)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3((xMin + xMax) / 2f, surfaceY, 0f);
            AddBox(root, new Rect(xMin, surfaceY, xMax - xMin, 0.32f), true);
            root.AddComponent<SpillHazard>();
            int segments = Mathf.Max(1, Mathf.CeilToInt((xMax - xMin) / 1.8f));
            float segmentWidth = (xMax - xMin) / segments;
            for (int i = 0; i < segments; i++)
            {
                var segment = (GameObject)PrefabUtility.InstantiatePrefab(PackPrefab("Puddle"));
                segment.name = "Puddle art " + (i + 1);
                segment.transform.SetParent(root.transform, true);
                PuddleVisual(segment, xMin + segmentWidth * (i + 0.5f), surfaceY, segmentWidth);
                segment.GetComponent<SpriteRenderer>().sortingOrder = i;
            }
            AddPuddleGlow(root.transform, (xMin + xMax) / 2f, surfaceY, xMax - xMin);
            return root;
        }

        // ------------------------------------------------------------------ Level One
        static void BuildLevelOne(PhysicsMaterial2D noFriction, PhysicsMaterial2D rough, GameObject audioPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Rect r;

            // Camera (Lab 2: orthographic, z = -10; Lab 4: CameraFollow)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.03f, 0.12f);
            camGo.transform.position = new Vector3(-7f, -0.75f, -10f);
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<CameraFollow>();

            // Environment ------------------------------------------------------------
            Transform env = new GameObject("Environment").transform;
            var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PackRoot + "/Art/Background.png");
            var bg = new GameObject("Background");
            bg.transform.SetParent(env);
            var bgRenderer = bg.AddComponent<SpriteRenderer>();
            bgRenderer.sprite = bgSprite;
            bgRenderer.sortingLayerName = "Background";
            float bgScale = 30f / bgSprite.bounds.size.x;
            bg.transform.localScale = new Vector3(bgScale, bgScale, 1f);
            bg.transform.position = new Vector3(0f, -0.5f, 0f);
            // The restaurant continues to the right: a mirrored copy of the pack background joins seamlessly at x = 15.
            var bgFar = new GameObject("Background (far side, mirrored)");
            bgFar.transform.SetParent(env);
            var bgFarRenderer = bgFar.AddComponent<SpriteRenderer>();
            bgFarRenderer.sprite = bgSprite;
            bgFarRenderer.flipX = true;
            bgFarRenderer.sortingLayerName = "Background";
            bgFar.transform.localScale = new Vector3(bgScale, bgScale, 1f);
            bgFar.transform.position = new Vector3(LevelRight - 15f, -0.5f, 0f);

            Transform floorTiles = new GameObject("Floor Tiles").transform;
            floorTiles.SetParent(env);
            int tileCount = Mathf.CeilToInt((LevelRight - LevelLeft) / 2.95f); //last tile reaches past the right wall
            for (int i = 0; i < tileCount; i++)
            {
                string piece = i == 0 ? "FloorLeft" : i == tileCount - 1 ? "FloorRight" : "FloorMiddle";
                Place(piece + " " + i, props[piece], "Props", LevelLeft + 1.4f + i * 2.95f, FloorTop - 1.41f, 3.05f, 1.41f, "Platforms", i % 2, floorTiles, out r);
            }
            var floor = new GameObject("Floor (collider)");
            floor.transform.SetParent(env);
            Solid(floor, new Rect(LevelLeft - 0.5f, FloorTop - 2f, LevelRight - LevelLeft + 1f, 2f), rough);

            var leftWall = new GameObject("Left Wall");
            leftWall.transform.SetParent(env);
            AddBox(leftWall, new Rect(LevelLeft - 0.5f, -6f, 0.5f, 16f), false, noFriction);
            var rightWall = new GameObject("Right Wall");
            rightWall.transform.SetParent(env);
            AddBox(rightWall, new Rect(LevelRight, -6f, 0.5f, 16f), false, noFriction);
            var fall = Zone("Fall Respawn Zone", new Rect(LevelLeft - 5f, -11f, LevelRight - LevelLeft + 10f, 2f), env);
            fall.AddComponent<FallRespawnZone>();

            // Platforms: chair and tables laid out like level-one-game-view.png (Lab 1 sorting: Platforms layer)
            Transform platforms = new GameObject("Platforms").transform;
            Place("Entrance Door", props["DoorOpen"], "Props", -13.7f, FloorTop, 2.5f, -1f, "Props", -5, env, out r);
            GameObject chair = Place("Chair", props["Chair"], "Props", -9.3f, FloorTop, 1.0f, -1f, "Platforms", 0, platforms, out r);
            Solid(chair, new Rect(r.x + 0.05f, FloorTop, r.width - 0.1f, 0.74f), rough); //seat height step
            GameObject table1 = Place("Table 1 (low)", props["TableLow"], "Props", -6.6f, FloorTop, 3.4f, 1.55f, "Platforms", 0, platforms, out r);
            Solid(table1, r, rough);
            float table1Top = r.yMax;
            // Section 2: stone wall ledges. A tall table, two ledges above the floor, then a low counter.
            // (Jump: 13.5 up at gravity 3 = ~3.1 high, ~3.7 across walking; every gap below is 1.0-1.6 wide.)
            GameObject ledgeTable = Place("Table B (tall, under the ledges)", props["TableTall"], "Props", -1.4f, FloorTop, 3.6f, 2.5f, "Platforms", 0, platforms, out Rect tb);
            Solid(ledgeTable, tb, rough);
            Rect ledge1 = Ledge("Stone Ledge 1", tb.xMax + 2.0f, -0.5f, 1.8f, platforms, rough);
            Rect ledge2 = Ledge("Stone Ledge 2", ledge1.xMax + 2.3f, -0.5f, 1.8f, platforms, rough);
            GameObject counter = Place("Counter (low)", props["TableLow"], "Props", ledge2.xMax + 3.1f, FloorTop, 3.4f, 1.55f, "Platforms", 1, platforms, out Rect tc);
            Solid(counter, tc, rough);

            // Section 3 (GDD core beat): tall table with the crate, the spill table, the Moonberry table.
            GameObject table2 = Place("Table 2 (tall, crate)", props["TableTall"], "Props", tc.xMax + 2.9f, FloorTop, 3.6f, 2.5f, "Platforms", 0, platforms, out Rect t2);
            Solid(table2, t2, rough);
            GameObject table3 = Place("Table 3 (spill)", props["TableLow"], "Props", t2.xMax + 2.75f, FloorTop, 5.1f, 1.55f, "Platforms", 1, platforms, out Rect t3); //safe strips either side of the spill
            Solid(table3, t3, rough);
            GameObject table4 = Place("Table 4 (Moonberry)", props["TableCloth"], "Props", t3.xMax + 2.8f, FloorTop, 3.6f, 1.9f, "Platforms", 0, platforms, out Rect t4);
            Solid(table4, t4, rough);

            // Section 4: the curse spreads towards the pantry. A floor puddle, a low table, then a puddle too wide to
            // jump from the floor (walking) with a stone ledge above it, and the pantry door.
            GameObject curseTable = Place("Table D (low)", props["TableLow"], "Props", t4.xMax + 7.9f, FloorTop, 3.4f, 1.55f, "Platforms", 0, platforms, out Rect td);
            Solid(curseTable, td, rough);
            Rect ledge3 = Ledge("Stone Ledge 3 (over the long spill)", td.xMax + 2.7f, -1.6f, 1.8f, platforms, rough);

            Transform decor = new GameObject("Decor").transform;
            Place("Cooking Pot", props["CookingPot"], "Props", -7.4f, table1Top - 0.04f, 0.8f, -1f, "Props", 5, decor, out r);
            Place("Candles (ledge table)", props["Candles"], "Props", tb.x + 0.7f, tb.yMax - 0.04f, 0.62f, -1f, "Props", 5, decor, out r);
            Place("Cooking Pot (counter)", props["CookingPot"], "Props", tc.xMax - 0.7f, tc.yMax - 0.04f, 0.8f, -1f, "Props", 5, decor, out r);
            Place("Candles", props["Candles"], "Props", t2.x + 0.6f, t2.yMax - 0.04f, 0.62f, -1f, "Props", 5, decor, out r);
            Place("Plates And Jar", props["PlatesAndJar"], "Props", t4.x + 3.05f, t4.yMax - 0.04f, 0.9f, -1f, "Props", 5, decor, out r);
            Place("Plates And Jar (far table)", props["PlatesAndJar"], "Props", td.x + 0.8f, td.yMax - 0.04f, 0.9f, -1f, "Props", 5, decor, out r);

            // Checkpoints (Lab 5) ---------------------------------------------------------
            Transform checkpoints = new GameObject("Checkpoints").transform;
            GameObject cpStart = Level1Checkpoint("CP_Start", -11.2f, FloorTop + 0.02f, checkpoints);
            Level1Checkpoint("CP_Ledges (tall table)", tb.x + 0.8f, tb.yMax + 0.02f, checkpoints);
            Level1Checkpoint("CP_Counter", tc.x + 0.7f, tc.yMax + 0.02f, checkpoints);
            GameObject cpTable2 = Level1Checkpoint("CP_Table2 (behind spill)", t2.x + 0.8f, t2.yMax + 0.02f, checkpoints);
            Level1Checkpoint("CP_Table4 (Moonberry table)", t4.x + 1.0f, t4.yMax + 0.02f, checkpoints);
            Level1Checkpoint("CP_CurseTable (before the long spill)", td.x + 0.6f, td.yMax + 0.02f, checkpoints);

            // Mina (Lab 2 player setup, Lab 3 animator) -------------------------------------
            var player = new GameObject("Mina");
            player.tag = "Player";
            player.transform.position = new Vector3(-13.4f, FloorTop + 0.01f, 0f);
            player.transform.localScale = Vector3.one * MinaScale;
            var minaRenderer = player.AddComponent<SpriteRenderer>();
            minaRenderer.sprite = mina["Mina_Idle_00"];
            minaRenderer.sortingLayerName = "Player";
            var animator = player.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Generated + "/Animations/Mina.controller");
            var body = player.AddComponent<Rigidbody2D>();
            body.gravityScale = 3f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.sharedMaterial = noFriction;
            var minaBox = player.AddComponent<BoxCollider2D>();
            minaBox.size = new Vector2(0.5f, 1.55f) / MinaScale;
            minaBox.offset = new Vector2(0f, 0.775f / MinaScale);
            minaBox.sharedMaterial = noFriction;
            var groundCheck = new GameObject("groundCheck");
            groundCheck.transform.SetParent(player.transform, false);
            groundCheck.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            var controller = player.AddComponent<Level1PlayerController>();
            controller.groundCheck = groundCheck.transform;
            controller.whatIsGround = 1 << groundLayer;
            controller.footstepSound = Clip("Footstep");
            controller.jumpSound = Clip("Jump");
            controller.landSound = Clip("Land");
            var stats = player.AddComponent<Level1PlayerStats>();

            // Crate, spill and puddle --------------------------------------------------------
            Transform hazards = new GameObject("Crate And Spill").transform;
            GameObject crateGo = Place("Crate", props["CrateClosed"], "Props", t2.xMax - 0.55f, t2.yMax, 0.95f, -1f, "Props", 10, hazards, out Rect crateRect);
            BoxCollider2D crateSolid = AddBox(crateGo, crateRect, false, noFriction);
            AddBox(crateGo, new Rect(crateRect.x - 0.08f, crateRect.y, crateRect.width + 0.16f, 3.6f), true); //bump column: brushing past also tips it
            var crate = crateGo.AddComponent<CrateSpill>();
            crate.closedSprite = props["CrateClosed"];
            crate.tippedSprite = props["CrateTipped"];
            crate.solidCollider = crateSolid;
            crate.spillSound = Clip("Spill");
            crate.safeCheckpoint = cpTable2;

            var spill = (GameObject)PrefabUtility.InstantiatePrefab(PackPrefab("Spill"));
            spill.name = "Spill (effect)";
            spill.transform.SetParent(hazards);
            spill.transform.localScale = Vector3.one * 0.9f;
            spill.transform.position = new Vector3(crateRect.xMax + 1.05f, t3.yMax + 1.05f, 0f);
            spill.GetComponent<SpriteRenderer>().sortingLayerName = "Effects";

            // Puddle 2.0..3.6: stepping (or running) off table 2 lands on the left strip (~1.0-1.7), a walking jump
            // from table 2's edge or from the left strip clears it, and the right strip (3.6..5.1) is a safe landing.
            float puddleWidth = 1.6f, puddleCenter = t3.x + 2.8f;
            var puddle = (GameObject)PrefabUtility.InstantiatePrefab(PackPrefab("Puddle"));
            puddle.name = "Puddle (purple spell)";
            puddle.transform.SetParent(hazards);
            PuddleVisual(puddle, puddleCenter, t3.yMax, puddleWidth);
            AddBox(puddle, new Rect(puddleCenter - puddleWidth / 2f, t3.yMax, puddleWidth, 0.32f), true);
            puddle.AddComponent<SpillHazard>();
            AddPuddleGlow(puddle.transform, puddleCenter, t3.yMax, puddleWidth);
            crate.spillEffect = spill;
            crate.puddle = puddle;
            spill.SetActive(false);
            puddle.SetActive(false);

            // Section 4 hazards: puddles the curse left near the pantry (same SpillHazard: half a heart per distinct touch).
            // Floor puddle: stepping or running off table 4 lands before it (~1.5-2.4 out); a walking jump clears it.
            Transform curse = new GameObject("Curse Puddles (near the pantry)").transform;
            CursedPuddle("Cursed Puddle 1 (floor)", t4.xMax + 3.1f, t4.xMax + 4.7f, FloorTop, curse);
            // Long puddle (5 wide): too wide for a walking jump from the floor; jump from table D to the stone ledge, then
            // jump down past it (a running jump from the floor also clears it).
            CursedPuddle("Cursed Puddle 2 (long, under the ledge)", td.xMax + 0.2f, td.xMax + 5.2f, FloorTop, curse);

            // Moonberry (glowing ingredient on the table beyond the spill) -----------------------
            var berry = new GameObject("Moonberry");
            berry.transform.position = new Vector3(t4.x + 2.15f, t4.yMax + 0.62f, 0f);
            berry.transform.localScale = Vector3.one * 0.6f;
            var berryRenderer = berry.AddComponent<SpriteRenderer>();
            berryRenderer.sprite = Art("Moonberry");
            berryRenderer.sortingLayerName = "Props";
            berryRenderer.sortingOrder = 20;
            var berryCollider = berry.AddComponent<CircleCollider2D>();
            berryCollider.isTrigger = true;
            berryCollider.radius = 0.75f;
            var berryGlow = new GameObject("Moonberry Glow");
            berryGlow.transform.SetParent(berry.transform, false);
            berryGlow.transform.localScale = Vector3.one * 1.9f;
            var berryGlowRenderer = berryGlow.AddComponent<SpriteRenderer>();
            berryGlowRenderer.sprite = Art("MoonberryGlow");
            berryGlowRenderer.color = new Color(0.75f, 0.65f, 1f, 0.8f);
            berryGlowRenderer.sortingLayerName = "Props";
            berryGlowRenderer.sortingOrder = 19;
            var berryBob = berry.AddComponent<Bobbing>();
            berryBob.amplitude = 0.08f;
            berryBob.pulse = 0.04f;
            berryBob.glow = berryGlowRenderer;
            var pickup = berry.AddComponent<MoonberryPickup>();
            pickup.pickupSound = Clip("Pickup");
            var sparkle = PackPrefab("CollectSparkle");
            pickup.collectEffect = MakeEffectVariant(sparkle, "CollectSparkleOneShot", 0.6f, "Effects", 0.75f);

            // Pantry door (exit) ------------------------------------------------------------------
            GameObject doorGo = Place("Pantry Door", props["DoorClosed"], "Props", LevelRight - 1.6f, FloorTop, 2.8f, -1f, "Props", -2, env, out Rect doorRect);
            var door = doorGo.AddComponent<ExitDoor>();
            door.doorRenderer = doorGo.GetComponent<SpriteRenderer>();
            door.lockedSprite = props["DoorClosed"];
            door.openSprite = props["DoorOpen"];
            door.lockedSound = Clip("DoorLocked");
            door.doorOpenSound = Clip("DoorCreak");
            AddBox(doorGo, new Rect(doorRect.center.x - 1.0f, FloorTop, 2.0f, 2.4f), true); //interaction threshold
            var threshold = new GameObject("Threshold");
            threshold.transform.SetParent(doorGo.transform, true);
            threshold.transform.position = new Vector3(doorRect.center.x, FloorTop, 0f);
            door.threshold = threshold.transform;
            GameObject arrow = Place("Exit Arrow", ui["ExitArrow"], "UI", doorRect.center.x, doorRect.yMax + 0.15f, 0.55f, -1f, "Effects", 0, null, out r);
            arrow.transform.rotation = Quaternion.Euler(0f, 0f, -90f); //point down at the open door
            var arrowParent = new GameObject("Exit Cue");
            arrowParent.transform.position = arrow.transform.position;
            arrow.transform.SetParent(arrowParent.transform, true);
            arrowParent.transform.SetParent(doorGo.transform, true);
            var arrowBob = arrowParent.AddComponent<Bobbing>();
            arrowBob.amplitude = 0.15f;
            arrowBob.pulse = 0f;
            arrowBob.speed = 4f;
            door.exitArrow = arrowParent;
            arrowParent.SetActive(false);
            pickup.exitDoor = door;

            // Tutorial prompts ------------------------------------------------------------------
            Transform prompts = new GameObject("Prompt Zones").transform;
            Prompt("Prompt: jump", new Rect(-10.6f, FloorTop, 1.4f, 2f), "SPACE  Jump — hop onto the chair, then from table to table", prompts);
            Prompt("Prompt: run", new Rect(-7.8f, table1Top, 2.2f, 2f), "Hold SHIFT to run     S / ↓  Duck", prompts);
            Prompt("Prompt: ledges", new Rect(tb.x + 0.2f, tb.yMax, 0.8f, 2.2f), "Jump across the stone ledges — or drop down and climb the counter", prompts);
            Prompt("Prompt: crate", new Rect(t2.x + 0.1f, t2.yMax, 1.0f, 2.2f), "Something is rattling inside that crate...", prompts);
            Prompt("Prompt: moonberry", new Rect(t4.x + 0.2f, t4.yMax, 0.6f, 2.2f), "A glowing Moonberry! Collect it by touching it.", prompts);
            Prompt("Prompt: curse", new Rect(t4.xMax + 0.3f, FloorTop, 1.0f, 2.2f), "The curse is spreading — jump over the purple puddles!", prompts);
            Prompt("Prompt: long spill", new Rect(td.x + 0.3f, td.yMax, 0.8f, 2.2f), "Too wide to jump from the floor — use the stone ledge (or take a running jump)", prompts);

            // Opening shadow (pack ShadowVanish effect) -------------------------------------------
            var shadow = (GameObject)PrefabUtility.InstantiatePrefab(PackPrefab("ShadowVanish"));
            shadow.name = "Shadow (ShadowVanish)";
            shadow.transform.localScale = Vector3.one * MinaScale;
            Rect shadowLocal = VisibleLocal(effects["ShadowVanish_00"], "Effects");
            shadow.GetComponent<SpriteRenderer>().sortingLayerName = "Props";
            shadow.GetComponent<SpriteRenderer>().sortingOrder = 30;
            shadow.SetActive(false);

            // Managers and HUD ----------------------------------------------------------------------
            var levelManagerGo = new GameObject("Level Manager");
            var levelManager = levelManagerGo.AddComponent<Level1LevelManager>();
            var introGo = new GameObject("Opening Sequence");
            var intro = introGo.AddComponent<IntroCutscene>();
            PrefabUtility.InstantiatePrefab(audioPrefab);
            HUDController hud = BuildHud(out Level1NavigationController nav);
            nav.buttonSound = Clip("Button");
            MakeEventSystem();

            // Inspector wiring ----------------------------------------------------------------------
            follow.Target = player.transform;
            follow.levelBounds = new[] { bgRenderer, bgFarRenderer };
            follow.minY = -0.75f;
            follow.maxY = -0.75f;
            follow.lookAhead = 2.2f;
            stats.hud = hud;
            stats.levelManager = levelManager;
            levelManager.player = controller;
            levelManager.playerStats = stats;
            levelManager.hud = hud;
            levelManager.startCheckpoint = cpStart;
            levelManager.CurrentCheckpoint = cpStart;
            levelManager.hurtSound = Clip("Hurt");
            levelManager.lifeLostSound = Clip("LifeLost");
            levelManager.successSound = Clip("Success");
            crate.player = controller;
            crate.hud = hud;
            crate.levelManager = levelManager;
            pickup.hud = hud;
            door.player = controller;
            door.hud = hud;
            door.levelManager = levelManager;
            intro.player = controller;
            intro.hud = hud;
            intro.cameraFollow = follow;
            intro.shadow = shadow;
            intro.shadowSound = Clip("ShadowWhoosh");
            intro.walkToX = -11.2f;
            intro.shadowOffsetX = -1.9f;
            intro.shadowYOffset = -MinaScale * shadowLocal.yMin;

            EditorSceneManager.SaveScene(scene, LevelScenePath);
        }

        static void Prompt(string name, Rect world, string message, Transform parent)
        {
            var zone = Zone(name, world, parent);
            var prompt = zone.AddComponent<PromptZone>();
            prompt.message = message;
            prompt.displayTime = 4f;
        }

        /// <summary>Copy of a pack effect prefab that removes itself after playing (pack prefabs stay untouched).</summary>
        static GameObject MakeEffectVariant(GameObject source, string name, float lifetime, string sortingLayer, float scale)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            instance.name = name;
            instance.transform.localScale = Vector3.one * scale;
            instance.GetComponent<SpriteRenderer>().sortingLayerName = sortingLayer;
            instance.AddComponent<OneShotEffect>().lifetime = lifetime;
            GameObject variant = PrefabUtility.SaveAsPrefabAsset(instance, Root + "/Prefabs/" + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(instance);
            return variant;
        }

        static void MakeEventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // ------------------------------------------------------------------ HUD (Lab 8)
        static RectTransform UIObject(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        static RectTransform Stretch(string name, Transform parent)
        {
            RectTransform rt = UIObject(name, parent, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static Image Img(RectTransform rt, Sprite sprite, Color color, bool raycast = false)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = sprite != null;
            image.raycastTarget = raycast;
            return image;
        }

        static Text Txt(RectTransform rt, string text, int size, Color color, TextAnchor alignment, bool bold = false, bool shadow = true)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = alignment;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (shadow)
            {
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.85f);
                s.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        static GameObject Panel(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color color, Color outline)
        {
            RectTransform rt = UIObject(name, parent, anchor, pivot, position, size);
            Img(rt, null, color);
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = outline;
            o.effectDistance = new Vector2(3f, -3f);
            return rt.gameObject;
        }

        static Button MakeButton(string name, Transform parent, Vector2 position, string label)
        {
            RectTransform rt = UIObject(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(380f, 140f));
            Image image = Img(rt, ui["LivesPanel"], Color.white, true);
            image.preserveAspect = false;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.92f, 0.7f);
            colors.pressedColor = new Color(0.8f, 0.7f, 0.5f);
            button.colors = colors;
            Txt(UIObject("Label", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(300f, 70f)),
                label, 38, new Color(0.3f, 0.1f, 0.16f), TextAnchor.MiddleCenter, true, false);
            return button;
        }

        static Canvas MakeCanvas(string name)
        {
            var go = new GameObject(name);
            go.layer = 5;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        static readonly Color Cream = new Color(1f, 0.95f, 0.84f);
        static readonly Color Gold = new Color(0.98f, 0.78f, 0.35f);

        static HUDController BuildHud(out Level1NavigationController nav)
        {
            Canvas canvas = MakeCanvas("HUD Canvas");
            Transform c = canvas.transform;
            var hud = canvas.gameObject.AddComponent<HUDController>();
            nav = canvas.gameObject.AddComponent<Level1NavigationController>();
            Vector2 tl = new Vector2(0f, 1f), tr = new Vector2(1f, 1f), center = new Vector2(0.5f, 0.5f);

            // top-left: portrait, lives panel, three hearts
            Img(UIObject("Mina Portrait", c, tl, tl, new Vector2(20f, -14f), new Vector2(150f, 172f)), ui["MinaPortrait"], Color.white);
            RectTransform livesPanel = UIObject("Lives Panel", c, tl, tl, new Vector2(176f, -22f), new Vector2(250f, 109f));
            Img(livesPanel, ui["LivesPanel"], Color.white);
            hud.livesText = Txt(UIObject("Lives Text", livesPanel, center, center, new Vector2(0f, -2f), new Vector2(220f, 60f)),
                                "LIVES: 3", 36, new Color(0.3f, 0.1f, 0.16f), TextAnchor.MiddleCenter, true, false);
            // each heart = the empty heart frame + the full heart drawn on top as a left-to-right Filled image,
            // so fillAmount 1 / 0.5 / 0 shows a full, half or empty heart (damage is half a heart per hit)
            hud.hearts = new Image[3];
            hud.heartFills = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform heart = UIObject("Heart " + (i + 1), c, tl, center, new Vector2(222f + i * 78f, -170f), new Vector2(70f, 62f));
                hud.hearts[i] = Img(heart, ui["HeartEmpty"], Color.white);
                Image fill = Img(Stretch("Fill", heart), ui["HeartFull"], Color.white);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
                fill.fillAmount = 1f;
                hud.heartFills[i] = fill;
            }
            hud.heartFull = ui["HeartFull"];
            hud.heartEmpty = ui["HeartEmpty"];

            // top-right: 5 ingredient slots, 1 tool slot, 1 finished-dish slot, exit status
            const float slot = 92f, top = -18f;
            float dishX = -22f, toolX = dishX - slot - 12f, ingredientRight = toolX - slot - 30f;
            Slot("Dish Slot", c, dishX, top, slot, new Color(1f, 0.85f, 0.6f));
            Slot("Tool Slot", c, toolX, top, slot, new Color(0.75f, 0.85f, 1f));
            hud.ingredientIcons = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                float x = ingredientRight - (4 - i) * (slot + 10f);
                RectTransform frame = Slot("Ingredient Slot " + (i + 1), c, x, top, slot, Color.white);
                hud.ingredientIcons[i] = Img(UIObject("Icon", frame, center, center, Vector2.zero, new Vector2(slot - 34f, slot - 34f)), Art("Moonberry"), Color.white);
            }
            float groupLeft = ingredientRight - 4 * (slot + 10f) - slot;
            hud.ingredientCountText = Txt(UIObject("Ingredients Label", c, tr, new Vector2(0.5f, 1f), new Vector2((groupLeft + ingredientRight) / 2f, top - slot - 4f), new Vector2(520f, 34f)),
                                          "INGREDIENTS  0/1", 24, Cream, TextAnchor.MiddleCenter, true);
            Txt(UIObject("Tool Label", c, tr, new Vector2(0.5f, 1f), new Vector2(toolX - slot / 2f, top - slot - 4f), new Vector2(120f, 34f)), "TOOL", 22, Cream, TextAnchor.MiddleCenter, true);
            Txt(UIObject("Dish Label", c, tr, new Vector2(0.5f, 1f), new Vector2(dishX - slot / 2f, top - slot - 4f), new Vector2(120f, 34f)), "DISH", 22, Cream, TextAnchor.MiddleCenter, true);
            hud.exitStatusIcon = Img(UIObject("Exit Status", c, tr, new Vector2(0.5f, 0.5f), new Vector2(groupLeft - 46f, top - 40f), new Vector2(58f, 66f)), ui["Lock"], Color.white);
            Txt(UIObject("Exit Label", c, tr, new Vector2(0.5f, 1f), new Vector2(groupLeft - 46f, top - slot - 4f), new Vector2(90f, 34f)), "EXIT", 22, Cream, TextAnchor.MiddleCenter, true);
            hud.moonberrySprite = Art("Moonberry");
            hud.lockSprite = ui["Lock"];
            hud.exitArrowSprite = ui["ExitArrow"];

            // dialogue (top-centre, below the HUD rows), objective (just under the dialogue: above every platform top, so
            // floor puddles and landing spots stay visible), prompt (bottom-left, below the floor surface)
            GameObject dialogue = Panel("Dialogue Panel", c, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -205f), new Vector2(1040f, 118f),
                                        new Color(0.09f, 0.04f, 0.13f, 0.9f), Gold);
            hud.dialoguePanel = dialogue;
            hud.dialogueSpeaker = Txt(UIObject("Speaker", dialogue.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -8f), new Vector2(300f, 30f)),
                                      "MINA", 22, Gold, TextAnchor.UpperLeft, true);
            hud.dialogueText = Txt(UIObject("Line", dialogue.transform, center, center, new Vector2(0f, -10f), new Vector2(980f, 70f)),
                                   "", 34, Cream, TextAnchor.MiddleCenter);
            GameObject objective = Panel("Objective Panel", c, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -336f), new Vector2(940f, 60f),
                                         new Color(0.26f, 0.08f, 0.36f, 0.92f), Gold);
            hud.objectivePanel = objective;
            hud.objectiveText = Txt(UIObject("Objective Text", objective.transform, center, center, Vector2.zero, new Vector2(920f, 56f)),
                                    "", 30, Gold, TextAnchor.MiddleCenter, true);
            GameObject prompt = Panel("Prompt Panel", c, Vector2.zero, Vector2.zero, new Vector2(22f, 22f), new Vector2(1180f, 64f),
                                      new Color(0.05f, 0.02f, 0.09f, 0.88f), new Color(0.75f, 0.55f, 1f));
            hud.promptPanel = prompt;
            hud.promptText = Txt(UIObject("Prompt Text", prompt.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(1140f, 60f)),
                                 "", 29, Color.white, TextAnchor.MiddleLeft, true);

            // level complete
            RectTransform complete = Stretch("Level Complete Panel", c);
            Img(complete, null, new Color(0.05f, 0.02f, 0.08f, 0.55f));
            Txt(UIObject("Title", complete, center, center, new Vector2(0f, 170f), new Vector2(1400f, 120f)), "LEVEL 1 COMPLETE", 96, Gold, TextAnchor.MiddleCenter, true);
            Img(UIObject("Moonberry", complete, center, center, new Vector2(0f, 30f), new Vector2(150f, 150f)), Art("Moonberry"), Color.white);
            hud.levelCompleteText = Txt(UIObject("Text", complete, center, center, new Vector2(0f, -120f), new Vector2(1300f, 120f)), "", 38, Cream, TextAnchor.MiddleCenter);
            hud.levelCompletePanel = complete.gameObject;

            // game over (Lab 8 buttons wired to Level1NavigationController through On Click ())
            RectTransform over = Stretch("Game Over Panel", c);
            Img(over, null, new Color(0f, 0f, 0f, 0.78f), true);
            Txt(UIObject("Title", over, center, center, new Vector2(0f, 200f), new Vector2(1400f, 140f)), "GAME OVER", 120, new Color(0.95f, 0.3f, 0.35f), TextAnchor.MiddleCenter, true);
            Txt(UIObject("Text", over, center, center, new Vector2(0f, 70f), new Vector2(1300f, 100f)),
                "Mina ran out of lives... the curse grows stronger.\nPress Restart (or R) to try Level 1 again.", 34, Cream, TextAnchor.MiddleCenter);
            Button restart = MakeButton("RestartButton", over, new Vector2(0f, -110f), "RESTART");
            UnityEventTools.AddPersistentListener(restart.onClick, nav.onClickRestart);
            Button quit = MakeButton("QuitButton", over, new Vector2(0f, -270f), "QUIT");
            UnityEventTools.AddPersistentListener(quit.onClick, nav.onClickQuit);
            hud.gameOverPanel = over.gameObject;
            nav.gameOverPanel = over.gameObject;

            RectTransform fade = Stretch("Fade", c);
            hud.fadeImage = Img(fade, null, Color.black);
            return hud;
        }

        static RectTransform Slot(string name, Transform parent, float rightX, float top, float size, Color tint)
        {
            RectTransform frame = UIObject(name, parent, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(rightX, top), new Vector2(size, size));
            Img(frame, ui["IngredientEmpty"], tint);
            return frame;
        }

        // ------------------------------------------------------------------ Level 2 hand-off
        static void BuildPantry(GameObject audioPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.03f, 0.08f);
            camGo.transform.position = new Vector3(0f, -0.75f, -10f);
            camGo.AddComponent<AudioListener>();

            Rect r;
            Transform env = new GameObject("Environment").transform;
            var bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PackRoot + "/Art/Background.png");
            var bg = new GameObject("Background (dimmed)");
            bg.transform.SetParent(env);
            var bgRenderer = bg.AddComponent<SpriteRenderer>();
            bgRenderer.sprite = bgSprite;
            bgRenderer.color = new Color(0.55f, 0.5f, 0.65f);
            bgRenderer.sortingLayerName = "Background";
            float s = 30f / bgSprite.bounds.size.x;
            bg.transform.localScale = new Vector3(s, s, 1f);
            bg.transform.position = new Vector3(6f, -0.5f, 0f);
            for (int i = 0; i < 6; i++)
                Place("Floor " + i, props["FloorMiddle"], "Props", -7.4f + i * 2.95f, FloorTop - 1.41f, 3.05f, 1.41f, "Platforms", i % 2, env, out r);
            Place("Pantry Door (arrived through)", props["DoorOpen"], "Props", -6.4f, FloorTop, 2.6f, -1f, "Props", -2, env, out r);

            var minaGo = new GameObject("Mina");
            minaGo.transform.position = new Vector3(-4.3f, FloorTop + 0.01f, 0f);
            minaGo.transform.localScale = Vector3.one * MinaScale;
            var sr = minaGo.AddComponent<SpriteRenderer>();
            sr.sprite = mina["Mina_Idle_00"];
            sr.sortingLayerName = "Player";
            minaGo.AddComponent<Animator>().runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Generated + "/Animations/Mina.controller");

            PrefabUtility.InstantiatePrefab(audioPrefab);
            Canvas canvas = MakeCanvas("Pantry Canvas");
            Transform c = canvas.transform;
            Vector2 center = new Vector2(0.5f, 0.5f);
            var nav = canvas.gameObject.AddComponent<Level1NavigationController>();
            nav.buttonSound = Clip("Button");
            var arrival = canvas.gameObject.AddComponent<PantryArrival>();

            GameObject card = Panel("Arrival Card", c, center, center, new Vector2(140f, 60f), new Vector2(1120f, 640f), new Color(0.08f, 0.03f, 0.12f, 0.88f), Gold);
            Transform k = card.transform;
            Txt(UIObject("Title", k, center, center, new Vector2(0f, 250f), new Vector2(1080f, 100f)), "LEVEL 2 — THE PANTRY", 72, Gold, TextAnchor.MiddleCenter, true);
            arrival.statusText = Txt(UIObject("Status", k, center, center, new Vector2(0f, 135f), new Vector2(1040f, 110f)), "", 34, Cream, TextAnchor.MiddleCenter);
            RectTransform slotFrame = UIObject("Moonberry Slot", k, center, center, new Vector2(0f, 0f), new Vector2(130f, 130f));
            Img(slotFrame, ui["IngredientEmpty"], Color.white);
            arrival.moonberryIcon = Img(UIObject("Icon", slotFrame, center, center, Vector2.zero, new Vector2(84f, 84f)), Art("Moonberry"), Color.white);
            arrival.ingredientCountText = Txt(UIObject("Count", k, center, center, new Vector2(0f, -88f), new Vector2(600f, 40f)), "", 28, Cream, TextAnchor.MiddleCenter, true);
            Txt(UIObject("Note", k, center, center, new Vector2(0f, -140f), new Vector2(1040f, 40f)),
                "Hand-off scene: the full pantry level (honey, ghost, enchanted sugar) is built separately.", 22, new Color(0.8f, 0.75f, 0.9f), TextAnchor.MiddleCenter);
            Button replay = MakeButton("ReplayButton", k, new Vector2(-210f, -235f), "REPLAY LEVEL 1");
            replay.GetComponentInChildren<Text>().fontSize = 30;
            UnityEventTools.AddPersistentListener(replay.onClick, nav.onClickReplayLevelOne);
            Button quit = MakeButton("QuitButton", k, new Vector2(210f, -235f), "QUIT");
            UnityEventTools.AddPersistentListener(quit.onClick, nav.onClickQuit);
            MakeEventSystem();
            EditorSceneManager.SaveScene(scene, PantryScenePath);
        }

        // ------------------------------------------------------------------ manifest classes
        [Serializable] class SpriteInfo { public string name; public int[] cell; public int[] visible_bounds; }
        [Serializable] class SheetInfo { public int width; public int height; public SpriteInfo[] sprites; }
        [Serializable] class SheetsInfo { public SheetInfo Effects; public SheetInfo Mina; public SheetInfo Props; public SheetInfo UI; }
        [Serializable] class ManifestInfo { public SheetsInfo sheets; }
    }
}
