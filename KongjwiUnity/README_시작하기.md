그림 비율 수정판: `Builds/ArtProportions/Kongjwi.exe`.
바닥은 양끝 테두리를 유지하면서 가운데 그림을 반복해 가로 찌그러짐을 줄였다. 경사도 그림의 비율을 유지하고 윗면 위치를 맞춘다. 다리는 원본 알파 경계를 따라 촘촘하게 샘플링하고 상체와 같은 가로 픽셀 비율을 적용해 윤곽선 잘림과 가로 두께 변형을 줄였다. 버튼 단축키는 별도 키캡 없이 `다시 R`, `쉬기 Esc`처럼 한 버튼에 표시한다. 물리·입력·물 소모 코드는 그대로다. 변경 전 코드는 작업 폴더 `Backups/BeforeArtProportions`, Windows 화면 점검은 `ArtProportionsQA/Screenshots`에 있다. 실행 및 17개 화면 자동 점검 통과.

모델링 참고 도면: 작업 폴더 `ArtRedesign/ModelingReference/Kongjwi-OriginalPose-4Views-v2.png`. 인게임 캐릭터의 물동이 든 자세를 기준으로 만든 정면·좌측·후면·우측 이미지다. 보이지 않던 면은 원화를 바탕으로 추정한 디자인 참고이며 정밀 치수 도면은 아니다.

UI 가독성 개선판: `Builds/ReadableUI/Kongjwi.exe`.

기존 동화풍 그래픽을 유지하고 시작 화면은 캐릭터 왼쪽·메뉴 오른쪽, 스테이지 선택은 세로 목록으로 정리했다. 플레이 화면 하단의 1P/2P 카드와 몸 기울기·발 위치 안내를 숨기고 상단 중앙에 물 잔량, 퍼센트, 별 기준을 크게 표시한다. 배경에만 캐시된 가우시안 흐림과 약한 색 보정을 적용하며 캐릭터·지형·장애물은 선명하게 유지한다. 물리·입력·물 소모 규칙은 변경하지 않았다.

폰트: 제목과 버튼은 Jua, 본문은 Gowun Dodum. Google Fonts의 SIL Open Font License 폰트이며 원본과 라이선스는 `Assets/Kongjwi/Art/Fonts`에 포함했다. Unity 메뉴 `Kongjwi > Apply Readable UI Layout`으로 기본 UI 배치를 적용할 수 있다. 변경 전 UI 코드와 씬은 작업 폴더 `Backups/BeforeReadableUI`, 기존 실행판은 `Builds/Storybook`에 보존했다.

검증: Windows 빌드 성공. 1440×900 및 1920×1080 실행 화면을 확인했고 메뉴·플레이·실패·역할 교체·별 0~3개 결과를 포함한 자동 실행 점검이 통과했다. 에셋 GUID 검사 발견 사항 0건. 실제 장시간 2인 플레이 밸런스 검증은 이번 UI 변경 범위에 포함하지 않았다.

기획서 반영판: `Builds/SpecPolish/Kongjwi.exe`. 손그림 UI, 키보드만으로 넘기는 메뉴(Space 확인 · Esc 뒤로 · ←→/숫자로 길 선택 · M 소리 · F11 전체 화면), 발 놓일 자리와 "지금 누르면 ○cm" 표시, 몸을 앞발에 실을 때를 알려 주는 표시, 바람 표시, 물 넘치는 소리, 클리어 뒤 다시 도전. 돌턱·구멍 가장자리에서 반대 발이 안 나가던 결함을 고쳤다. 바뀐 규칙과 끄는 방법, 측정 결과와 확인하지 못한 것은 `Docs/기획반영_조작물리개선.md`.

동화풍 이미지 교체판: `Builds/Storybook/Kongjwi.exe`. 2026-11-26 첨부한 한옥 배경·클리어 게시판을 기준으로 배경, 콩쥐, 두꺼비 2종, 흙길·경사·돌, 물동이 4단계, 별과 버튼 이미지를 다시 제작했다. 물리·입력·세션 코드는 유지했다.

