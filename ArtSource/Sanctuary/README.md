# 성소 UI

`Assets/Resources/LostZoneSkin.asset`의 artwork 목록이 화면에서 사용하는 이름과 스프라이트를 연결한다. 각 이름은 중복 없이 유지한다. 기본 글꼴은 나눔명조 Regular, 제목은 Bold다. 배포 시 `Assets/Art/Fonts/Sanctuary/OFL.txt`를 함께 제공한다.

- 이 폴더에는 아이콘, 카드, 버튼의 SVG 원본과 출전 문서 PNG가 있다. SVG를 2배 크기로 출력해 `Assets/Art/Sprites/{UI,Icons,Cards}/Sanctuary`에 있는 PNG를 갱신한다. 기존 .meta는 유지한다. 9분할 여백은 픽셀 단위다.
- `Assets/Art/Sprites/Backgrounds`의 Hall은 거점, Ruins는 탐험 및 전투에 사용한다. 출전 문구와 스테이지명, 재화, 레벨은 실시간 데이터로 표시한다.
- `Assets/Art/Sprites/Portraits/Trainers.png`는 3열 3행이다. 왼쪽 위부터 H1, H3, H5 / H7, H8, H2 / H4, H6, H9 순이다. H1은 Arin.png를 우선한다. 표시 순서와 영역은 GameRoot.Widgets.cs의 Portrait에서 정한다. 전투에 등장하는 모델은 기존 Figure와 FigureView 애니메이션을 사용한다.
- 로비는 `Assets/Art/Prefabs/Screens/Hub 로비.prefab`의 요소를 재사용한다. 나머지 화면은 기존 씬의 배치와 GameRoot, Ui, UiNode, CardView를 이용해 조합한다. 공통 버튼은 원래 Button 프리팹에 스킨의 스프라이트를 적용한다. `Prefabs/UI/Sanctuary`의 독립 버튼은 별도 화면에서 조립할 수 있는 예시다.
- 로비 왼쪽은 위에서 퀘스트, 오늘의 재료, 연회, 출전 바로가기다. 하단 메뉴와 오른쪽 출전 문서의 기능은 그대로 유지한다.

## 검증

Unity 6000.3.27f1에서 EditMode와 PlayMode를 실행한다. 환경 변수 LOSTZONE_SHOTS에 빈 출력 폴더 경로를 지정하면 SmokeTest가 실제 카메라로 화면을 저장한다. 로비의 버튼과 장식 중복, 클릭 영역, 카드 드래그, 각 화면 이동, 12회 출전과 자동 진행을 포함한다.
