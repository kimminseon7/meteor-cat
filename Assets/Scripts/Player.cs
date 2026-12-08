using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

// 고양이에 붙임
// 필요한 컴포넌트: SpriteRenderer, CircleCollider2D, Rigidbody2D (Dynamic, Gravity Scale 0)
// 새 Input System 만 켜진 프로젝트(유니티 6 기본)와 예전 Input Manager 모두에서 동작
public class Player : MonoBehaviour
{
    public float keySpeed = 7f;        // 키보드 이동 속도
    public float halfWidth = 2.5f;     // 화면 좌우 끝 (카메라 Size 5, 9:16 기준)
    public float follow = 14f;         // 목표 위치를 따라가는 빠르기
    public GameObject shieldVisual;    // 방패 그림 (고양이의 자식 오브젝트)

    SpriteRenderer sr;
    float targetX;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    void Update()
    {
        if (!GameManager.Instance.IsRunning) return;

        float key = 0f;
        bool pressed;
        Vector2 pointer;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) key -= 1f;
            if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) key += 1f;
        }
        Pointer p = Pointer.current;                                  // 마우스, 터치 모두
        pressed = p != null && p.press.isPressed;
        pointer = pressed ? p.position.ReadValue() : Vector2.zero;
#else
        key = Input.GetAxisRaw("Horizontal");                         // ← → 또는 A D
        pressed = Input.GetMouseButton(0);                            // 마우스 드래그, 모바일 터치
        pointer = (Vector2)Input.mousePosition;
#endif

        if (key != 0f) targetX += key * keySpeed * Time.deltaTime;
        if (pressed) targetX = Camera.main.ScreenToWorldPoint(pointer).x;

        targetX = Mathf.Clamp(targetX, -halfWidth, halfWidth);
        Vector3 pos = transform.position;
        pos.x = Mathf.Lerp(pos.x, targetX, Time.deltaTime * follow);
        transform.position = pos;
    }

    public void ResetPosition()
    {
        targetX = 0f;
        Vector3 pos = transform.position; pos.x = 0f; transform.position = pos;
    }

    public void SetShield(bool on) { if (shieldVisual != null) shieldVisual.SetActive(on); }

    public void SetBlink(bool on)   // 무적 시간 동안 깜빡임
    {
        Color c = sr.color;
        c.a = on && Mathf.FloorToInt(Time.time * 10f) % 2 == 0 ? 0.4f : 1f;
        sr.color = c;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        FallingItem item = other.GetComponent<FallingItem>();
        if (item != null) GameManager.Instance.OnHit(item);
    }
}
