using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;

// 유성냥 Game 씬의 흐름 (수업의 ScoreManager 역할)
//   메뉴에서 방패를 골랐으면 코인 20 → 플레이 → 운석에 맞음 → 이어하기 (보상형 광고, 판당 1번)
//   → 결과 → 다시 하기 / 메뉴로 (그 사이에 전면 광고. 광고 제거를 샀으면 안 뜸)
// 서버: 점수는 ScoreSaver (10강), 광고 횟수는 AdStats (11강), 코인은 DummyIAP (13강). 광고는 DummyAds (11강)
// 코인을 쓰는 곳은 방패 하나 (MenuUI.ShieldCost)
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public bool IsRunning { get; private set; }

    [Header("플레이")]
    public Player player;
    public FallingItem starPrefab, bigStarPrefab, meteorPrefab;
    public float spawnY = 6f;
    public float spawnHalfWidth = 2.5f;

    [Header("화면 (Panel)")]
    public GameObject hudPanel, continuePanel, resultPanel;

    [Header("글자")]
    public TMP_Text hudScore, hudStars;
    public TMP_Text continueScore, continueAdInfo;
    public TMP_Text resultTitle, resultScore, resultInfo;
    public TMP_Text toastText;
    public GameObject toastBox;

    [Header("버튼")]
    public Button continueAdButton;               // 광고 보고 이어하기

    [Header("전면 광고 빈도 제한 (11강 실습 4)")]
    public float adCooldown = 30f;                // 전면 광고 사이의 최소 간격 (초)

    // static: 씬을 다시 불러도 남음 (11강 실습 4)
    static int playCount;                         // 다시 하기 / 메뉴로 를 누른 횟수
    static float lastAdTime = -999f;              // 마지막 전면 광고를 띄운 시각

    readonly List<FallingItem> items = new List<FallingItem>();
    float t, spawnStar, spawnRock, invincible;
    int stars, score, bestBefore;
    bool continued, shield;
    Coroutine toastCo;

    void Awake() { Instance = this; }

    void Start()
    {
        toastBox.SetActive(false);
        if (AuthManager.Uid == "") Toast("로그인 전이라 기록이 저장되지 않아요. Login 씬부터 재생하세요");
        StartRun();
    }

    void ShowOnly(GameObject panel)
    {
        foreach (GameObject p in new[] { hudPanel, continuePanel, resultPanel }) p.SetActive(p == panel);
    }

    // ================= 플레이 =================
    void StartRun()
    {
        Time.timeScale = 1f;                      // 11강 Reload 와 같은 역할. 광고나 결제 창 뒤에 멈춰 있지 않게
        foreach (FallingItem it in items) Destroy(it.gameObject);
        items.Clear();
        t = 0f; stars = 0; score = 0; invincible = 0f;
        spawnStar = 0.3f; spawnRock = 0.8f;
        continued = false; shield = false;
        player.ResetPosition();
        player.SetShield(false);
        ShowOnly(hudPanel);
        UpdateHud();

        // 메뉴에서 방패를 골랐으면 코인 20 을 서버에서 깎은 뒤 시작 (13강: 성공 답을 받은 뒤에 보상)
        if (MenuUI.UseShield && DummyIAP.IsReady && DummyIAP.Coins >= MenuUI.ShieldCost)
        {
            DummyIAP.Spend(MenuUI.ShieldCost, ok =>
            {
                shield = ok; player.SetShield(ok);
                Toast(ok ? "코인 " + MenuUI.ShieldCost + "개로 방패를 꼈어요" : "방패를 끼지 못했어요");
                Begin();
            });
        }
        else
        {
            if (MenuUI.UseShield) Toast("코인이 모자라 방패 없이 시작해요");
            Begin();
        }
    }

    void Begin()
    {
        IsRunning = true;
        Track("game_start", shield ? "shield" : "");
    }

    void Update()
    {
        // 광고가 준비됐을 때만 이어하기 버튼을 보여 줌 (11강 실습 8). 광고가 없어도 '그만하기' 로 진행
        if (continuePanel.activeSelf)
        {
            bool adReady = DummyAds.Instance != null && DummyAds.Instance.IsRewardedReady();
            if (continueAdButton.gameObject.activeSelf != adReady) continueAdButton.gameObject.SetActive(adReady);
            continueAdInfo.text = adReady ? "광고를 끝까지 보면 맞은 자리에서 이어해요" : "지금은 광고가 없어요. '그만하기' 를 누르면 결과로 가요";
        }

        if (!IsRunning) return;

        t += Time.deltaTime;
        invincible = Mathf.Max(0f, invincible - Time.deltaTime);
        player.SetBlink(invincible > 0f);

        spawnStar -= Time.deltaTime;
        spawnRock -= Time.deltaTime;
        if (spawnStar <= 0f)
        {
            Spawn(UnityEngine.Random.value < 0.08f ? bigStarPrefab : starPrefab, 0.8f);
            spawnStar = UnityEngine.Random.Range(0.45f, 0.8f);
        }
        if (spawnRock <= 0f)   // 시간이 갈수록 운석이 자주, 빨리 떨어짐
        {
            Spawn(meteorPrefab, UnityEngine.Random.Range(0.9f, 1.4f));
            spawnRock = Mathf.Max(0.3f, 1.05f - t * 0.013f) * UnityEngine.Random.Range(0.7f, 1.3f);
        }

        score = Mathf.FloorToInt(t * 10f) + stars * 10;
        UpdateHud();
    }

    void UpdateHud()
    {
        hudScore.text = score.ToString();
        hudStars.text = "별 " + stars;
    }

    void Spawn(FallingItem prefab, float speedMul)
    {
        Vector3 pos = new Vector3(UnityEngine.Random.Range(-spawnHalfWidth, spawnHalfWidth), spawnY, 0f);
        FallingItem it = Instantiate(prefab, pos, Quaternion.identity);
        it.speed = (3.5f + t * 0.09f) * speedMul;
        items.Add(it);
    }

    public void Remove(FallingItem it)
    {
        items.Remove(it);
        Destroy(it.gameObject);
    }

    public void OnHit(FallingItem it)
    {
        if (!IsRunning) return;
        if (it.kind == ItemKind.Star) { stars += it.value; Remove(it); return; }
        if (invincible > 0f) return;
        Remove(it);
        if (shield)
        {
            shield = false; player.SetShield(false); invincible = 1.2f;
            Track("shield_block", "");
            return;
        }
        GameOver();
    }

    // ================= 이어하기 =================
    void GameOver()
    {
        IsRunning = false;
        if (continued) { Finish(); return; }   // 이어하기는 한 판에 한 번
        ShowOnly(continuePanel);
        continueScore.text = score.ToString();
        Track("continue_offer", "");
    }

    public void OnContinueAd()   // 보상형 광고로 이어하기
    {
        DummyAds.Instance.ShowRewarded(OnRewardClosed);
    }

    void OnRewardClosed(bool earned)   // 광고가 닫히면 DummyAds 가 부름 (11강 실습 6)
    {
        if (!earned) { Toast("광고를 끝까지 봐야 이어할 수 있어요"); return; }   // 중간에 닫았으면 보상 없음, 버튼은 그대로
        if (continued) return;                                                   // 보상이 두 번 와도 한 번만 (11강 2.9)
        if (AdStats.Instance != null) AdStats.Instance.Count("rewarded");        // 11강 실습 14
        Resume("ad");
    }

    void Resume(string method)
    {
        continued = true;
        invincible = 2f;
        for (int i = items.Count - 1; i >= 0; i--)   // 고양이 가까이 있는 운석은 치워 줌
            if (items[i].kind == ItemKind.Meteor && items[i].transform.position.y < player.transform.position.y + 4f)
                Remove(items[i]);
        ShowOnly(hudPanel);
        IsRunning = true;
        Track("continue_used", method);
    }

    public void OnGiveUp() { Finish(); }

    // ================= 결과 =================
    void Finish()
    {
        IsRunning = false;
        bestBefore = ScoreSaver.Best;
        ShowOnly(resultPanel);
        ShowResult();
        SaveScore();
        Track("game_over", "score=" + score + ",stars=" + stars + ",time=" + Mathf.RoundToInt(t) + ",continued=" + continued);
    }

    void ShowResult()
    {
        resultTitle.text = score > bestBefore ? "최고 기록!" : "결과";
        resultScore.text = score.ToString();
        resultInfo.text = "별 " + stars + "개   " + Mathf.RoundToInt(t) + "초"
                          + "\n최고 기록 " + Mathf.Max(bestBefore, score);
    }

    void SaveScore()
    {
        if (ScoreSaver.Instance != null) ScoreSaver.Instance.Save(score);   // 10강: 서버 기록보다 높을 때만 저장됨
    }

    public void OnAgain() { MaybeInterstitial("again", StartRun); }
    public void OnToMenu() { MaybeInterstitial("menu", () => SceneManager.LoadScene("Menu")); }

    // 전면 광고: 11강 실습 4 의 Restart 와 같은 조건 + 13강 실습 8 의 광고 제거
    void MaybeInterstitial(string placement, Action next)
    {
        playCount++;
        bool noAds = DummyIAP.IsOwned("no_ads");                                       // 광고 제거를 샀는가
        bool enoughPlays = playCount >= 2;                                             // 첫 판 뒤에는 띄우지 않음
        bool enoughTime = Time.realtimeSinceStartup - lastAdTime > adCooldown;         // 마지막 광고 뒤 일정 시간
        if (!noAds && enoughPlays && enoughTime && DummyAds.Instance.IsInterstitialReady())
        {
            lastAdTime = Time.realtimeSinceStartup;
            if (AdStats.Instance != null) AdStats.Instance.Count("interstitial");      // 11강 실습 14
            Track("ad_interstitial", placement);
            DummyAds.Instance.ShowInterstitial(next);                                  // 닫히면 next 를 부름 (괄호 없이)
        }
        else next();
    }

    // ================= 공통 =================
    void Toast(string msg)
    {
        if (toastCo != null) StopCoroutine(toastCo);
        toastCo = StartCoroutine(ToastCo(msg));
    }

    IEnumerator ToastCo(string msg)
    {
        toastText.text = msg;
        toastBox.SetActive(true);
        yield return new WaitForSecondsRealtime(2.2f);
        toastBox.SetActive(false);
    }

    void Track(string eventName, string detail)   // 데이터 추적 자리 (14강에서 서버 저장)
    {
        Debug.Log("[track] " + eventName + " " + detail);
    }
}
