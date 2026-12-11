using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class CasaSmoke
{
    const string Active = "CasaSmoke.Active";
    const string Status = "CasaSmoke.Status";
    static IEnumerator routine;
    static CasaSmoke()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (!SessionState.GetBool(Active, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            { routine = Test(); EditorApplication.update += Tick; }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Active, false);
                EditorApplication.Exit(SessionState.GetInt(Status, 1));
            }
        };
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/CasaAmueblada.unity");
        SessionState.SetBool(Active, true); SessionState.SetInt(Status, 1);
        EditorApplication.EnterPlaymode();
    }

    public static void BuildAndRun()
    {
        CasaBuilder.Build();
        Run();
    }

    static void Must(bool pass, string msg)
    {
        if (!pass) throw new Exception(msg);
        Debug.Log("CASA OK · " + msg);
    }

    static void Tick()
    {
        try { if (routine.MoveNext()) return; SessionState.SetInt(Status, 0); }
        catch (Exception error) { Debug.LogException(error); SessionState.SetInt(Status, 1); }
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
    }

    static IEnumerator Test()
    {
        yield return null;
        var player = Object.FindAnyObjectByType<script_Moves>();
        var camera = player.GetComponentInChildren<Camera>();
        var switcher = Object.FindAnyObjectByType<lightSwitch>();
        var actions = Object.FindObjectsByType<CasaInteractuable>(FindObjectsSortMode.None);
        var speaker = actions.Single(x => x.tipo == CasaInteractuable.Tipo.Bocina);
        var door = actions.Single(x => x.tipo == CasaInteractuable.Tipo.Puerta);
        var trigger = player.GetComponent<CasaInteraccion>().contactoBocina;
        var reflective = Object.FindAnyObjectByType<CasaEspejo>();
        var comedor = GameObject.Find("Comedor · modelo");
        var vajilla = GameObject.Find("Vajilla · mesa servida");
        var beetle = GameObject.Find("Beetle · modelo");
        Must(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset, "URP activo");
        Must(comedor.GetComponentsInChildren<MeshRenderer>().Length == 33 && vajilla.GetComponentsInChildren<MeshRenderer>().Length == 7 && beetle.GetComponentsInChildren<MeshRenderer>().Length == 44, "33 mallas del comedor, 7 de la vajilla y 44 del Beetle");
        Must(new[] { comedor, vajilla, beetle }.SelectMany(g => g.GetComponentsInChildren<MeshRenderer>()).All(r => r.sharedMaterials.All(m => m && m.shader.name == "Universal Render Pipeline/Lit")), "Materiales de los tres modelos compatibles con URP");
        Must(new[] { comedor, vajilla }.All(g => g.GetComponentsInChildren<MeshRenderer>().Any(r => r.sharedMaterials.Any(m => m.mainTexture))), "Mapas de color presentes");
        var table = comedor.GetComponentsInChildren<Renderer>().Single(r => r.name == "Box001").bounds;
        foreach (Transform item in vajilla.transform)
        {
            var bounds = item.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a,b) => { a.Encapsulate(b); return a; });
            Must(bounds.min.y >= table.max.y - .011f && bounds.min.y < table.max.y + .025f && bounds.min.x >= table.min.x && bounds.max.x <= table.max.x && bounds.min.z >= table.min.z && bounds.max.z <= table.max.z,
                item.name + " sobre la mesa");
        }
        Must(Physics.Raycast(new Vector3(0,1.5f,-3), Vector3.right, 0.5f) || Physics.Raycast(new Vector3(-1,1.5f,-3), Vector3.right, 2f), "Muro con colisión");
        Must(beetle.GetComponentInChildren<BoxCollider>(), "Colisión del auto");
        player.transform.SetPositionAndRotation(new Vector3(9.55f,.52f,1.1f), Quaternion.identity);
        Physics.SyncTransforms();
        for (int i = 0; i < 45; i++) player.Step(Vector2.up, .02f);
        Must(player.transform.position.z < 1.99f, "La puerta cerrada detiene al jugador");
        door.Interactuar();
        for (int i = 0; i < 240 && Quaternion.Angle(Quaternion.identity, door.bisagra.localRotation) < 96; i++) yield return null;
        Physics.SyncTransforms();
        for (int i = 0; i < 75; i++) player.Step(Vector2.up, .02f);
        Must(player.transform.position.z > 3.0f && Mathf.Abs(player.transform.position.y - .5f) < .1f, "El jugador pasa al exterior por la puerta abierta");
        Must(switcher.IsOn, "Luces encendidas al comenzar");
        switcher.Toggle(); Must(!switcher.IsOn && !GameObject.Find("Luz · Comedor"), "Apagador apaga las lámparas interiores");
        yield return null;
        switcher.Toggle(); Must(switcher.IsOn && GameObject.Find("Luz · Comedor"), "Apagador vuelve a encender las lámparas");
        Must(speaker.audioObjeto.clip && speaker.audioObjeto.spatialBlend == 1 && speaker.audioObjeto.maxDistance > speaker.audioObjeto.minDistance, "AudioClip reemplazable y atenuación 3D configurados");
        player.transform.position = new Vector3(trigger.bounds.center.x, .53f, trigger.bounds.center.z);
        Physics.SyncTransforms();
        for (int i = 0; i < 60 && !speaker.Activo; i++) yield return null;
        Must(speaker.Activo, "La bocina se activa al entrar en contacto");
        yield return null;
        Must(speaker.audioObjeto.isPlaying, "Audio Source reproduce el AudioClip asignado");
        speaker.Interactuar(); Must(!speaker.Activo, "La bocina se pausa con la interacción");
        yield return null;
        Must(!speaker.audioObjeto.isPlaying, "Audio Source queda en pausa");
        speaker.PrimerContacto(); Must(!speaker.Activo, "El contacto posterior no reactiva la música");
        yield return null;
        speaker.Interactuar(); Must(speaker.Activo, "La bocina reanuda la música con la interacción");
        yield return null;
        Must(speaker.audioObjeto.isPlaying, "Audio Source vuelve a reproducir el clip");
        if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
        {
            player.transform.SetPositionAndRotation(new Vector3(9.75f,.52f,.64f), Quaternion.Euler(0,90,0));
            for (int i = 0; i < 12; i++) yield return null;
            Capture(camera, new Vector3(9.75f,2.14f,.64f), new Vector3(11.4f,1.95f,.64f), "Espejo");
            var surface = reflective.GetComponent<Renderer>();
            var block = new MaterialPropertyBlock(); surface.GetPropertyBlock(block);
            Must(block.GetTexture("_BaseMap") is RenderTexture rt && rt.IsCreated(), "Espejo genera su textura en tiempo real");
            Capture(camera, new Vector3(17.55f,2.27f,-1.15f), new Vector3(13.8f,1.6f,-5.1f), "Comedor");
            Capture(camera, new Vector3(8.95f,2.35f,-2.2f), new Vector3(4.4f,1.57f,-6f), "Sala");
            Capture(camera, new Vector3(21.3f,4.7f,11.6f), new Vector3(12.6f,1.6f,1.5f), "Exterior");
        }
        else Debug.Log("CASA INFO · espejo y render omitidos porque se inició sin GPU");
    }

    static void Capture(Camera reference, Vector3 from, Vector3 to, string name)
    {
        string dir = Path.Combine(Path.GetTempPath(), "CasaAmueblada-Vistas");
        Directory.CreateDirectory(dir);
        var camera = new GameObject("Vista de validación").AddComponent<Camera>();
        camera.CopyFrom(reference); camera.enabled = false; camera.aspect = 1.6f;
        camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        if (name == "Espejo") Object.FindAnyObjectByType<CasaEspejo>().jugador = camera;
        var target = RenderTexture.GetTemporary(1200, 750, 24);
        var previous = RenderTexture.active;
        RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
        RenderTexture.active = target;
        var picture = new Texture2D(1200, 750, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0,0,1200,750),0,0); picture.Apply();
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), picture.EncodeToPNG());
        if (name == "Espejo") Object.FindAnyObjectByType<CasaEspejo>().jugador = reference;
        RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target);
        Object.Destroy(picture); Object.Destroy(camera.gameObject);
    }
}
