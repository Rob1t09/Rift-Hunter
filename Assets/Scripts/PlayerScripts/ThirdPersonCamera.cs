using UnityEngine;
using UnityEngine.InputSystem;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Kamera")]
    public Transform target;
    public Vector3 offset;
    public float zoom = 1;

    [Header("Zoom")]
    InputAction zoomAction;
    public float zoomStep = 0.1f;
    public float minZoom = 0.5f;
    public float maxZoom = 2f;


    //ID promìnných v shaderu
    static readonly int playerScreenPosID = Shader.PropertyToID("_PlayerScreenPos");
    static readonly int playerDepthID = Shader.PropertyToID("_PlayerDepth");

    InputAction lookAction;
    InputAction middleAction;
    float yaw = 0f;
    float pitch = 0f;
    public float minPitch = -10f;
    public float maxPitch = 40f;
    public float rotateSpeed = 0.2f;

    Camera cam;


    private void Awake()
    {
        zoomAction = InputSystem.actions.FindAction("Scroll");
        lookAction = InputSystem.actions.FindAction("Look");
        middleAction = InputSystem.actions.FindAction("CameraRotate");


        cam = GetComponent<Camera>();
    }


    private void LateUpdate()
    {
        if (target == null) return;

        //zoom
        float scroll = zoomAction.ReadValue<Vector2>().y;
        if (scroll != 0f)
        {
            zoom -= Mathf.Sign(scroll) * zoomStep; //mathf.sign vraci jen -1/1 nebo jen +-
            zoom = Mathf.Clamp(zoom, minZoom, maxZoom);
        }





        //focus = kam komera kouká 
        Vector3 focus = target.position + Vector3.up;


        //rotace kamery
        if (middleAction.IsPressed())
        {
            Vector2 look = lookAction.ReadValue<Vector2>();
            yaw += look.x * rotateSpeed;
            pitch -= look.y * rotateSpeed;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        cam.transform.position = focus + Quaternion.Euler(pitch, yaw, 0f) * offset * zoom;
        cam.transform.LookAt(focus);

        if (middleAction.WasPressedThisFrame())
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else if (middleAction.WasReleasedThisFrame())
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }


            //x, y = pozice hráèe na obrazovce (0-1), z = vzdálenost od kamery
            Vector3 viewport = cam.WorldToViewportPoint(focus);
        Shader.SetGlobalVector(playerScreenPosID, new Vector4(viewport.x, viewport.y, 0f, 0f));
        Shader.SetGlobalFloat(playerDepthID, viewport.z);
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
