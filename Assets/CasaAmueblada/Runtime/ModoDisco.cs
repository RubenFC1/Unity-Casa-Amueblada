using UnityEngine;

public class ModoDisco : MonoBehaviour
{
    [SerializeField] Light[] luces;
    [SerializeField] Color[] colores = {
        new Color(.10f, .34f, 1f), new Color(.55f, .15f, 1f), new Color(1f, .20f, .62f),
        new Color(1f, .23f, .19f), new Color(.17f, 1f, .43f), new Color(.13f, .88f, 1f)
    };
    [SerializeField, Min(0f)] float intensidad = 5.5f;
    [SerializeField, Min(.65f)] float segundosPorColor = 1.35f;
    bool activo;
    float tiempo;
    public bool Activo => activo;

    public void Alternar()
    {
        activo = !activo;
        tiempo = 0f;
        foreach (var luz in luces) if (luz) luz.enabled = activo;
        if (activo) ActualizarLuces();
    }

    void Update()
    {
        if (!activo) return;
        tiempo += Time.deltaTime;
        ActualizarLuces();
    }

    void ActualizarLuces()
    {
        float paso = tiempo / Mathf.Max(.65f, segundosPorColor);
        int indice = Mathf.FloorToInt(paso);
        float fase = paso - indice;
        // Pulso suave. Las luces normales conservan sus valores y su interruptor.
        for (int i = 0; i < luces.Length; i++)
        {
            var luz = luces[i];
            if (!luz) continue;
            if (colores != null && colores.Length > 0)
            {
                int color = (indice + i * 2) % colores.Length;
                luz.color = Color.Lerp(colores[color], colores[(color + 1) % colores.Length], fase);
            }
            luz.intensity = intensidad * (.67f + .33f * Mathf.Cos((fase + i * .28f) * 2f * Mathf.PI));
        }
    }
}
