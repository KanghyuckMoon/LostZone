# 그래픽 에셋 폴더

새 그래픽은 아래 폴더에 넣는다. 폴더가 없어졌으면 메뉴 `LostZone > 그래픽 프리팹과 씬 틀 만들기 (빠진 것만)`이 다시 만든다.
처음 가져올 때 폴더에 맞는 설정이 자동으로 붙는다(`Scripts/Editor/ArtImportRules.cs`).

| 폴더 | 넣는 것 | 가져오기 설정 |
|---|---|---|
| `Fonts` | 글꼴(.ttf, .otf) | |
| `Sprites/UI` | 버튼, 패널, 둥근 모서리 같은 UI 조각 | 스프라이트 |
| `Sprites/Icons` | 재화, 시설, 장비, 키워드 아이콘 | 스프라이트 |
| `Sprites/Cards` | 카드 일러스트, 카드 틀 | 스프라이트 |
| `Sprites/Portraits` | 캐릭터 얼굴, 전신 일러스트 | 스프라이트 |
| `Sprites/Backgrounds` | 로비, 지도, 전투 배경 | 스프라이트 |
| `Sprites/Effects` | 2D 효과 조각(베기, 빛) | 스프라이트 |
| `Models/Characters` | 캐릭터 3D 모델. 캐릭터마다 폴더 하나(`Mannequin/` 참고) | 휴머노이드 |
| `Models/Enemies` | 적 3D 모델 | 뼈대 그대로(Generic) |
| `Models/Props` | 무기, 소품 | 뼈대 그대로(Generic) |
| `Models/Environment` | 배경 지형, 건물 | 뼈대 그대로(Generic) |
| `Textures/*` | 3D 모델용 텍스처(캐릭터, 적, 환경, UI) | |
| `Materials/*` | 머티리얼(캐릭터, 적, 환경, 효과) | |
| `Animations/*` | 애니메이션 클립, 애니메이터 컨트롤러 | |
| `Shaders` | 셰이더, 셰이더 그래프 | |
| `VFX` | 파티클, VFX 그래프 | |
| `Prefabs/UI` | 버튼, 카드, 전투 무대 프리팹 | |
| `Prefabs/Screens` | 화면 68개(씬에 놓여 있는 원본) | |
| `Prefabs/Characters` | 캐릭터 표시 프리팹(지금은 2D 도형) | |
| `Prefabs/Enemies` | 적 표시 프리팹 | |
| `Prefabs/Effects` | 떠오르는 글자, 베기, 보호막 | |
| `Prefabs/Props`, `Prefabs/Environment` | 소품, 배경 프리팹 | |

## 마네킹

- `Models/Characters/Mannequin/Mannequin.fbx`: 키 1.8m, T포즈, 유니티 휴머노이드 뼈 이름(Hips, Spine, Chest, Neck, Head, 팔다리 21개). 휴머노이드 애니메이션을 그대로 걸 수 있다.
- 블렌더 원본은 Assets 밖 `ArtSource/Models/Characters/Mannequin/Mannequin.blend`에 둔다(유니티가 .blend를 가져오려면 블렌더가 깔려 있어야 해서). 다시 만들려면 `Tools/Blender/make_mannequin.py`를 실행한다(파일 맨 위에 명령이 있다).
- `Prefabs/Characters/Mannequin.prefab`: 씬에 바로 놓을 수 있는 프리팹.
- 아직 게임 화면에는 쓰지 않는다. 지금 화면의 캐릭터는 2D 도형(`Prefabs/Characters`)이다.
