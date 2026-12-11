using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class CasaBuilder
{
    const string Source = "Assets/Scenes/SampleScene.unity";
    const string Target = "Assets/Scenes/CasaAmueblada.unity";
    const string Folder = "Assets/CasaAmueblada";
    const string Models = "Assets/Models/Exportacion_Unity/";
    const float Floor = .5f, Ceiling = 3.24f;
    static Material plaster, trim, oak, dark, linen, sage, clay, glass;

    public static void Build()
    {
        if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source)) throw new Exception("Falta SampleScene");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Target) && !Environment.GetCommandLineArgs().Contains("-regenerarCasa"))
            throw new Exception("CasaAmueblada ya existe");
        var scene = EditorSceneManager.OpenScene(Source);
        if (!EditorSceneManager.SaveScene(scene, Target, true)) throw new Exception("No se pudo duplicar la escena");
        scene = EditorSceneManager.OpenScene(Target);
        var roots = scene.GetRootGameObjects().ToDictionary(x => x.name);
        var player = roots["Capsule"].GetComponent<script_Moves>();
        var view = player.GetComponentInChildren<Camera>();
        var sourceWall = roots["Cube (2)"];
        var art = sourceWall.transform.Find("Cube (8)");
        var originalSwitch = roots["apagador"].GetComponent<lightSwitch>();
        var floor = roots["Cube"].transform;
        var lights = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Light>(true)).ToArray();
        var suns = lights.Where(l => l.type == LightType.Directional).ToArray();

        var shell = Group("Casa · arquitectura");
        var furniture = Group("Casa · muebles");
        var outdoors = Group("Exterior · jardín y cochera");
        var details = Group("Casa · iluminación e interacciones");
        var previous = Group("Elementos originales sustituidos");
        previous.gameObject.SetActive(false);
        MakeMaterials();
        floor.name = "Piso de madera original";
        floor.SetParent(shell);
        floor.position = new Vector3(10, Floor - .1f, -3);
        floor.localScale = new Vector3(20, .2f, 10);
        var floorMat = floor.GetComponent<Renderer>().sharedMaterial;
        if (floorMat)
        {
            var tuned = new Material(floorMat) { name = "Piso de madera · escala interior" };
            tuned.SetTextureScale("_BaseMap", new Vector2(8, 4));
            floor.GetComponent<Renderer>().sharedMaterial = SaveMaterial(tuned, "PisoInterior");
        }
        if (art)
        {
            art.SetParent(furniture, false); art.position = new Vector3(5.65f, 2.06f, -7.79f);
            art.rotation = Quaternion.identity; art.localScale = new Vector3(2.35f, 1.25f, .055f);
            var collider = art.GetComponent<Collider>(); if (collider) Object.DestroyImmediate(collider);
        }
        sourceWall.transform.SetParent(previous);
        roots["Comedor"].transform.SetParent(previous);
        roots["Cube (1)"].transform.SetParent(previous);
        if (roots.TryGetValue("Audio Source", out var oldAudio)) oldAudio.transform.SetParent(previous);

        // Perímetro existente. Los muros se montan por tramos para que los huecos
        // de la puerta y ventanas existan tanto en el render como en física.
        Box(shell, "Muro oeste", 0, 1.87f, -3, .24f, 2.74f, 10, plaster);
        Box(shell, "Muro este", 20, 1.87f, -3, .24f, 2.74f, 10, plaster);
        FrontWall(shell, -8, new[] { (1.55f, 3.9f, 1.32f, 2.64f), (10.95f, 14.2f, 1.28f, 2.65f) });
        FrontWall(shell, 2, new[] { (3f, 6f, 1.26f, 2.68f), (8.75f, 10.35f, Floor, 2.80f), (13f, 16.8f, 1.28f, 2.65f) });
        Box(shell, "Cubierta con alero", 10, Ceiling + .10f, -3, 20.65f, .20f, 10.65f, trim);
        Box(shell, "Borde frontal de cubierta", 10, 3.37f, 2.38f, 20.85f, .14f, .17f, dark, false);
        Box(shell, "División del vestíbulo", 11.55f, 1.87f, .78f, .19f, 2.74f, 2.35f, plaster);
        Box(shell, "Remate de división", 11.55f, 1.88f, -.40f, .23f, 2.72f, .10f, oak, false);
        BuildDoor(shell);

        var dining = PlaceModel("Comedor", furniture, new Vector3(14.9f, Floor, -4.9f), 0f, .76f, 1);
        var table = dining.GetComponentsInChildren<MeshRenderer>().Single(x => x.name == "Box001");
        var tabletop = table.bounds;
        DressTable(furniture, tabletop);
        BuildLounge(furniture);
        BuildYard(outdoors);
        var car = PlaceModel("Beetle", outdoors, new Vector3(17.5f, Floor, 7.3f), 0, 4.53f, 0);
        var carBox = BoundsOf(car);
        carBox.size = new Vector3(carBox.size.x * .94f, carBox.size.y * .91f, carBox.size.z * .96f);
        WorldCollider(car.transform, "Colisión Beetle", carBox);

        ColorUtility.TryParseHtmlString("#898f93", out var ambient);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        if (suns.Length > 0)
        {
            var sun = suns[0]; sun.name = "Sol · luz exterior"; sun.intensity = 1.32f;
            sun.color = new Color(1f, .94f, .81f); sun.shadows = LightShadows.Soft; sun.shadowStrength = .78f;
            sun.transform.rotation = Quaternion.Euler(40, -40, 0); RenderSettings.sun = sun;
            foreach (var extra in suns.Skip(1)) extra.enabled = false;
        }
        var controlled = new List<GameObject>();
        controlled.Add(Pendant(details, 14.9f, -4.9f, "Comedor"));
        controlled.Add(Pendant(details, 5.1f, -4.55f, "Sala"));
        controlled.Add(Lamp(details, "Luz de entrada", new Vector3(9.6f, 2.78f, -.15f), 4.4f, 2f));
        Lamp(details, "Luz del porche", new Vector3(8.40f, 2.62f, 2.2f), 3.2f, 1.05f);
        SetSwitch(originalSwitch, details, controlled);
        SetPlayer(player, view);
        Speaker(details, player.GetComponent<CasaInteraccion>());
        Mirror(details, view);

        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("No se pudo guardar CasaAmueblada");
        var entries = EditorBuildSettings.scenes.Where(s => s.path != Target).ToList();
        entries.Insert(0, new EditorBuildSettingsScene(Target, true));
        EditorBuildSettings.scenes = entries.ToArray();
        Debug.Log($"CASA GUARDADA: {Target}; URP={GraphicsSettings.currentRenderPipeline}; mesa {tabletop.size}; Beetle {carBox.size}");
    }

    static Transform Group(string name, Transform parent = null)
    {
        var result = new GameObject(name).transform;
        if (parent) result.SetParent(parent, false);
        return result;
    }

    static Material SaveMaterial(Material mat, string name)
    {
        var path = $"{Folder}/Materiales/{name}.mat";
        var current = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (current) { EditorUtility.CopySerialized(mat, current); Object.DestroyImmediate(mat); return current; }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static Material Lit(string name, string hex, float smoothness = .25f)
    {
        ColorUtility.TryParseHtmlString(hex, out var rgb);
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        material.SetColor("_BaseColor", rgb); material.SetFloat("_Smoothness", smoothness);
        return SaveMaterial(material, name);
    }

    static void MakeMaterials()
    {
        plaster = Lit("Yeso marfil", "#dfd6c7"); trim = Lit("Moldura blanca", "#f4eee2");
        oak = Lit("Roble miel", "#9a633d"); dark = Lit("Grafito", "#313e41");
        linen = Lit("Lino arena", "#c6bba5", .08f); sage = Lit("Verde salvia", "#536a5f", .16f);
        clay = Lit("Terracota", "#b0654a"); glass = Lit("Vidrio de ventana", "#a9d4dd77", .88f);
        Transparent(glass, 3000);
        EditorUtility.SetDirty(glass);
    }

    static void Transparent(Material mat, int queue)
    {
        mat.SetFloat("_Surface", 1); mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); mat.SetFloat("_ZWrite", 0);
        mat.SetOverrideTag("RenderType", "Transparent"); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetShaderPassEnabled("ShadowCaster", false); mat.renderQueue = queue;
    }

    static GameObject Primitive(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 size, Material mat, bool solid)
    {
        var obj = GameObject.CreatePrimitive(type); obj.name = name;
        obj.transform.SetParent(parent, false); obj.transform.localPosition = pos; obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        if (!solid) Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    static GameObject Box(Transform p, string name, float x, float y, float z, float w, float h, float d, Material mat, bool solid = true) =>
        Primitive(p, PrimitiveType.Cube, name, new Vector3(x, y, z), new Vector3(w, h, d), mat, solid);

    static void FrontWall(Transform shell, float z, (float l, float r, float b, float t)[] openings)
    {
        float previous = .12f;
        foreach (var (l, r, b, t) in openings.Concat(new[] { (19.88f, 19.88f, Floor, Ceiling) }))
        {
            if (l > previous) Box(shell, "Muro · tramo", (l + previous) / 2, (Floor + Ceiling) / 2, z, l - previous, Ceiling - Floor, .24f, plaster);
            if (r > l)
            {
                if (b > Floor) Box(shell, "Antepecho", (l + r) / 2, (b + Floor) / 2, z, r - l, b - Floor, .24f, plaster);
                Box(shell, "Dintel", (l + r) / 2, (t + Ceiling) / 2, z, r - l, Ceiling - t, .24f, plaster);
                if (b > Floor) Window(shell, l, r, b, t, z);
            }
            previous = r;
        }
    }

    static void Window(Transform shell, float l, float r, float b, float t, float z)
    {
        var frame = Group("Ventana", shell);
        float w = r - l, h = t - b, x = (l + r) / 2, y = (b + t) / 2;
        Box(frame, "Cristal", x, y, z, w, h, .035f, glass);
        foreach (var side in new[] { l, x, r }) Box(frame, "Marco vertical", side, y, z, .08f, h + .07f, .115f, dark, false);
        foreach (var edge in new[] { b, t }) Box(frame, "Marco horizontal", x, edge, z, w + .08f, .08f, .115f, dark, false);
        Box(frame, "Alféizar", x, b - .055f, z, w + .22f, .10f, .38f, oak, false);
    }

    static AudioSource Sound(GameObject obj, string file, float range, float volume = .6f, bool loop = false)
    {
        var source = obj.AddComponent<AudioSource>(); source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/Audio/{file}.wav");
        if (!source.clip) throw new Exception("Falta AudioClip: " + file);
        source.playOnAwake = false; source.loop = loop; source.volume = volume;
        source.spatialBlend = 1f; source.dopplerLevel = 0; source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = .85f; source.maxDistance = range;
        return source;
    }

    static void BuildDoor(Transform shell)
    {
        var hinge = Group("Puerta principal", shell); hinge.localPosition = new Vector3(8.78f, Floor, 2);
        var door = Box(hinge, "Hoja de madera", .765f, 1.13f, 0, 1.53f, 2.25f, .09f, oak);
        Box(hinge, "Inset de la puerta", .765f, 1.28f, .055f, 1.23f, 1.61f, .035f, sage, false);
        foreach (var z in new[] { -.087f, .087f }) Box(hinge, "Manija", 1.31f, 1.05f, z, .16f, .045f, .07f, dark, false);
        foreach (var x in new[] { 8.75f, 10.35f }) Box(shell, "Jamba", x, 1.65f, 2, .09f, 2.3f, .29f, dark, false);
        var action = hinge.gameObject.AddComponent<CasaInteractuable>(); action.tipo = CasaInteractuable.Tipo.Puerta;
        action.bisagra = hinge; action.audioObjeto = Sound(hinge.gameObject, "Puerta", 6, .45f); action.cierre = action.audioObjeto.clip;
    }

    static Bounds BoundsOf(GameObject obj)
    {
        var mesh = obj.GetComponentsInChildren<MeshRenderer>();
        if (mesh.Length == 0) throw new Exception("Modelo sin mallas: " + obj.name);
        var bounds = mesh[0].bounds;
        foreach (var r in mesh.Skip(1)) bounds.Encapsulate(r.bounds);
        return bounds;
    }

    static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}{name}/{name}.fbx")
        ?? throw new Exception("Falta FBX " + name);

    static GameObject PlaceModel(string name, Transform parent, Vector3 at, float yaw, float target, int axis)
    {
        var root = Group(name + " · modelo", parent);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(Model(name), root);
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>()) ApplyMaterials(name, renderer);
        if (name == "Comedor")
        {
            var mesh = model.GetComponentsInChildren<MeshFilter>().Single(m => m.name == "Box001");
            var vs = mesh.sharedMesh.vertices;
            var ids = mesh.sharedMesh.triangles;
            var best = 0f; var up = Vector3.up;
            for (int i = 0; i < ids.Length; i += 3)
            {
                var normal = Vector3.Cross(mesh.transform.TransformVector(vs[ids[i+1]]-vs[ids[i]]), mesh.transform.TransformVector(vs[ids[i+2]]-vs[ids[i]]));
                if (normal.normalized.y > .94f && normal.sqrMagnitude > best) { best = normal.sqrMagnitude; up = normal.normalized; }
            }
            root.rotation = Quaternion.FromToRotation(up, Vector3.up);
            var table = mesh.GetComponent<Renderer>();
            root.localScale *= target / table.bounds.size.y;
        }
        else root.localScale *= target / BoundsOf(root.gameObject).size[axis];
        root.rotation = Quaternion.Euler(0, yaw, 0) * root.rotation;
        Ground(root, at);
        if (name == "Comedor")
            foreach (var m in model.GetComponentsInChildren<MeshFilter>())
                if (m.name == "Box001") m.gameObject.AddComponent<MeshCollider>().sharedMesh = m.sharedMesh;
                else {
                    var box = m.gameObject.AddComponent<BoxCollider>(); box.center = m.sharedMesh.bounds.center; box.size = m.sharedMesh.bounds.size;
                }
        return root.gameObject;
    }

    static void Ground(Transform root, Vector3 at)
    {
        var b = BoundsOf(root.gameObject);
        root.position += at - new Vector3(b.center.x, b.min.y, b.center.z);
    }

    static void WorldCollider(Transform parent, string name, Bounds b)
    {
        var obj = Group(name);
        obj.position = b.center; obj.gameObject.AddComponent<BoxCollider>().size = b.size;
        obj.SetParent(parent, true);
    }

    static void ApplyMaterials(string model, MeshRenderer renderer)
    {
        var materials = renderer.sharedMaterials;
        for (int i = 0; i < materials.Length; i++)
        {
            var src = materials[i]; if (!src) continue;
            var key = model + "_" + src.name.Replace('/', '_').Replace(':', '_');
            var material = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/Materiales/{key}.mat");
            if (!material)
            {
                var color = src.color;
                var tex = src.mainTexture;
                if (model == "Comedor") tex = Texture(model, "madera-textura-maicra.png");
                if (model == "Vajilla")
                {
                    if (src.name.StartsWith("03")) tex = Texture(model, "textura-taza.png");
                    if (src.name.StartsWith("07")) tex = Texture(model, "cristal.png");
                    if (src.name.StartsWith("08")) tex = Texture(model, "plato.png");
                }
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = src.name };
                bool crystal = model == "Vajilla" && src.name.StartsWith("07");
                if (crystal) { color.a = Mathf.Clamp(color.a, .45f, .70f); Transparent(material, 3001); }
                material.SetColor("_BaseColor", color);
                if (tex) material.SetTexture("_BaseMap", tex);
                material.SetFloat("_Smoothness", crystal ? .87f : model == "Beetle" ? .48f : .32f);
                material = SaveMaterial(material, key);
            }
            materials[i] = material;
        }
        renderer.sharedMaterials = materials;
    }

    static Texture Texture(string model, string file) => AssetDatabase.LoadAssetAtPath<Texture>($"{Models}{model}/Texturas/{file}");

    static void DressTable(Transform parent, Bounds table)
    {
        var collection = Group("Vajilla · mesa servida", parent);
        var prefab = (GameObject)PrefabUtility.InstantiatePrefab(Model("Vajilla"));
        var pieces = prefab.GetComponentsInChildren<MeshRenderer>().ToDictionary(r => r.name, r => r.gameObject);
        PrefabUtility.UnpackPrefabInstance(prefab, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var c = table.center; float y = table.max.y;
        var cup = Group("Taza con asa", collection);
        pieces["Line002"].transform.SetParent(cup, true); pieces["Line006"].transform.SetParent(cup, true);
        var arrangement = new[] {
            ("Line005", "Plato", -.105f, -.44f, .265f), ("Line003", "Cuenco", .105f, .40f, .21f),
            ("Line001", "Vaso bajo", .19f, -.51f, .087f), ("Line004", "Vaso alto", -.175f, .49f, .08f),
            ("Line007", "Botella", .15f, .05f, .30f)
        };
        foreach (var (id, name, dx, dz, size) in arrangement)
        {
            var p = Group(name, collection);
            pieces[id].transform.SetParent(p, true);
            var b = BoundsOf(p.gameObject);
            p.localScale = Vector3.one * (size / (id == "Line007" ? b.size.y : Mathf.Max(b.size.x, b.size.z)));
            Ground(p, new Vector3(c.x + dx, y + .006f, c.z + dz));
        }
        var cupBounds = BoundsOf(cup.gameObject);
        cup.localScale = Vector3.one * (.105f / cupBounds.size.y);
        Ground(cup, new Vector3(c.x - .16f, y + .006f, c.z - .16f));
        foreach (var r in collection.GetComponentsInChildren<MeshRenderer>()) ApplyMaterials("Vajilla", r);
        Object.DestroyImmediate(prefab);
    }

    static void BuildLounge(Transform furniture)
    {
        var living = Group("Sala · sofá y mesa baja", furniture);
        Box(living, "Alfombra", 5.35f, Floor+.011f, -4.45f, 4.65f, .02f, 3.45f, sage, false);
        Box(living, "Sofá · base", 5.35f, .72f, -6.34f, 3.04f, .44f, 1.06f, oak);
        Box(living, "Sofá · respaldo", 5.35f, 1.09f, -6.80f, 3.04f, .73f, .24f, linen);
        for (int i = -1; i <= 1; i++)
        {
            Box(living, "Cojín de asiento", 5.35f + i * .87f, 1.00f, -6.29f, .84f, .17f, .76f, linen);
            var cushion = Box(living, "Cojín decorativo", 5.35f + i * .79f, 1.23f, -6.61f, .50f, .43f, .17f, i == 0 ? clay : sage, false);
            cushion.transform.localRotation = Quaternion.Euler(-12, 0, i * 9);
        }
        foreach (int s in new[] { -1, 1 }) Box(living, "Brazo", 5.35f+s*1.435f, 1.04f, -6.34f, .17f, .37f, 1.05f, linen);
        Box(living, "Mesa baja · tablero", 5.35f, .93f, -4.53f, 1.58f, .075f, .84f, oak);
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
            Box(living, "Mesa baja · pata", 5.35f+sx*.65f, .70f, -4.53f+sz*.30f, .085f, .4f, .085f, dark);
        Box(living, "Libro", 5.04f, .996f, -4.55f, .28f, .042f, .21f, clay, false);
        Box(living, "Libro", 5.06f, 1.034f, -4.56f, .24f, .03f, .18f, linen, false);
        Plant(living, 2.22f, -6.69f);
        Plant(furniture, 18.48f, -6.88f);
        Box(furniture, "Consola del vestíbulo", 12.11f, .94f, -.08f, .80f, .88f, 1.30f, oak);
        Box(furniture, "Cubierta de consola", 12.11f, 1.40f, -.08f, .87f, .06f, 1.36f, dark);
    }

    static void Plant(Transform parent, float x, float z)
    {
        var p = Group("Maceta", parent); p.localPosition = new Vector3(x, Floor, z);
        Primitive(p, PrimitiveType.Cylinder, "Tiesto", new Vector3(0,.21f,0), new Vector3(.4f,.21f,.4f), clay, true);
        for (int i = 0; i < 7; i++)
        {
            float a = 2.399f*i;
            var leaf = Primitive(p, PrimitiveType.Sphere, "Hoja", new Vector3(.15f*Mathf.Cos(a), .53f + .08f*(i%3), .15f*Mathf.Sin(a)), new Vector3(.22f,.48f,.13f), sage, false);
            leaf.transform.localRotation = Quaternion.Euler(24, i*137.5f, 19);
        }
    }

    static void BuildYard(Transform exterior)
    {
        var grass = Lit("Jardín", "#687457", .08f);
        var concrete = Lit("Hormigón exterior", "#9b9990", .08f);
        Box(exterior, "Terreno", 10, .25f, 1, 34, .36f, 28, grass);
        Box(exterior, "Cochera", 17.5f, .46f, 7.3f, 6.28f, .08f, 4.65f, concrete);
        Box(exterior, "Entrada peatonal", 9.55f, .46f, 6.60f, 2.03f, .08f, 9.1f, concrete);
        Box(exterior, "Paso hacia la cochera", 12.50f, .454f, 5.61f, 5.0f, .068f, 1.16f, concrete);
        for (int x = 0; x < 6; x++) Box(exterior, "Junta de pavimento", 9.55f, .501f, 3.1f + x*1.3f, 2.02f, .002f, .014f, dark, false);
        Box(exterior, "Estacionamiento · marca", 17.5f, .501f, 5.17f, 5.75f, .002f, .07f, trim, false);
        Box(exterior, "Estacionamiento · marca", 17.5f, .501f, 9.43f, 5.75f, .002f, .07f, trim, false);
        for (int i = 0; i < 5; i++) Plant(exterior, 1.9f + i*1.17f, 2.78f);
        for (int i = 0; i < 3; i++) Plant(exterior, 12.1f + i*1.1f, 2.69f);
        var boundary = Group("Perímetro transitable", exterior);
        foreach (int sign in new[] {-1,1})
        {
            foreach (var edge in new[] { (new Vector3(10 + sign*16.85f, 1.4f, 1), new Vector3(.2f,2.2f,28)),
                                          (new Vector3(10,1.4f,1+sign*13.85f),new Vector3(34,2.2f,.2f)) })
            {
                var stop = Group("Límite", boundary); stop.position = edge.Item1;
                stop.gameObject.AddComponent<BoxCollider>().size = edge.Item2;
            }
        }
    }

    static GameObject Lamp(Transform p, string name, Vector3 position, float range, float intensity)
    {
        var node = Group(name, p); node.localPosition = position;
        var light = node.gameObject.AddComponent<Light>(); light.type = LightType.Point;
        light.color = new Color(1f, .84f, .67f); light.range = range; light.intensity = intensity;
        light.shadows = LightShadows.None;
        return node.gameObject;
    }

    static GameObject Pendant(Transform parent, float x, float z, string name)
    {
        Box(parent, "Cable · " + name, x, 3.08f, z, .025f, .30f, .025f, dark, false);
        Primitive(parent, PrimitiveType.Cylinder, "Pantalla · " + name, new Vector3(x,2.91f,z), new Vector3(.48f,.082f,.48f), dark, false);
        Primitive(parent, PrimitiveType.Cylinder, "Difusor · " + name, new Vector3(x,2.82f,z), new Vector3(.39f,.018f,.39f), trim, false);
        return Lamp(parent, "Luz · " + name, new Vector3(x,2.72f,z), 7.8f, 3.35f);
    }

    static void SetSwitch(lightSwitch original, Transform parent, List<GameObject> lights)
    {
        var obj = original.gameObject;
        obj.transform.SetParent(parent, false); obj.name = "Apagador";
        obj.transform.SetPositionAndRotation(new Vector3(10.69f, 1.60f, 1.826f), Quaternion.identity);
        obj.transform.localScale = Vector3.one;
        foreach (var r in obj.GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (var collider in obj.GetComponentsInChildren<Collider>()) collider.enabled = false;
        var plate = Box(obj.transform, "Placa", 0, 0, 0, .135f, .21f, .045f, trim);
        Box(obj.transform, "Tecla", 0, 0, -.035f, .07f, .10f, .026f, dark, false);
        original.Configure(lights, Sound(obj, "Apagador", 5, .66f));
        var action = obj.AddComponent<CasaInteractuable>(); action.tipo = CasaInteractuable.Tipo.Apagador; action.apagador = original;
    }

    static void SetPlayer(script_Moves player, Camera view)
    {
        player.gameObject.name = "Jugador";
        player.transform.position = new Vector3(9.60f, Floor + .035f, -.95f);
        player.transform.rotation = Quaternion.Euler(0, 124, 0);
        player.gameObject.layer = 2; // Ignore Raycast evita apuntarse a sí mismo.
        var c = player.GetComponent<CharacterController>();
        c.height = 1.76f; c.radius = .28f; c.center = new Vector3(0,.88f,0);
        c.stepOffset = .26f; c.skinWidth = .035f; c.minMoveDistance = 0;
        foreach (var other in player.GetComponents<Collider>().Where(item => item != c)) other.enabled = false;
        foreach (var rb in player.GetComponents<Rigidbody>()) Object.DestroyImmediate(rb);
        foreach (var r in player.GetComponentsInChildren<Renderer>()) r.enabled = false;
        view.transform.localPosition = new Vector3(0,1.62f,0); view.transform.localRotation = Quaternion.identity;
        view.nearClipPlane = .045f; view.farClipPlane = 95; view.fieldOfView = 64;
        var data = new SerializedObject(player); data.FindProperty("speed").floatValue = 2.9f;
        data.FindProperty("rotSpeed").floatValue = .12f; data.FindProperty("camera").objectReferenceValue = view.transform;
        data.ApplyModifiedPropertiesWithoutUndo();
        player.footsteps = Sound(player.gameObject, "Paso", 4, .56f);
        player.gameObject.AddComponent<CasaInteraccion>().vista = view;
    }

    static void Speaker(Transform parent, CasaInteraccion player)
    {
        var p = Group("Bocina", parent); p.position = new Vector3(12.12f, 1.43f, .11f);
        Box(p, "Carcasa", 0,.19f,0,.30f,.38f,.19f,dark);
        foreach (var y in new[] { .116f, .254f })
        {
            var cone = Primitive(p, PrimitiveType.Cylinder, "Cono", new Vector3(.148f,y,0), new Vector3(.114f,.018f,.114f), linen, false);
            cone.transform.localRotation = Quaternion.Euler(0,0,90);
        }
        Box(p, "Indicador", .161f,.329f,0,.012f,.020f,.027f,clay,false);
        var source = Sound(p.gameObject, "Musica", 9f, .65f, true);
        var interact = p.gameObject.AddComponent<CasaInteractuable>();
        interact.tipo = CasaInteractuable.Tipo.Bocina; interact.audioObjeto = source;
        var trigger = Group("Contacto de la bocina", p); trigger.localPosition = new Vector3(.63f,-.51f,0);
        var zone = trigger.gameObject.AddComponent<BoxCollider>(); zone.isTrigger = true; zone.size = new Vector3(.90f,1.8f,1.0f);
        var rb = trigger.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        player.bocina = interact; player.contactoBocina = zone;
    }

    static void Mirror(Transform parent, Camera view)
    {
        var root = Group("Espejo del vestíbulo", parent);
        root.position = new Vector3(11.433f,1.89f,.64f); root.rotation = Quaternion.Euler(0,-90,0);
        Box(root,"Marco",0,0,0,1.23f,1.48f,.045f,oak,false);
        var mat = SaveMaterial(new Material(Shader.Find("Casa/Espejo")), "EspejoPlano");
        var panel = Primitive(root, PrimitiveType.Quad, "Superficie reflectante", new Vector3(0,0,.028f), new Vector3(1.11f,1.36f,1), mat, false);
        panel.transform.localRotation = Quaternion.Euler(0,180,0);
        // El Quad de Unity tiene la cara visible hacia -Z. El plano y su normal
        // apuntan al vestíbulo, independientemente de la orientación del Quad.
        panel.layer = 31;
        var reflect = panel.AddComponent<CasaEspejo>(); reflect.jugador = view;
    }
}
