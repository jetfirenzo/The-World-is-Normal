using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Simpel rondlopen op desktop: WASD/pijltjes lopen, Shift rennen, muis kijken.
/// Esc maakt de muis vrij, klik pakt hem weer. Zet dit op een object met een CharacterController;
/// de camera is een kind-object (ooghoogte).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class SimpleWalker : MonoBehaviour
{
    public Transform cameraTransform;
    public float walkSpeed = 2.5f;
    public float runSpeed = 5f;
    public float mouseSensitivity = 0.12f;
    [Tooltip("m/s² om op snelheid te komen en te stoppen. 0 = direct.")]
    public float versnelling = 0f;

    CharacterController _cc;
    Vector3 _snelheid;
    float _yaw, _pitch, _fall;

    void Start()
    {
        _cc = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        _yaw = transform.eulerAngles.y;
        if (cameraTransform != null) _pitch = cameraTransform.localEulerAngles.x > 180f ? cameraTransform.localEulerAngles.x - 360f : cameraTransform.localEulerAngles.x;
        LockCursor(true);
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null) return;

        if (kb.escapeKey.wasPressedThisFrame) LockCursor(false);
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) LockCursor(true);

        // Kijken (alleen als de muis gevangen is)
        if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            var d = mouse.delta.ReadValue() * mouseSensitivity;
            _yaw += d.x;
            _pitch = Mathf.Clamp(_pitch - d.y, -85f, 85f);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (cameraTransform != null) cameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        // Lopen
        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
        input = Vector2.ClampMagnitude(input, 1f);

        float speed = kb.leftShiftKey.isPressed ? runSpeed : walkSpeed;
        Vector3 doel = (transform.right * input.x + transform.forward * input.y) * speed;
        // Zacht optrekken en afremmen; 0 = direct op snelheid (zoals vroeger).
        _snelheid = versnelling > 0f ? Vector3.MoveTowards(_snelheid, doel, versnelling * Time.deltaTime) : doel;

        if (_cc.isGrounded && _fall < 0f) _fall = -1f;
        _fall += Physics.gravity.y * Time.deltaTime;
        var flags = _cc.Move((_snelheid + Vector3.up * _fall) * Time.deltaTime);
        if ((flags & CollisionFlags.Sides) != 0 && versnelling > 0f)
        {
            // Langs een muur glijden in plaats van ertegenaan blijven duwen.
            var v = _cc.velocity; v.y = 0f;
            _snelheid = Vector3.ClampMagnitude(v, _snelheid.magnitude);
        }
    }

    static void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
