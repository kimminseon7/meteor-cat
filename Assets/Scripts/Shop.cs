using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 13강 실습 4 의 Shop 을 상품 3개로 늘린 것 (Menu 씬의 상점 화면)
//   coin_100 (소모성), coin_550 (소모성, 큰 묶음에 덤), no_ads (한 번만 사는 상품)
// 상품의 이름, 가격, 지급 코인은 DummyIAP 오브젝트의 Inspector 에서 정함
public class Shop : MonoBehaviour
{
    public TMP_Text coinText, statusText;                  // 가진 코인, 구매 결과 안내
    public TMP_Text menuCoinText;                          // 메인 화면에도 코인을 보여 줌 (없어도 됨)
    public string[] productIds = { "coin_100", "coin_550", "no_ads" };
    public Button[] buttons;                               // productIds 와 같은 순서
    public TMP_Text[] buttonTexts;                         // 각 버튼 안의 글자

    // 결제 창을 닫은 클릭이 창 아래의 상점 버튼까지 눌리는 것을 막음
    // (유니티 6 의 Input System 은 결제 창이 버튼을 잠근 동안 들어온 클릭을 잠금이 풀리자마자 아래 버튼에 전달함)
    static float blockUntil;
    public static bool Blocked { get { return Time.unscaledTime < blockUntil; } }

    void Start()
    {
        blockUntil = 0f;
        SetButtons(false);                                 // 준비되기 전에는 누르지 못하게
        statusText.text = "";
        coinText.text = "코인 불러오는 중...";
        if (menuCoinText != null) menuCoinText.text = coinText.text;
        DummyIAP.OnChanged = Refresh;                      // 코인이나 보유 상품이 바뀌면 화면 갱신
        DummyIAP.Init(AuthManager.Uid, AuthManager.IdToken, OnReady);
    }

    void OnDestroy() { DummyIAP.OnChanged = null; }        // 씬을 떠날 때 연결 해제
    void OnReady() { SetButtons(true); Refresh(); }
    void SetButtons(bool on) { foreach (Button b in buttons) b.interactable = on; }

    void Refresh()
    {
        coinText.text = "코인 " + DummyIAP.Coins;
        if (menuCoinText != null) menuCoinText.text = coinText.text;
        for (int i = 0; i < productIds.Length && i < buttonTexts.Length; i++)
        {
            DummyProduct p = DummyIAP.GetProduct(productIds[i]);
            if (p == null) { buttonTexts[i].text = "없는 상품: " + productIds[i]; continue; }
            buttonTexts[i].text = p.type == ProductType.NonConsumable && DummyIAP.IsOwned(p.id)
                ? p.title + " 구매 완료"
                : p.title + "  " + p.price;               // 이름과 가격은 모듈에서 받음
        }
    }

    public void Buy(string productId)                      // 상품 버튼의 On Click (상품 ID 를 넘김)
    {
        if (Blocked) return;                               // 방금 결제 창을 닫은 클릭이면 무시
        statusText.text = "";
        DummyIAP.Buy(productId, OnResult);
    }

    void OnResult(PurchaseResult result)                   // 결제가 끝나면 모듈이 부름
    {
        blockUntil = Time.unscaledTime + 0.4f;             // 결제 창이 닫힌 뒤 0.4초 동안 상점 버튼 무시
        if (result.state == PurchaseState.Success) statusText.text = "구매 완료";
        else if (result.state == PurchaseState.Pending) statusText.text = "결제 대기 중. 완료되면 코인이 들어옴";
        else statusText.text = "구매 안 됨: " + result.message;       // 취소, 결제 실패, 이미 보유
        Refresh();
    }
}
