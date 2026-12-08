# 유성냥 (Meteor Cat) — 수업 구조 버전

수업에서 배운 것을 그대로 쓰는 구조예요.

| 강의 | 쓰는 것 | 유성냥에서 |
|---|---|---|
| 9강 | Cloudflare Workers + GitHub 푸시 자동 배포 | web 폴더의 유니티 빌드만 올림 (서버 코드 없음) |
| 10강 | Firebase 익명 로그인 (AuthManager), Realtime Database (ScoreSaver) | Login 씬 게스트 로그인, scores/{uid} 에 최고 점수 |
| 11강 | DummyAds (교수님 코드), AdStats | 보상형 광고로 이어하기, 판 사이 전면 광고 (빈도 제한), 광고 횟수를 adstats/{uid} 에 기록 |
| 13강 | DummyIAP (교수님 코드), Shop | 코인 100 / 코인 550 / 광고 제거, 코인으로 방패 |

## 들어 있는 것 (유니티 프로젝트 폴더 = 저장소 루트에 그대로 풀기)
```
내 유니티 프로젝트/
├─ Assets/
│  ├─ Scripts/
│  │  ├─ AuthManager.cs   10강 실습 5 그대로 (Login 씬)
│  │  ├─ MenuUI.cs        10강 MenuUI + 최고 점수, 방패, 시작 (Menu 씬)
│  │  ├─ Shop.cs          13강 Shop 을 상품 3개로 (Menu 씬)
│  │  ├─ ScoreSaver.cs    10강 ScoreSaver + 최고 점수 읽기 (Menu 씬에 두고 계속 유지)
│  │  ├─ GameManager.cs   게임 흐름 (Game 씬, 수업의 ScoreManager 역할)
│  │  ├─ AdStats.cs       11강 실습 12 그대로 (Game 씬)
│  │  ├─ Player.cs, FallingItem.cs
│  │  └─ DummyAds.cs      교수님 코드 그대로
│  ├─ DummyIAP/
│  │  ├─ DummyIAP.cs          교수님 코드 그대로
│  │  └─ firebase_rules.txt   교수님 규칙 그대로
│  └─ Editor/
│     ├─ MeteorCatBuilder.cs      씬 자동 생성기 (빌드에는 안 들어감)
│     └─ FirebaseSettingsWindow.cs  Firebase 키와 주소 입력 창
├─ web/                        유니티 웹 빌드가 들어갈 폴더 (9강)
├─ wrangler.jsonc              9강의 세 줄 그대로 (name 만 meteor-cat)
└─ firebase_rules_meteor_cat.txt  10강 + 11강 + 13강 규칙을 합친 전체 규칙
```

## 순서

### 1. 준비 (수업에서 이미 했다면 건너뛰기)
- 10강 실습 1~3, 6: Firebase 프로젝트, 익명 로그인 켜기, 웹 API 키, Realtime Database
- 9강 실습 3: GitHub 저장소와 Cloudflare 연결

### 2. Firebase 규칙
Realtime Database > 규칙 탭에 `firebase_rules_meteor_cat.txt` 의 { } 전체를 붙여 넣고 게시
(이미 scores 규칙이 있다면 11강 실습 13 의 adstats 블록과 13강 실습 2 의 두 블록만 붙여도 같음)

### 3. 유니티
1. 이 zip 을 프로젝트 폴더(Assets 가 있는 곳)에 그대로 풀기
2. 한글 폰트 파일(예: Google Fonts 의 NotoSansKR-Regular.ttf)을 Assets 아래에 넣기
3. Window → TextMeshPro → Import TMP Essential Resources
4. File → Build Profiles → Web → Switch Platform
5. 메뉴 유성냥 → 0. Firebase 설정 → 웹 API 키, Database 주소 입력 (창 닫아도 저장됨)
6. 메뉴 유성냥 → 1. 씬 자동 만들기
   - Login, Menu, Game 씬 세 개 (Assets/MeteorCat), Scene List 순서도 Login 이 맨 위
   - AuthManager 의 Api Key, DummyIAP·ScoreSaver·AdStats 의 Db Url 이 자동으로 들어감
   - DummyIAP 상품 3개 (coin_100, coin_550, no_ads) 도 자동으로 들어감
7. Game 창 해상도를 9:16 (예: 1080x1920) 으로 바꾸고, **Login 씬에서** Play

