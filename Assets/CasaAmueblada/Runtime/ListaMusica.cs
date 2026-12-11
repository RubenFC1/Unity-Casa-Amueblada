using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class ListaMusica : MonoBehaviour
{
    [SerializeField] AudioClip[] canciones;
    [SerializeField, Min(.5f)] float distanciaControles = 2.35f;
    AudioSource fuente;
    int indice = -1;
    float revisarFinDesde;
    public bool Activa { get; private set; }

    void Awake()
    {
        fuente = GetComponent<AudioSource>();
        fuente.loop = false;
    }

    public bool EstaCerca(Vector3 position) =>
        (transform.position - position).sqrMagnitude <= distanciaControles * distanciaControles;

    public void Alternar()
    {
        if (Activa)
        {
            Activa = false;
            fuente.Pause();
            return;
        }
        if (indice < 0 && !Seleccionar(1)) return;
        if (!fuente.clip) return;
        Activa = true;
        fuente.UnPause();
        if (!fuente.isPlaying) Reproducir();
    }

    public void Cambiar(int direccion)
    {
        // Cambiar canción conserva el estado de pausa.
        if (Seleccionar(direccion) && Activa) Reproducir();
    }

    bool Seleccionar(int direccion)
    {
        if (canciones == null || canciones.Length == 0) return false;
        int total = canciones.Length;
        int delta = direccion < 0 ? -1 : 1;
        int siguiente = indice < 0 ? (delta > 0 ? 0 : total - 1) : (indice + delta + total) % total;
        for (int intentos = 0; intentos < total; intentos++)
        {
            if (canciones[siguiente])
            {
                fuente.Stop();
                indice = siguiente;
                fuente.clip = canciones[indice];
                return true;
            }
            siguiente = (siguiente + delta + total) % total;
        }
        return false;
    }

    void Reproducir()
    {
        fuente.Play();
        revisarFinDesde = Time.unscaledTime + .25f;
    }

    void Update()
    {
        // Si no está en pausa, el final del clip avanza la lista circular.
        if (Activa && Time.unscaledTime >= revisarFinDesde && !fuente.isPlaying &&
            fuente.clip && fuente.clip.loadState != AudioDataLoadState.Loading)
            Cambiar(1);
    }
}
