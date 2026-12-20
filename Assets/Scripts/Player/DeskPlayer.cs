using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class DeskPlayer : MonoBehaviour
{
    public VisitQueue queue;
    public Transform body;
    public KeyCode useSeat = KeyCode.E;
    [Min(0.1f)] public float walkSpeed = 3.4f;
    [Min(1f)] public float sprintMultiplier = 1.55f;
    [Min(0f)] public float jumpHeight = .65f;
    [Min(0.1f)] public float sensitivity = 2.6f;
    [Min(0.1f)] public float seatRange = 1.5f;
    public float standingHeight = 1.65f;
    [Range(40, 100)] public float fieldOfView = 72;
    [Range(35, 80)] public float focusFov = 52;
    public enum Detail { None, Shoes, Pockets }
    public Detail Inspection { get; private set; }
    public bool Seated { get; private set; } = true;
    public bool Looking { get; private set; }
    public bool AtDesk => Seated && !Looking && !queue.InHall;
    public bool NearSeat => Vector3.Distance(transform.position, SeatBase) < seatRange &&
                            Mathf.Abs(transform.position.y - SeatBase.y) < .3f;
    public bool Captured => Cursor.lockState == CursorLockMode.Locked;

    CharacterController motor;
    float mouseSpeed;
    bool invertY;
    float pitch, yaw, fall;
    bool dragging;
    int focusedVisit = -1;
    Transform Seat => queue.lookPoint;
    Vector3 SeatBase => Seat.position - Vector3.up * seatedHeight;
    float seatedHeight;
    Camera View => queue.view;
    bool Checking => queue.State == VisitQueue.Phase.Checking;

    public void ApplySettings()
    {
        mouseSpeed = GameSettings.MouseSpeed;
        invertY = GameSettings.InvertY;
    }

    void Awake()
    {
        motor = GetComponent<CharacterController>();
        ApplySettings();
        if (!queue || !queue.view || !queue.lookPoint || !body || !body.GetComponent<MeshRenderer>())
        {
            Debug.LogError("Проверьте ссылки на камеру, капсулу и место игрока.", this);
            enabled = false;
            return;
        }
        seatedHeight = Seat.position.y - transform.position.y;
        View.orthographic = false;
        body.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        Sit();
        View.transform.SetPositionAndRotation(Seat.position, Seat.rotation);
        View.fieldOfView = fieldOfView;
    }

    void Capture(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
        if (!locked) dragging = false;
    }

    public void SetPaused(bool paused) => Capture(!paused && enabled && !Seated);

    void OnDisable() => Capture(false);
    void OnApplicationFocus(bool active) { if (!active) Capture(false); }

    void Sit()
    {
        motor.enabled = false;
        Seated = true;
        transform.SetPositionAndRotation(SeatBase, Quaternion.Euler(0, Seat.eulerAngles.y, 0));
        body.localScale = new Vector3(.58f, seatedHeight * .5f, .58f);
        body.localPosition = Vector3.up * body.localScale.y;
        fall = 0;
        Focus();
    }

    public void ToggleSeat()
    {
        if (queue.Paused || queue.InHall || queue.Transitioning) return;
        if (!Seated)
        {
            if (NearSeat) Sit();
            return;
        }
        bool inspecting = Inspection != Detail.None;
        Seated = false;
        Inspection = Detail.None;
        Looking = false;
        yaw = View.transform.eulerAngles.y;
        pitch = inspecting ? 0 : Mathf.Clamp(Mathf.DeltaAngle(0, View.transform.eulerAngles.x), -78, 78);
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        body.localScale = new Vector3(motor.radius * 2, motor.height * .5f, motor.radius * 2);
        body.localPosition = motor.center;
        motor.enabled = true;
        Capture(true);
    }

    public void Focus(Detail detail = Detail.None)
    {
        if (!Seated) return;
        Capture(false);
        Looking = false;
        Inspection = Checking ? detail : Detail.None;
    }

    void ReadMouse()
    {
        float speed = sensitivity * mouseSpeed;
        yaw += Input.GetAxisRaw("Mouse X") * speed;
        float vertical = Input.GetAxisRaw("Mouse Y") * speed;
        pitch = Mathf.Clamp(pitch + (invertY ? vertical : -vertical), -78, 78);
        transform.rotation = Quaternion.Euler(0, yaw, 0);
    }

    void Update()
    {
        if (queue.Paused || queue.InHall || queue.Transitioning) return;
        if (Input.GetKeyDown(useSeat)) { ToggleSeat(); return; }
        if (!Seated)
        {
            if (Input.GetMouseButtonDown(0)) Capture(true);
            if (Captured) ReadMouse();
            var input = Captured ? new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")) : Vector2.zero;
            Walk(input, Time.deltaTime, Input.GetKey(KeyCode.LeftShift), Captured && Input.GetKeyDown(KeyCode.Space));
            return;
        }

        if (Input.GetKeyDown(KeyCode.Space)) Focus();
        if (Input.GetMouseButtonDown(1))
        {
            yaw = View.transform.eulerAngles.y;
            pitch = Mathf.DeltaAngle(0, View.transform.eulerAngles.x);
            Inspection = Detail.None;
            Looking = dragging = true;
            Capture(true);
        }
        if (dragging && Input.GetMouseButton(1)) ReadMouse();
        else if (dragging) Capture(false);
    }

    public void Walk(Vector2 axes, float dt, bool sprint = false, bool jump = false)
    {
        if (!motor.enabled) return;
        var direction = Vector2.ClampMagnitude(axes, 1f);
        var velocity = (transform.right * direction.x + transform.forward * direction.y) * walkSpeed;
        if (sprint) velocity *= sprintMultiplier;
        if (motor.isGrounded)
            fall = jump && jumpHeight > 0 ? Mathf.Sqrt(2 * Mathf.Abs(Physics.gravity.y) * jumpHeight) : -2;
        else
            fall = Mathf.Max(-30, fall + Physics.gravity.y * dt);
        var hits = motor.Move((velocity + Vector3.up * fall) * dt);
        if ((hits & CollisionFlags.Above) != 0) fall = 0;
    }

    void LateUpdate()
    {
        if (queue.Paused || queue.InHall || queue.Transitioning) return;
        if (Checking && focusedVisit != queue.Index)
        {
            focusedVisit = queue.Index;
            if (Seated) Focus();
        }
        if (!Checking) Inspection = Detail.None;

        var eye = Seated ? Seat.position : transform.position + Vector3.up * standingHeight;
        var rotation = Quaternion.Euler(pitch, yaw, 0);
        float fov = fieldOfView;
        if (AtDesk)
        {
            rotation = Seat.rotation;
            if (Checking)
            {
                var target = queue.deskPoint.position;
                fov = focusFov;
                if (Inspection != Detail.None)
                {
                    // Lean over the tabletop so it cannot hide the shoes.
                    eye = Vector3.Lerp(eye, target, .52f);
                    eye.y = Seat.position.y;
                    target.y -= Inspection == Detail.Shoes ? .74f : .30f;
                    fov = Inspection == Detail.Shoes ? 31 : 43;
                }
                rotation = Quaternion.LookRotation(target - eye);
            }
        }
        var camera = View.transform;
        float t = 1 - Mathf.Exp(-11 * Time.unscaledDeltaTime);
        camera.position = Vector3.Lerp(camera.position, eye, t);
        camera.rotation = AtDesk ? Quaternion.Slerp(camera.rotation, rotation, t) : rotation;
        View.fieldOfView = Mathf.Lerp(View.fieldOfView, fov, t);
    }

    public void EndShift()
    {
        Capture(false);
        motor.enabled = false;
        body.gameObject.SetActive(false);
        enabled = false;
    }
}
