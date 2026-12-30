# We Grow Peas 웨이브 모션

## 게임 적용 상태

정원과 튜토리얼에서 자연사 A안, 얼음, 가뭄, 홍수, 해충 타임바를 사용합니다. 웨이브를 숨기는 저주와 휴대폰 모드에서는 기존 표시 규칙을 유지합니다.

`TimeBar.prefab`과 튜토리얼 씬의 다섯 타임바는 `Art/WoodUI/SVG/BG_TimeBar.svg`에서 내보낸 `WoodTimeBar.png`와 숫자 테두리용 `WoodTimerDigits.mat`을 공유합니다. `BreedTimerController`가 각 타임바를 표시할 때 기존 배경을 숨기고, 개별 머티리얼의 `_Fill`에 남은 시간 비율을 전달합니다.

- 자연사는 `../SVG/A/Fill-A-Aging.svg`의 노란 사선과 하단 음영을 사용합니다.
- 얼음과 가뭄은 `WaveFill.js`의 `iceField`, `dryField`에서 고정된 면을 추출했습니다. `WaveTimerFill.shader`가 남은 시간에 맞춰 끝을 잘라 내고 외곽선을 그립니다. `WaveTimerParticles`는 교배 시간에 맞춰 얼음의 물방울, 가뭄의 흙 조각과 먼지를 그립니다. 가뭄의 절단면과 파편은 같은 균열 정보를 사용합니다.
- 홍수는 불투명한 물살로 남은 시간을 표시하고 시간이 끝나면 정원에 5초간 파도가 지나갑니다.
- 해충은 `../SVG/Pest/PestTimerPattern.svg`를 1243×110으로 내보내 사용합니다. 몸통 중심이 오른쪽 초 표시 앞의 x=916에서 왼쪽 x=80까지 이동합니다. 셰이더는 `_PestEdge` 위치에서 콩을 직선으로 자르고, 바퀴벌레가 이 경계를 전부 가립니다. 음수는 마지막 한 입을 먹은 상태, 0은 해충 효과가 꺼진 상태입니다. 다리와 부스러기는 홈 밖으로 나올 수 있습니다.
- `PestTimerRoach.cs`는 기존 `Assets/Resource/Sprites/bug/roach.png`의 몸통과 12fps 더듬이를 사용합니다. 5번 셀의 다리 여섯 개는 정원 [Spine 원본](../../../Spine/Roach/README.md)의 `Walk` 본을 따라 움직입니다. 타임바가 일시 정지되면 다리와 부스러기도 함께 멈춥니다.

## 이전 시안

[미리보기](Preview.html)에서 타임바를 스크럽하거나 정원 홍수와 새 타임바를 함께 합성한 영상을 확인할 수 있습니다. 타임바는 비교를 위해 9초로 시작합니다. 30초와 50초도 선택할 수 있습니다. 정원 영상은 11.5초입니다. 5초 동안 홍수가 지나간 뒤 약 6초에 걸쳐 풀이 일어납니다.

- `FloodPreview.mp4`는 플레이 모드에서 녹화한 정원에 Unity에서 별도로 렌더링한 불투명 타임바를 합성한 영상입니다. 60fps로 재생됩니다. `Drainage.gif`는 물막이 끊어지는 부분을 1/3 속도로 표시합니다.
- `RunoffCompare.mp4`와 `RunoffCompare.gif`는 왼쪽 울타리에서 물이 빠지는 3~5초 구간을 확대했습니다. 왼쪽이 이전 시안, 오른쪽이 수정본이며 둘 다 1배속입니다. `FlowComparison.mp4`에서는 전체 화면으로 비교할 수 있습니다.
- `Puddles.png`는 홍수가 지나간 직후, `Recovery.gif`는 물이 빠지고 풀이 일어나는 구간입니다.
- `GardenFlood.mp4`는 Unity에서 캡처한 원본입니다. 상단에는 기존 프리팹이 남아 있습니다.
- `DroughtEdges.gif`는 30초 타이머의 같은 구간을 서로 다른 두 번의 재생으로 비교합니다.

## Unity에서 홍수 다시 보기

`Tools > Spine > 텃밭 전체 미리보기`를 실행하고 Game 창에서 **H**를 누르면 게임과 같은 `WaveManager.StartWave`가 홍수를 재생합니다. 이 단축키는 별도 프로필의 정원 미리보기에서만 동작합니다. 현재 날짜와 타임바는 유지되고 웨이브 판정은 생략됩니다. 재생 중 누른 키는 중복 실행을 막기 위해 무시합니다.

