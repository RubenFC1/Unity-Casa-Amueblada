using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Renderer))]
public class CasaEspejo : MonoBehaviour
{
    public Camera jugador;
    Camera reflejo;
    RenderTexture imagen;
    Renderer superficie;
    bool renderizando;
    static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

    void OnEnable()
    {
        superficie = GetComponent<Renderer>();
        RenderPipelineManager.beginCameraRendering += AntesDeCamara;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= AntesDeCamara;
        if (reflejo) Destroy(reflejo.gameObject);
        if (imagen) { imagen.Release(); Destroy(imagen); }
    }

    void AntesDeCamara(ScriptableRenderContext context, Camera camera)
    {
        if (renderizando || camera != jugador || !Application.isPlaying) return;
        var normal = -transform.forward;
        var posicion = transform.position;
        if (Vector3.Dot(camera.transform.position - posicion, normal) <= 0.03f ||
            (camera.transform.position - posicion).sqrMagnitude > 64 ||
            !GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(camera), superficie.bounds)) return;
        if (!reflejo)
        {
            var objeto = new GameObject("Cámara temporal del espejo") { hideFlags = HideFlags.HideAndDontSave };
            reflejo = objeto.AddComponent<Camera>();
            reflejo.enabled = false;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)
                reflejo.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        }
        int ancho = 640, alto = Mathf.Max(96, Mathf.RoundToInt(ancho / camera.aspect));
        if (!imagen || imagen.height != alto)
        {
            if (imagen) { imagen.Release(); Destroy(imagen); }
            imagen = new RenderTexture(ancho, alto, 24) { name = "Reflejo de la casa" };
            imagen.Create();
            var propiedades = new MaterialPropertyBlock();
            superficie.GetPropertyBlock(propiedades);
            propiedades.SetTexture(BaseMap, imagen);
            superficie.SetPropertyBlock(propiedades);
        }
        reflejo.CopyFrom(camera);
        reflejo.enabled = false;
        reflejo.targetTexture = imagen;
        // La capa 30 contiene el cuerpo visible del jugador.
        reflejo.cullingMask |= 1 << 30;
        reflejo.cullingMask &= ~(1 << gameObject.layer);
        reflejo.useOcclusionCulling = false;
        var matriz = Matrix4x4.identity;
        var plano = new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(normal, posicion));
        for (int fila = 0; fila < 3; fila++)
            for (int col = 0; col < 4; col++) matriz[fila, col] -= 2f * plano[fila] * plano[col];
        reflejo.transform.position = matriz.MultiplyPoint(camera.transform.position);
        reflejo.worldToCameraMatrix = camera.worldToCameraMatrix * matriz;
        var vista = reflejo.worldToCameraMatrix;
        var n = vista.MultiplyVector(normal).normalized;
        var p = vista.MultiplyPoint(posicion + normal * 0.015f);
        reflejo.projectionMatrix = camera.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, p)));
        var invertido = GL.invertCulling;
        renderizando = true;
        try
        {
            GL.invertCulling = !invertido;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)
                RenderPipeline.SubmitRenderRequest(reflejo, new UniversalRenderPipeline.SingleCameraRequest { destination = imagen });
            else reflejo.Render();
        }
        finally { GL.invertCulling = invertido; renderizando = false; }
    }
}
