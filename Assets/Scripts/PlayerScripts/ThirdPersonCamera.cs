using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Kamera")]
    public Transform target;
    public Vector3 offset;
    public float zoom = 1;
    public LayerMask obstacleMask;

    [Header("Zoom")]
    InputAction zoomAction;
    public float zoomStep = 0.1f;
    public float minZoom = 0.5f;
    public float maxZoom = 2f;


    //ID promìnných v shaderu
    static readonly int playerScreenPosID = Shader.PropertyToID("_PlayerScreenPos");
    static readonly int playerDepthID = Shader.PropertyToID("_PlayerDepth");

    Camera cam;


    //všechno, co je právì skryté
    readonly List<Renderer> hidden = new List<Renderer>();

    private void Awake()
    {
        zoomAction = InputSystem.actions.FindAction("Scroll");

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
        //kamera
        transform.position = focus + offset * zoom;
        transform.LookAt(focus);


        //x, y = pozice hráèe na obrazovce (0-1), z = vzdálenost od kamery
        Vector3 viewport = cam.WorldToViewportPoint(focus);
        Shader.SetGlobalVector(playerScreenPosID, new Vector4(viewport.x, viewport.y, 0f, 0f));
        Shader.SetGlobalFloat(playerDepthID, viewport.z);
    }
}