- `FloodCameraShake`가 가상 카메라의 위치 보정에 같은 진동을 더합니다. 정원에 진입할 때 커지고 퇴수 시 줄어듭니다. 기본 강도는 0.065 월드 단위입니다.
- `GardenFloodWake`가 파도 위치를 기준으로 스파인에 가해지는 힘을 계산합니다. 완두콩은 루트 뼈, 나머지 식물은 땅에 닿은 brush 뼈를 중심으로 기울었다가 가볍게 반동을 줍니다. 미리보기의 땅콩 두 개는 기존 스프라이트를 유지합니다.
- 정원 그래프의 GardenPull은 물 조각이 최종 위치의 오른쪽에서 출발해 왼쪽으로 밀려가도록 세 겹의 노이즈를 함께 이동시킵니다. 물막이 끊어져도 한동안 같은 방향으로 미끄러지다가 웅덩이에 고입니다. 웅덩이 아래 잔디는 수면 반사와 별도로 어두워지고 젖은 테두리까지 서서히 마릅니다.
- 본류와 뒤쪽 물막은 `GardenFlood.hlsl`의 GardenCurrent를 함께 사용합니다. 물막은 본류의 기본값인 Flow 16.8과 SiltAmount 0.38을 사용합니다. 물이 고일 때는 흐르는 무늬가 서서히 옅어지고 잔잔한 반사가 남습니다.

## 타임바

| 웨이브 | 내부 | 줄어드는 끝 |
| --- | --- | --- |
| 홍수 | 속도가 다른 푸른 물줄기가 왼쪽에서 오른쪽으로 흐름 | 큼직한 흰 거품과 사이로 물이 비치는 거품막 |
| 추위 | 이웃 면끼리 꼭짓점을 공유하는 얼음 | 반투명한 물이 맺힌 뒤 분리되어 낙하 |
| 가뭄 | 갈라진 흙판과 어두운 단면 | 깨어진 위치에서 조각이 회전하며 떨어지고 가루가 흩어짐 |

- 파일명에 Sample이 없는 SVG는 홈 전체를 덮는 1243 × 110 벡터입니다. 나무 SVG의 (236, 176)에 배치합니다. 어두운 외곽선은 #251310, 기본 두께는 12입니다.
- Sample SVG는 나무와 효과가 포함된 한 프레임입니다. 나무 밑으로 떨어지는 물 때문에 아래쪽에 투명 여백이 있습니다. 왼쪽 원판은 표정을 넣을 자리입니다.
- WaveFill.js의 `waveArt().fill(kind, elapsed, duration, id, seed)`가 지정 시각의 SVG 그룹을 만듭니다. kind는 Flood, Cold 또는 Drought, 시간은 초 단위입니다. id는 한 화면에서 겹치지 않게 지정합니다. 폭을 줄일 때 내부 무늬는 눌리지 않습니다.
- 가뭄의 seed는 재생마다 정하는 정수입니다. 생략하면 0입니다. 같은 재생의 모든 프레임에 같은 값을 넣으면 시간을 앞뒤로 옮겨도 깨진 모양과 파편이 일치합니다. 미리보기의 처음부터 버튼이나 자동 반복으로 새 모양을 볼 수 있습니다. Animated/Drought.svg는 서로 다른 세 번의 재생 후 반복됩니다.
- 자연사는 A안을 선택했고 바람과 폭우는 기존 게임 디자인을 유지합니다.

## 정원 홍수

홍수 시안은 플레이 모드에서 확인했습니다. 새 물과 웅덩이, 타임바 자산은 프로젝트의 `Assets/Resource/FX/Effect/Water`에 있습니다. 프로젝트에 있는 자산과 아카이브 안의 같은 파일은 GUID가 동일합니다. 중복 임포트를 피해주세요.

### 구현과 연결

