using UnityEngine;

// 교수님의 DummyIAP (결제 창) 와 DummyAds (광고 화면) 는 OnGUI 로 직접 그림.
// OnGUI 의 기본 글꼴에는 한글이 없어서 웹 빌드에서는 한글이 비어 보임
// (에디터에서는 윈도우의 한글 글꼴을 빌려 써서 보임).
// 이 스크립트가 OnGUI 의 기본 글꼴을 한글 글꼴로 바꿔 줌. 교수님 코드는 고치지 않음.
// Login 씬에 하나 두면 씬이 바뀌어도 유지됨.
public class KoreanGUIFont : MonoBehaviour
{
    public Font font;                      // Assets 의 NotoSansKR-Regular.ttf
    static KoreanGUIFont instance;

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }   // 하나만 유지
        instance = this; DontDestroyOnLoad(gameObject);
    }

    void OnGUI()
    {
        // GUI.skin 은 OnGUI 안에서만 쓸 수 있음. 기본 스킨의 글꼴을 바꾸면 다른 스크립트의 OnGUI 에도 적용됨
        if (font != null && GUI.skin.font != font) GUI.skin.font = font;
    }
}
