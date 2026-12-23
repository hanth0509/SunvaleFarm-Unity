using UnityEngine;

[DisallowMultipleComponent]
public sealed class FarmPreviewWalkTest : MonoBehaviour
{
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform[] solidProps;
    [SerializeField] private float moveSpeed = 4f;

    private CharacterController walker;
    private Camera previewCamera;
    private Vector3 spawn;
    private Vector3 cameraVelocity;
    private float fallSpeed;

    private void Start()
    {
        previewCamera = GetComponent<Camera>();
        spawn = startPoint.position + Vector3.up * 0.2f;

        foreach (Transform prop in solidProps)
        {
            if (prop == null || prop.GetComponentInChildren<Collider>() != null)
                continue;

            Renderer[] renderers = prop.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                continue;

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer visual in renderers)
                bounds.Encapsulate(visual.bounds);

            GameObject obstacle = new GameObject(prop.name + " (preview collision)");
            obstacle.transform.SetPositionAndRotation(bounds.center, Quaternion.identity);
            obstacle.AddComponent<BoxCollider>().size = bounds.size;
        }

        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Preview Walker";
        player.GetComponent<CapsuleCollider>().enabled = false;
        player.transform.SetPositionAndRotation(spawn + Vector3.up * 0.65f, Quaternion.identity);
        player.transform.localScale = new Vector3(0.65f, 0.65f, 0.65f);
        walker = player.AddComponent<CharacterController>();
        walker.height = 2f;
        walker.radius = 0.43f;
        walker.stepOffset = 0.33f;

        previewCamera.orthographicSize = 5.8f;
        transform.position = CameraPosition();
    }

    private void Update()
    {
        float x = Axis(KeyCode.A, KeyCode.LeftArrow, KeyCode.D, KeyCode.RightArrow);
        float z = Axis(KeyCode.S, KeyCode.DownArrow, KeyCode.W, KeyCode.UpArrow);
        Vector3 direction = Vector3.ClampMagnitude(new Vector3(x, 0f, z), 1f);

        fallSpeed = walker.isGrounded ? -2f : fallSpeed + Physics.gravity.y * Time.deltaTime;
        walker.Move((direction * moveSpeed + Vector3.up * fallSpeed) * Time.deltaTime);

        if (Input.GetKeyDown(KeyCode.R) || walker.transform.position.y < spawn.y - 12f)
        {
            walker.enabled = false;
            walker.transform.position = spawn + Vector3.up * 0.65f;
            walker.enabled = true;
            fallSpeed = 0f;
            cameraVelocity = Vector3.zero;
            transform.position = CameraPosition();
        }
    }

    private void LateUpdate()
    {
        transform.position = Vector3.SmoothDamp(transform.position, CameraPosition(), ref cameraVelocity, 0.14f);
    }

    private Vector3 CameraPosition()
    {
        return walker.transform.position - transform.forward * 13f;
    }

    private static float Axis(KeyCode negative, KeyCode negativeAlternate, KeyCode positive, KeyCode positiveAlternate)
    {
        float value = Input.GetKey(positive) || Input.GetKey(positiveAlternate) ? 1f : 0f;
        if (Input.GetKey(negative) || Input.GetKey(negativeAlternate))
            value -= 1f;
        return value;
    }
}
