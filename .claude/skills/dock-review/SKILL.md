---
name: dock-review
description: PineDock(윈도우 맥 스타일 독)을 빌드·자동 점검·스크린샷으로 검토하고, 요구사항 검토 에이전트와 UI 비평 에이전트를 돌려 고칠 목록을 만든 뒤 고치는 반복 루프. "독 검토", "PineDock 리뷰", "독 다듬어줘", "/dock-review" 에 사용.
---

# PineDock 검토 루프

PineDock 폴더: 이 스킬이 있는 프로젝트 루트 (`PineDock.exe`, `src/*.cs`, `docs/`).

## 1. 검증 (항상 먼저)
PowerShell 에서 실행한다 (Git Bash 는 `/cfg` 같은 인자를 경로로 바꿔 버려서 안 됨):

```
powershell -NoProfile -ExecutionPolicy Bypass -File tools\verify.ps1
```

- 빌드 → `/test` 자동 점검(PASS/FAIL) → `shots\latest\*.png` 스크린샷.
- 테스트용 설정은 `.testcfg` 폴더를 쓴다. 사용자의 실제 설정(%APPDATA%\PineDock)은 건드리지 않는다.
- 하나라도 FAIL 이면 그것부터 고친다.

## 2. 검토 에이전트 두 개를 동시에 (백그라운드)
`.claude/agents/` 의 정의를 그대로 프롬프트로 넘긴다 (에이전트 정의가 아직 로드되지 않았으면 general-purpose 에 파일 내용을 붙여서):

- **dock-requirements** — `docs/요구사항.md` 의 R1~R25 를 코드와 테스트 결과로 하나씩 판정.
- **dock-ui-critic** — `shots/latest` 스크린샷을 보고 `docs/디자인원칙.md` 기준으로 시각 문제를 찾음.

둘 다 "고칠 목록(심각도 순, 파일:줄 포함)" 만 돌려준다. 코드는 고치지 않는다.

## 3. 고치기
- 두 보고를 합쳐 심각도 순으로 고친다. 한 번에 다 고치고 1단계를 다시 돌린다.
- 새 기능을 넣으면 `docs/요구사항.md` 에 R 번호를 추가하고, `src/Program.cs` 의 `Tests.Body()` 에 점검을, `tools/verify.ps1` 에 스크린샷을 추가한다.
- 2회 반복해도 남는 항목은 사용자에게 보고하고 멈춘다.

## 4. 금지
- 사용자 동의 없이 자동 시작(레지스트리 Run) 켜기, 실제 설정 폴더 덮어쓰기, 사용자가 켜 둔 PineDock 끄기.
- 실제 브랜드 로고 복제 (크롬·카카오 등은 일반 글리프 + 색으로만).
