using UnityEngine;
using UnityEngine.InputSystem;

public class CasaInteractuable : MonoBehaviour
{
    public enum Tipo { Apagador, Bocina, Puerta, Disco }
    public Tipo tipo;
    public AudioSource audioObjeto;
    public AudioClip cierre;
    public lightSwitch apagador;
    public Transform bisagra;
    public ModoDisco disco;
    public bool Activo { get; private set; }
    bool autoActivada;
    int frameAnterior = -1;
    float giro;

    public string Indicacion => tipo switch
    {
        Tipo.Apagador => apagador.IsOn ? "Apagar las luces" : "Encender las luces",
        Tipo.Bocina => Activo ? "Pausar la música" : "Reproducir música",
        Tipo.Disco => disco.Activo ? "Apagar modo disco" : "Encender modo disco",
        _ => Activo ? "Cerrar la puerta" : "Abrir la puerta"
    };

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<script_Moves>()) PrimerContacto();
    }

    public void PrimerContacto()
    {
        if (tipo != Tipo.Bocina || autoActivada) return;
        autoActivada = true;
        if (!Activo) Interactuar();
    }

    public void Interactuar()
    {
        if (frameAnterior == Time.frameCount) return;
        frameAnterior = Time.frameCount;
        if (tipo == Tipo.Apagador) { apagador.Toggle(); return; }
        if (tipo == Tipo.Disco)
        {
            disco.Alternar();
            if (audioObjeto && audioObjeto.clip) audioObjeto.PlayOneShot(audioObjeto.clip);
            return;
        }
        if (tipo == Tipo.Bocina && TryGetComponent<ListaMusica>(out var lista))
        {
            autoActivada = true;
            lista.Alternar();
            Activo = lista.Activa;
            return;
        }
        Activo = !Activo;
        if (tipo == Tipo.Bocina)
        {
            autoActivada = true;
            if (Activo) { audioObjeto.UnPause(); if (!audioObjeto.isPlaying) audioObjeto.Play(); }
            else audioObjeto.Pause();
        }
        else if (Activo && audioObjeto && audioObjeto.clip) audioObjeto.PlayOneShot(audioObjeto.clip);
    }

    void Update()
    {
        if (!bisagra) return;
        float giroAnterior = giro;
        giro = Mathf.MoveTowards(giro, Activo ? -102f : 0f, 145f * Time.deltaTime);
        bisagra.localRotation = Quaternion.Euler(0, giro, 0);
        if (tipo == Tipo.Puerta && !Activo && giroAnterior != 0f && giro == 0f && audioObjeto)
        {
            AudioClip clipCierre = cierre ? cierre : audioObjeto.clip;
            if (clipCierre) audioObjeto.PlayOneShot(clipCierre);
        }
    }
}
