using UnityEngine;

public enum ItemKind { Star, Meteor }

// 별, 큰 별, 운석 프리팹에 붙임
// 필요한 컴포넌트: SpriteRenderer, CircleCollider2D (Is Trigger 체크), Rigidbody2D (Body Type = Kinematic)
// 고양이 쪽 Rigidbody2D 는 Dynamic (Gravity Scale 0) 이어야 트리거가 확실히 잡힘
public class FallingItem : MonoBehaviour
{
    public ItemKind kind = ItemKind.Star;
    public int value = 1;                         // 별: 1, 큰 별: 5
    [HideInInspector] public float speed = 4f;    // GameManager 가 만들 때 정해 줌

    void Update()
    {
        if (!GameManager.Instance.IsRunning) return;   // 이어하기 화면, 결과 화면에서는 멈춤
        transform.position += Vector3.down * speed * Time.deltaTime;
        if (kind == ItemKind.Meteor) transform.Rotate(0f, 0f, 90f * Time.deltaTime);
        if (transform.position.y < -7f) GameManager.Instance.Remove(this);   // 화면 아래로 나가면 삭제
    }
}
