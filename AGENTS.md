# MR 원소로봇 공간 꾸미기

새 PC에서 복원했거나 기존 대화에서 작업을 이어갈 때는 먼저 [29개 작업자 인계 절차](https://github.com/softwere123/Visnise/blob/main/TEAM_SYNC.md#worker-start)를 실행한다. 실제 작업 폴더·역할, 노션의 최신 결정, 담당 인계 MD와 Git 검증 기록을 대조한 뒤 다음 작업을 정한다.

작업 전 대통령의 [PC 간 공유 지침](https://github.com/softwere123/Visnise/blob/main/SYNC.md)에 따라 최신 문서를 확인한다. 대통령이 이미 동기화했으면 변경 문서만 다시 읽는다. 개선한 MD는 이 저장소에 커밋·푸시하고 커밋 번호와 적용 내용을 대통령에게 전달한다. 공통 결정은 Visnise에서도 갱신한다.

경로는 이 문서가 있는 Unity 프로젝트 루트 기준이다. Unity Hub에서 **Unity 6000.2.3f1**로 연다. `Packages/manifest.json`과 `Packages/packages-lock.json`에 따라 패키지 설치가 끝날 때까지 기다린다.

## WaterGarden · Quest 첫 플레이

Auto Hand 4.0.4는 로컬에만 설치한다. Unity 6에서 API 업데이트를 승인하면 컴파일된다. 패키지 없는 클론은 기존 Meta 핀치, Touch, PC 입력으로 실행한다.

- `Assets/Scenes/WaterGarden.unity`가 시작 씬이다. Meta XR SDK All 201.0.0, Oculus XR 4.5.2, Android ARM64·IL2CPP·Vulkan·Multiview를 사용한다. 손 추적, 패스스루, 방 인식을 활성화했다. 본편 진행과 저장 연동 없이 독립 실행한다. 게임 내 안내는 영어 텍스트로 표시한다.
- Quest에서 방을 스캔하고 공간 접근을 허용한다. 오른손 핀치로 아래 아이콘의 물웅덩이를 집어 빈 바닥에 옮긴다. 청록색이면 손을 펴서 배치하고, 빨간색이면 자리를 옮긴다. 가구와 겹치거나 추적을 잃으면 배치가 취소된다.
- 오른손 Touch가 연결되고 위치와 회전이 추적되면 검지 트리거로 같은 배치를 수행한다. 입력 전환 시 진행 중인 잡기는 취소된다. 바닥의 물체 반경이 방 경계를 넘으면 벽에서 떨어지라는 안내를 표시한다.
- 공식 Meta XR Simulator 210.0의 Empty Room에서 검증용 복사본으로 오른손 Touch를 사용해 연못·수초·돌 배치, 로봇 착석과 자유 꾸미기까지 확인했다. 시뮬레이터 창에 초기 안내가 깜빡여 Unity 양안 미러에서 확인했다. 실기 핀치와 컨트롤러 전환은 별도로 검증해야 한다.
- A에서 로봇이 첫 타일을 가리킨다. 연못을 집고 청록색 테두리가 보일 때 놓는다. 연못 가장자리에 수초를 놓고 로봇을 따라간다. 물장구 후 금색 원에 돌을 놓으면 로봇이 앉는다.
- B에서 마지막 타일의 수초를 가구와 겹치지 않게 배치한다. 배치가 성공하면 C에서 수초 두 개를 더 심고 직접 옮겨 로봇의 쉼터를 꾸민다. PC는 마우스 드래그와 `R` 초기화를 사용한다. 첫 체험 목표는 약 5분이며 실제 소요 시간은 플레이어에 따라 달라진다.
- `Assets/Scripts/WaterVisit.cs`는 배치 규칙·단계, `WaterGardenView.cs`는 반응·행동, `WaterGarden.cs`는 입력·방 인식·충돌을 담당한다. MRUK의 방 바닥과 가구 볼륨을 사용한다. 손 입력은 XR Hands 관절과 OVRPlugin 포인터를 지원한다.
- `WaterGarden.unity`의 `useAutoHand`가 켜져 있다. `WaterGardenAutoHandBuild`가 씬 처리 중 로컬 오른손 프리팹을 연결한다. 원본 프리팹은 저장소에 포함하지 않는다. `Hand`, `Grabbable`, `Grabbing`, `HandPlayer` 레이어와 `Assets/link.xml`을 사용한다.
- 자유 꾸미기에서 심은 수초를 오른손으로 가리키고 핀치한다. `WaterGardenAutoHand`가 수초에 캡슐 콜라이더와 Rigidbody를 추가한다. 잡기 시작과 놓기는 실제 SDK 이벤트, 잡는 동안의 위치는 손 광선을 통해 `Point`에 전달한다. 추적 손실, 강제 해제, 입력 전환 시 `Cancel`로 기존 위치를 유지한다. 바닥과 가구 검증은 동일하다.
- 설치된 복사본에서 테스트 광선을 주입해 SDK 잡기·조인트·놓기, 가구 충돌 거부와 추적 손실 취소를 포함한 32건을 확인했다. 이 검증은 초기화 메서드를 직접 실행했다. Quest 손 추적과 Android 빌드는 미검증이다.

### Wwise

- 저장소 안의 `MR_Wwise/MR_Wwise.wproj`를 사용한다. Wwise 2023.1.4.8496에서 아래 명령으로 Windows와 Android의 `Init`, `MR_SFX`를 생성했다. 결과는 `MR_Wwise/GeneratedSoundBanks/<플랫폼>/`에 있다.

```powershell
WwiseConsole.exe generate-soundbank MR_Wwise/MR_Wwise.wproj --platform Android Windows --bank MR_SFX --no-source-control
```

- 기존 음원은 `MR_Wwise/Originals/SFX/Concrete_Wall_Impact.wav`다. 두 플랫폼의 `SoundbanksInfo.xml`에서 `Play_Wall_Impact`(2871685899)와 `Play_WaterGarden_StonePlace`(982568543)가 같은 미디어 345077247을 사용하는지 검증했다. 통합 후 `WaterGarden.Point`에서 돌 배치가 성공했을 때만 `Play_WaterGarden_StonePlace`를 한 번 호출한다. 기존 디자인과 음원을 재사용하고 새로운 모델이나 음원은 별도 요청이 있을 때만 제작한다.
- Unity 연동에는 호환되는 Wwise Integration, Windows 및 Android ARM64 플러그인과 라이선스 확인이 필요하다. 현재 게임 내 재생과 실기 성능은 미검증이다. 연결 후 `Init`, `MR_SFX` 순서로 로드하고 배치 취소 시 무음인지 확인한다. 같은 Quest 장면에서 변경 전후 CPU, 메모리, 동시 발음 수를 Wwise Profiler로 비교한다.

## Quest 빌드와 PC 검증

Unity Hub에서 Android Build Support, SDK·NDK, OpenJDK를 설치한다. 프로젝트 루트에서 환경 변수 `MR_APK`에 출력 APK 경로를 지정하고 다음 명령을 실행한다. 설정을 새로 만들 때는 먼저 같은 명령의 `QuestBuild.Build`를 `QuestBuild.Configure`로 바꿔 실행한다.

```powershell
Unity.exe -batchmode -quit -buildTarget Android -projectPath . -executeMethod QuestBuild.Build -logFile Logs/Quest.log
```

- Unity 6에서 APK 빌드와 v2 서명 검증을 통과했다. 패키지 ID는 `com.elementrobot.watergarden`이다. APK에서 ARM64, 최소 API 32, GameActivity, 손 추적·방 인식 권한과 패스스루 지원을 확인했다. Gradle 캐시 이동 오류는 별도 `GRADLE_USER_HOME`으로 해결했다.
- APK는 `adb install -r`로 설치하고 Quest 앱 목록에서 실행한다. 실기에서 고개를 돌린 뒤 위치 유지, 핀치당 한 번 배치, 추적 손실 복귀, 두 행동의 순서를 검증한다.
- PC 대체 입력 녹화는 `MR_FFMPEG`에 FFmpeg 실행 파일 경로, `MR_VIDEO`에 MP4 출력 경로를 지정한다. 프로젝트 루트에서 다음 명령을 실행한다. 에디터가 자동으로 종료될 때까지 기다린다.

```powershell
Unity.exe -batchmode -projectPath . -executeMethod WaterVisitCheck.Start -logFile Logs/WaterVisit.log
```

- `Assets/Editor/WaterVisitCheck.cs`가 WaterGarden 씬을 Play 모드에서 24fps로 렌더링하고 가상 마우스로 조작한다. Auto Hand 없는 Unity 6 복사본에서 첫 안내, A→B→C 순서, 가구 충돌 거부, 6개 배치, 수초 이동과 R 초기화까지 23건 통과했다. 자동 검증 영상은 673프레임으로 약 28초다. 새 튜토리얼의 핀치 조작, MR 화면 안내, 실기 소요 시간과 성능은 미검증이다.

## 기존 Decoration 보드

- `Assets/Scenes/Decoration.unity`는 두 번째 활성 씬이다. 에디터에서 이 씬을 열고 Play를 누른다. 기존 `Assets/Scenes/SampleScene.unity`는 보존한다.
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

이 절은 Unity 2022.3.59f1에서 기존 Decoration 보드를 Windows로 빌드한 기록이다. 당시 원본 빌드는 Meta SDK의 XR 플러그인 검사에서 실패해 별도 PC 복제본에서 빌드했다. 현재 원본에 WaterGarden과 Android 설정이 추가됐다.

1. 새 빈 Unity 프로젝트 폴더에 `ProjectSettings/`, `Packages/`, `Assets/Scenes/Decoration.unity`, `Assets/Scripts/DecorationBoard.cs`, `Assets/Scripts/HandTracking.cs`, `Assets/Editor/DecorationCheck.cs`와 해당 `.meta`를 복사한다.
2. 복제본의 `Packages/manifest.json`에서 `com.meta.xr.sdk.all`, `com.unity.xr.oculus`, `com.coplaydev.unity-mcp`를 빼고 `com.unity.inputsystem` 1.11.2와 `com.unity.xr.hands` 1.7.2를 직접 추가한다. Unity가 패키지를 다시 해석하도록 한다.
3. 복제본 씬의 `headsetRig`를 `{fileID: 0}`으로 바꾸고 `EditorBuildSettings.asset`의 `m_configObjects`를 빈 매핑으로 초기화한다. 테스트의 리그 검사도 `objectReferenceValue == null`로 바꾼다.
4. 복제본에서 `Decoration`을 첫 활성 씬으로 확인하고 Windows x86_64로 새 폴더에 빌드한다. `MR.exe`와 같은 폴더의 데이터·DLL·런타임을 함께 배포한다. DesktopProject에서 Build Settings를 사용하거나 DecorationCheck.Build로 Builds/Windows/MR.exe에 빌드한다.

## 인수인계와 다음 작업

- 저장소에는 `Assets/`와 `.meta`, `Packages/`, `ProjectSettings/`를 함께 포함한다. PC 빌드용 소스는 DesktopProject/에 있다. Windows 산출물은 별도 배포한다. Wwise 프로젝트도 별도 경로 `MR_Wwise/MR_Wwise.wproj`에 있다.
- Quest 실기 검증 결과와 PC 대체 입력 결과를 구분해 기록한다. `Assets/Oculus/OculusProjectConfig.asset`과 Android XR 로더는 프로젝트 공통 설정이므로 기존 보드에도 적용된다.
- 다른 팀에 영향이 있는 결정과 재사용 결과, 막힌 인계는 관련 총괄에 원본 위치와 검증 상태를 공유한다. 사용자 결정은 아래처럼 항목별로 남겨 대통령 총괄이 취합한다.


[PC 간 공유 및 총괄 인계](https://github.com/softwere123/Visnise/blob/main/SYNC.md)
