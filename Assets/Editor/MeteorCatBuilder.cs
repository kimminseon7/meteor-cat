using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using TMPro;
using System.IO;
using System.Linq;
using System.Collections.Generic;

// 유성냥 씬 자동 생성기 (수업 구조: Login → Menu → Game 씬)
// 메뉴 "유성냥" 에서 실행:
//   0. Firebase 설정       : 웹 API 키 (10강 실습 3), Realtime Database 주소 (10강 실습 6) 입력
//   1. 씬 자동 만들기      : 그림, 프리팹, 세 씬, 버튼 연결, Inspector 칸 채우기, 웹 빌드 설정까지 한 번에
//   2. 웹 빌드 설정 적용    : 세로 540x960, Brotli + Decompression Fallback (9강), Managed Stripping Medium
//   3. 웹 빌드 (WebGL)     : 프로젝트 폴더의 web 폴더에 빌드 (9강의 wrangler.jsonc 가 올리는 폴더)
// 이 파일은 반드시 Assets/Editor 폴더 안에 있어야 함 (빌드에는 포함되지 않음)
public static class MeteorCatBuilder
{
    const string Root = "Assets/MeteorCat";
    public const string LoginPath = Root + "/Login.unity";
    public const string MenuPath = Root + "/Menu.unity";
    public const string GamePath = Root + "/Game.unity";

    static TMP_FontAsset font;
    static Font koreanTTF;                 // OnGUI (결제 창, 광고 화면) 용 한글 글꼴
    static Sprite circle, square, star, cat, meteor;

    // 색
    static readonly Color Night = Hex("1B1640");
    static readonly Color PanelBg = new Color(0.08f, 0.06f, 0.2f, 0.82f);
    static readonly Color StarYellow = Hex("FFD45C");
    static readonly Color CatOrange = Hex("FF9A4D");
    static readonly Color AdGreen = Hex("8FE3A8");
    static readonly Color CoinGold = Hex("FFC23D");
    static readonly Color ShopBlue = Hex("7FE3FF");
    static readonly Color Ghost = new Color(1f, 1f, 1f, 0.15f);
    static readonly Color Ink = Hex("FFF8EA");
    static readonly Color Muted = Hex("C9BFE8");
    static readonly Color Dark = Hex("2A1A00");

    // =====================================================================
    [MenuItem("유성냥/0. Firebase 설정", false, 0)]
    public static void OpenSettings() { FirebaseSettingsWindow.Open(); }

    [MenuItem("유성냥/1. 씬 자동 만들기", false, 1)]
    public static void BuildScenes()
    {
        if (Resources.Load<TMP_Settings>("TMP Settings") == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro 준비 필요",
                "먼저 메뉴 Window → TextMeshPro → Import TMP Essential Resources 를 눌러 가져온 뒤, 다시 실행해 주세요.", "확인");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder("Assets", "MeteorCat");
        EnsureFolder(Root, "Sprites");
        EnsureFolder(Root, "Prefabs");
        EnsureFolder(Root, "Fonts");

        koreanTTF = FindKoreanTTF();
        font = FindKoreanFont();

        // ---------- 그림 만들기
        circle = MakeSprite("circle", 128, (x, y) => Dist(x, y, 0.5f, 0.5f) < 0.48f ? Color.white : Color.clear);
        square = MakeSprite("square", 8, (x, y) => Color.white);
        star = MakeSprite("star", 128, (x, y) => InStar(x, y) ? Color.white : Color.clear);
        cat = MakeSprite("cat", 256, CatPixel);
        meteor = MakeSprite("meteor", 128, MeteorPixel);

        BuildLoginScene();
        BuildMenuScene();
        BuildGameScene();

        // Scene List: Login 이 맨 위 (10강 실습 5)
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(LoginPath, true),
            new EditorBuildSettingsScene(MenuPath, true),
            new EditorBuildSettingsScene(GamePath, true),
        };
        ApplyWebSettings(false);
        EditorSceneManager.OpenScene(LoginPath);