새 원본 그림은 `Assets/Kongjwi/Resources/Storybook`, 개별 게임 에셋은 `Assets/Kongjwi/Resources/UserArt`에 있다. 카메라 자식 `Storybook Village Backdrop`에서 배경과 세로 위치를 편집할 수 있다. 클리어 별과 버튼은 실제 결과·동작에 따라 별도로 그린다. 교체 전 원본과 씬·UI 코드는 작업 폴더의 `Backups/BeforeStorybookArt`에 보존했다. 생성 프롬프트는 작업 폴더의 `ArtRedesign/generation-prompts.json`에 있다.

상호작용 테스트판: `Builds/InteractionPass/Kongjwi.exe`. 2P의 기본 발 조작은 ↑(왼발)와 ↓(오른발)이며 ←/→도 사용할 수 있다. 넘어진 뒤에는 콩쥐가 잠깐 울고 나서 재도전 UI가 열린다.

Unity에서 `Assets/Kongjwi/Scenes/Main.unity`를 연다. GameSession 아래 **Editable Stage Layouts**의 각 스테이지에서 지형·장애물·도착 지점을 고친다. 비활성인 편집용 스테이지는 한 번에 하나만 켜서 확인하고 편집을 마치면 다시 끈다. 플레이할 때는 선택한 배치가 복제된다.

**Editable UI**의 화면별 자식 오브젝트에서 `HudLayout`의 Bounds(1440×900 좌상단 기준), Caption, 버튼 색을 편집한다. IMGUI를 유지하므로 Canvas에 직접 그려지는 방식은 아니며, 바뀐 배치는 Play 모드에서 확인한다. 물 잔량이나 접지 표시처럼 플레이에 따라 바뀌는 내용은 GameHud가 그린다. 콩쥐 프리팹의 **Editable Character Art**에서 상체와 다리 렌더러, Cry Origin을 편집하고, CharacterVisual의 Artwork Leg Segment Length에서 다리 그림 길이를 조절한다.

스테이지 선택 테스트판: `Builds/StagePicker/Kongjwi.exe`. 타이틀 → 스테이지 선택 → 출발. 테스트 중에는 1~5를 바로 선택할 수 있으며, 일반 진행 기록은 변경되지 않는다. 정식 진행은 Main 씬의 GameSession Inspector에서 Free Stage Select For Testing을 끄면 돌아온다.

연타 보행판: `Builds/QuickSteps/Kongjwi.exe`. 좌우 발을 빠르게 번갈아 누르면 한 걸음까지 예약된다. 이미 예약된 반대 발을 빠르게 다시 누르면 보폭이 너무 짧아지지 않도록 보완하고, 앞선 발이 땅을 딛어야 다음 발을 든다. 평소 입력 간격에 따른 보폭과 균형 물리는 유지한다.

이전 약한 균형 보정판: `Builds/GentleAssist/Kongjwi.exe` / `Docs/약한균형보정.md`

이전 자연 회복 조정판: `Builds/EdgeRecovery/Kongjwi.exe` / `Docs/자연회복_조정.md`

최신 균형 물리 실험판: `Builds/ContactBalance/Kongjwi.exe`
참고 조사와 새 물리 규칙: `Docs/균형물리_레퍼런스와규칙.md`
아래 이전 구현 설명보다 위 문서의 새 규칙이 우선합니다.

최신 이미지 적용판: `Builds/SuppliedArt/Kongjwi.exe`
변경 내용과 조절 위치: `Docs/제공이미지_보행보정.md`

# 콩쥐 마 니 똑디 걸어라 — Unity 프로젝트

Unity **6000.6.2f1** 기준으로 만든 2D 로컬 2인 협동게임입니다. 외형과 소리는 임시 에셋이며, 최종 밸런스는 두 사람이 플레이하면서 조정해야 합니다. 외부 라이브러리 없이 Unity 내장 기능만 사용합니다.

## 바로 플레이

이번 평지 실험판은 `Builds/FootingTrial/Kongjwi.exe`입니다. 기존 빌드는 별도로 보존했습니다.

Windows 실행 파일이 있는 경우 `Builds/Windows/Kongjwi.exe`를 실행합니다. `.exe`만 따로 이동하지 말고 같은 폴더의 데이터 파일도 함께 보관하세요.

Unity에서 열 때:

1. Unity Hub → Projects → Add → 이 `KongjwiUnity` 폴더를 선택합니다.
2. Unity 6000.6.2f1로 엽니다.
3. `Assets/Kongjwi/Scenes/Main.unity`를 더블클릭합니다.
4. 상단 ▶ Play → **물 배달 출발**을 누릅니다.