- `GardenFlood.shadergraph`에서 Flow는 빠른 표면 물살에, Drift는 그 아래의 느린 흐름에 연결됩니다. 두 그래픽이 공유하는 물색과 포말 계산은 `GardenFlood.hlsl`에 있습니다.
- `OpaqueFloodBar.mat`은 0~1 전체 UV를 쓰는 Simple UI Image나 RawImage용입니다. 홈에 맞춘 사각 영역을 유지하며 머티리얼 인스턴스의 `_Fill`에 남은 시간 비율을 넣습니다. 물색은 불투명하게 그리며, 오른쪽에 거품이 모입니다. 미리보기 HTML과 SVG에는 같은 공식을 등고선으로 변환한 벡터 버전을 사용했습니다.
- `GardenPuddles.shadergraph`의 Gradient Noise 세 겹이 흙과 잔디를 덮는 높이 맵 하나를 만듭니다. 물 높이를 낮추면 물이 얕은 곳부터 사라집니다. 물과 땅의 경계를 구한 뒤 그곳에만 음영과 외곽선을 넣습니다. WaterLevel은 0.34, RimWidth는 2.35입니다. 물의 기본 불투명도는 흙 49%, 잔디 45.5%이며 잔디에는 별도 흡광이 적용됩니다. 울타리와 덤불의 제외 영역은 기존 2560 × 1440 정원 원화에 맞췄습니다.
- `GardenBackground.prefab`의 `Folliage/WaveEffects`에 `GardenFloodWake`를 연결했습니다. Flood는 FloodEffect의 SpriteRenderer, Grass Root는 Folliage/GrassProps, Garden은 Garden의 SpriteRenderer, Puddles는 GardenPuddles.mat입니다. 튜토리얼은 씬 내부에 같은 구성을 갖습니다. Dry Seconds의 기본값은 6초입니다.
- `Assets/Resource/FX/GrassSway/GrassChunkSwayEffect.shader`는 기존 풀 셰이더에 물살을 따라 눕고 젖는 연출을 추가한 파일입니다. MaterialPropertyBlock으로 각 풀에만 적용되며 값이 0일 때 기존 흔들림으로 돌아옵니다.

정원 씬의 70 유닛짜리 FloodEffect를 기준으로 제작했습니다. 기존 5초 InOutSine 이동을 사용하며 왼쪽이 물의 선두입니다. GardenFlood.mat이 물결과 거품을 그리므로 기존 Foam 파티클과 식물별 거품은 재생하지 않습니다. 건너뛰면 그 위치에서 이동을 멈추고 이미 물이 닿은 구역만 마릅니다.

| 머티리얼 항목 | 기본값 | 역할 |
| --- | --- | --- |
| Flow | 16.8 | 표면 물살의 이동 속도 |
| Drift | 4.3 | 굴절에 쓰이는 소용돌이의 이동 속도 |
| EddyStrength | 0.23 | 소용돌이가 물결을 휘게 하는 정도 |
| Density | 0.71 | 배경에 섞이는 물색의 비율 |
| Refraction | 0.018 | 배경의 굴절 강도 |
| FoamWidth | 3.2 | 포말 띠의 폭 |
| FoamSize | 0.74 | 거품 한 개의 크기 |
| SiltAmount | 0.38 | 부유하는 흙빛의 강도 |
| UnderwaterTint | #A3D6FF | 굴절된 배경의 색조 |
| Tint | 흰색 | 전체 물색에 곱하는 색상 |

2D Renderer의 Camera Sorting Layer Texture가 켜져 있어야 합니다. Shader Graph에서 월드 좌표와 시간으로 흐름을 만들고 Custom Function으로 굴절 오프셋, 물색, 포말 경계를 구합니다. 굴절된 화면 좌표로 카메라 텍스처를 읽어 물색과 섞습니다. 물 내부에서는 원래 배경이 이중으로 겹치지 않도록 굴절한 화면과의 혼합 비율로 투명감을 냅니다. 바깥 경계와 물이 빠지는 부분은 알파로 처리합니다.

[두 번째 영상 초반](https://www.youtube.com/watch?v=25kwDu3OPmM)의 폭포를 참고했습니다. 푸른 물층은 길게 흐르고, 부딪히는 부분의 흰 포말은 둥글게 뭉쳤다가 물이 비치며 갈라집니다. 구현 시 [Unity Custom Function 문서](https://docs.unity3d.com/Packages/com.unity.shadergraph@17.0/manual/Custom-Function-Node.html)와 [Catlike Coding의 방향성 물살 자료](https://catlikecoding.com/unity/tutorials/flow/directional-flow/)를 참고했습니다.
