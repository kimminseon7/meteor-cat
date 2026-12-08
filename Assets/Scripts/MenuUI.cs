using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// 10강 실습 5 의 MenuUI 에 유성냥 메뉴를 더함
//   메인 화면: 손님 번호, 서버의 최고 점수, 코인, 시작 / 상점 / 로그아웃
//   상점 화면: 위에 방패 (판마다 코인 20), 아래에 결제 상품 (Shop.cs), 돌아가기
public class MenuUI : MonoBehaviour
{
    [Header("화면")]
    public GameObject mainPanel, shopPanel;

    [Header("메인 화면")]
    public TMP_Text uidText, bestText;
    public TMP_Text shieldInfoText;                // 방패를 켰는지 메인 화면에서 알려 줌

    [Header("상점 화면")]
    public Toggle shieldToggle;                    // 방패 끼고 시작 (판마다 코인 20)
    public TMP_Text shopStatusText;                // 상점에 들어갈 때 지난 결과 안내를 지움

    public const int ShieldCost = 20;
    public static bool UseShield;                  // Game 씬의 GameManager 가 읽음

    void Start()
    {
        uidText.text = AuthManager.Name;
        if (AuthManager.Uid == "") uidText.text = "로그인 전 (Login 씬부터 재생하세요)";
        bestText.text = "최고 기록 불러오는 중...";
        if (ScoreSaver.Instance != null)
            ScoreSaver.Instance.LoadBest(best => { if (bestText != null) bestText.text = "최고 기록 " + best; });
        shieldToggle.isOn = UseShield;
        shieldToggle.onValueChanged.AddListener(on => UseShield = on);
        shopPanel.SetActive(false); mainPanel.SetActive(true);   // 처음에는 메인 화면
    }

    void Update()
    {
        bool canShield = DummyIAP.IsReady && DummyIAP.Coins >= ShieldCost;   // 코인이 모자라면 고를 수 없음
        shieldToggle.interactable = canShield;
        if (!canShield && shieldToggle.isOn) shieldToggle.isOn = false;
        shieldInfoText.text = UseShield ? "방패 끼고 시작: 켜짐 (판마다 코인 " + ShieldCost + ")" : "방패는 상점에서 켤 수 있어요";
    }

    public void OpenShop()                         // 상점 버튼
    {
        if (Shop.Blocked) return;
        if (shopStatusText != null) shopStatusText.text = "";
        mainPanel.SetActive(false); shopPanel.SetActive(true);
    }

    public void CloseShop()                        // 상점 화면의 돌아가기 버튼
    {
        if (Shop.Blocked) return;                  // 결제 창을 닫은 클릭이 아래 버튼까지 눌리는 것을 막음
        shopPanel.SetActive(false); mainPanel.SetActive(true);
    }

    public void StartGame() { SceneManager.LoadScene("Game"); }   // 시작 버튼
    public void Logout() { AuthManager.Logout(); }                 // 로그아웃 버튼
}
