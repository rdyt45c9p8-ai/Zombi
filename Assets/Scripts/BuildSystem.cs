using UnityEngine;

// 拠点づくり(B で建築モード。1~4 で選ぶ、ホイールで回す、左クリックで置く)
// 置くのは「頼む → 確かめて置く」の形にしてある。オンライン化のときは TryPlace をホストに頼む形にする
public class BuildSystem : MonoBehaviour
{
    public class Piece
    {
        public string name, modelName;
        public Vector3 size;     // 幅、高さ、奥行き(メートル)
        public Color color;
        public float hp;         // 壁は体力、罠は使える回数
        public bool trap;
        public Res[] costRes;
        public int[] costAmount;
    }

    public Piece[] pieces;
    public bool Active { get; private set; }
    public int Selected { get; private set; }
    public bool CanPlaceNow { get; private set; }
    public float range = 7f;

    PlayerController pc;
    Inventory inv;
    Health health;
    Transform baseRoot;
    GameObject ghost;
    Renderer ghostRend;
    int ghostFor = -1;
    float rotation;
    Vector3 placePos;
    Quaternion placeRot;

    void Awake()
    {
        pc = GetComponent<PlayerController>();
        inv = GetComponent<Inventory>();
        health = GetComponent<Health>();

        Color wood = new Color(0.45f, 0.3f, 0.17f);
        Color metal = new Color(0.42f, 0.44f, 0.46f);
        Color dark = new Color(0.2f, 0.18f, 0.15f);
        // 置けるもの(大きさ、体力、材料はすべて仮)
        pieces = new Piece[]
        {
            P("Low cover", "LowCover", new Vector3(2f, 1f, 0.4f), wood, 80f, false, new[] { Res.Wood }, new[] { 2 }),
            P("Wood wall", "WoodWall", new Vector3(3f, 2.2f, 0.3f), wood, 150f, false, new[] { Res.Wood }, new[] { 4 }),
            P("Metal wall", "MetalWall", new Vector3(3f, 2.6f, 0.25f), metal, 400f, false, new[] { Res.Scrap, Res.Wood }, new[] { 4, 2 }),
            P("Spike trap", "SpikeTrap", new Vector3(2f, 0.25f, 2f), dark, 30f, true, new[] { Res.Wood, Res.Scrap }, new[] { 2, 2 }),
        };
    }

    static Piece P(string name, string model, Vector3 size, Color c, float hp, bool trap, Res[] res, int[] amt)
    {
        return new Piece { name = name, modelName = model, size = size, color = c, hp = hp, trap = trap, costRes = res, costAmount = amt };
    }

    void Start()
    {
        baseRoot = new GameObject("Base").transform;
        baseRoot.SetParent(transform.parent, false);
    }

    void OnDestroy()
    {
        if (ghost != null) Destroy(ghost);
    }

    public bool CanAfford(int i)
    {
        var p = pieces[i];
        for (int k = 0; k < p.costRes.Length; k++)
            if (!inv.Has(p.costRes[k], p.costAmount[k])) return false;
        return true;
    }

    public static string CostText(Piece p)
    {
        string s = "";
        for (int k = 0; k < p.costRes.Length; k++)
        {
            if (k > 0) s += "  ";
            s += Inventory.Names[(int)p.costRes[k]] + " " + p.costAmount[k];
        }
        return s;
    }

    void Update()
    {
        if (health.IsDead) { SetActive(false); return; }
        if (GInput.BuildToggleDown() && !pc.uiOpen) SetActive(!Active);
        if (!Active) return;

        int slot = GInput.SlotDown();
        if (slot >= 1 && slot <= pieces.Length) Selected = slot - 1;
        float sc = GInput.Scroll();
        if (sc > 0.1f) rotation += 90f;
        else if (sc < -0.1f) rotation -= 90f;

        UpdateGhost();

        if (pc.CursorLocked && GInput.FireDown())
        {
            if (CanPlaceNow) TryPlace(Selected, placePos, placeRot);
            else if (!CanAfford(Selected)) GameHUD.Toast("Not enough materials", 1.2f);
        }
    }

    void SetActive(bool on)
    {
        if (Active == on) return;
        Active = on;
        if (ghost != null) ghost.SetActive(false);
        if (on) GameHUD.Toast("Build mode", 1f);
    }

    // 置く場所の見本(緑 = 置ける、赤 = 置けない)。仮の箱
    void UpdateGhost()
    {
        var p = pieces[Selected];
        if (ghostFor != Selected || ghost == null)
        {
            if (ghost != null) Destroy(ghost);
            ghost = Prim.Make(PrimitiveType.Cube, "BuildGhost", Color.green, null, Vector3.zero, p.size);
            ghostRend = ghost.GetComponent<Renderer>();
            ghostRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ghostFor = Selected;
        }

        CanPlaceNow = false;
        RaycastHit hit;
        Transform camT = pc.cam.transform;
        if (!pc.AimCast(camT.position, camT.forward, range, out hit) || hit.normal.y < 0.7f)
        {
            ghost.SetActive(false);
            return;
        }

        // 0.5m ごとにそろえ、向きは90度ごと
        Vector3 pos = hit.point;
        pos.x = Mathf.Round(pos.x * 2f) / 2f;
        pos.z = Mathf.Round(pos.z * 2f) / 2f;
        float yaw = Mathf.Round(transform.eulerAngles.y / 90f) * 90f + rotation;
        placePos = pos;
        placeRot = Quaternion.Euler(0f, yaw, 0f);

        ghost.SetActive(true);
        ghost.transform.position = pos + Vector3.up * (p.size.y / 2f);
        ghost.transform.rotation = placeRot;

        Vector3 half = p.size * 0.5f * 0.95f;
        bool blocked = Physics.CheckBox(pos + Vector3.up * (p.size.y / 2f + 0.05f), half, placeRot, ~0, QueryTriggerInteraction.Ignore);
        CanPlaceNow = !blocked && CanAfford(Selected);
        ghostRend.material.color = CanPlaceNow ? new Color(0.3f, 0.9f, 0.3f) : new Color(0.9f, 0.25f, 0.2f);
    }

    public int IndexOf(Piece p) { return System.Array.IndexOf(pieces, p); }

    // ロードしたときに、置いてあった壁や罠を戻す(材料は使わない)
    public void RestorePiece(int i, Vector3 pos, Quaternion rot, float hp)
    {
        if (i < 0 || i >= pieces.Length || baseRoot == null) return;
        var bp = BuildPiece.Create(pieces[i], pos, rot, baseRoot);
        var h = bp.GetComponent<Health>();
        if (h != null) h.current = Mathf.Clamp(hp, 1f, h.max);
    }

    public bool TryPlace(int i, Vector3 pos, Quaternion rot)
    {
        if (i < 0 || i >= pieces.Length || !CanAfford(i)) return false;
        var p = pieces[i];
        for (int k = 0; k < p.costRes.Length; k++) inv.Take(p.costRes[k], p.costAmount[k]);
        BuildPiece.Create(p, pos, rot, baseRoot);
        SynthAudio.Play(SynthAudio.Hit, pos, 0.6f);
        return true;
    }
}
