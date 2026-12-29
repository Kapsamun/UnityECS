using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ArenaBuilder
{
    [MenuItem("Tools/Построить арену (RPG Poly Pack)")]
    public static void BuildArena()
    {
        Scene mainScene = SceneManager.GetActiveScene();
        Scene subScene = default;

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene s = SceneManager.GetSceneAt(i);
            if (s.name.Contains("EntitiesSubScene") && s.isLoaded)
            {
                subScene = s;
                break;
            }
        }

        if (!subScene.IsValid())
        {
            EditorUtility.DisplayDialog(
                "Откройте EntitiesSubScene",
                "Пожалуйста, раскройте (откройте для редактирования) подсцену EntitiesSubScene в окне Hierarchy (поставьте на ней галочку Edit/Open), затем снова нажмите Tools -> Построить арену!",
                "Понятно"
            );
            return;
        }

        // Загружаем префабы из RPGPP_LT
        var grassPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RPGPP_LT/Prefabs/Nature/Terrain/rpgpp_lt_terrain_grass_01.prefab");
        var rock1 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RPGPP_LT/Prefabs/Nature/Rocks/rpgpp_lt_rock_01.prefab");
        var rock2 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RPGPP_LT/Prefabs/Nature/Rocks/rpgpp_lt_rock_02.prefab");
        var rock3 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RPGPP_LT/Prefabs/Nature/Rocks/rpgpp_lt_rock_03.prefab");
        var tree1 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RPGPP_LT/Prefabs/Nature/Vegetation/Trees/rpgpp_lt_tree_01.prefab");
        var tree2 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RPGPP_LT/Prefabs/Nature/Vegetation/Trees/rpgpp_lt_tree_02.prefab");
        var pine1 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RPGPP_LT/Prefabs/Nature/Vegetation/Trees/rpgpp_lt_tree_pine_01.prefab");
        var bush1 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RPGPP_LT/Prefabs/Nature/Vegetation/Bushes/rpgpp_lt_bush_01.prefab");
        var fence1 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RPGPP_LT/Prefabs/Exterior/Wood_path/rpgpp_lt_fence_wood_01a.prefab");
        var bld1 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RPGPP_LT/Prefabs/Buildings/Bld_closed/rpgpp_lt_building_01.prefab");
        var bld2 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RPGPP_LT/Prefabs/Buildings/Bld_closed/rpgpp_lt_building_02.prefab");
        var bld3 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RPGPP_LT/Prefabs/Buildings/Bld_closed/rpgpp_lt_building_03.prefab");

        if (grassPrefab == null || rock1 == null)
        {
            EditorUtility.DisplayDialog("Ошибка", "Не найдены префабы RPGPP_LT. Проверьте папку Assets/RPGPP_LT.", "OK");
            return;
        }

        // --- 1. ОФОРМЛЕНИЕ ОСНОВНОЙ СЦЕНЫ (Пол + Декорации по краям) ---
        GameObject oldPlane = GameObject.Find("Plane");
        if (oldPlane != null)
            oldPlane.SetActive(false);

        GameObject oldEnv = GameObject.Find("ArenaEnvironment");
        if (oldEnv != null)
            Object.DestroyImmediate(oldEnv);

        GameObject envRoot = new GameObject("ArenaEnvironment");
        SceneManager.MoveGameObjectToScene(envRoot, mainScene);

        // Определяем размер плитки земли и застилаем арену 80x80 м
        float tileSize = 10f;
        var tempTile = (GameObject)PrefabUtility.InstantiatePrefab(grassPrefab, mainScene);
        var tileRend = tempTile.GetComponentInChildren<Renderer>();
        if (tileRend != null && tileRend.bounds.size.x > 0.5f)
            tileSize = tileRend.bounds.size.x;
        Object.DestroyImmediate(tempTile);

        int tilesCount = Mathf.CeilToInt(80f / tileSize);
        float startOffset = -(tilesCount - 1) * tileSize * 0.5f;

        GameObject groundParent = new GameObject("GroundTiles");
        groundParent.transform.SetParent(envRoot.transform);

        for (int z = 0; z < tilesCount; z++)
        {
            for (int x = 0; x < tilesCount; x++)
            {
                var tile = (GameObject)PrefabUtility.InstantiatePrefab(grassPrefab, mainScene);
                tile.transform.SetParent(groundParent.transform);
                tile.transform.position = new Vector3(startOffset + x * tileSize, 0f, startOffset + z * tileSize);
            }
        }

        // Добавляем фоновый коллайдер пола под ногами на MainScene (на всякий случай)
        var floorColliderObj = new GameObject("VisualFloorCollider");
        floorColliderObj.transform.SetParent(envRoot.transform);
        var floorCol = floorColliderObj.AddComponent<BoxCollider>();
        floorCol.center = new Vector3(0f, -0.5f, 0f);
        floorCol.size = new Vector3(90f, 1f, 90f);

        // Декоративные здания и лес за пределами арены (радиус 33..42м)
        GameObject decorParent = new GameObject("OuterDecor");
        decorParent.transform.SetParent(envRoot.transform);

        GameObject[] buildings = { bld1, bld2, bld3 };
        for (int i = 0; i < 8; i++)
        {
            var bPrefab = buildings[i % buildings.Length];
            if (bPrefab == null) continue;
            float angle = i * (Mathf.PI * 2f / 8f);
            Vector3 pos = new Vector3(Mathf.Cos(angle) * 36f, 0f, Mathf.Sin(angle) * 36f);
            var bObj = (GameObject)PrefabUtility.InstantiatePrefab(bPrefab, mainScene);
            bObj.transform.SetParent(decorParent.transform);
            bObj.transform.position = pos;
            bObj.transform.LookAt(Vector3.zero);
        }

        GameObject[] trees = { tree1, tree2, pine1 };
        for (int i = 0; i < 36; i++)
        {
            var tPrefab = trees[i % trees.Length];
            if (tPrefab == null) continue;
            float angle = i * (Mathf.PI * 2f / 36f) + 0.1f;
            float dist = 32f + (i % 3) * 3.5f;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            var tObj = (GameObject)PrefabUtility.InstantiatePrefab(tPrefab, mainScene);
            tObj.transform.SetParent(decorParent.transform);
            tObj.transform.position = pos;
            tObj.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
            float scale = 1.1f + (i % 3) * 0.2f;
            tObj.transform.localScale = Vector3.one * scale;
        }

        if (bush1 != null)
        {
            for (int i = 0; i < 24; i++)
            {
                float angle = i * (Mathf.PI * 2f / 24f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * 30.5f, 0f, Mathf.Sin(angle) * 30.5f);
                var bush = (GameObject)PrefabUtility.InstantiatePrefab(bush1, mainScene);
                bush.transform.SetParent(decorParent.transform);
                bush.transform.position = pos;
                bush.transform.rotation = Quaternion.Euler(0f, i * 33f, 0f);
            }
        }

        // --- 2. ПРЕПЯТСТВИЯ И ГРАНИЦЫ В ENTITIESSUBSCENE (для FlowField и физики) ---
        GameObject[] rocks = { rock1, rock2, rock3 };
        var rootObjects = subScene.GetRootGameObjects();
        int rockIdx = 0;

        foreach (var obj in rootObjects)
        {
            if (obj.name == "Cube")
            {
                Vector3 pos = obj.transform.position;
                pos.y = 0f;
                var rPrefab = rocks[rockIdx % rocks.Length];
                rockIdx++;

                var rockObj = (GameObject)PrefabUtility.InstantiatePrefab(rPrefab, subScene);
                rockObj.name = $"Obstacle_Rock_{rockIdx}";
                rockObj.transform.position = pos;
                rockObj.transform.rotation = Quaternion.Euler(0f, rockIdx * 60f, 0f);
                rockObj.transform.localScale = Vector3.one * 1.4f;

                AddSolidBoxCollider(rockObj);
                Object.DestroyImmediate(obj);
            }
            else if (obj.name == "ArenaBorders")
            {
                Object.DestroyImmediate(obj);
            }
        }

        // Границы арены из заборов и камней на +-29м (чтобы нельзя было выйти с арены)
        GameObject bordersRoot = new GameObject("ArenaBorders");
        SceneManager.MoveGameObjectToScene(bordersRoot, subScene);

        if (fence1 != null)
        {
            float fenceStep = 4f;
            for (float p = -28f; p <= 28f; p += fenceStep)
            {
                CreateBorderFence(fence1, subScene, bordersRoot.transform, new Vector3(p, 0f, 29.5f), Quaternion.identity);
                CreateBorderFence(fence1, subScene, bordersRoot.transform, new Vector3(p, 0f, -29.5f), Quaternion.identity);
                CreateBorderFence(fence1, subScene, bordersRoot.transform, new Vector3(29.5f, 0f, p), Quaternion.Euler(0f, 90f, 0f));
                CreateBorderFence(fence1, subScene, bordersRoot.transform, new Vector3(-29.5f, 0f, p), Quaternion.Euler(0f, 90f, 0f));
            }
        }

        EditorSceneManager.MarkSceneDirty(mainScene);
        EditorSceneManager.MarkSceneDirty(subScene);

        EditorUtility.DisplayDialog(
            "Арена построена!",
            "1. Пол и внешнее окружение добавлены в MainScene.\n2. Кубы заменены на 3D-скалы с коллайдерами и добавлен забор по периметру в EntitiesSubScene.\n\nТеперь нажмите Ctrl+S и сделайте Rebake для EntitiesSubScene!",
            "Отлично"
        );
    }

    private static void CreateBorderFence(GameObject prefab, Scene subScene, Transform parent, Vector3 pos, Quaternion rot)
    {
        var f = (GameObject)PrefabUtility.InstantiatePrefab(prefab, subScene);
        f.transform.SetParent(parent);
        f.transform.position = pos;
        f.transform.rotation = rot;
        f.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
        AddSolidBoxCollider(f);
    }

    private static void AddSolidBoxCollider(GameObject go)
    {
        var col = go.GetComponent<BoxCollider>();
        if (col == null)
            col = go.AddComponent<BoxCollider>();

        col.isTrigger = false;

        var rend = go.GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            Bounds b = rend.bounds;
            col.center = go.transform.InverseTransformPoint(b.center);
            Vector3 lossy = go.transform.lossyScale;
            col.size = new Vector3(
                b.size.x / Mathf.Max(lossy.x, 0.01f),
                b.size.y / Mathf.Max(lossy.y, 0.01f),
                b.size.z / Mathf.Max(lossy.z, 0.01f)
            );
        }
    }
}