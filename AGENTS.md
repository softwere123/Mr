# MR 원소로봇 공간 꾸미기

경로는 이 문서가 있는 Unity 프로젝트 루트 기준이다. 저장소에 `Mr/` 폴더가 있으면 그 폴더를 Unity Hub에서 연다. Unity **2022.3.59f1**과 Windows 빌드 지원 모듈을 사용한다. `Packages/manifest.json`과 `Packages/packages-lock.json`에 따라 패키지 설치가 끝날 때까지 기다린다.

## 실행과 작업 위치

- `Assets/Scenes/Decoration.unity`가 `ProjectSettings/EditorBuildSettings.asset`의 첫 활성 씬이다. 에디터에서 이 씬을 열고 Play를 누른다. 기존 `Assets/Scenes/SampleScene.unity`는 보존한다.
- 아래 버튼에서 로봇 또는 화분을 선택하고 5×3 보드의 빈칸을 클릭한다. 놓은 물체를 드래그하거나 버튼에서 다시 선택해 옮긴다. 겹치는 칸이나 보드 밖에 놓으면 원래 위치로 돌아간다. 두 물체를 배치하면 완료 문구와 애니메이션이 나온다. `R` 또는 빨간 X로 초기화하고 Windows 플레이어는 `Esc`로 종료한다.
- `Assets/Scripts/DecorationBoard.cs`가 기본 도형으로 보드와 물체를 생성하고 입력·배치·반응을 처리한다. 에디터와 Windows는 마우스·키보드를 사용한다. Android 기기에서는 Meta 카메라 리그와 패스스루를 구성하고 `Assets/Scripts/HandTracking.cs`의 오른손 관절 또는 OVRPlugin의 핀치 정보를 사용한다.

## 검증 및 재현

Unity 에디터를 닫고 프로젝트 루트에서 아래 명령을 실행한다. `Unity.exe`는 설치된 에디터 실행 파일을 가리킨다. 테스트가 직접 종료하므로 `-quit`를 붙이지 않는다.

```powershell
Unity.exe -batchmode -projectPath . -executeMethod DecorationCheck.Start -logFile Logs/MR-Decoration.log
```

- `Assets/Editor/DecorationCheck.cs`가 Play 모드에서 Input System의 가상 마우스와 키보드로 검사한다. 종료 코드 0, 로그의 `MR PASS` 14건, `Logs/MR-Decoration.png`를 확인한다.
- 원본과 PC 복제본에서 각각 14건 통과했다. 초기 상태, 리그 참조, 두 물체 배치, 이동 미리보기, 겹침 차단, 보드 밖 취소, 재배치, 반응, 두 초기화 방식과 재시도를 확인했다. 원본은 리그 연결을, 복제본은 참조가 비어 있는지 검사한다.
- Windows 64비트 빌드 성공 후 실행 창 응답과 정상 종료를 확인했다. 플레이 검증은 에디터의 모의 입력으로 진행했다. Android 빌드, 실제 핀치·패스스루·기기 성능은 미검증이다.
- 최근 로컬 근거는 `Logs/MR-Decoration-11.log`(원본), `Logs/MR-Decoration-9.log`(PC), `Logs/MR-Decoration-8.log`(빌드), `Logs/MR-Player.log`(실행)이다. 로그와 캡처는 재생성한다.

## Windows 빌드와 Meta SDK

원본은 Meta XR SDK All 201.0.0과 Unity MCP를 사용한다. 원본 Windows 빌드는 Meta SDK의 XR 플러그인 검사에서 실패했다. PC 빌드는 별도 복제본에서 성공했다. 두 프로젝트의 게임·손 추적 소스는 동일하다.

1. 새 빈 Unity 프로젝트 폴더에 `ProjectSettings/`, `Packages/`, `Assets/Scenes/Decoration.unity`, `Assets/Scripts/`, `Assets/Editor/DecorationCheck.cs`와 해당 `.meta`를 복사한다.
2. 복제본의 `Packages/manifest.json`에서 `com.meta.xr.sdk.all`과 `com.coplaydev.unity-mcp`를 빼고 `com.unity.inputsystem` 1.11.2와 `com.unity.xr.hands` 1.7.2를 직접 추가한다. Unity가 패키지를 다시 해석하도록 한다.
3. 복제본 씬의 `headsetRig`를 `{fileID: 0}`으로 바꾸고 `EditorBuildSettings.asset`의 `m_configObjects`를 빈 매핑으로 초기화한다. 테스트의 리그 검사도 `objectReferenceValue == null`로 바꾼다.
4. 복제본에서 `Decoration`을 첫 활성 씬으로 확인하고 Windows x86_64로 새 폴더에 빌드한다. `MR.exe`와 같은 폴더의 데이터·DLL·런타임을 함께 배포한다. DesktopProject에서 Build Settings를 사용하거나 DecorationCheck.Build로 Builds/Windows/MR.exe에 빌드한다.

## 인수인계와 다음 작업

- 저장소에는 `Assets/`와 `.meta`, `Packages/`, `ProjectSettings/`를 함께 포함한다. PC 빌드용 소스는 DesktopProject/에 있다. Windows 산출물은 별도 배포한다. Wwise 프로젝트도 별도 경로 `MR_Wwise/MR_Wwise.wproj`에 있다.
- 원본에 XR 로더가 등록되지 않았고 손 추적·패스스루 지원도 꺼져 있다. 기기 검증 전 대상 기기에 맞는 XR 로더와 `Assets/Oculus/OculusProjectConfig.asset`을 확인한다. 실제로 선택·이동·추적 손실·초기화를 검증하고 결과를 기록한다.
- 다른 팀에 영향이 있는 결정과 재사용 결과, 막힌 인계는 관련 총괄에 원본 위치와 검증 상태를 공유한다. 사용자 결정은 아래처럼 항목별로 남겨 대통령 총괄이 취합한다.

- [ ] 첫 실기기 검증에 사용할 Meta 헤드셋 모델은 무엇인가?
- [ ] Windows 플레이어는 별도 배포 파일로 공유할까?

[PC 간 공유 및 총괄 인계](https://github.com/softwere123/Visnise/blob/main/SYNC.md)
