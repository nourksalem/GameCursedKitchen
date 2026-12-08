using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MinaLevelOne.Editor
{
    /// <summary>Uses Unity 2021.3 built-in sprite import and animation APIs; no extra packages.</summary>
    public static class MinaAssetBuilder
    {
        private const string Root = "Assets/MinaLevelOne";
        private static readonly string[] Motions = { "Idle", "Walk", "Jump", "Fall", "Land", "Hurt", "Defeat", "Celebrate" };
        private static readonly float[] Rates = { 5, 9, 10, 6, 12, 10, 7, 7 };
        private static readonly bool[] Loops = { true, true, false, true, false, false, false, true };
        private static readonly string[] EffectNames = { "Puddle", "Spill", "CollectSparkle", "ShadowVanish" };
        private static readonly string[] PropNames = {
            "TableLow", "TableTall", "TableCloth", "Chair", "CrateClosed", "CrateTipped", "DoorClosed", "DoorOpen",
            "FloorMiddle", "FloorLeft", "FloorRight", "StoneStep", "Onion", "PlatesAndJar", "CookingPot", "Candles"
        };
        private static readonly string[] UiNames = { "HeartFull", "HeartEmpty", "MinaPortrait", "LivesPanel", "IngredientEmpty", "IngredientFull", "Lock", "ExitArrow" };
        private static readonly Dictionary<string, Rect> VisibleRects = new Dictionary<string, Rect>();
        private static readonly StringBuilder Report = new StringBuilder();

        /// <summary>Set by the Cursed Kitchen level builder so an automated editor run is never blocked by a modal dialog.</summary>
        public static bool SuppressDialogs;

        [MenuItem("Tools/Mina Level One/Build sprites, animations and preview")]
        public static void Build()
        {
            if (!Application.isBatchMode && !SuppressDialogs && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            VisibleRects.Clear();
            Report.Clear();
            Report.AppendLine("Unity version: " + Application.unityVersion);
            ImportBackground();
            Slice("Mina", 4, 8, Enumerable.Range(0, 32).Select(i => "Mina_" + Motions[i / 4] + "_" + (i % 4).ToString("00")).ToArray(), true, false);
            Slice("Props", 4, 4, PropNames, false, true);
            Slice("Effects", 4, 4, Enumerable.Range(0, 16).Select(i => EffectNames[i / 4] + "_" + (i % 4).ToString("00")).ToArray(), false, false);
            Slice("UI", 4, 2, UiNames, false, true);
            string generated = AssetDatabase.GenerateUniqueAssetPath(Root + "/Generated");
            Directory.CreateDirectory(generated + "/Animations");
            Directory.CreateDirectory(generated + "/Prefabs");
            Directory.CreateDirectory(generated + "/Scenes");
            AssetDatabase.Refresh();

            var mina = Sprites("Mina");
            var effects = Sprites("Effects");
            var props = Sprites("Props");
            var ui = Sprites("UI");
            var controller = AnimatorController.CreateAnimatorControllerAtPath(generated + "/Animations/Mina.controller");
            controller.AddParameter("Motion", AnimatorControllerParameterType.Int);
            var machine = controller.layers[0].stateMachine;
            for (int row = 0; row < Motions.Length; row++)
            {
                var frames = Enumerable.Range(0, 4).Select(i => mina["Mina_" + Motions[row] + "_" + i.ToString("00")]).ToArray();
                var clip = MakeClip(generated, "Mina_" + Motions[row], frames, Rates[row], Loops[row]);
                var state = machine.AddState(Motions[row], new Vector3(320 * (row % 4), 100 * (row / 4), 0));
                state.motion = clip;
                if (row == 0) machine.defaultState = state;
                var transition = machine.AddAnyStateTransition(state);
                transition.hasExitTime = false;
                transition.duration = 0;
                transition.canTransitionToSelf = false;
                transition.AddCondition(AnimatorConditionMode.Equals, row, "Motion");
            }
            var character = new GameObject("Mina");
            character.AddComponent<SpriteRenderer>().sprite = mina["Mina_Idle_00"];
            character.AddComponent<Animator>().runtimeAnimatorController = controller;
            character.AddComponent<MinaAnimationPreview>().cycleAutomatically = false;
            PrefabUtility.SaveAsPrefabAsset(character, generated + "/Prefabs/Mina.prefab");
            UnityEngine.Object.DestroyImmediate(character);

            for (int row = 0; row < EffectNames.Length; row++)
            {
                var frames = Enumerable.Range(0, 4).Select(i => effects[EffectNames[row] + "_" + i.ToString("00")]).ToArray();
                var clip = MakeClip(generated, EffectNames[row], frames, row == 0 ? 6 : 10, row == 0);
                var fxController = AnimatorController.CreateAnimatorControllerAtPath(generated + "/Animations/" + EffectNames[row] + ".controller");
                var state = fxController.layers[0].stateMachine.AddState(EffectNames[row]);
                state.motion = clip;
                fxController.layers[0].stateMachine.defaultState = state;
                var go = new GameObject(EffectNames[row]);
                go.AddComponent<SpriteRenderer>().sprite = frames[0];
                go.AddComponent<Animator>().runtimeAnimatorController = fxController;
                PrefabUtility.SaveAsPrefabAsset(go, generated + "/Prefabs/" + EffectNames[row] + ".prefab");
                UnityEngine.Object.DestroyImmediate(go);
            }
            foreach (var pair in props.Concat(ui))
            {
                var go = new GameObject(pair.Key);
                go.AddComponent<SpriteRenderer>().sprite = pair.Value;
                PrefabUtility.SaveAsPrefabAsset(go, generated + "/Prefabs/" + pair.Key + ".prefab");
                UnityEngine.Object.DestroyImmediate(go);
            }
            BuildLevelPreview(generated, props, ui, mina, effects, controller);
            BuildAnimationGallery(generated, mina, controller);
            AssetDatabase.SaveAssets();
            File.WriteAllText(Root + "/IMPORT_REPORT.txt", Report.ToString());
            AssetDatabase.Refresh();
            Validate(generated);
            Debug.Log("MINA_ASSET_BUILD_OK: " + generated);
            if (!Application.isBatchMode && !SuppressDialogs) EditorUtility.DisplayDialog("Mina assets ready", "Created 72 sprites, 12 animation clips, 29 prefabs and 2 preview scenes in " + generated + ".", "OK");
        }

        private static void Configure(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 100;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 4096;
            importer.isReadable = false;
        }

        private static void ImportBackground()
        {
            string path = Root + "/Art/Background.png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException(path);
            Configure(importer);
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }

        private static void Slice(string sheet, int columns, int rows, string[] names, bool feetPivot, bool trim)
        {
            string path = Root + "/Art/" + sheet + ".png";
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(source, File.ReadAllBytes(path))) throw new InvalidDataException(path);
            var pixels = source.GetPixels32();
            int width = source.width, height = source.height;
            long transparent = pixels.LongCount(p => p.a == 0);
            if (transparent < pixels.LongLength / 10) throw new InvalidDataException(sheet + " has insufficient transparency.");
            var metadata = new List<SpriteMetaData>();
            Report.AppendLine(sheet + ": " + width + " x " + height + ", grid " + columns + " x " + rows + ", transparent pixels " + transparent);
            Report.AppendLine("name,x,y,width,height,pivotX,pivotY (Unity bottom-left pixel coordinates)");
            for (int row = 0; row < rows; row++)
            for (int col = 0; col < columns; col++)
            {
                int x0 = Mathf.RoundToInt(col * width / (float)columns);
                int x1 = Mathf.RoundToInt((col + 1) * width / (float)columns);
                int y0 = height - Mathf.RoundToInt((row + 1) * height / (float)rows);
                int y1 = height - Mathf.RoundToInt(row * height / (float)rows);
                int minX = x1, minY = y1, maxX = x0, maxY = y0, count = 0;
                for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    if (pixels[y * width + x].a < 32) continue;
                    minX = Math.Min(minX, x); minY = Math.Min(minY, y);
                    maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); count++;
                }
                if (count < 10) throw new InvalidDataException("Empty sprite cell: " + names[row * columns + col]);
                string name = names[row * columns + col];
                var visible = new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
                var rect = trim ? new Rect(Math.Max(x0, minX - 2), Math.Max(y0, minY - 2), 0, 0) : new Rect(x0, y0, x1 - x0, y1 - y0);
                if (trim) { rect.xMax = Math.Min(x1, maxX + 3); rect.yMax = Math.Min(y1, maxY + 3); }
                var pivot = feetPivot ? new Vector2((visible.center.x - rect.x) / rect.width, (visible.yMin - rect.y) / rect.height) : new Vector2(0.5f, 0.5f);
                metadata.Add(new SpriteMetaData { name = name, rect = rect, alignment = (int)SpriteAlignment.Custom, pivot = pivot });
                VisibleRects[name] = visible;
                Report.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5:F5},{6:F5}", name, rect.x, rect.y, rect.width, rect.height, pivot.x, pivot.y));
            }
            UnityEngine.Object.DestroyImmediate(source);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Configure(importer);
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritesheet = metadata.ToArray();
            importer.SaveAndReimport();
        }

        private static Dictionary<string, Sprite> Sprites(string sheet)
        {
            return AssetDatabase.LoadAllAssetsAtPath(Root + "/Art/" + sheet + ".png").OfType<Sprite>().ToDictionary(s => s.name);
        }

        private static AnimationClip MakeClip(string generated, string name, Sprite[] frames, float fps, bool loop)
        {
            var clip = new AnimationClip { name = name, frameRate = fps };
            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = loop ? frames[0] : frames[frames.Length - 1] };
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, generated + "/Animations/" + name + ".anim");
            return clip;
        }

        private static GameObject Place(Sprite sprite, float x, float y, float width, float height, int order)
        {
            var go = new GameObject(sprite.name);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            go.transform.localScale = new Vector3(width / sprite.bounds.size.x, height / sprite.bounds.size.y, 1);
            go.transform.position = new Vector3(x, y, 0) - Vector3.Scale(sprite.bounds.center, go.transform.localScale);
            return go;
        }

        private static Camera CameraFor(float height, float aspect)
        {
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 0, -10);
            camera.orthographic = true;
            camera.orthographicSize = height / 2;
            camera.aspect = aspect;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.025f, 0.11f);
            return camera;
        }

        private static void Label(string text, float x, float y, float size, Color color)
        {
            var mesh = new GameObject("Label: " + text).AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            mesh.GetComponent<MeshRenderer>().sharedMaterial = mesh.font.material;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.characterSize = size;
            mesh.fontSize = 64;
            mesh.color = color;
            mesh.transform.position = new Vector3(x, y, -1);
            mesh.GetComponent<MeshRenderer>().sortingOrder = 100;
        }

        private static void BuildLevelPreview(string generated, Dictionary<string, Sprite> props, Dictionary<string, Sprite> ui, Dictionary<string, Sprite> mina, Dictionary<string, Sprite> effects, RuntimeAnimatorController controller)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = CameraFor(10, 3);
            Place(AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/Background.png"), 0, 0, 30, 10, -100);
            for (int i = 0; i < 10; i++) Place(props[i == 0 ? "FloorLeft" : i == 9 ? "FloorRight" : "FloorMiddle"], -13.5f + 3 * i, -4.5f, 3.04f, 1, 5);
            Place(props["DoorOpen"], -13.4f, -2.3f, 2.6f, 3.4f, 0);
            Place(props["Chair"], -9.4f, -3.4f, 1.0f, 1.2f, 10);
            Place(props["TableLow"], -6.9f, -3.15f, 3.5f, 1.7f, 10);
            Place(props["TableTall"], -2.7f, -2.8f, 3.7f, 2.4f, 10);
            Place(props["TableCloth"], 2.1f, -3.05f, 4.4f, 1.9f, 10);
            Place(props["TableTall"], 7.2f, -2.8f, 3.5f, 2.4f, 10);
            Place(props["CrateTipped"], 0.3f, -1.7f, 1.0f, 0.9f, 20);
            Place(props["Onion"], 7.3f, -1.1f, 0.75f, 0.9f, 20);
            Place(props["DoorClosed"], 12.8f, -2.1f, 2.8f, 3.8f, 10);
            Place(props["CookingPot"], -6.8f, -1.95f, 0.8f, 0.7f, 20);
            Place(props["Candles"], -2.8f, -1.25f, 0.65f, 0.75f, 20);
            var puddle = effects["Puddle_00"];
            var visible = VisibleRects[puddle.name];
            float scale = 3.1f / (visible.width / puddle.pixelsPerUnit);
            var fx = new GameObject("Puddle animated");
            fx.AddComponent<SpriteRenderer>().sprite = puddle;
            fx.GetComponent<SpriteRenderer>().sortingOrder = 30;
            fx.transform.localScale = Vector3.one * scale;
            Vector2 offset = (visible.center - puddle.rect.position - puddle.pivot) / puddle.pixelsPerUnit;
            fx.transform.position = new Vector3(2.2f - offset.x * scale, -2.04f - offset.y * scale, 0);
            fx.AddComponent<Animator>().runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(generated + "/Animations/Puddle.controller");
            var actor = new GameObject("Mina (idle art preview)");
            actor.AddComponent<SpriteRenderer>().sprite = mina["Mina_Idle_00"];
            actor.GetComponent<SpriteRenderer>().sortingOrder = 40;
            actor.AddComponent<Animator>().runtimeAnimatorController = controller;
            actor.transform.position = new Vector3(-11.4f, -4, 0);
            actor.transform.localScale = Vector3.one * 0.85f;
            Place(ui["LivesPanel"], -0.7f, 4.15f, 3.2f, 0.75f, 80);
            Label("LIVES: 3", -0.7f, 4.15f, 0.28f, new Color(0.18f, 0.07f, 0.15f));
            for (int i = 0; i < 3; i++) Place(ui["HeartFull"], -1.4f + i * 0.7f, 3.35f, 0.6f, 0.6f, 80);
            Place(ui["IngredientFull"], 2.3f, 4.1f, 0.85f, 0.85f, 80);
            Label("0/1", 3.2f, 4.1f, 0.3f, Color.white);
            EditorSceneManager.SaveScene(scene, generated + "/Scenes/LevelOne_ArtPreview.unity");
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null) Render(camera, generated + "/LevelOne_ImportedPreview.png", 1800, 600);
        }

        private static void BuildAnimationGallery(string generated, Dictionary<string, Sprite> mina, RuntimeAnimatorController controller)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = CameraFor(9, 16f / 9);
            for (int row = 0; row < Motions.Length; row++)
            {
                float x = -6 + (row % 4) * 4;
                float y = row < 4 ? 0.7f : -3.2f;
                var go = new GameObject(Motions[row]);
                go.AddComponent<SpriteRenderer>().sprite = mina["Mina_" + Motions[row] + "_00"];
                var animator = go.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                var preview = go.AddComponent<MinaGalleryState>();
                preview.motion = row;
                go.transform.position = new Vector3(x, y, 0);
                Label(Motions[row] + "  /  " + Rates[row] + " fps", x, y - 0.45f, 0.22f, Color.white);
            }
            Label("MINA — ANIMATION PREVIEW", 0, 4, 0.3f, new Color(1, 0.8f, 0.35f));
            EditorSceneManager.SaveScene(scene, generated + "/Scenes/Mina_AnimationGallery.unity");
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null) Render(camera, generated + "/Mina_AnimationGallery.png", 1600, 900);
        }

        private static void Render(Camera camera, string filename, int width, int height)
        {
            var target = new RenderTexture(width, height, 24);
            var previous = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var capture = new Texture2D(width, height, TextureFormat.RGB24, false);
            capture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            capture.Apply();
            File.WriteAllBytes(Path.GetFullPath(filename), capture.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = previous;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(capture);
        }

        private static void Validate(string generated)
        {
            if (Sprites("Mina").Count != 32 || Sprites("Props").Count != 16 || Sprites("Effects").Count != 16 || Sprites("UI").Count != 8) throw new InvalidDataException("Unexpected sprite count");
            var clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { generated });
            if (clips.Length != 12) throw new InvalidDataException("Expected 12 animation clips");
            foreach (string guid in clips)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(guid));
                var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                if (bindings.Length != 1) throw new InvalidDataException(clip.name + ": missing sprite curve");
                var keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
                if (keys.Length != 5 || keys.Any(k => k.value == null)) throw new InvalidDataException(clip.name + ": invalid frames");
            }
            Debug.Log("MINA_VALIDATION_OK: 72 sprite cells, 12 clips, non-null animation frame references.");
        }
    }
}
