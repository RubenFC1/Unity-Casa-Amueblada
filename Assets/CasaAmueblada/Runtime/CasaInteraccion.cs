using UnityEngine;
using UnityEngine.InputSystem;

public class CasaInteraccion : MonoBehaviour
{
    public Camera vista;
    public CasaInteractuable bocina;
    public Collider contactoBocina;
    CasaInteractuable objetivo;
    GUIStyle texto, ayuda;
    bool cercaDeBocina;

    void Update()
    {
        objetivo = null;
        cercaDeBocina = false;
        // El CharacterController se desplaza sin Rigidbody. El volumen de contacto
        // también se consulta aquí para que funcione al entrar o aparecer dentro.
        if (bocina && contactoBocina && GetComponent<CharacterController>().bounds.Intersects(contactoBocina.bounds))
            bocina.PrimerContacto();
        if (Cursor.lockState != CursorLockMode.Locked || !vista) return;
        if (bocina && bocina.TryGetComponent<ListaMusica>(out var lista) && lista.EstaCerca(transform.position))
        {
            cercaDeBocina = true;
            if (Keyboard.current?.nKey.wasPressedThisFrame == true) lista.Cambiar(1);
            else if (Keyboard.current?.bKey.wasPressedThisFrame == true) lista.Cambiar(-1);
        }
        if (Physics.Raycast(vista.transform.position, vista.transform.forward, out var hit, 2.7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            objetivo = hit.collider.GetComponentInParent<CasaInteractuable>();
        if (objetivo && Keyboard.current?.eKey.wasPressedThisFrame == true) objetivo.Interactuar();
    }

    void OnGUI()
    {
        if (texto == null)
        {
            texto = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
            ayuda = new GUIStyle(GUI.skin.label) { fontSize = 13, padding = new RectOffset(12, 12, 5, 5) };
        }
        GUI.Box(new Rect(18, Screen.height - 49, 350, 30), GUIContent.none);
        GUI.Label(new Rect(18, Screen.height - 49, 350, 30), "WASD / flechas   ·   Ratón   ·   E interactuar   ·   Esc", ayuda);
        if (Cursor.lockState != CursorLockMode.Locked) return;
        var centro = new Vector2(Screen.width / 2f, Screen.height / 2f);
        GUI.DrawTexture(new Rect(centro.x - 1, centro.y - 1, 3, 3), Texture2D.whiteTexture);
        if (cercaDeBocina)
        {
            var musica = new Rect(18, Screen.height - 81, 275, 27);
            GUI.Box(musica, GUIContent.none);
            GUI.Label(musica, "B  Anterior     ·     N  Siguiente", ayuda);
        }
        if (!objetivo) return;
        var caja = new Rect(centro.x - 145, centro.y + 26, 290, 37);
        GUI.Box(caja, GUIContent.none);
        GUI.Label(caja, "[E]   " + objetivo.Indicacion, texto);
    }
}