Scene, Prefab, 스테이지 데이터, 카메라, 폰트와 사운드 참조는 이미 연결되어 있습니다. 스크립트를 복붙하거나 버튼을 따로 연결할 필요가 없습니다.

## 조작

| 플레이어 | 키 | 기본 역할 |
|---|---|---|
| 1P | A / D | 상체에 왼쪽 / 오른쪽 회전력 주기 |
| 2P | ← / → | 왼발 / 오른발을 앞으로 내딛기 |
| 공통 | Space | 출발 |
| 공통 | Esc | 일시정지 / 계속 |
| 공통 | R | 현재 스테이지 재시작 |

하체 입력 사이 시간이 길수록 보폭이 커집니다. 정해진 정답 박자는 없습니다. 발이 움직이는 중에 다음 키를 누르면 입력 하나를 저장하고 착지하고 몸의 중심이 다음 지지 발에 도달하면 실행합니다. 키를 계속 누르고 있는 것만으로 연속 걸음이 나오지는 않습니다.

물이 0이어도 도착하면 성공입니다. 남은 물이 2/3 이상이면 별 3개, 1/3 이상이면 2개, 0보다 많으면 1개, 0이면 0개입니다. 몸통/머리의 지면 접촉이나 추락으로 실패합니다.

5스테이지는 넘어질 때마다 역할을 바꿉니다. 1P는 계속 A/D, 2P는 계속 화살표를 사용하며 담당 부위만 바뀝니다. 수동 재시작 R은 역할을 바꾸지 않습니다.

## 수치와 배치를 조절할 곳

### 걷기와 물리

Project 창 → `Assets/Kongjwi/Data/BalanceSettings.asset`

- `Inertial Steering Torque`: A/D 회전력. 키를 놓아도 수직으로 자동 복귀하지 않습니다.
- `Release Angular Drag`, `Body Inertia Scale`: 회전 감쇠와 몸의 관성
- `Weight Transfer Window`: 다음 발을 들기 위한 체중 이동 허용 거리
- `Foot Muscle Spring/Damping`, `Moving Foot Mass`: 물리 발의 근력과 질량
- `Foot Reaction`, `Swing Leg Tether`: 발 반작용과 다리 도달 제한
- `Leg Axial Spring`, `Leg Axial Damping`: 접지한 발에서 다리 방향으로 전달되는 지지력
- `Lean Acceleration`: 상체 기울기에 따른 체중 이동
- `Stance Drag`, `Maximum Walking Speed`, `Stance Speed Brake`: 접지 마찰과 과속 제동
- `Contact Probe`: 실제 발 접촉을 확인하는 짧은 범위
- `Landing Prediction`: 진행 속도를 고려한 약한 착지 위치 보정
- `Min/Max Stride`, `Stride Per Second`: 입력 간격과 보폭 관계
- `Min/Max Step Duration`, `Foot Lift`: 발의 이동 시간과 높이
- `Spill Angle`, `Spill Rate`: 물이 쏟아지는 조건과 양
- `Toad Impulse`, `Toad Torque`, `Toad Launch`: 충돌과 두꺼비 발사

조금씩 바꾸고 Play로 비교하세요. 정지 보정부터 없애기보다 큰 보폭과 충돌 후 복구 가능 여부를 먼저 확인하는 편이 좋습니다.

### 캐릭터 외형과 판정

`Assets/Kongjwi/Prefabs/Kongjwi.prefab`를 더블클릭합니다.

- `Appearance` 아래의 도형은 임시 외형입니다. 위치·색·크기·이미지를 교체할 수 있습니다.
- 몸통의 `CapsuleCollider2D`와 머리의 `CircleCollider2D`는 실제 판정입니다.
- 외형 자식의 Scale을 바꾸어도 루트 충돌체 크기는 자동 변경되지 않습니다.
- `CharacterVisual`의 두 선은 실제 발 위치를 따라 무릎을 그립니다.
- 발 오브젝트는 Prefab에서는 자식이지만 실행 중에는 독립된 물리 그룹으로 옮겨집니다. 몸통 회전에 발이 딸려가지 않게 하기 위한 처리입니다.

### 스테이지

