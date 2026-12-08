using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kongjwi.Editor
{
    public static class KongjwiProjectBuilder
    {
        const string Root = "Assets/Kongjwi";
        static Sprite square, circle;
        static Material lineMaterial;
        static PhysicsMaterial2D groundMaterial;
        static BalanceSettings settings;
        static void Folder(string folder) { Directory.CreateDirectory(folder); }
        [MenuItem("Kongjwi/Build Initial Project (new assets only)")]
        public static void Build()
        {
            if (File.Exists(Root + "/Scenes/Main.unity")) { Debug.Log("Kongjwi scene already exists; kept all user edits."); return; }
            foreach (string sub in new[] { "Art", "Audio", "Data", "Prefabs", "Stages", "Scenes" }) Folder(Root + "/" + sub);
            SetProject();
            square = MakeSprite("Square", false); circle = MakeSprite("Circle", true);
            lineMaterial = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(lineMaterial, Root + "/Art/Legs.mat");
            groundMaterial = new PhysicsMaterial2D("Ground") { friction = .75f, bounciness = .03f };
            AssetDatabase.CreateAsset(groundMaterial, Root + "/Data/Ground.physicsMaterial2D");
            settings = ScriptableObject.CreateInstance<BalanceSettings>(); AssetDatabase.CreateAsset(settings, Root + "/Data/BalanceSettings.asset");
            var character = BuildCharacter();
            var toad = BuildToad();
            var stages = new StageDefinition[5];
            string[] names = { "우물 앞 첫걸음", "두꺼비 마실길", "구멍 난 논두렁", "출렁이는 고갯길", "집 앞이 제일 멀다" };
            string[] descriptions = { "평지에서 호흡을 맞추고, 첫 두꺼비를 넘어보세요.", "작은 걸음과 높은 걸음을 골라 두꺼비와 돌턱을 통과해요.", "구멍 너머에 발을 딛고 몸의 중심을 옮겨요.", "높낮이가 바뀌는 길. 착지 뒤 자세를 먼저 잡아요.", "넘어질 때마다 상체와 하체가 바뀝니다. 상대 역할도 맡아보세요!" };
            for (int i = 0; i < 5; i++)
            {
                stages[i] = ScriptableObject.CreateInstance<StageDefinition>();
                stages[i].stageId = "stage-" + (i + 1); stages[i].displayName = names[i]; stages[i].description = descriptions[i];
                stages[i].finishX = 14 + i * 4; stages[i].spawn = new Vector2(1, 1.9f); stages[i].swapOnFall = i == 4; stages[i].wind = i >= 3 ? .35f : 0;
                stages[i].environmentPrefab = BuildStage(i, stages[i].finishX, toad);
                AssetDatabase.CreateAsset(stages[i], Root + "/Data/Stage" + (i + 1) + ".asset");
            }
            BuildScene(character, stages);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("KONGJWI_BUILD_OK: scene, character/toad prefabs, five stage prefabs, settings, Korean font and sound references created.");
        }
        static void SetProject()
        {
            PlayerSettings.companyName = "Kongjwi Studio"; PlayerSettings.productName = "콩쥐 마 니 똑디 걸어라";
            PlayerSettings.defaultScreenWidth = 1440; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.runInBackground = false;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers"); layers.GetArrayElementAtIndex(6).stringValue = "Ground"; layers.GetArrayElementAtIndex(7).stringValue = "Player"; layers.GetArrayElementAtIndex(8).stringValue = "Foot"; layers.GetArrayElementAtIndex(9).stringValue = "Toad"; tagManager.ApplyModifiedProperties();
            Physics2D.gravity = new Vector2(0, -9.81f); Physics2D.velocityIterations = 12; Physics2D.positionIterations = 8;
            Physics2D.IgnoreLayerCollision(7, 8, true); Physics2D.IgnoreLayerCollision(8, 8, true);
            Time.fixedDeltaTime = 1f / 60;
            var project = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var input = project.FindProperty("activeInputHandler"); if (input != null) { input.intValue = 0; project.ApplyModifiedProperties(); }
        }
        static Sprite MakeSprite(string name, bool round)
        {
            const int size = 64; var texture = new Texture2D(size, size); var colors = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) colors[y * size + x] = !round || Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(32, 32)) < 31 ? Color.white : Color.clear;
            texture.SetPixels(colors); texture.Apply(); string path = Root + "/Art/" + name + ".png"; File.WriteAllBytes(path, texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path); var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 64; importer.filterMode = FilterMode.Bilinear; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static GameObject Shape(string name, Transform parent, Vector2 at, Vector2 size, Color color, bool round = false, int order = 0)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = at; go.transform.localScale = new Vector3(size.x, size.y, 1);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = round ? circle : square; sr.color = color; sr.sortingOrder = order; return go;
        }
        static GameObject BuildCharacter()
        {
            var root = new GameObject("Kongjwi"); root.layer = 7;
            var rb = root.AddComponent<Rigidbody2D>(); rb.mass = settings.bodyMass; rb.angularDamping = .15f; rb.interpolation = RigidbodyInterpolation2D.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = root.AddComponent<CapsuleCollider2D>(); collider.size = new Vector2(.58f, 1.25f); collider.offset = new Vector2(0, .12f); collider.sharedMaterial = groundMaterial;
            var headCollider = root.AddComponent<CircleCollider2D>(); headCollider.radius = .28f; headCollider.offset = new Vector2(0, .60f); headCollider.sharedMaterial = groundMaterial;
            var character = root.AddComponent<BalanceCharacter>(); character.body = rb; character.settings = settings;
            var visuals = new GameObject("Appearance (edit shapes here)"); visuals.transform.SetParent(root.transform, false);
            Shape("Hanbok", visuals.transform, new Vector2(0, -.1f), new Vector2(.66f, .8f), new Color(.8f, .43f, .4f), false, 5);
            Shape("Collar", visuals.transform, new Vector2(0, .25f), new Vector2(.5f, .13f), new Color(.97f, .83f, .64f), false, 6);
            Shape("Head", visuals.transform, new Vector2(0, .57f), new Vector2(.53f, .57f), new Color(.96f, .81f, .61f), true, 7);
            Shape("Hair", visuals.transform, new Vector2(0, .8f), new Vector2(.56f, .27f), new Color(.21f, .23f, .19f), true, 8);
            Shape("LeftEye", visuals.transform, new Vector2(-.1f, .59f), new Vector2(.045f, .065f), Color.black, true, 9);
            Shape("RightEye", visuals.transform, new Vector2(.1f, .59f), new Vector2(.045f, .065f), Color.black, true, 9);
            Shape("Mouth", visuals.transform, new Vector2(0, .45f), new Vector2(.12f, .025f), new Color(.6f, .32f, .25f), false, 9);
            foreach (float side in new[] { -1f, 1f }) Shape("Arm", visuals.transform, new Vector2(side * .35f, .42f), new Vector2(.13f, .72f), new Color(.96f, .81f, .61f), false, 4);
            Shape("WaterBowl", visuals.transform, new Vector2(0, 1.06f), new Vector2(.82f, .34f), new Color(.61f, .42f, .29f), false, 9);
            var waterShape = Shape("WaterSurface", visuals.transform, new Vector2(0, 1.1f), new Vector2(.68f, .22f), new Color(.38f, .75f, .85f), false, 10);
            var vessel = root.AddComponent<WaterVessel>(); vessel.character = character; vessel.waterSurface = waterShape.transform; character.water = vessel;
            var spill = new GameObject("WaterDrops"); spill.transform.SetParent(visuals.transform, false); spill.transform.localPosition = new Vector3(.4f, 1.2f, -.3f);
            var particles = spill.AddComponent<ParticleSystem>(); var main = particles.main; main.startColor = new Color(.35f, .7f, .85f); main.startSize = .06f; main.startSpeed = 1; main.startLifetime = .5f; main.gravityModifier = 1; main.maxParticles = 50; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission; emission.rateOverTime = 18; emission.enabled = false; var renderer = particles.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = lineMaterial; vessel.spillParticles = particles;
            character.leftFoot = BuildFoot(root.transform, "LeftFoot", -.22f); character.rightFoot = BuildFoot(root.transform, "RightFoot", .22f);
            var view = root.AddComponent<CharacterVisual>(); view.character = character; character.visual = view;
            view.leftLeg = Leg(root.transform, "LeftLeg"); view.rightLeg = Leg(root.transform, "RightLeg");
            root.transform.position = new Vector3(1, 1.9f, 0);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/Kongjwi.prefab"); UnityEngine.Object.DestroyImmediate(root); return prefab;
        }
        static FootMotor BuildFoot(Transform parent, string name, float x)
        {
            var foot = new GameObject(name); foot.layer = 8; foot.transform.SetParent(parent, false); foot.transform.localPosition = new Vector3(x, -1.78f, 0);
            var body = foot.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic; body.useFullKinematicContacts = true; body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var collider = foot.AddComponent<CircleCollider2D>(); collider.radius = .12f; collider.sharedMaterial = groundMaterial;
            var motor = foot.AddComponent<FootMotor>(); motor.body = body;
            Shape("Shoe", foot.transform, Vector2.zero, new Vector2(.36f, .17f), new Color(.25f, .24f, .22f), true, 6); return motor;
        }
        static LineRenderer Leg(Transform parent, string name)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); var line = go.AddComponent<LineRenderer>(); line.sharedMaterial = lineMaterial; line.startWidth = line.endWidth = .16f; line.numCapVertices = 5; line.numCornerVertices = 5; line.sortingOrder = 3; return line;
        }
        static GameObject BuildToad()
        {
            var root = new GameObject("Toad"); root.layer = 9; var rb = root.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
            var hitbox = root.AddComponent<BoxCollider2D>(); hitbox.size = new Vector2(.30f, .24f); hitbox.isTrigger = true;
            var obstacle = root.AddComponent<ToadObstacle>(); obstacle.body = rb; obstacle.hitbox = hitbox;
            Shape("Body", root.transform, Vector2.zero, new Vector2(.52f, .3f), new Color(.45f, .59f, .32f), true, 4);
            foreach (float side in new[] { -1f, 1f }) { Shape("Eye", root.transform, new Vector2(side * .14f, .16f), new Vector2(.15f, .16f), new Color(.58f, .7f, .4f), true, 5); Shape("Pupil", root.transform, new Vector2(side * .14f, .18f), new Vector2(.06f, .07f), new Color(.15f, .23f, .15f), true, 6); }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/Toad.prefab"); UnityEngine.Object.DestroyImmediate(root); return prefab;
        }
        static GameObject BuildStage(int index, float finish, GameObject toad)
        {
            var root = new GameObject("Stage" + (index + 1)); var scenery = new GameObject("Scenery"); scenery.transform.SetParent(root.transform);
            for (int i = 0; i < 12; i++) Shape("Hill " + i, scenery.transform, new Vector2(i * 4 - 2, .2f), new Vector2(9, 5 + i % 3), new Color(.70f + i % 2 * .07f, .79f, .64f), true, -15);
            Shape("Sun", scenery.transform, new Vector2(9, 6), new Vector2(1.1f, 1.1f), new Color(.98f, .85f, .52f), true, -16);
            float[][] gaps = { Array.Empty<float>(), Array.Empty<float>(), new[] { 8f, 13f, 18f }, new[] { 10f, 17f, 22f }, new[] { 8f, 15f, 22f, 27f } };
            float cursor = -3;
            foreach (float gap in gaps[index]) { Ground(root.transform, cursor, gap, 0); cursor = gap + .48f; }
            Ground(root.transform, cursor, finish + 5, 0);
            float[][] toads = { new[] { 9f }, new[] { 6f, 11f, 15f }, new[] { 5f, 15.5f }, new[] { 6f, 13f, 20f }, new[] { 5f, 12f, 19f, 25f } };
            foreach (float x in toads[index]) { var t = (GameObject)PrefabUtility.InstantiatePrefab(toad); t.transform.SetParent(root.transform); t.transform.position = new Vector3(x, .16f, 0); }
            // 돌(폭 .28)은 구멍 가장자리에서 최소 .3 떨어진 땅 위에만 둔다. 구멍 위에 떠 있는 돌을 막는다.
            float StoneX(float x) { foreach (float gap in gaps[index]) if (x > gap - .44f && x < gap + .48f + .44f) return gap + 2f; return x; }
            if (index >= 1) foreach (float want in new[] { 8.5f, 12.5f }) { float x = StoneX(want); var stone = Shape("Stone (editable)", root.transform, new Vector2(x, .1f), new Vector2(.28f, .2f), new Color(.56f, .57f, .49f), true, 2); stone.layer = 6; stone.AddComponent<BoxCollider2D>().sharedMaterial = groundMaterial; }
            if (index >= 3)
            {
                var slope = Shape("Gentle slope", root.transform, new Vector2(4, .1f), new Vector2(3.3f, .25f), new Color(.5f, .62f, .36f), false, 1); slope.layer = 6; slope.transform.rotation = Quaternion.Euler(0, 0, 7); slope.AddComponent<BoxCollider2D>();
            }
            var gate = new GameObject("FinishGate"); gate.transform.SetParent(root.transform); gate.transform.position = new Vector3(finish, 1.5f, 0); gate.AddComponent<FinishGate>(); var trigger = gate.AddComponent<BoxCollider2D>(); trigger.isTrigger = true; trigger.size = new Vector2(.5f, 4);
            Shape("Post", gate.transform, new Vector2(0, -.3f), new Vector2(.07f, 2.4f), new Color(.56f, .42f, .29f), false, 2);
            Shape("Finish flag", gate.transform, new Vector2(.45f, .7f), new Vector2(.9f, .5f), new Color(.82f, .45f, .27f), false, 2);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Stages/Stage" + (index + 1) + ".prefab"); UnityEngine.Object.DestroyImmediate(root); return prefab;
        }
        static void Ground(Transform parent, float start, float end, float height)
        {
            var go = new GameObject("Ground " + start.ToString("0.0") + " to " + end.ToString("0.0")); go.layer = 6; go.transform.SetParent(parent); go.transform.position = new Vector3((start + end) / 2, height - .6f, 0);
            var collider = go.AddComponent<BoxCollider2D>(); collider.size = new Vector2(end - start, 1.2f); collider.sharedMaterial = groundMaterial;
            Shape("Earth", go.transform, Vector2.zero, collider.size, new Color(.71f, .61f, .44f), false, 0);
            Shape("Grass", go.transform, new Vector2(0, .57f), new Vector2(end - start, .09f), new Color(.49f, .63f, .36f), false, 1);
        }
        static void BuildScene(GameObject character, StageDefinition[] stages)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraGo = new GameObject("Main Camera"); cameraGo.tag = "MainCamera"; cameraGo.transform.position = new Vector3(7.5f, 2.7f, -10);
            var camera = cameraGo.AddComponent<Camera>(); camera.orthographic = true; camera.orthographicSize = 4.6f; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = stages[0].sky; cameraGo.AddComponent<AudioListener>();
            var sessionGo = new GameObject("GameSession"); var session = sessionGo.AddComponent<GameSession>(); var input = sessionGo.AddComponent<CoopInput>(); var sound = sessionGo.AddComponent<GameSoundPlayer>(); var source = sessionGo.AddComponent<AudioSource>(); source.playOnAwake = false;
            sound.source = source; sound.step = Tone("Step", 150, .08f); sound.toad = Tone("Toad", 850, .35f); sound.fall = Tone("Fall", 90, .4f); sound.clear = Tone("Clear", 620, .5f); sound.click = Tone("Click", 350, .08f);
            session.stages = stages; session.characterPrefab = character.GetComponent<BalanceCharacter>(); session.input = input; session.sound = sound; input.session = session;
            var follow = cameraGo.AddComponent<FollowCamera>(); follow.session = session; session.followCamera = follow;
            var ui = sessionGo.AddComponent<GameHud>(); ui.session = session;
            string fontPath = Root + "/Art/Korean.ttf";
            if (File.Exists("C:/Windows/Fonts/malgun.ttf")) { File.Copy("C:/Windows/Fonts/malgun.ttf", fontPath, true); AssetDatabase.ImportAsset(fontPath); ui.font = AssetDatabase.LoadAssetAtPath<Font>(fontPath); }
            session.previewEnvironment = (GameObject)PrefabUtility.InstantiatePrefab(stages[0].environmentPrefab);
            session.previewEnvironment.name = "EDIT PREVIEW — Stage 1";
            session.previewCharacter = ((GameObject)PrefabUtility.InstantiatePrefab(character)).GetComponent<BalanceCharacter>(); session.previewCharacter.name = "EDIT PREVIEW — Kongjwi";
            EditorSceneManager.SaveScene(scene, Root + "/Scenes/Main.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Root + "/Scenes/Main.unity", true) };
        }
        static AudioClip Tone(string name, float frequency, float duration)
        {
            const int rate = 22050; int count = (int)(rate * duration); var data = new byte[44 + count * 2];
            using (var stream = new MemoryStream(data)) using (var writer = new BinaryWriter(stream))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + count * 2); writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(rate); writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16); writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(count * 2);
                for (int i = 0; i < count; i++) { float t = (float)i / count; float f = frequency * (1 - t * .45f); writer.Write((short)(Mathf.Sin(i * f * 2 * Mathf.PI / rate) * (1 - t) * 9000)); }
            }
            string path = Root + "/Audio/" + name + ".wav"; File.WriteAllBytes(path, data); AssetDatabase.ImportAsset(path); return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        public static void BuildWindows()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Root + "/Scenes/Main.unity" }, locationPathName = "Builds/Windows/Kongjwi.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Windows build failed: " + report.summary.result);
            Debug.Log("KONGJWI_WINDOWS_BUILD_OK");
        }
        // Unity -batchmode -quit -executeMethod Kongjwi.Editor.KongjwiProjectBuilder.BuildNamed -kongjwi-build <name>
        // Writes Builds/<name>/Kongjwi.exe so earlier builds stay untouched.
        public static void BuildNamed()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-kongjwi-build");
            string name = index >= 0 && index + 1 < args.Length ? args[index + 1] : "Windows";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Root + "/Scenes/Main.unity" }, locationPathName = "Builds/" + name + "/Kongjwi.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Windows build failed: " + report.summary.result);
            Debug.Log("KONGJWI_WINDOWS_BUILD_OK " + name);
        }
        public static void ApplyPhysicsFix()
        {
            var root = PrefabUtility.LoadPrefabContents(Root + "/Prefabs/Kongjwi.prefab");
            if (!root.GetComponent<CircleCollider2D>())
            {
                var head = root.AddComponent<CircleCollider2D>(); head.radius = .28f; head.offset = new Vector2(0, .60f);
                head.sharedMaterial = root.GetComponent<CapsuleCollider2D>().sharedMaterial;
                PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/Kongjwi.prefab");
            }
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
