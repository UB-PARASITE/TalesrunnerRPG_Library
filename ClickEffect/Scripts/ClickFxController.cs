using UnityEngine;

/// 點擊:生成 ClickFx prefab 並播放 Click.wav
/// 按住拖曳:TrailerGold 拖尾 + CuteStarGold(反向)
/// 使用舊版 Input(滑鼠/觸控皆可)。若專案只啟用新 Input System,請把 Update 內的輸入改成對應 API。
public class ClickFxController : MonoBehaviour
{
    public GameObject clickFxPrefab;
    public GameObject dragFxPrefab;
    public AudioClip clickSound;
    public Camera cam;
    [Tooltip("特效離相機的距離(正交相機只影響前後排序)")] public float distance = 10f;
    [Tooltip("拖曳時每移動多少螢幕像素才產生一段拖尾")] public float minStepPx = 6f;
    [Tooltip("拖曳時每移動多少螢幕像素產生一顆金星")] public float starSpacingPx = 14f;
    [Tooltip("拖尾旋轉方向,若拖尾方向看起來反了就改成 -1")] public float rotationSign = 1f;
    public float trailThicknessPx = 23f;   // 46 × 0.5

    AudioSource src;
    ParticleSystem trail, dragStars;
    Vector2 last; float acc; bool down;

    void Awake()
    {
        if (cam == null) cam = Camera.main;
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        if (dragFxPrefab != null)
        {
            var d = Instantiate(dragFxPrefab, transform);
            d.transform.localScale = Vector3.one * (UnitsPerPixel() * 100f);   // prefab 以 100px = 1 unit 製作
            trail = d.transform.Find("TrailerGold").GetComponent<ParticleSystem>();
            dragStars = d.transform.Find("CuteStarGold_Drag").GetComponent<ParticleSystem>();
            trail.Play(); dragStars.Play();
        }
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            last = Input.mousePosition; acc = 0f; down = true;
            PlayClick(last);
        }
        else if (down && Input.GetMouseButton(0))
        {
            Vector2 cur = Input.mousePosition, d = cur - last;
            float len = d.magnitude;
            if (len >= minStepPx) { Drag(cur, d, len); last = cur; }
        }
        if (Input.GetMouseButtonUp(0)) down = false;
    }

    float UnitsPerPixel()
    {
        return cam.orthographic
            ? 2f * cam.orthographicSize / Screen.height
            : 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Screen.height;
    }

    Vector3 ToWorld(Vector2 s) { return cam.ScreenToWorldPoint(new Vector3(s.x, s.y, distance)); }

    void PlayClick(Vector2 screen)
    {
        if (clickFxPrefab != null)
        {
            var go = Instantiate(clickFxPrefab, ToWorld(screen), cam.transform.rotation);
            go.transform.localScale = Vector3.one * (UnitsPerPixel() * 100f);
            Destroy(go, 2f);
        }
        if (clickSound != null) src.PlayOneShot(clickSound);
    }

    void Drag(Vector2 cur, Vector2 d, float len)
    {
        float upp = UnitsPerPixel();
        Vector3 head = ToWorld(cur);
        float L = Mathf.Clamp(len * 2.4f, 40f, 150f);                 // 拖尾長度(螢幕像素)
        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        Vector3 dirW = (cam.transform.right * d.x + cam.transform.up * d.y) / len;

        if (trail != null)
        {
            var ep = new ParticleSystem.EmitParams();
            ep.position = head - dirW * (L * 0.4f * upp);             // 貼圖頭部在左側,頭部對齊游標
            ep.rotation = (ang + 180f) * rotationSign;
            ep.startSize3D = new Vector3(L * upp, trailThicknessPx * upp, 1f);
            trail.Emit(ep, 1);
        }
        acc += len;
        if (dragStars != null && acc >= starSpacingPx)
        {
            acc = 0f;
            dragStars.transform.position = head;
            dragStars.Emit(1);
        }
    }
}