        string fontMsg = font != null && font.name.StartsWith("KR_")
            ? "한글 폰트: " + font.name
            : "한글 폰트를 찾지 못했어요. NotoSansKR-Regular.ttf 같은 한글 폰트 파일을 Assets 에 넣고 다시 실행하면 한글이 제대로 보여요.";
        string fbMsg = FirebaseSettingsWindow.IsFilled
            ? "Firebase 키와 주소를 넣었어요."
            : "Firebase 키와 주소가 비어 있어요. 메뉴 '유성냥 → 0. Firebase 설정' 에서 넣고 '지금 씬에 적용' 을 눌러 주세요.";
        EditorUtility.DisplayDialog("유성냥", "씬 세 개를 만들었어요 (Login, Menu, Game).\n\n" + fbMsg + "\n" + fontMsg +
            "\n\nGame 창 해상도를 9:16 (예: 1080x1920) 으로 바꾸고, 지금 열린 Login 씬에서 Play 를 눌러 보세요.", "확인");
    }

    // =====================================================================
    // Login 씬: 게스트 로그인 버튼과 상태 글자 (10강 실습 5)
    static void BuildLoginScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeCamera();
        MakeBackground();
        GameObject deco = SpriteObject("Cat", cat, Color.white, 5, null);
        deco.transform.position = new Vector3(0f, -4f, 0f);
        deco.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

        AuthManager auth = new GameObject("AuthManager").AddComponent<AuthManager>();
        auth.apiKey = FirebaseSettingsWindow.ApiKey;

        // 결제 창과 광고 화면 (OnGUI) 의 한글이 웹 빌드에서도 보이게. 씬이 바뀌어도 유지됨
        KoreanGUIFont guiFont = new GameObject("KoreanGUIFont").AddComponent<KoreanGUIFont>();
        guiFont.font = koreanTTF;

        Transform c = MakeCanvas();
        Transform p = Panel(c, "LoginPanel", new Color(0f, 0f, 0f, 0f));
        Text(p, "Title", "유성냥", 150, StarYellow, 190);
        Text(p, "Desc", "밤하늘에서 떨어지는 별을 받고\n운석은 피하세요", 46, Muted, 140);
        Space(p, 40);
        Btn(p, "게스트 로그인", StarYellow, Dark, auth.GuestLogin);
        auth.statusText = Text(p, "StatusText", "", 38, Muted, 120);
        Text(p, "Help", "같은 브라우저에서 다시 누르면 같은 손님으로 이어져요", 32, Muted, 60);

        EditorUtility.SetDirty(auth);
        EditorUtility.SetDirty(guiFont);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), LoginPath);
    }

    // Menu 씬: 손님 번호, 최고 점수, 코인과 상점 (13강), 방패, 시작, 로그아웃
    static void BuildMenuScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeCamera();
        MakeBackground();

        // 씬이 바뀌어도 유지되는 두 오브젝트 (Menu 씬에 하나씩)
        DummyIAP iap = new GameObject("DummyIAP").AddComponent<DummyIAP>();
        iap.dbUrl = FirebaseSettingsWindow.DbUrl;
        iap.products = new[]
        {
            new DummyProduct { id = "coin_100", title = "코인 100개", price = "1,200원", type = ProductType.Consumable, coins = 100 },
            new DummyProduct { id = "coin_550", title = "코인 550개 (덤 50)", price = "5,500원", type = ProductType.Consumable, coins = 550 },
            new DummyProduct { id = "no_ads", title = "광고 제거", price = "3,300원", type = ProductType.NonConsumable, coins = 0 },
        };
        ScoreSaver saver = new GameObject("ScoreSaver").AddComponent<ScoreSaver>();
        saver.dbUrl = FirebaseSettingsWindow.DbUrl;

        MenuUI menu = new GameObject("MenuUI").AddComponent<MenuUI>();
        Shop shop = new GameObject("Shop").AddComponent<Shop>();

        Transform c = MakeCanvas();

        // ---------- 메인 화면: 정보와 큰 버튼 세 개
        Transform m = Panel(c, "MainPanel", PanelBg);
        menu.mainPanel = m.gameObject;
        Text(m, "Title", "유성냥", 150, StarYellow, 190);
        menu.uidText = Text(m, "UidText", "손님 000000", 46, Ink, 66);
        menu.bestText = Text(m, "BestText", "최고 기록 0", 46, Ink, 66);
        shop.menuCoinText = Text(m, "CoinText", "코인 0", 54, CoinGold, 80);
        Space(m, 30);
        Btn(m, "시작하기", StarYellow, Dark, menu.StartGame);
        menu.shieldInfoText = Text(m, "ShieldInfo", "방패는 상점에서 켤 수 있어요", 34, Muted, 50);
        Btn(m, "상점", ShopBlue, Dark, menu.OpenShop);
        Btn(m, "로그아웃", Ghost, Ink, menu.Logout);

        // ---------- 상점 화면: 위에 아이템 (방패), 아래에 결제 상품
        Transform s = Panel(c, "ShopPanel", PanelBg);
        menu.shopPanel = s.gameObject;
        Text(s, "Title", "상점", 90, Ink, 120);
        shop.coinText = Text(s, "CoinText", "코인 0", 54, CoinGold, 80);

        Space(s, 20);
        Text(s, "ItemTitle", "아이템", 40, Muted, 56);
        menu.shieldToggle = MakeToggle(s, "방패 끼고 시작 (판마다 코인 " + MenuUI.ShieldCost + ")");
        Text(s, "ItemDesc", "운석을 한 번 막아 줘요. 코인이 " + MenuUI.ShieldCost + "개 이상일 때 켤 수 있어요", 32, Muted, 50);

        Space(s, 30);
        Text(s, "PayTitle", "코인 충전 (테스트 결제)", 40, Muted, 56);
        string[] ids = { "coin_100", "coin_550", "no_ads" };
        shop.productIds = ids;
        shop.buttons = new Button[ids.Length];
        shop.buttonTexts = new TMP_Text[ids.Length];
        for (int i = 0; i < ids.Length; i++)
        {
            Button b = NewButton(s, ids[i], ShopBlue, Dark, 100f, 42f);
            UnityEventTools.AddStringPersistentListener(b.onClick, shop.Buy, ids[i]);   // On Click: Shop.Buy("상품 ID")
            shop.buttons[i] = b;
            shop.buttonTexts[i] = b.GetComponentInChildren<TMP_Text>();
        }
        shop.statusText = Text(s, "StatusText", "", 36, Muted, 56);
        menu.shopStatusText = shop.statusText;
        Space(s, 20);
        Btn(s, "돌아가기", Ghost, Ink, menu.CloseShop);
        s.gameObject.SetActive(false);   // 처음에는 메인 화면만

        EditorUtility.SetDirty(iap);
        EditorUtility.SetDirty(saver);
        EditorUtility.SetDirty(menu);
        EditorUtility.SetDirty(shop);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), MenuPath);
    }

    // Game 씬: 고양이, 별과 운석, 이어하기, 결과, 광고
    static void BuildGameScene()
    {
        FallingItem starPrefab = MakeItemPrefab("Star", star, StarYellow, 0.45f, ItemKind.Star, 1);
        FallingItem bigStarPrefab = MakeItemPrefab("BigStar", star, Hex("FFF0A8"), 0.7f, ItemKind.Star, 5);
        FallingItem meteorPrefab = MakeItemPrefab("Meteor", meteor, Color.white, 0.75f, ItemKind.Meteor, 0);

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeCamera();
        MakeBackground();

        // 고양이
        GameObject playerGo = SpriteObject("Player", cat, Color.white, 5, null);
        playerGo.transform.position = new Vector3(0f, -4f, 0f);
        playerGo.transform.localScale = new Vector3(1.1f, 1.1f, 1f);
        CircleCollider2D pc = playerGo.AddComponent<CircleCollider2D>();
        pc.radius = 0.32f;
        Rigidbody2D prb = playerGo.AddComponent<Rigidbody2D>();
        prb.bodyType = RigidbodyType2D.Dynamic;          // 운석, 별(Kinematic 트리거)과 확실히 닿게
        prb.gravityScale = 0f;
        prb.freezeRotation = true;
        prb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        Player player = playerGo.AddComponent<Player>();
        GameObject shield = SpriteObject("ShieldVisual", circle, new Color(0.5f, 0.89f, 1f, 0.35f), 6, playerGo.transform);
        shield.transform.localPosition = Vector3.zero;
        shield.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
        shield.SetActive(false);
        player.shieldVisual = shield;

        GameManager gm = new GameObject("GameManager").AddComponent<GameManager>();
        new GameObject("DummyAds").AddComponent<DummyAds>();     // 11강: 게임 씬의 빈 오브젝트에 붙이면 끝
        AdStats adStats = new GameObject("AdStats").AddComponent<AdStats>();   // 11강 실습 14: 광고 횟수 → adstats
        adStats.dbUrl = FirebaseSettingsWindow.DbUrl;
        gm.player = player;
        gm.starPrefab = starPrefab;
        gm.bigStarPrefab = bigStarPrefab;
        gm.meteorPrefab = meteorPrefab;

        Transform c = MakeCanvas();

        // 플레이 화면 (HUD). 배경 없음: 드래그 조작을 막지 않게
        GameObject hud = new GameObject("HudPanel", typeof(RectTransform));
        hud.transform.SetParent(c, false);
        Stretch(hud.GetComponent<RectTransform>());
        gm.hudPanel = hud;
        gm.hudScore = Corner(hud.transform, "Score", "0", TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(40f, -40f));
        gm.hudStars = Corner(hud.transform, "Stars", "별 0", TextAlignmentOptions.TopRight, new Vector2(1f, 1f), new Vector2(-40f, -40f));

        // 이어하기
        Transform cont = Panel(c, "ContinuePanel", PanelBg);
        gm.continuePanel = cont.gameObject;
        Text(cont, "Title", "운석에 맞았어요!", 80, Ink, 110);
        gm.continueScore = Text(cont, "Score", "0", 170, StarYellow, 200);
        Text(cont, "Ask", "한 번 더 해 볼까요?", 44, Muted, 70);
        gm.continueAdButton = Btn(cont, "광고 보고 이어하기", AdGreen, Dark, gm.OnContinueAd);
        gm.continueAdInfo = Text(cont, "AdInfo", "광고를 끝까지 보면 맞은 자리에서 이어해요", 34, Muted, 56);
        Btn(cont, "그만하기", Ghost, Ink, gm.OnGiveUp);

        // 결과
        Transform result = Panel(c, "ResultPanel", PanelBg);
        gm.resultPanel = result.gameObject;
        gm.resultTitle = Text(result, "Title", "결과", 80, Ink, 110);
        gm.resultScore = Text(result, "Score", "0", 170, StarYellow, 200);
        gm.resultInfo = Text(result, "Info", "별 0개   0초\n최고 기록 0", 44, Ink, 130);
        Btn(result, "다시 하기", StarYellow, Dark, gm.OnAgain);
        Btn(result, "메뉴로", Ghost, Ink, gm.OnToMenu);

        // 토스트 (Canvas 바로 아래, 맨 위에 그려지게 마지막에 만듦)
        GameObject box = new GameObject("Toast", typeof(RectTransform), typeof(Image));
        box.transform.SetParent(c, false);
        RectTransform br = box.GetComponent<RectTransform>();
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f);
        br.pivot = new Vector2(0.5f, 0f);
        br.anchoredPosition = new Vector2(0f, 120f);
        br.sizeDelta = new Vector2(980f, 130f);
        Image bi = box.GetComponent<Image>();
        bi.color = new Color(0f, 0f, 0f, 0.8f);
        bi.raycastTarget = false;
        TMP_Text tt = NewText(box.transform, "Text", "알림", 36, Ink);
        Stretch(tt.rectTransform);
        tt.alignment = TextAlignmentOptions.Center;
        gm.toastText = tt;
        gm.toastBox = box;

        cont.gameObject.SetActive(false);
        result.gameObject.SetActive(false);
        EditorUtility.SetDirty(gm);
        EditorUtility.SetDirty(player);
        EditorUtility.SetDirty(adStats);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), GamePath);
    }

    // =====================================================================
    // Firebase 키와 주소를 이미 만든 씬에 넣기 (0번 창의 버튼)
    public static void ApplyFirebaseToScenes()
    {
        if (!File.Exists(LoginPath) || !File.Exists(MenuPath))
        {
            EditorUtility.DisplayDialog("유성냥", "씬이 아직 없어요. 메뉴 '1. 씬 자동 만들기' 를 먼저 실행하면 이 값이 들어가요.", "확인");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EditorSceneManager.OpenScene(LoginPath);
        AuthManager auth = FindFirst<AuthManager>();
        if (auth != null) { auth.apiKey = FirebaseSettingsWindow.ApiKey; EditorUtility.SetDirty(auth); }
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

        EditorSceneManager.OpenScene(MenuPath);
        DummyIAP iap = FindFirst<DummyIAP>();
        if (iap != null) { iap.dbUrl = FirebaseSettingsWindow.DbUrl; EditorUtility.SetDirty(iap); }
        ScoreSaver saver = FindFirst<ScoreSaver>();
        if (saver != null) { saver.dbUrl = FirebaseSettingsWindow.DbUrl; EditorUtility.SetDirty(saver); }
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

        if (File.Exists(GamePath))
        {
            EditorSceneManager.OpenScene(GamePath);
            AdStats adStats = FindFirst<AdStats>();
            if (adStats != null) { adStats.dbUrl = FirebaseSettingsWindow.DbUrl; EditorUtility.SetDirty(adStats); }
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        EditorSceneManager.OpenScene(LoginPath);
        EditorUtility.DisplayDialog("유성냥", "Login 씬의 AuthManager, Menu 씬의 DummyIAP 와 ScoreSaver, Game 씬의 AdStats 에 넣었어요.", "확인");
    }

    static T FindFirst<T>() where T : Object
    {
#if UNITY_2022_2_OR_NEWER
        return Object.FindFirstObjectByType<T>();
#else
        return Object.FindObjectOfType<T>();
#endif
    }

    // =====================================================================
    // 공통 오브젝트
    static void MakeCamera()
    {
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Night;
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        camGo.AddComponent<AudioListener>();
    }

    static void MakeBackground()
    {
        GameObject bg = new GameObject("Background");
        Random.InitState(7);
        for (int i = 0; i < 45; i++)
        {
            GameObject dot = SpriteObject("BgStar", circle, new Color(1f, 1f, 1f, Random.Range(0.25f, 0.8f)), -10, bg.transform);
            dot.transform.position = new Vector3(Random.Range(-3f, 3f), Random.Range(-4.2f, 5.2f), 0f);
            float s = Random.Range(0.03f, 0.08f);
            dot.transform.localScale = new Vector3(s, s, 1f);
        }
        GameObject roof = SpriteObject("Roof", square, Hex("16122F"), -5, bg.transform);
        roof.transform.position = new Vector3(0f, -5.1f, 0f);
        roof.transform.localScale = new Vector3(12f, 1.2f, 1f);
    }

    static Transform MakeCanvas()
    {
        GameObject canvasGo = new GameObject("Canvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
        return canvasGo.transform;
    }

    // ---------- UI 도우미
    static Transform Panel(Transform parent, string name, Color bg)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>());
        Image img = go.GetComponent<Image>();
        img.color = bg;
        img.raycastTarget = bg.a > 0f;
        VerticalLayoutGroup v = go.GetComponent<VerticalLayoutGroup>();
        v.childAlignment = TextAnchor.MiddleCenter;
        v.spacing = 24f;
        v.padding = new RectOffset(60, 60, 90, 90);
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = false;
        v.childForceExpandHeight = false;
        return go.transform;
    }

    static TMP_Text Text(Transform parent, string name, string text, float size, Color color, float height)
    {
        TMP_Text t = NewText(parent, name, text, size, color);
        t.alignment = TextAlignmentOptions.Center;
        LayoutElement le = t.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 960f;
        le.preferredHeight = height;
        return t;
    }

    static TMP_Text NewText(Transform parent, string name, string text, float size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    static TMP_Text Corner(Transform parent, string name, string text, TextAlignmentOptions align, Vector2 anchor, Vector2 pos)
    {
        TMP_Text t = NewText(parent, name, text, 70, Ink);
        RectTransform r = t.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = new Vector2(480f, 110f);
        t.alignment = align;
        return t;
    }

    static void Space(Transform parent, float height)
    {
        GameObject go = new GameObject("Space", typeof(RectTransform), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        go.GetComponent<LayoutElement>().preferredHeight = height;
    }

    static Button Btn(Transform parent, string label, Color bg, Color fg, UnityAction action)
    {
        Button b = NewButton(parent, label, bg, fg, 116f, 48f);
        UnityEventTools.AddPersistentListener(b.onClick, action);   // On Click() 칸에 저장되는 연결
        return b;
    }

    static Button NewButton(Transform parent, string label, Color bg, Color fg, float height, float fontSize)
    {
        GameObject go = new GameObject("Btn " + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = bg;
        Button b = go.GetComponent<Button>();
        b.targetGraphic = img;
        LayoutElement le = go.GetComponent<LayoutElement>();
        le.preferredWidth = 780f;
        le.preferredHeight = height;
        TMP_Text t = NewText(go.transform, "Text (TMP)", label, fontSize, fg);
        Stretch(t.rectTransform);
        t.alignment = TextAlignmentOptions.Center;
        return b;
    }

    static Toggle MakeToggle(Transform parent, string label)
    {
        GameObject go = new GameObject("ShieldToggle", typeof(RectTransform), typeof(Toggle), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        LayoutElement le = go.GetComponent<LayoutElement>();
        le.preferredWidth = 780f;
        le.preferredHeight = 80f;

        GameObject boxGo = new GameObject("Box", typeof(RectTransform), typeof(Image));
        boxGo.transform.SetParent(go.transform, false);
        RectTransform br = boxGo.GetComponent<RectTransform>();
        br.anchorMin = br.anchorMax = br.pivot = new Vector2(0f, 0.5f);
        br.anchoredPosition = new Vector2(20f, 0f);
        br.sizeDelta = new Vector2(64f, 64f);
        Image boxImg = boxGo.GetComponent<Image>();
        boxImg.color = Ghost;

        GameObject checkGo = new GameObject("Check", typeof(RectTransform), typeof(Image));
        checkGo.transform.SetParent(boxGo.transform, false);
        RectTransform cr = checkGo.GetComponent<RectTransform>();
        cr.anchorMin = Vector2.zero; cr.anchorMax = Vector2.one;
        cr.offsetMin = new Vector2(12f, 12f); cr.offsetMax = new Vector2(-12f, -12f);
        Image checkImg = checkGo.GetComponent<Image>();
        checkImg.color = StarYellow;

        TMP_Text t = NewText(go.transform, "Label", label, 40, Ink);
        RectTransform tr = t.rectTransform;
        tr.anchorMin = new Vector2(0f, 0f); tr.anchorMax = new Vector2(1f, 1f);
        tr.offsetMin = new Vector2(110f, 0f); tr.offsetMax = Vector2.zero;
        t.alignment = TextAlignmentOptions.MidlineLeft;

        Toggle tg = go.GetComponent<Toggle>();
        tg.targetGraphic = boxImg;
        tg.graphic = checkImg;
        tg.isOn = false;
        return tg;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    // ---------- 월드 오브젝트, 프리팹
    static GameObject SpriteObject(string name, Sprite sprite, Color color, int order, Transform parent)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return go;
    }

    static FallingItem MakeItemPrefab(string name, Sprite sprite, Color color, float scale, ItemKind kind, int value)
    {
        GameObject go = SpriteObject(name, sprite, color, 3, null);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.radius = kind == ItemKind.Meteor ? 0.4f : 0.45f;
        col.isTrigger = true;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        FallingItem item = go.AddComponent<FallingItem>();
        item.kind = kind;
        item.value = value;
        string path = Root + "/Prefabs/" + name + ".prefab";
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return saved.GetComponent<FallingItem>();
    }

    // ---------- 그림을 코드로 그려서 PNG 로 저장
    delegate Color Pixel(float x, float y);   // x, y: 0~1 (왼쪽 아래가 0,0)

    static Sprite MakeSprite(string name, int size, Pixel pixel)
    {
        string path = Root + "/Sprites/" + name + ".png";
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = pixel((x + 0.5f) / size, (y + 0.5f) / size);
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = size;             // 그림 하나 = 1 유닛
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.filterMode = FilterMode.Bilinear;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    static float Dist(float x, float y, float cx, float cy)
    {
        return Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
    }

    static bool InStar(float x, float y)
    {
        Vector2[] pts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float r = i % 2 == 0 ? 0.48f : 0.2f;
            pts[i] = new Vector2(0.5f + Mathf.Cos(a) * r, 0.5f + Mathf.Sin(a) * r);
        }
        return InPolygon(new Vector2(x, y), pts);
    }

    static bool InPolygon(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
        }
        return inside;
    }

    static Color CatPixel(float x, float y)
    {
        Vector2 p = new Vector2(x, y);
        bool head = Dist(x, y, 0.5f, 0.45f) < 0.33f;
        bool earL = InPolygon(p, new[] { new Vector2(0.2f, 0.6f), new Vector2(0.27f, 0.93f), new Vector2(0.45f, 0.72f) });
        bool earR = InPolygon(p, new[] { new Vector2(0.8f, 0.6f), new Vector2(0.73f, 0.93f), new Vector2(0.55f, 0.72f) });
        if (!head && !earL && !earR) return Color.clear;
        if (Dist(x, y, 0.38f, 0.5f) < 0.045f || Dist(x, y, 0.62f, 0.5f) < 0.045f) return Hex("2B1A10");   // 눈
        if (Dist(x, y, 0.5f, 0.4f) < 0.03f) return Hex("FF6F8A");                                         // 코
        if (y > 0.66f && y < 0.78f && (Mathf.Abs(x - 0.44f) < 0.018f || Mathf.Abs(x - 0.56f) < 0.018f) && head)
            return Hex("E0702A");                                                                          // 줄무늬
        if (Dist(x, y, 0.5f, 0.3f) < 0.13f) return Hex("FFD7B0");                                         // 입 주변
        return CatOrange;
    }

    static Color MeteorPixel(float x, float y)
    {
        if (Dist(x, y, 0.5f, 0.5f) >= 0.47f) return Color.clear;
        if (Dist(x, y, 0.38f, 0.6f) < 0.11f || Dist(x, y, 0.64f, 0.38f) < 0.08f || Dist(x, y, 0.62f, 0.68f) < 0.05f)
            return Hex("6B4236");
        return Hex("8A5A4A");
    }

    static Color Hex(string hex)
    {
        Color c;
        ColorUtility.TryParseHtmlString("#" + hex, out c);
        return c;
    }

    // ---------- Assets 안의 한글 ttf/otf 찾기
    static Font FindKoreanTTF()
    {
        string[] hints = { "KR", "Kor", "kor", "Noto", "Nanum", "Pretendard", "Gothic", "한" };
        List<string> fonts = AssetDatabase.FindAssets("t:Font", new[] { "Assets" })
            .Select(g => AssetDatabase.GUIDToAssetPath(g))
            .Where(p => p.EndsWith(".ttf") || p.EndsWith(".otf") || p.EndsWith(".TTF") || p.EndsWith(".OTF"))
            .ToList();
        string pick = fonts.FirstOrDefault(p => hints.Any(h => Path.GetFileName(p).Contains(h))) ?? fonts.FirstOrDefault();
        return pick == null ? null : AssetDatabase.LoadAssetAtPath<Font>(pick);
    }

    // ---------- 한글 폰트 찾기 (없으면 Assets 안의 한글 ttf/otf 로 만들어 저장)
    static TMP_FontAsset FindKoreanFont()
    {

        foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { "Assets" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileName(p).StartsWith("KR_"))
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p);
        }

        Font src = koreanTTF;
        if (src == null) return TMP_Settings.defaultFontAsset;
        TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(src);   // 동적 폰트: 쓰는 글자가 자동으로 추가됨
        if (fa == null) return TMP_Settings.defaultFontAsset;
        fa.name = "KR_" + src.name;
        string path = Root + "/Fonts/KR_" + src.name + " SDF.asset";
        AssetDatabase.CreateAsset(fa, path);
        fa.atlasTexture.name = fa.name + " Atlas";
        fa.material.name = fa.name + " Material";
        AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    // =====================================================================
    [MenuItem("유성냥/2. 웹 빌드 설정 적용", false, 2)]
    public static void ApplyWebSettingsMenu() { ApplyWebSettings(true); }

    static void ApplyWebSettings(bool showDialog)
    {
        PlayerSettings.defaultWebScreenWidth = 540;      // 세로 9:16
        PlayerSettings.defaultWebScreenHeight = 960;
        PlayerSettings.runInBackground = true;
        PlayerSettings.WebGL.template = "APPLICATION:Default";   // 유니티 로고, 로딩 바, 전체 화면 버튼
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;   // 9강: 25MiB 제한을 넘지 않게
        PlayerSettings.WebGL.decompressionFallback = true;       // 9강: 이중 압축 문제를 유니티 로더가 직접 해결 (.unityweb)
#if UNITY_2021_2_OR_NEWER
        PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);   // 9강 권장값
#endif
        AssetDatabase.SaveAssets();
        if (showDialog)
            EditorUtility.DisplayDialog("유성냥", "웹 빌드 설정을 적용했어요.\n세로 540x960, Brotli + Decompression Fallback, Managed Stripping Medium, Default 템플릿", "확인");
    }

    // =====================================================================
    [MenuItem("유성냥/3. 웹 빌드 (WebGL)", false, 3)]
    public static void BuildWeb()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            EditorUtility.DisplayDialog("WebGL 모듈 없음",
                "Unity Hub → Installs → 이 에디터 버전 → Add modules 에서 Web Build Support 를 설치해 주세요.", "확인");
            return;
        }
        if (!File.Exists(LoginPath))
        {
            EditorUtility.DisplayDialog("유성냥", "먼저 '1. 씬 자동 만들기' 를 실행해 주세요.", "확인");
            return;
        }
        if (!FirebaseSettingsWindow.IsFilled &&
            !EditorUtility.DisplayDialog("유성냥", "Firebase 키와 주소가 비어 있으면 배포본에서 로그인이 안 돼요. 그래도 빌드할까요?", "빌드", "취소"))
            return;

        // 9강 구조: 프로젝트(저장소) 루트의 web 폴더에 빌드. wrangler.jsonc 의 assets.directory 가 ./web
        string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "web");
        string oldBuild = Path.Combine(dir, "Build");
        if (Directory.Exists(oldBuild)) Directory.Delete(oldBuild, true);   // 압축 방식이 바뀌어도 옛 파일이 남지 않게 비움

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        ApplyWebSettings(false);
        BuildPlayerOptions opt = new BuildPlayerOptions
        {
            scenes = new[] { LoginPath, MenuPath, GamePath },
            locationPathName = dir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(opt);
        bool ok = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
        EditorUtility.DisplayDialog("유성냥", ok
            ? "빌드 완료: " + dir + "\n\nweb/Build 파일이 .unityweb 으로 끝나는지 확인한 뒤 Fork 에서 커밋, 푸시하면 Cloudflare 가 자동으로 배포해요."
            : "빌드 실패. Console 창의 빨간 오류를 확인해 주세요.", "확인");
    }
}
