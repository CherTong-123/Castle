using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Editor-only baking: the saved scene contains normal editable Tilemaps.
[InitializeOnLoad]
public static class SketchTilemapLayout
{
    const string Request = ".utmp/build-sketch-tiles.request";
    static SketchTilemapLayout() { EditorApplication.delayCall += RunRequest; }
    static void RunRequest()
    {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Build(); }
        catch (Exception e) { File.WriteAllText(".utmp/sketch-tiles-result.txt",e.ToString()); Debug.LogException(e); }
    }

    [MenuItem("Tools/Level/Build Sketch Tilemap Layout")]
    public static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity") throw new InvalidOperationException("Open SampleScene first.");
        if (GameObject.Find("Sketch Layout Portals") != null) throw new InvalidOperationException("Layout already exists; edit the saved Tilemaps directly.");
        var grid = UnityEngine.Object.FindObjectOfType<Grid>();
        if (grid == null) grid = new GameObject("Grid",typeof(Grid)).GetComponent<Grid>();
        var floorMap = grid.GetComponentInChildren<Tilemap>();
        if (floorMap == null) floorMap = NewMap("Floor",grid.transform,-20);
        if (floorMap.GetUsedTilesCount() != 0) throw new InvalidOperationException("Existing Tilemap contains painted tiles; preserve it before rebuilding.");
        Undo.RecordObject(floorMap.gameObject,"Name floor Tilemap");
        floorMap.gameObject.name="Floor";
        floorMap.GetComponent<TilemapRenderer>().sortingOrder=-20;

        var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/GameScene/Floor.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        if (sprites.Length != 4) throw new InvalidOperationException("Expected the four existing Floor slices.");
        var floorTiles = new RuleTile[4];
        for(int i=0;i<4;i++)
        {
            string path=i==0 ? "Assets/Tiles/Floor.asset" : "Assets/Tiles/Floor_"+i+".asset";
            var tile=AssetDatabase.LoadAssetAtPath<RuleTile>(path);
            if(tile==null) { tile=ScriptableObject.CreateInstance<RuleTile>(); AssetDatabase.CreateAsset(tile,path); }
            Undo.RecordObject(tile,"Configure floor tile");
            tile.m_DefaultSprite=sprites[i];
            tile.m_DefaultColliderType=Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            floorTiles[i]=tile;
        }
        // Reassemble the original 2x2 design: 0/1 above 2/3.
        Undo.RecordObject(floorMap,"Paint continuous floor");
        for(int x=-12;x<12;x++) for(int y=-6;y<3;y++)
        {
            int col=(x+12)%2;
            int row=(y+6)%2==0 ? 2 : 0;
            floorMap.SetTile(new Vector3Int(x,y,0),floorTiles[row+col]);
        }

        var wallSprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/GameScene/Wall.png");
        if(wallSprite==null) throw new InvalidOperationException("Missing Wall sprite.");
        var wallTile=ScriptableObject.CreateInstance<Tile>();
        wallTile.sprite=wallSprite;
        wallTile.colliderType=Tile.ColliderType.Grid;
        wallTile.transform=Matrix4x4.Scale(new Vector3(1/wallSprite.bounds.size.x,1/wallSprite.bounds.size.y,1));
        const string wallPath="Assets/Tiles/Wall.asset";
        if(AssetDatabase.LoadMainAssetAtPath(wallPath)!=null) throw new InvalidOperationException("Wall asset already exists.");
        AssetDatabase.CreateAsset(wallTile,wallPath);
        var wallMap=NewMap("Wall",grid.transform,-10);
        wallMap.gameObject.layer=LayerMask.NameToLayer("obstacle");
        for (int y = -7; y < 5; y++)
            for (int x = -13; x <= 12; x++)
                if (y >= 3 || y == -7 || x == -13 || x == 12)
                    wallMap.SetTile(new Vector3Int(x, y, 0), wallTile);
        var wallCollider=wallMap.gameObject.AddComponent<TilemapCollider2D>();
        wallCollider.ProcessTilemapChanges();

        var bounds=new GameObject("Floor Bounds (collision only)");
        bounds.transform.SetParent(grid.transform,false);
        bounds.layer=LayerMask.NameToLayer("obstacle");
        Boundary(bounds,new Vector2(-12.5f,-1.5f),new Vector2(1,9));
        Boundary(bounds,new Vector2(12.5f,-1.5f),new Vector2(1,9));
        Boundary(bounds,new Vector2(0,-6.5f),new Vector2(26,1));

        var portal=GameObject.Find("Portal");
        if(portal==null) throw new InvalidOperationException("Missing existing Portal.");
        var portals=new GameObject("Sketch Layout Portals");
        for(int row=0;row<2;row++) for(int col=0;col<5;col++)
        {
            var go=row==0 && col==0 ? portal : UnityEngine.Object.Instantiate(portal);
            Undo.RecordObject(go.transform,"Place portal");
            go.transform.SetParent(portals.transform,true);
            go.name=row==0 && col==0 ? "Portal" : "Portal "+(row==0 ? "Upper " : "Lower ")+(col+1);
            go.transform.position=new Vector3(-9.5f+col*5f,row==0 ? 2.5f : -4.5f,0);
            var renderer=go.GetComponent<SpriteRenderer>();
            float scale=1.8f/renderer.sprite.bounds.size.x;
            go.transform.localScale=Vector3.one*scale;
            renderer.sortingOrder=2;
            var trigger=go.GetComponent<CircleCollider2D>();
            trigger.isTrigger=true;
            trigger.radius=.4f/scale;
        }

        // Fit the existing one-unit movement grid, without changing movement code.
        var player=GameObject.Find("Player");
        var playerCollider=player.GetComponent<BoxCollider2D>();
        Undo.RecordObject(playerCollider,"Fit collider inside movement cell");
        playerCollider.size=new Vector2(.8f,.8f);
        // A one-cell NPC trigger no longer reaches an adjacent .8-cell player.
        // Keep interaction working after fitting the player to the movement grid.
        foreach(var npc in UnityEngine.Object.FindObjectsOfType<Npc>())
            foreach(var trigger in npc.GetComponentsInChildren<BoxCollider2D>())
                if(trigger.isTrigger)
                {
                    Undo.RecordObject(trigger,"Keep adjacent NPC dialogue reachable");
                    trigger.size=Vector2.Max(trigger.size,new Vector2(1.6f,1.6f));
                }
        var camera=Camera.main;
        Undo.RecordObject(camera,"Frame sketch layout");
        Undo.RecordObject(camera.transform, "Center sketch layout");
        wallMap.CompressBounds();
        var boundsInCells = wallMap.cellBounds;
        var min = wallMap.CellToWorld(boundsInCells.min);
        var max = wallMap.CellToWorld(boundsInCells.max);
        var roomBounds = new Bounds((min + max) * 0.5f, max - min);
        camera.transform.position = new Vector3(roomBounds.center.x, roomBounds.center.y, camera.transform.position.z);
        camera.orthographicSize=7.5f;
        camera.backgroundColor=new Color(.12f,.15f,.18f);
        CreatePalette(floorTiles,wallTile);
        AssetDatabase.SaveAssets();
        Physics2D.SyncTransforms();
        Validate(floorMap,wallMap,portals,player);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject=grid.gameObject;
        SceneView.lastActiveSceneView?.Frame(roomBounds, false);
        File.WriteAllText(".utmp/sketch-tiles-result.txt","PASS: 216 floor cells, 96 wall cells and 10 reachable portal triggers. Scene and Tile Palette saved.");
        Debug.Log("Sketch Tilemap layout saved with perimeter walls and two rows of five portals.");
    }

    static Tilemap NewMap(string name,Transform parent,int order)
    {
        var go=new GameObject(name,typeof(Tilemap),typeof(TilemapRenderer));
        go.transform.SetParent(parent,false);
        go.GetComponent<TilemapRenderer>().sortingOrder=order;
        return go.GetComponent<Tilemap>();
    }
    static void Boundary(GameObject go,Vector2 offset,Vector2 size)
    {
        var c=go.AddComponent<BoxCollider2D>(); c.offset=offset; c.size=size;
    }
    static void CreatePalette(RuleTile[] floor,Tile wall)
    {
        const string path="Assets/Tiles/Scene Palette.prefab";
        if(AssetDatabase.LoadMainAssetAtPath(path)!=null) return;
        var palette=GridPaletteUtility.CreateNewPalette("Assets/Tiles","Scene Palette",GridLayout.CellLayout.Rectangle,GridPalette.CellSizing.Manual,Vector3.one,GridLayout.CellSwizzle.XYZ);
        var contents=PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(palette));
        try
        {
            var map=contents.GetComponentInChildren<Tilemap>();
            map.SetTile(new Vector3Int(0,1,0),floor[0]); map.SetTile(new Vector3Int(1,1,0),floor[1]);
            map.SetTile(new Vector3Int(0,0,0),floor[2]); map.SetTile(new Vector3Int(1,0,0),floor[3]);
            map.SetTile(new Vector3Int(3,1,0),wall);
            PrefabUtility.SaveAsPrefabAsset(contents,path);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
    }
    static void Validate(Tilemap floor,Tilemap wall,GameObject portals,GameObject player)
    {
        if(portals.transform.childCount!=10) throw new InvalidOperationException("Expected ten portals.");
        var rb=player.GetComponent<Rigidbody2D>(); var original=rb.position;
        var filter=new ContactFilter2D(); filter.SetLayerMask(LayerMask.GetMask("obstacle")); filter.useTriggers=false;
        var hits=new RaycastHit2D[8];
        var visited=new System.Collections.Generic.HashSet<Vector3Int>();
        var queue=new System.Collections.Generic.Queue<Vector3Int>();
        var start=floor.WorldToCell(original); visited.Add(start); queue.Enqueue(start);
        try
        {
            while(queue.Count>0)
            {
                var cell=queue.Dequeue(); rb.position=floor.GetCellCenterWorld(cell); Physics2D.SyncTransforms();
                foreach(var direction in new[]{Vector3Int.up,Vector3Int.down,Vector3Int.left,Vector3Int.right})
                {
                    var next=cell+direction; bool hit=rb.Cast((Vector2)(Vector3)direction,filter,hits,1f)>0;
                    if(!floor.HasTile(next) && !hit) throw new InvalidOperationException("Unblocked floor edge: "+next);
                    if(!hit && floor.HasTile(next) && visited.Add(next)) queue.Enqueue(next);
                }
            }
            foreach(Transform portal in portals.transform)
            {
                if(!visited.Contains(floor.WorldToCell(portal.position))) throw new InvalidOperationException("Unreachable portal: "+portal.name);
                if(!portal.GetComponent<CircleCollider2D>().OverlapPoint(portal.position)) throw new InvalidOperationException("Portal trigger is not aligned.");
            }
            for (int y = -7; y < 5; y++)
                for (int x = -13; x <= 12; x++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    if (wall.HasTile(cell) == floor.HasTile(cell))
                        throw new InvalidOperationException("Gap or overlap at " + cell);
                }
        }
        finally { rb.position=original; Physics2D.SyncTransforms(); }
    }
}
