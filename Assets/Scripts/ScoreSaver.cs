using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections;

// 10강 실습 7 의 ScoreSaver 에 두 가지를 더함
//   1. Menu 씬에 두고 씬이 바뀌어도 유지 (DummyIAP 와 같은 방식). Db Url 을 한 곳에만 넣으면 됨
//   2. LoadBest: Menu 에 서버의 내 최고 점수를 보여 줌 (다시 접속해도 같은 기록인지 확인용)
//   3. 저장 중에 또 저장이 오면 (빠르게 다시 하기를 눌렀을 때 등) 끝난 뒤 이어서 저장
// 저장 위치와 형식은 10강과 같음: scores/{uid} = { name, score } → 10강 규칙 그대로 동작
public class ScoreSaver : MonoBehaviour
{
    public string dbUrl;                       // Realtime Database 주소. 끝에 / 없이
    public static ScoreSaver Instance;         // 다른 스크립트에서 ScoreSaver.Instance 로 접근
    public static int Best;                    // 마지막으로 서버에서 읽었거나 저장한 내 최고 점수
    bool busy;                                 // 저장 요청이 진행 중인가
    int pending;                               // 저장 중에 들어온 점수

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }   // Menu 에 다시 들어와도 하나만 유지
        Instance = this; DontDestroyOnLoad(gameObject);
    }

    string Url() { return dbUrl.TrimEnd('/') + "/scores/" + AuthManager.Uid + ".json?auth=" + AuthManager.IdToken; }

    public void Save(int score)
    {
        if (AuthManager.Uid == "") return;                 // 로그인 전이면 보내지 않음
        if (busy) { pending = Mathf.Max(pending, score); return; }   // 저장 중이면 끝난 뒤 이어서
        busy = true; StartCoroutine(Put(score));
    }

    public void LoadBest(Action<int> onLoaded)
    {
        if (AuthManager.Uid == "") return;
        StartCoroutine(Get(onLoaded));
    }

    IEnumerator Get(Action<int> onLoaded)
    {
        using (UnityWebRequest get = UnityWebRequest.Get(Url()))
        {
            yield return get.SendWebRequest();
            if (get.result != UnityWebRequest.Result.Success) { Debug.LogWarning("best load failed " + get.error); yield break; }
            string old = get.downloadHandler.text;                     // 저장된 적이 없으면 null
            Best = old.StartsWith("{") ? JsonUtility.FromJson<ScoreData>(old).score : 0;
        }
        if (onLoaded != null) onLoaded(Best);
    }

    IEnumerator Put(int score)
    {
        string url = Url();
        UnityWebRequest get = UnityWebRequest.Get(url);
        yield return get.SendWebRequest();             // 서버에 있는 내 기록을 먼저 읽음. 없으면 null
        string old = get.downloadHandler.text;
        int best = old.StartsWith("{") ? JsonUtility.FromJson<ScoreData>(old).score : 0;
        get.Dispose();
        if (score > best)                              // 서버 기록이 더 높으면 덮어쓰지 않음
        {
            string body = "{\"name\":\"" + AuthManager.Name + "\",\"score\":" + score + "}";
            UnityWebRequest req = UnityWebRequest.Put(url, body);
            req.SetRequestHeader("Content-Type", "application/json");
            yield return req.SendWebRequest();
            bool ok = req.result == UnityWebRequest.Result.Success;
            Debug.Log(ok ? "saved" : "save failed " + req.error);
            if (ok) best = score;
            req.Dispose();
        }
        Best = Mathf.Max(Best, best);
        busy = false;
        if (pending > 0) { int next = pending; pending = 0; Save(next); }
    }
}

[System.Serializable] public class ScoreData { public string name; public int score; }
