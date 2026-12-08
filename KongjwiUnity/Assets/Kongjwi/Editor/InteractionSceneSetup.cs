using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kongjwi.Editor
{
    public static class InteractionSceneSetup
    {
        const string Root = "Assets/Kongjwi/";
        static GameObject Node(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing) return existing.gameObject;
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            return node;
        }
        static T Part<T>(GameObject go) where T : Component => go.TryGetComponent<T>(out var part) ? part : go.AddComponent<T>();
        static void CharacterArt(BalanceCharacter character)
        {
            if (!character || !character.visual) return;
            var root = Node(character.transform, "Editable Character Art").transform;
            var torso = Node(root, "Torso");
            torso.transform.localPosition = new Vector3(0, -.65f, 0);
            character.visual.artworkTorso = Part<SpriteRenderer>(torso);
            character.visual.artworkTorso.sortingOrder = 12;
            var cry = Node(torso.transform, "Cry Origin").transform;
            cry.localPosition = new Vector3(.13f,1.30f,0);
            character.visual.cryOrigin = cry;
            var left = Node(root, "Left Leg");
            var right = Node(root, "Right Leg");
            character.visual.artworkLeftLeg = Part<MeshFilter>(left);
            character.visual.artworkRightLeg = Part<MeshFilter>(right);
            Part<MeshRenderer>(left).sortingOrder = 10;
            Part<MeshRenderer>(right).sortingOrder = 11;
        }
        static bool resetLayout;
        [MenuItem("Tools/Kongjwi/Reset Editable UI To Defaults")]
        public static void ResetLayout() { resetLayout = true; try { Run(); } finally { resetLayout = false; } }
        [MenuItem("Tools/Kongjwi/Prepare Editable Interaction Scene")]
        public static void Run()
        {
            string prefabPath = Root + "Prefabs/Kongjwi.prefab";
            var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try { CharacterArt(prefab.GetComponent<BalanceCharacter>()); PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath); }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            var scene = EditorSceneManager.OpenScene(Root + "Scenes/Main.unity");
            var session = Object.FindAnyObjectByType<GameSession>();
            var hud = Object.FindAnyObjectByType<GameHud>();
            CharacterArt(session.previewCharacter);
            var layouts = Node(session.transform, "Editable Stage Layouts").transform;
            session.stageLayouts = new GameObject[session.stages.Length];
            for (int i = 0; i < session.stages.Length; i++)
            {
                string name = $"Stage {i+1:00} - {session.stages[i].displayName}";
                var existing = layouts.Find(name);
                var stage = existing ? existing.gameObject : i == 0 && session.previewEnvironment
                    ? session.previewEnvironment : (GameObject)PrefabUtility.InstantiatePrefab(session.stages[i].environmentPrefab, layouts);
                stage.name = name;
                if (stage.transform.parent != layouts) stage.transform.SetParent(layouts, true);
                stage.SetActive(false);
                session.stageLayouts[i] = stage;
            }
            hud.editableUi = Node(hud.transform, "Editable UI").transform;
            // GameHud.Defaults is the single list of editable pieces. Existing Inspector edits are kept
            // unless ResetLayout asks for the defaults again; pieces the HUD no longer reads are removed.
            foreach (var entry in GameHud.Defaults)
            {
                string[] path = entry.Key.Split('/');
                var node = Node(Node(hud.editableUi, path[0]).transform, path[1]);
                bool fresh = !node.TryGetComponent<HudLayout>(out var layout);
                if (fresh) layout = node.AddComponent<HudLayout>();
                if (fresh || resetLayout) { layout.bounds = entry.Value.bounds; layout.caption = entry.Value.caption; layout.color = entry.Value.color; }
            }
            for (int p = hud.editableUi.childCount - 1; p >= 0; p--)
            {
                var panel = hud.editableUi.GetChild(p);
                for (int c = panel.childCount - 1; c >= 0; c--)
                    if (!GameHud.Defaults.ContainsKey(panel.name + "/" + panel.GetChild(c).name)) Object.DestroyImmediate(panel.GetChild(c).gameObject);
                if (panel.childCount == 0) Object.DestroyImmediate(panel.gameObject);
            }
            EditorUtility.SetDirty(hud);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Scene save failed");
            Debug.Log("KONGJWI_EDITABLE_SCENE_READY");
        }
    }
}