- `Assets/Kongjwi/Data/Stage1.asset` ~ `Stage5.asset`: 이름, 설명, 환경 Prefab, 시작 위치, 역할 교대, 바람
- `Assets/Kongjwi/Stages/Stage1.prefab` ~ `Stage5.prefab`: 지형, 구멍, 돌턱, 두꺼비, 도착 지점
- 각 Stage Prefab을 더블클릭하여 Scene 도구로 오브젝트를 이동하고 저장하면 됩니다.
- 구멍은 지면 오브젝트 사이의 실제 빈 공간입니다.
- 두꺼비 추가는 `Prefabs/Toad.prefab`을 맵에 드래그합니다.
- 도착 판정은 `FinishGate`의 Trigger Collider입니다. 화면 장식인 깃발만 옮기지 말고 `FinishGate` 루트를 이동하세요.

첫 스테이지는 Main Scene의 `EDIT PREVIEW` 오브젝트로도 미리 볼 수 있습니다. 이 인스턴스의 배치 수정은 실행과 재도전에 유지됩니다. 다른 스테이지는 해당 Stage Prefab에서 편집하세요. 첫 스테이지 시작 위치를 Scene에서 지정했다면 Scene의 캐릭터 위치가 우선입니다.

### 화면과 UI

- `Main Camera / FollowCamera`: 카메라 높이, 선행 거리와 추적 속도
- `GameSession / GameHud`: 폰트, 색상, 기준 해상도와 HUD 높이
- UI는 Unity 내장 IMGUI로 그리며, 별도 Canvas 연결이 필요 없습니다.
- 기준 해상도는 1440×900이며 다른 해상도에서는 비례 확대합니다.
- 외부 UI 패키지는 사용하지 않았습니다.

### 소리

`GameSession / GameSoundPlayer`의 각 AudioClip과 음량을 교체할 수 있습니다. 현재 WAV는 합성한 임시 효과음입니다. 메뉴의 소리 버튼으로 켜고 끌 수 있습니다.

## 구현 구조

- `GameSession`: 준비 / 진행 / 일시정지 / 넘어지는 중 / 실패 / 클리어
- `CoopInput`: 두 사람의 입력과 역할 교대
- `BalanceCharacter`: 몸의 Rigidbody2D, 발 지지 힘과 상체 조작
- `FootMotor`: 동적 Rigidbody2D 발의 들기·뻗기·내리기와 실제 충돌 착지
- `WaterVessel`: 물 잔량과 출렁임, 물방울
- `ToadObstacle`: 실제 접촉으로 균형 충격과 발사
- `ProgressStore`: 별점과 해금 저장, 검증 기록 분리
- `GameHud`, `FollowCamera`, `GameSoundPlayer`: 화면·카메라·소리
- `StageDefinition`, `BalanceSettings`: 원본 설정; 실행 중 잔량·역할·상태는 별도 컴포넌트에서 관리

## 검증과 빌드

`Logs/Validation.txt`에서 실제 Unity 물리 검증 결과를 볼 수 있습니다. 자동 검증은 별도의 저장 키를 사용하고 기존 진행 기록을 삭제하지 않습니다. 초기 개발 검증으로 이 PC에 별점이 이미 표시될 수 있지만 기존 기록은 보존합니다.

Unity 메뉴 `Kongjwi / Build Initial Project`는 Scene이 이미 있으면 기존 에셋을 덮어쓰지 않습니다. 재생성을 위해 기존 에셋을 지울 필요는 없습니다.

Windows 빌드는 File → Build Profiles에서 Windows를 선택해 빌드하거나, 제공한 `Build-Windows.ps1`을 실행합니다.

## 현재 범위

5스테이지, 협동 조작, 발 간격 보폭, 2D 균형 물리, 두꺼비·돌턱·구멍·경사, 넘어짐/재시작, 물·별점·저장, 마지막 맵 역할 교대, 메뉴·일시정지·카메라·임시 효과음까지 포함합니다.

최종 일러스트, 본 애니메이션, 배경음악, 온라인 멀티플레이는 포함하지 않습니다. 이번 기획은 한 PC에서 두 사람이 하는 게임이며, 임시 에셋 교체와 두 사람의 실제 플레이를 통한 최종 밸런스 조정이 남아 있습니다.
