# FancyZones Hotkeys

[English](README.md) · **한국어** · [설정 예시](presets.yaml) · [빌드](#빌드와-테스트)

활성 창을 원하는 모니터나 PowerToys FancyZones의 사용자 지정 영역으로 옮기는 Windows 트레이 앱입니다. **Shift를 500ms 안에 세 번 눌렀다 떼면** 현재 모니터의 중앙에 창이 놓입니다.

중앙 정렬과 모니터 이동은 이 앱만으로 동작합니다. 영역 단축키를 사용하려면 FancyZones에서 사용자 지정 그리드나 캔버스를 만드세요. 레이아웃 편집과 Shift 드래그는 계속 FancyZones에서 처리합니다.

<p align="center">
  <img src="assets/fancyzones_hotkey.gif" width="800" alt="단축키로 모니터 사이에서 창을 이동하는 모습">
</p>

## 다운로드 · Windows x64

[설치 파일](https://github.com/EggR0/FancyZones-Hotkeys/releases/download/v2.1.0/FancyZonesHotkeys_Setup_v2.1.0.exe) · [포터블 ZIP](https://github.com/EggR0/FancyZones-Hotkeys/releases/download/v2.1.0/FancyZonesHotkeys_Portable_v2.1.0.zip) · [변경 내역과 체크섬](https://github.com/EggR0/FancyZones-Hotkeys/releases/tag/v2.1.0)

두 패키지 모두 .NET 런타임을 포함합니다. 업데이트 전에 기존 앱을 종료하세요. 설치 프로그램은 기존 `presets.yaml`을 유지하고 새 예시를 `presets.example.yaml`로 제공합니다. 포터블 버전은 새 폴더에 압축을 풀고 기존 설정을 옮기세요.

## 처음 실행하기

1. 설치 파일을 실행하거나 쓰기 가능한 폴더에 포터블 ZIP 전체를 풉니다. 단축키 충돌을 피하려면 한 버전만 실행하세요.
2. `FancyZonesHotkeys.exe`를 실행하고 트레이 아이콘을 우클릭한 뒤 **모니터 번호 및 단축키 지정...**을 엽니다.
3. 각 화면에 나타나는 번호와 단축키를 확인합니다. 원하는 모니터를 행마다 선택하고 **저장**을 누릅니다. 이 번호는 Windows의 `DISPLAY` 장치 번호이므로 디스플레이 설정의 식별 번호와 다를 수 있습니다.
4. 창을 선택하고 아래 단축키를 사용합니다. 바꾸고 싶다면 **Open Settings (presets.yaml)**로 파일을 열어 UTF-8로 저장한 뒤 **Reload Settings**를 누르세요.

### 저장소의 기본 단축키

[기본 설정 파일](presets.yaml)의 화면 번호는 예시입니다. PC에 맞게 바꾸세요. [presets_kr.yaml](presets_kr.yaml)은 Alt+1과 Alt+2를 현재 화면의 영역 이동에 할당한 대체 예시입니다. 앱은 실행 파일 옆에 있는 `presets.yaml`만 읽습니다.

| 단축키 | 기본 동작 |
| --- | --- |
| Shift 세 번 | 현재 화면의 중앙으로 이동합니다. 최대화된 창은 먼저 복원합니다. |
| Alt+1 / Alt+2 / Alt+3 | 각각 지정한 모니터의 작업 영역을 채웁니다. 예시 번호는 차례로 3, 2, 1입니다. |
| Alt+Shift+← / → | 상대 위치와 크기 비율을 유지하며 이전 또는 다음 모니터로 이동합니다. |
| Ctrl+Alt+F / Ctrl+Alt+C | 2번 화면에서 최대화하거나 1번 화면의 작업 영역 중앙으로 이동합니다. |
| Ctrl+Alt+M | 2번 화면의 작업 영역에서 오른쪽과 아래로 각각 100px 떨어진 곳에 1280 × 720 크기로 배치합니다. |
| Ctrl+Alt+1 / Ctrl+Alt+Q | 1번 또는 2번 화면에 적용한 사용자 지정 레이아웃의 첫 영역으로 이동합니다. |
| Ctrl+Alt+F9 / Ctrl+Alt+F10 | 화면 갱신 또는 설정 다시 불러오기입니다. 두 항목은 기본적으로 꺼져 있습니다. |

## 중앙 정렬 키 바꾸기

기존 `settings.center-window` 항목을 수정하세요. 아래 예시는 F8을 800ms 안에 두 번 누르면 창을 중앙으로 옮깁니다.

```yaml
settings:
  center-window:
    enabled: true
    key: F8
    count: 2
    interval-ms: 800
    restore-maximized: true
    use-work-area: false
```

- **키**는 `Shift`, `LShift`, `RShift`, `Ctrl`, `F8`처럼 하나만 지정합니다. 원래 키 입력도 활성 앱에 전달됩니다. Windows Raw Input을 사용하며 입력한 글자는 저장하지 않습니다.
- **시간**은 처음 누른 순간부터 마지막에 뗀 순간까지 잽니다. `count`는 1~10회, `interval-ms`는 1~60000ms입니다. 길게 누른 키는 한 번만 세며 다른 키를 섞으면 처음부터 셉니다.
- **위치**는 기본적으로 화면 전체의 중앙입니다. `use-work-area: true`로 바꾸면 작업 표시줄을 제외한 영역의 중앙을 사용합니다. 두 경우 모두 창이 작업 영역 안에 들어오도록 보정합니다.

## 모니터 변경과 복구

| 상황 | 트레이에서 선택할 메뉴 |
| --- | --- |
| 설정 파일을 수정했을 때 | **Reload Settings**로 파일을 검사하고 단축키를 등록합니다. 오류가 있으면 수정 후 다시 불러오세요. |
| 드라이버 업데이트, 도킹 또는 절전 복귀 후 화면 구성이 달라졌을 때 | **Refresh Displays & Hotkeys**로 메모리에 있는 설정을 유지하면서 모니터와 단축키를 갱신합니다. |
| 창이 엉뚱한 모니터로 이동할 때 | **모니터 번호 및 단축키 지정...**에서 연결할 화면을 바꾸거나 해당 행의 설정 파일 기본값을 선택하세요. |

화면·장치 변경이나 절전 복귀 알림이 마지막으로 들어온 뒤 기본 1200ms를 기다려 갱신합니다. 장치가 인식되지 않거나 단축키 등록에 실패하면 기본 3500ms 뒤에 한 번 더 시도합니다. 감지할 이벤트, 대기 시간과 재시도 횟수는 `settings.display-refresh`에서 바꿀 수 있습니다.

화면 지정은 `%LOCALAPPDATA%\FancyZonesHotkeys\display-bindings.json`에 저장합니다. 화면 위치보다 모니터 모델과 연결 단자를 우선해 찾습니다. 같은 모델의 케이블을 바꿨다면 연결을 다시 확인하세요. 파일에 적은 번호만 쓰려면 `settings.displays.use-saved-bindings`를 `false`로 설정하세요.

화면이 위아래로 놓이거나 엇갈려 있어도 `cycle-order: []`는 Alt+1부터 Alt+9까지 지정된 모니터 순서를 따릅니다. 남은 화면은 장치 번호순으로 붙습니다. 순서를 고정하려면 `cycle-order: [2, 1, 3]`처럼 지정하세요. `wrap: false`는 양 끝에서 이동을 멈춥니다.

## 단축키와 배치 설정

`presets` 목록에서 한 항목만 끄려면 `enabled: false`로 바꿉니다. 여러 단축키가 같은 목적지를 쓴다면 `targets`에 정의하고 각 단축키의 `target`에서 참조하세요. 개별 항목에 적은 값이 우선하며, 자동 생성한 키와 겹칠 때도 직접 켠 단축키가 우선합니다.

- **모니터 이동**에는 장치 번호 또는 `active`, `primary`, `next`, `previous`를 사용합니다. `placement`에서 `fill`, `maximize`, `center`, `preserve-size`, `preserve-relative`, `top-left`, `custom`을 선택합니다. 직접 지정하는 좌표는 작업 영역 왼쪽 위가 기준이며 단위는 픽셀입니다.
- **영역 이동**은 `%LOCALAPPDATA%\Microsoft\PowerToys\FancyZones`에서 사용자 지정 레이아웃을 읽습니다. 현재 적용한 레이아웃은 `layout: '@applied'`로 지정하거나 이름과 UUID 중 하나를 적으세요. 영역 번호는 1부터 시작합니다. 자동 할당은 기본 제공 템플릿을 건너뜁니다.
- **기타 설정**에는 일반 단축키 전체 사용 여부, 자동 생성할 키 조합과 숫자 범위, 알림과 Windows 바로가기가 있습니다. 중앙 정렬은 별도로 켜고 끕니다. `run-on-startup`과 `add-to-start-menu`에 `null`을 쓰면 기존 바로가기를 유지합니다. 설치 프로그램의 자동 시작 등록은 별개입니다.

## 빌드와 테스트

Windows x64에서 .NET 10 SDK를 준비하고 저장소 루트에서 PowerShell을 엽니다. 설치 파일 생성에는 Inno Setup 6도 필요합니다. **빌드 스크립트가 `dist`를 지우고 다시 만들므로 수정한 설정을 먼저 백업하세요.**

```powershell
.\build.ps1
```

Inno Setup 없이 실행 파일만 만들려면 새 폴더에 게시하고 설정 파일을 복사하세요.

```powershell
dotnet publish .\src\FancyZonesHotkeys\FancyZonesHotkeys.csproj -c Release -r win-x64 --self-contained true -o .\dist\portable
Copy-Item .\presets.yaml .\dist\portable\presets.yaml
```

다음 명령은 사용 중인 창을 이동하지 않고 회귀 테스트와 두 예시 파일 검사를 실행합니다.

```powershell
dotnet run --project .\tests\DisplayRecovery.csproj -- --validate .\presets.yaml .\presets_kr.yaml
.\tests\PackagingConsistency.ps1 -RepositoryRoot $PWD.Path
```

EggR0의 독립 프로젝트입니다. [라이선스](LICENSE)와 [외부 라이브러리 고지](THIRD-PARTY-NOTICES.md)를 확인하세요.
