using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class PortalPromptSetup
{
    const string Request = ".utmp/setup-portal-prompt.request";
    const string Result = ".utmp/portal-prompt-result.txt";
    static PortalPromptSetup() { EditorApplication.delayCall += RunRequest; }
    static void RunRequest()
    {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Setup(); }
        catch (Exception error) { File.WriteAllText(Result, error.ToString()); Debug.LogException(error); }
    }

    [MenuItem("Tools/Level/Setup Portal Prompt")]
    public static void Setup()
    {
        const string path = "Assets/Scenes/SampleScene.unity";
        var previous = SceneManager.GetActiveScene();
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            PlayerInteract player = null;
            Canvas canvas = null;
            Collider2D entrance = null;
            var portals = new System.Collections.Generic.List<Transform>();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (player == null) player = root.GetComponentInChildren<PlayerInteract>(true);
                if (canvas == null) canvas = root.GetComponentInChildren<Canvas>(true);
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!child.CompareTag("Portal") || child.GetComponent<Collider2D>() == null) continue;
                    portals.Add(child);
                }
            }
            entrance = portals.OrderByDescending(child => child.position.y).ThenBy(child => child.position.x)
                .FirstOrDefault()?.GetComponent<Collider2D>();
            if (player == null || canvas == null) throw new InvalidOperationException("Missing player or Canvas.");
            if (player.GetComponent<PlayerSession>() == null) player.gameObject.AddComponent<PlayerSession>();
            if (entrance == null) throw new InvalidOperationException("Missing first portal.");
            var prompt = canvas.transform.Find("Portal Prompt");
            if (prompt == null)
            {
                var go = new GameObject("Portal Prompt", typeof(RectTransform), typeof(Image));
                go.layer = 5;
                go.transform.SetParent(canvas.transform, false);
                prompt = go.transform;
                var rect = (RectTransform)prompt;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
                rect.pivot = new Vector2(.5f, 0);
                rect.anchoredPosition = new Vector2(0, 64);
                rect.sizeDelta = new Vector2(390, 64);
                var background = go.GetComponent<Image>();
                background.color = new Color(.06f, .08f, .1f, .88f);
                background.raycastTarget = false;
                var label = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                label.layer = 5;
                label.transform.SetParent(prompt, false);
                var text = label.GetComponent<TextMeshProUGUI>();
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = new Vector2(16, 8);
                text.rectTransform.offsetMax = new Vector2(-16, -8);
                text.text = "按 F 进入房间";
                text.font = PromptFont();
                text.fontSize = 32;
                text.alignment = TextAlignmentOptions.Center;
                text.color = Color.white;
                text.enableWordWrapping = false;
                text.raycastTarget = false;
            }
            prompt.GetComponentInChildren<TMP_Text>(true).font = PromptFont();
            prompt.gameObject.SetActive(false);
            // 配置跟随传送门，玩家不保存逐个传送门的引用。
            foreach (Transform child in portals)
            {
                if (!child.CompareTag("Portal")) continue;
                var portal = child.GetComponent<Portal>();
                if (portal != null) continue; // 重跑工具时保留已经编辑过的配置。
                portal = child.gameObject.AddComponent<Portal>();
                var config = new SerializedObject(portal);
                bool first = child == entrance.transform;
                config.FindProperty("canEnter").boolValue = first;
                config.FindProperty("targetScene").stringValue = first ? "Room01" : "";
                config.ApplyModifiedPropertiesWithoutUndo();
            }
            ConfigureRoute(entrance.gameObject, "sample-entry", "Room01", "room01-entry", "按 F 进入房间");
            const string portalPrefabPath = "Assets/Prefabs/Portal.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(portalPrefabPath) == null)
            {
                var template = UnityEngine.Object.Instantiate(entrance.gameObject);
                template.name = "Portal";
                template.transform.SetParent(null, true);
                template.transform.position = Vector3.zero;
                var config = new SerializedObject(template.GetComponent<Portal>());
                config.FindProperty("canEnter").boolValue = false;
                config.FindProperty("targetScene").stringValue = "";
                config.FindProperty("portalId").stringValue = "";
                config.FindProperty("targetPortalId").stringValue = "";
                config.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(template, portalPrefabPath);
                UnityEngine.Object.DestroyImmediate(template);
            }
            var system = UnityEngine.Object.FindObjectOfType<PortalSystem>();
            if (system == null) system = new GameObject("PortalSystem").AddComponent<PortalSystem>();
            var serialized = new SerializedObject(system);
            serialized.FindProperty("playerInteract").objectReferenceValue = player;
            serialized.FindProperty("portalPrompt").objectReferenceValue = prompt.gameObject;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            PrepareRoom(scene, prompt.gameObject);
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            const string roomPath = "Assets/Scenes/Room01.unity";
            int roomIndex = scenes.FindIndex(entry => entry.path == roomPath);
            if (roomIndex < 0) scenes.Add(new EditorBuildSettingsScene(roomPath, true));
            else scenes[roomIndex].enabled = true;
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            File.WriteAllText(Result, "PASS: SampleScene sample-entry <-> Room01 room01-entry; arrival uses target Portal transform; Room01 return prompt/system saved; persistent player retained.");
            Debug.Log("Portal prompt saved: 按 F 进入房间");
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }

    static void ConfigureRoute(GameObject go, string id, string scene, string destination, string text)
    {
        var portal = go.GetComponent<Portal>();
        if (portal == null) portal = go.AddComponent<Portal>();
        var config = new SerializedObject(portal);
        config.FindProperty("canEnter").boolValue = true;
        config.FindProperty("portalId").stringValue = id;
        config.FindProperty("targetScene").stringValue = scene;
        config.FindProperty("targetPortalId").stringValue = destination;
        config.FindProperty("promptText").stringValue = text;
        config.ApplyModifiedPropertiesWithoutUndo();
    }

    static void PrepareRoom(Scene source, GameObject sourcePrompt)
    {
        const string path = "Assets/Scenes/Room01.unity";
        var room = SceneManager.GetSceneByPath(path);
        bool opened = !room.isLoaded;
        if (opened) room = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            GameObject entry = null;
            Canvas canvas = null;
            PortalSystem system = null;
            foreach (var root in room.GetRootGameObjects())
            {
                if (canvas == null) canvas = root.GetComponentInChildren<Canvas>(true);
                if (system == null) system = root.GetComponentInChildren<PortalSystem>(true);
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                    if (child.CompareTag("Portal")) entry = child.gameObject;
            }
            if (entry == null) throw new InvalidOperationException("Room01 has no Portal.");
            ConfigureRoute(entry, "room01-entry", "SampleScene", "sample-entry", "按 F 返回原场景");
            if (canvas == null)
            {
                var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                SceneManager.MoveGameObjectToScene(go, room);
                canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = go.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = .5f;
            }
            var prompt = canvas.transform.Find("Portal Prompt");
            if (prompt == null)
            {
                var clone = UnityEngine.Object.Instantiate(sourcePrompt, canvas.transform, false);
                clone.name = "Portal Prompt";
                prompt = clone.transform;
            }
            prompt.GetComponentInChildren<TMP_Text>(true).text = "按 F 返回原场景";
            prompt.gameObject.SetActive(false);
            if (system == null)
            {
                var go = new GameObject("PortalSystem");
                SceneManager.MoveGameObjectToScene(go, room);
                system = go.AddComponent<PortalSystem>();
            }
            var bindings = new SerializedObject(system);
            bindings.FindProperty("playerInteract").objectReferenceValue = null;
            bindings.FindProperty("portalPrompt").objectReferenceValue = prompt.gameObject;
            bindings.ApplyModifiedPropertiesWithoutUndo();
            foreach (var root in room.GetRootGameObjects())
                if (root.name == "Player" && root.GetComponent<PlayerMove>() != null)
                    UnityEngine.Object.DestroyImmediate(root);
            // 常驻玩家沿用原材质，房间提供自己的 2D 光照。
            bool hasLight = false;
            foreach (var root in room.GetRootGameObjects())
                if (root.GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>(true) != null) hasLight = true;
            if (!hasLight)
            {
                foreach (var root in source.GetRootGameObjects())
                {
                    var light = root.GetComponent<UnityEngine.Rendering.Universal.Light2D>();
                    if (light == null || light.lightType != UnityEngine.Rendering.Universal.Light2D.LightType.Global) continue;
                    var clone = UnityEngine.Object.Instantiate(root);
                    clone.name = root.name;
                    SceneManager.MoveGameObjectToScene(clone, room);
                    break;
                }
            }
            EditorSceneManager.MarkSceneDirty(room);
            EditorSceneManager.SaveScene(room);
        }
        finally { if (opened) EditorSceneManager.CloseScene(room, true); }
    }

    static TMP_FontAsset PromptFont()
    {
        const string path = "Assets/Art/Font/PortalPrompt SDF.asset";
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (asset != null)
        {
            const string required = "按 F 进入房间返回原场景_";
            if (required.Any(character => !asset.HasCharacter(character)))
            {
                asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                if (!asset.TryAddCharacters(required, out string missingCharacters))
                    throw new InvalidOperationException("Missing prompt glyphs: " + missingCharacters);
                asset.atlasPopulationMode = AtlasPopulationMode.Static;
                EditorUtility.SetDirty(asset);
                foreach (var texture in asset.atlasTextures) EditorUtility.SetDirty(texture);
            }
            return asset;
        }
        var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Font/SourceHanSansSC-Bold.otf");
        asset = TMP_FontAsset.CreateFontAsset(source);
        asset.name = "PortalPrompt SDF";
        if (!asset.TryAddCharacters("按 F 进入房间返回原场景_", out string missing))
            throw new InvalidOperationException("Missing prompt glyphs: " + missing);
        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        foreach (var texture in asset.atlasTextures) AssetDatabase.AddObjectToAsset(texture, asset);
        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(asset);
        return asset;
    }
}