### 4. 확인 (수업 과제 기준)
| 확인할 것 | 강의 |
|---|---|
| 게스트 로그인 → Menu 에 '손님 ○○○○○○' | 10강 |
| 로그아웃 → 다시 게스트 로그인 → 같은 손님 번호, 같은 최고 기록 | 10강 |
| 한 판 → Firebase 데이터 탭에 scores > 내 uid > name, score | 10강 |
| 다시 하기 두 번째부터 전면 광고 (30초 간격, Game 씬 GameManager 의 Ad Cooldown) | 11강 실습 4 |
| 운석에 맞음 → 광고 보고 이어하기 → 끝까지 보면 이어짐, 중간에 닫으면 그대로 | 11강 실습 6, 7 |
| DummyAds 의 No Fill 체크 → 이어하기 버튼이 숨겨지고 그만하기로 진행 | 11강 실습 8 |
| Firebase 데이터 탭에 adstats > 내 uid > interstitial, rewarded 숫자 | 11강 실습 14 |
| 코인 100개 구매 → 코인 100. 취소 → 그대로 | 13강 실습 6 |
| DummyIAP 의 Test Mode 를 Always Fail / Pending 으로 → 실패, 대기 후 자동 지급 | 13강 실습 7 |
| 광고 제거 구매 → 전면 광고 안 뜸, 보상형 광고는 그대로 | 13강 실습 8 |
| 상점 화면에서 '방패 끼고 시작' 체크 → 돌아가기 → 시작하기 → 코인 20 줄고 운석 1번을 막음 (코인 20 미만이면 고를 수 없음) | 13강 실습 9 |
| Firebase 데이터 탭에 wallets > 내 uid > coins, purchases > 내 uid > 거래 번호 | 13강 실습 10 |

### 5. 빌드와 배포 (9강)
1. 메뉴 유성냥 → 3. 웹 빌드 (WebGL) → 프로젝트의 web 폴더에 빌드됨
   (Brotli + Decompression Fallback, Managed Stripping Medium 자동 적용)
2. web/Build 파일이 .unityweb 으로 끝나는지, 가장 큰 파일이 25MB 보다 작은지 확인
3. Fork 에서 커밋 → 푸시 → Cloudflare 자동 배포 → https://meteor-cat.<내 계정>.workers.dev
4. 폰으로 접속 → 게스트 로그인 → 새로고침 → 다시 게스트 로그인 → 같은 손님 번호

## 코인과 광고를 쓰는 곳
| 쓰는 곳 | 얻는 방법 |
|---|---|
| 방패 끼고 시작 (운석 1번 막기) | 코인 20 (상점 화면 위쪽에서 선택, 판마다) |
| 운석에 맞은 뒤 이어하기 (판당 1번) | 보상형 광고를 끝까지 보기 |

코인은 방패에만 써요 (13강 2.11 '쓸 곳이 먼저'). 값은 MenuUI.ShieldCost 에서 바꿈.
광고가 준비되지 않았으면 이어하기 버튼이 꺼지고, '그만하기' 로 결과 화면에 갈 수 있어요.

## 자주 나는 문제
| 증상 | 원인과 조치 |
|---|---|
| 게스트 로그인 후 HTTP 400 | 익명 로그인이 꺼져 있거나 API 키 오타 (10강 4.1) |
| 두 번째 로그인부터 400 | 저장된 refreshToken 이 무효 → 한 번 더 누르면 새 손님으로 가입 |
| Menu 에 '로그인 전' 이라고 나옴 | Menu 씬에서 바로 재생함 → Login 씬에서 재생 |
| 코인이 '불러오는 중' 에서 멈춤, 상점 버튼 안 눌림 | Console 의 DummyIAP 초기화 실패 메시지 확인: 규칙 게시, Db Url, 로그인 1시간 경과 (13강 4.1) |
| 결제는 됐는데 '서버 기록 실패' | 규칙에 purchases 가 없음 |
| save failed 401 | 규칙 오타 또는 로그인 1시간 경과 → 로그아웃 후 다시 로그인 |
| save failed 404 | Db Url 끝에 / (0번 창은 자동으로 빼지만 Inspector 에 직접 넣었다면 확인) |
| 로딩 바에서 멈춤, SyntaxError | Decompression Fallback 꺼짐 → 메뉴 2번 → 다시 빌드 → 푸시 (9강 5.1) |
| 배포 실패: 25 MiB | 비압축 빌드 → 메뉴 2번 (Brotli) → 다시 빌드 |
| 한글이 네모 | 한글 ttf 를 Assets 에 넣고 메뉴 1번을 다시 실행 |
| 메뉴에 유성냥이 안 보임 | Console 의 빨간 컴파일 오류부터. 이전 버전의 Api.cs 가 남아 있으면 지우기 |
