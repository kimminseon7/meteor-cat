using UnityEngine;
using UnityEditor;

// 0. Firebase 설정 창: 웹 API 키와 Realtime Database 주소를 한 번만 넣으면
// 씬을 만들 때 AuthManager, DummyIAP, ScoreSaver, AdStats 의 칸에 자동으로 들어감
public class FirebaseSettingsWindow : EditorWindow
{
    const string KeyPref = "MeteorCat.ApiKey", UrlPref = "MeteorCat.DbUrl";

    public static string ApiKey { get { return EditorPrefs.GetString(KeyPref, "").Trim(); } }
    public static string DbUrl { get { return EditorPrefs.GetString(UrlPref, "").Trim().TrimEnd('/'); } }   // 끝의 / 는 뺌 (10강 4.1)
    public static bool IsFilled { get { return ApiKey != "" && DbUrl != ""; } }

    public static void Open()
    {
        FirebaseSettingsWindow w = GetWindow<FirebaseSettingsWindow>(true, "Firebase 설정");
        w.minSize = new Vector2(520f, 230f);
    }

    void OnGUI()
    {
        EditorGUILayout.HelpBox("10강에서 만든 Firebase 프로젝트의 값을 넣어 주세요.\n" +
            "웹 API 키: 프로젝트 설정 → 일반 탭 (AIza 로 시작)\n" +
            "Database 주소: Realtime Database → 데이터 탭 위쪽 주소 (끝의 / 없이)", MessageType.Info);
        EditorGUI.BeginChangeCheck();
        string key = EditorGUILayout.TextField("웹 API 키", EditorPrefs.GetString(KeyPref, ""));
        string url = EditorGUILayout.TextField("Database 주소", EditorPrefs.GetString(UrlPref, ""));
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetString(KeyPref, key);
            EditorPrefs.SetString(UrlPref, url);
        }
        if (url.Trim().EndsWith("/")) EditorGUILayout.HelpBox("주소 끝의 / 는 자동으로 빼고 넣어요.", MessageType.None);
        GUILayout.Space(8f);
        if (GUILayout.Button("지금 씬에 적용 (이미 씬을 만든 경우)", GUILayout.Height(30f)))
            MeteorCatBuilder.ApplyFirebaseToScenes();
    }
}
