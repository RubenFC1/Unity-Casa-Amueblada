using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class script_Moves : MonoBehaviour
{
    [SerializeField] InputActionReference moveValues;
    [SerializeField] InputActionReference mLook;
    [SerializeField] new Transform camera;
    [SerializeField] float speed = 2.9f;
    [SerializeField] float rotSpeed = 0.12f;
    [SerializeField] float gravity = -9.81f;
    CharacterController controller;
    float pitch, verticalVelocity;
    public AudioSource footsteps;
    const float FadeIn = 0.06f;
    const float FadeOut = 0.045f;
    float footstepsVolume;
    bool playingFootsteps;

    void UpdateFootsteps(bool walking, float seconds)
    {
        if (!footsteps || !footsteps.clip) return;
        if (walking && !playingFootsteps)
        {
            footsteps.volume = 0f;
            footsteps.Play();
            playingFootsteps = true;
        }
        if (!playingFootsteps) return;

        // La pista ya contiene varios pasos. Una sola reproducción, sin solaparlos.
        footsteps.volume = Mathf.MoveTowards(footsteps.volume, walking ? footstepsVolume : 0f,
            footstepsVolume * seconds / (walking ? FadeIn : FadeOut));
        if (!walking && footsteps.volume <= 0f)
        {
            footsteps.Stop();
            footsteps.volume = footstepsVolume;
            playingFootsteps = false;
        }
    }
    public Vector3 Step(Vector2 input, float seconds)
    {
        if (!controller) controller = GetComponent<CharacterController>();
        verticalVelocity = controller.isGrounded && verticalVelocity < 0 ? -1.8f : verticalVelocity + gravity * seconds;
        input = Vector2.ClampMagnitude(input, 1f);
        var move = transform.right * input.x + transform.forward * input.y;
        var start = transform.position;
        controller.Move((move * speed + Vector3.up * verticalVelocity) * seconds);
        return transform.position - start;
    }
    void OnEnable()
    {
        controller = GetComponent<CharacterController>();
        if (footsteps)
        {
            footstepsVolume = footsteps.volume;
            footsteps.loop = true;
        }
        moveValues?.action?.Enable();
        mLook?.action?.Enable();
        if (!Application.isBatchMode) CaptureMouse();
    }
    void OnDisable()
    {
        if (footsteps && playingFootsteps)
        {
            footsteps.Stop();
            footsteps.volume = footstepsVolume;
        }
        playingFootsteps = false;
        moveValues?.action?.Disable();
        mLook?.action?.Disable();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
    void CaptureMouse() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

    void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (Mouse.current?.leftButton.wasPressedThisFrame == true) CaptureMouse();
        bool captured = Cursor.lockState == CursorLockMode.Locked;
        var look = captured ? (mLook?.action?.ReadValue<Vector2>() ?? Vector2.zero) : Vector2.zero;
        transform.Rotate(Vector3.up, look.x * rotSpeed);
        pitch = Mathf.Clamp(pitch - look.y * rotSpeed, -77, 77);
        if (camera) camera.localRotation = Quaternion.Euler(pitch, 0, 0);
        var input = captured ? (moveValues?.action?.ReadValue<Vector2>() ?? Vector2.zero) : Vector2.zero;
        var displacement = Step(input, Time.deltaTime);
        float horizontalDistance = new Vector2(displacement.x, displacement.z).magnitude;
        bool walking = controller.isGrounded && input.sqrMagnitude > 0.01f && horizontalDistance > 0.12f * Time.deltaTime;
        UpdateFootsteps(walking, Time.deltaTime);
    }
}
