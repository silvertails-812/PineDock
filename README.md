# PineDock 🌲

Windows용 맥 스타일 독. 깔자마자 쓸 수 있고, 아이콘이 한 세트처럼 보이게 만들어 줍니다.

![독](docs/images/dock-hover.png)

## 내려받기

**[최신 버전 zip 내려받기 (Releases)](../../releases/latest)** → 압축을 풀고 `PineDock.exe` 실행.

- Windows 10/11, .NET Framework 4.8 (Windows에 기본으로 들어 있음). 설치 과정 없음.
- 서명되지 않은 exe라 처음 실행할 때 "Windows의 PC 보호" 창이 뜰 수 있습니다 → **추가 정보 → 실행**.
- 설정은 `%APPDATA%\PineDock` 에 저장됩니다. 다른 PC로 옮길 때는 설정 → 백업 → 내보내기/가져오기.

## 기능

**아이콘**
- 기본 아이콘 100개 (시스템·웹·문서·개발·소통·미디어·그래픽·게임·생활)
- 스타일 팩 9종 — 원본 · 젤리 · 파스텔 · 글래스 · 네온 · 다크 · 라이트 모노 · 클레이 · 테마 톤
- **새 프로그램을 넣으면 아이콘이 자동으로 만들어짐** — 아는 앱(200개 이상)은 맞는 글리프 + 그 앱의 대표 색, 모르는 앱은 원래 아이콘의 실루엣 + 대표 색으로 현재 스타일에 맞춰 구움
- 아이콘 바꾸기 창: 검색, 카테고리, 색, 원본, 내 이미지 파일(.png/.ico/.jpg)

![스타일 팩](docs/images/packs.png)

**독**
- 호버 확대, 실행할 때 튀어오름, 테마 7종, 아이콘 모양 5종, 크기 4단계, 화면 아래/위, 모니터 선택
- 끌어서 순서 바꾸기, 독 밖으로 끌어내면 제거, 파일을 끌어다 놓으면 그 자리에 추가
- 앱 아이콘에 파일을 놓으면 그 앱으로 열기, 휴지통에 놓으면 휴지통으로
- 폴더 스택(누르면 위로 펼쳐지는 격자), 휴지통, 구분선, 바탕화면 보기
- 실행 중 표시(창 수만큼 점), 실행 중인 다른 앱도 표시, 클릭으로 앞으로/최소화/창 전환
- 자동 숨기기, 전체 화면 앱에서 비키기, **Ctrl+Alt+D** 로 숨기기/보이기
- 설치된 앱 목록에서 골라 넣기, 설정 백업/가져오기, Windows 시작 시 실행

![설정](docs/images/ui-settings1.png)

## 직접 빌드

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1          # src\*.cs → PineDock.exe
powershell -ExecutionPolicy Bypass -File tools\verify.ps1   # 빌드 + 자동 점검 + 스크린샷 + 성능 측정
```

Visual Studio 없이 Windows에 들어 있는 C# 컴파일러(.NET Framework 4.x `csc.exe`)만 씁니다. 검증 명령은 [docs/검증.md](docs/검증.md), 요구사항은 [docs/요구사항.md](docs/요구사항.md).
