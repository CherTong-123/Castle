using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Bakes ordinary editable Tilemaps; no layout generation is needed in play mode.
[InitializeOnLoad]
public static class Room01Layout
{
    const string ScenePath = "Assets/Scenes/Room01.unity";
    const string RequestPath = ".utmp/build-room01.request";
    const string ResultPath = ".utmp/room01-result.txt";

    static Room01Layout() { EditorApplication.delayCall += RunRequest; }

    static void RunRequest()
    {
        if (!File.Exists(RequestPath) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(RequestPath);
        try
        {
            if (GameObject.Find("Room01 Layout") != null) Finish();
            else Build();
        }
        catch (Exception error) { File.WriteAllText(ResultPath, error.ToString()); Debug.LogException(error); }
    }

    [MenuItem("Tools/Level/Build Room01 Sketch Layout")]
    public static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new InvalidOperationException("Open Room01 first.");
        if (GameObject.Find("Room01 Layout") != null)
            throw new InvalidOperationException("Room01 already has a layout. Edit its saved Tilemaps directly.");

        var wallTile = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Tiles/Wall.asset");
        var floorTiles = new TileBase[4];
        for (int i = 0; i < 4; i++)
        {
            floorTiles[i] = AssetDatabase.LoadAssetAtPath<TileBase>(i == 0
                ? "Assets/Tiles/Floor.asset" : "Assets/Tiles/Floor_" + i + ".asset");
            if (floorTiles[i] == null) throw new InvalidOperationException("Missing floor tile " + i);
        }
        var portalSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/GameScene/传送门.png");
        if (wallTile == null || portalSprite == null) throw new InvalidOperationException("Missing room art.");

        var root = new GameObject("Room01 Layout", typeof(Grid));
        Undo.RegisterCreatedObjectUndo(root, "Build Room01 layout");
        var floor = NewMap("Floor", root.transform, -20);
        var walls = NewMap("Walls", root.transform, -10);
        walls.gameObject.layer = LayerMask.NameToLayer("obstacle");

        // Outer footprint: 14 x 12. Top: two cells. Sides: one cell.
        // The sketch's lower line is the floor edge, without a raised wall.
        for (int x = -6; x < 6; x++)
            for (int y = -6; y < 4; y++)
                floor.SetTile(new Vector3Int(x, y, 0), floorTiles[((y + 6) % 2 == 0 ? 2 : 0) + (x + 6) % 2]);
        for (int x = -7; x < 7; x++)
            for (int y = 4; y < 6; y++)
                walls.SetTile(new Vector3Int(x, y, 0), wallTile);
        for (int y = -6; y < 4; y++)
        {
            walls.SetTile(new Vector3Int(-7, y, 0), wallTile);
            walls.SetTile(new Vector3Int(6, y, 0), wallTile);
        }
        AddWallColliders(walls.gameObject);
        var lowerEdge = new GameObject("Lower Floor Boundary", typeof(BoxCollider2D));
        lowerEdge.transform.SetParent(root.transform, false);
        lowerEdge.layer = LayerMask.NameToLayer("obstacle");
        lowerEdge.GetComponent<BoxCollider2D>().offset = new Vector2(0, -6.5f);
        lowerEdge.GetComponent<BoxCollider2D>().size = new Vector2(14, 1);

        var portal = new GameObject("Portal", typeof(SpriteRenderer), typeof(CircleCollider2D));
        portal.transform.SetParent(root.transform, false);
        portal.transform.position = new Vector3(0, -4.5f, 0);
        portal.transform.localScale = Vector3.one * (1.8f / portalSprite.bounds.size.x);
        portal.tag = "Portal";
        var renderer = portal.GetComponent<SpriteRenderer>();
        renderer.sprite = portalSprite;
        renderer.sortingOrder = 2;
        renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        var trigger = portal.GetComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = .7f / portal.transform.localScale.x;

        var camera = Camera.main;
        if (camera == null) throw new InvalidOperationException("Missing Main Camera.");
        Undo.RecordObject(camera, "Frame Room01");
        Undo.RecordObject(camera.transform, "Center Room01 camera");
        camera.transform.position = new Vector3(0, 0, -10);
        camera.orthographic = true;
        // At 16:9, the 14-unit room spans 49.2% of the frame width.
        camera.orthographicSize = 8;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.12f, .15f, .18f, 1);
        floor.CompressBounds();
        walls.CompressBounds();
        Physics2D.SyncTransforms();
        EditorApplication.delayCall += Finish;
    }

    static void Finish()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new InvalidOperationException("Open Room01 first.");
        var root = GameObject.Find("Room01 Layout");
        var floor = root.transform.Find("Floor").GetComponent<Tilemap>();
        var walls = root.transform.Find("Walls").GetComponent<Tilemap>();
        var lowerEdge = root.transform.Find("Lower Floor Boundary").GetComponent<BoxCollider2D>();
        var camera = Camera.main;
        // Three straight box shapes exactly match this rectangular wall layout.
        var oldCollider = walls.GetComponent<TilemapCollider2D>();
        if (oldCollider != null) UnityEngine.Object.DestroyImmediate(oldCollider);
        if (walls.GetComponents<BoxCollider2D>().Length == 0) AddWallColliders(walls.gameObject);
        Physics2D.SyncTransforms();
        Validate(floor, walls, lowerEdge, camera);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root;
        SceneView.lastActiveSceneView?.Frame(new Bounds(Vector3.zero, new Vector3(30, 17, 0)), false);
        RenderPreview(camera);
        File.WriteAllText(ResultPath, "PASS: Room01 saved; 120 floor cells, 48 wall cells; top wall 2 cells, sides 1 cell; lower edge collision; bottom-center portal; room width 49.22% at 16:9. Preview: .utmp/room01-preview.png");
        Debug.Log("Room01 sketch layout saved and validated.");
    }

    static Tilemap NewMap(string name, Transform parent, int order)
    {
        var map = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        map.transform.SetParent(parent, false);
        var renderer = map.GetComponent<TilemapRenderer>();
        renderer.sortingOrder = order;
        renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        return map.GetComponent<Tilemap>();
    }

    static void AddWallColliders(GameObject walls)
    {
        var top = walls.AddComponent<BoxCollider2D>();
        top.offset = new Vector2(0, 5);
        top.size = new Vector2(14, 2);
        var left = walls.AddComponent<BoxCollider2D>();
        left.offset = new Vector2(-6.5f, -1);
        left.size = new Vector2(1, 10);
        var right = walls.AddComponent<BoxCollider2D>();
        right.offset = new Vector2(6.5f, -1);
        right.size = new Vector2(1, 10);
    }

    static void Validate(Tilemap floor, Tilemap wall, BoxCollider2D lowerEdge, Camera camera)
    {
        int floors = 0, walls = 0;
        foreach (var cell in floor.cellBounds.allPositionsWithin) if (floor.HasTile(cell)) floors++;
        foreach (var cell in wall.cellBounds.allPositionsWithin) if (wall.HasTile(cell)) walls++;
        if (floors != 120 || walls != 48) throw new InvalidOperationException("Unexpected tile count.");
        for (int x = -7; x < 7; x++)
            for (int y = -6; y < 6; y++)
            {
                var cell = new Vector3Int(x, y, 0);
                bool expectedWall = y >= 4 || x == -7 || x == 6;
                if (wall.HasTile(cell) != expectedWall || floor.HasTile(cell) == expectedWall)
                    throw new InvalidOperationException("Incorrect room boundary at " + cell);
            }
        if (!lowerEdge.OverlapPoint(new Vector2(0, -6.25f))) throw new InvalidOperationException("Lower edge collider missing.");
        var filter = new ContactFilter2D();
        filter.SetLayerMask(LayerMask.GetMask("obstacle"));
        filter.useTriggers = false;
        var hits = new RaycastHit2D[4];
        foreach (var direction in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
            if (Physics2D.Raycast(new Vector2(0, -1), direction, filter, hits, 20) == 0)
                throw new InvalidOperationException("Missing collision boundary: " + direction);
        float widthRatio = 14f / (2 * camera.orthographicSize * 16 / 9);
        if (Mathf.Abs(widthRatio - .5f) > .02f) throw new InvalidOperationException("Unexpected camera framing.");
    }

    static void RenderPreview(Camera camera)
    {
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        var target = new RenderTexture(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();
            File.WriteAllBytes(".utmp/room01-preview.png", image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(image);
        }
    }
}
