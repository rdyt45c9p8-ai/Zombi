using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    public float walkSpeed = 5f;
    public float sprintSpeed = 8f;
    public float crouchSpeed = 2.5f;
    public float jumpHeight = 1.2f;
    public float gravity = -22f;
    public Transform cameraPivot;
    public Camera cam;
    public GameObject bodyVisual;
    public bool thirdPerson;
    public Vector3 thirdPersonOffset = new Vector3(0.7f, 0.35f, -3.4f);
    WeaponSystem ws;
    public bool uiOpen;   // クラフト画面などが開いている(マウスを出して、見回しを止める)
    // 銃を覗いているときに WeaponSystem が変える
    public float lookScale = 1f, moveScale = 1f;
    public bool allowSprint = true;
    public bool IsSprinting { get; private set; }
    public bool IsCrouching { get; private set; }   // C で切り替え。ゾンビに見つかりにくく、足音が出ない

    CharacterController cc;
    Health health;
    Survival survival;
    float yaw, pitch, yVel, stepTimer, pivotBaseY;

    public bool CursorLocked { get { return Cursor.lockState == CursorLockMode.Locked; } }

    void Awake()
    {
        Instance = this;
        cc = GetComponent<CharacterController>();
        health = GetComponent<Health>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        survival = GetComponent<Survival>();
        if (cameraPivot != null) pivotBaseY = cameraPivot.localPosition.y;
        yaw = transform.eulerAngles.y;
        SetCursorLock(true);
        ApplyView();
    }

    public void SetCursorLock(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void ApplyView()
    {
        if (bodyVisual != null) bodyVisual.SetActive(thirdPerson);
    }

    void Update()
    {
        // Esc は PauseMenu が使う(メニューが開くとマウスが出る)
        if (uiOpen) { if (CursorLocked) SetCursorLock(false); }
        else if (!CursorLocked && GInput.FireDown()) SetCursorLock(true);

        if (health != null && health.IsDead) return;

        if (GInput.ViewToggleDown())
        {
            thirdPerson = !thirdPerson;
            ApplyView();
        }

        if (CursorLocked)
        {
            Vector2 look = GInput.Look() * lookScale;
            if (ws == null) ws = GetComponent<WeaponSystem>();
            if (ws != null) look *= Mathf.Lerp(1f, Settings.AimSensitivity, ws.AimAmount);   // 覗いているときの感度
            if (Settings.InvertY) look.y = -look.y;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -80f, 80f);
        }
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        Vector2 m = GInput.Move();
        Vector3 dir = transform.right * m.x + transform.forward * m.y;
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        // しゃがむ(C)。走るとしゃがむのをやめる
        if (GInput.CrouchDown()) IsCrouching = !IsCrouching;
        if (GInput.Sprint() && m.sqrMagnitude > 0.01f) IsCrouching = false;
        if (cameraPivot != null)
        {
            Vector3 lp = cameraPivot.localPosition;
            lp.y = Mathf.MoveTowards(lp.y, pivotBaseY - (IsCrouching ? 0.55f : 0f), Time.deltaTime * 3f);
            cameraPivot.localPosition = lp;
        }
        // 走るにはスタミナがいる(Survival)
        IsSprinting = GInput.Sprint() && allowSprint && m.sqrMagnitude > 0.01f && (survival == null || survival.CanSprint);
        float speed = (IsSprinting ? sprintSpeed : IsCrouching ? crouchSpeed : walkSpeed) * moveScale;

        // 足音: 走ると遠くまで聞こえる。しゃがんでいると音が出ない(仮)
        stepTimer -= Time.deltaTime;
        if (cc.isGrounded && m.sqrMagnitude > 0.01f && stepTimer <= 0f)
        {
            stepTimer = 0.45f;
            if (!IsCrouching) Noise.Make(transform.position, IsSprinting ? Noise.Sprint : Noise.Walk);
        }

        if (cc.isGrounded && yVel < 0f) yVel = -2f;
        if (cc.isGrounded && GInput.JumpDown() && (survival == null || survival.UseStamina(survival.jumpCost)))
            yVel = Mathf.Sqrt(jumpHeight * -2f * gravity);
        yVel += gravity * Time.deltaTime;

        cc.Move((dir * speed + Vector3.up * yVel) * Time.deltaTime);
    }

    void LateUpdate()
    {
        if (cam == null || cameraPivot == null) return;
        cam.transform.localRotation = Quaternion.identity;

        if (!thirdPerson)
        {
            cam.transform.localPosition = Vector3.zero;
            return;
        }

        // 三人称: 壁にめり込まないようにカメラを手前に寄せる
        Vector3 origin = cameraPivot.position;
        Vector3 desired = cameraPivot.TransformPoint(thirdPersonOffset);
        Vector3 dir = desired - origin;
        float dist = dir.magnitude;
        dir /= dist;
        float use = dist;
        var hits = Physics.SphereCastAll(origin, 0.2f, dir, dist, ~0, QueryTriggerInteraction.Ignore);
        foreach (var h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.GetComponentInParent<ZombieAI>() != null) continue;
            if (h.distance > 0.01f && h.distance < use) use = h.distance;
        }
        cam.transform.position = origin + dir * use;
    }

    // 画面中央(狙っている先)へのレイキャスト。自分自身は無視する
    public bool AimCast(Vector3 origin, Vector3 dir, float range, out RaycastHit best)
    {
        best = default(RaycastHit);
        bool found = false;
        float nearest = float.MaxValue;
        var hits = Physics.RaycastAll(origin, dir, range, ~0, QueryTriggerInteraction.Ignore);
        foreach (var h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.distance < nearest)
            {
                nearest = h.distance;
                best = h;
                found = true;
            }
        }
        return found;
    }
}
