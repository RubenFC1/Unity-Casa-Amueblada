using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class lightSwitch : MonoBehaviour
{
    [SerializeField] List<GameObject> light = new();
    [SerializeField] InputAction lightSwitchAction;
    [SerializeField] AudioSource click;
    public bool IsOn { get; private set; } = true;
    bool useInteraction;
    int lastFrame = -1;
    public void Configure(IEnumerable<GameObject> lights, AudioSource sound)
    {
        light = new List<GameObject>(lights);
        click = sound;
        useInteraction = true;
    }
    void OnEnable() => lightSwitchAction?.Enable();
    void OnDisable() => lightSwitchAction?.Disable();
    void OnTriggerStay(Collider other)
    {
        // Compatibilidad con la escena original y su activador de proximidad.
        if (!GetComponent<CasaInteractuable>() && other.CompareTag("Player") && lightSwitchAction?.WasPressedThisFrame() == true)
            Toggle();
    }
    public void Toggle()
    {
        if (lastFrame == Time.frameCount) return;
        lastFrame = Time.frameCount;
        IsOn = useInteraction ? !IsOn : !(light.Count > 0 && light[0] && light[0].activeSelf);
        foreach (var item in light) if (item) item.SetActive(IsOn);
        if (click && click.clip) click.PlayOneShot(click.clip);
    }
}
