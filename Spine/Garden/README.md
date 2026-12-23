# 텃밭 Spine 모델

[Unity 플레이 영상 · 5초](Garden.mp4)

Unity의 **Tools → Spine → 텃밭 전체 미리보기**에서 실제 정원 씬에 여덟 포기를 배치한다. 기존 세이브와 분리된 임시 프로필을 사용한다. 첫날 타이머가 멈춘 상태에서도 마우스 반응과 애니메이션은 계속 동작한다.

| Game 창 단축키 | 확인할 동작 |
| --- | --- |
| F6 | 눈 쌓임과 녹기 전환 |
| F7 | 고추와 돈나무의 흔들림, 네펜데스의 포획, 스프링클러 살수 등 각 모델의 Action 재생 |
| N | 낮과 밤의 조명 및 그림자 전환 |

미리보기에서는 일반·황금 완두콩과 땅콩을 한 쌍씩 보여 준다. 땅콩은 게임과 미리보기 모두 기존 스프라이트와 Animator를 사용한다. 황금 외형은 비교를 위해 켜며 실제 게임에서는 기존 형질 판정을 따른다. F7은 동작 확인용으로, 웨이브 진행이나 보상 지급을 호출하지 않는다.

## 파일과 역할

| 모델 | 주요 동작 |
| --- | --- |
| [완두콩](../PeaIdle/README.md) | 꼬투리별 흔들림, 여섯 얼굴의 회전, 형질 교체 |
| [네펜데스](Nepenthes/Nepenthes.spine) | 벌레가 닿으면 입구의 타원에 맞춰 잎 뚜껑을 닫고, 몸통이 튕긴 뒤 다시 열기 |
| [고추](ChiliPepper/ChiliPepper.spine) | 열매 두 개가 각자 흔들리며 마우스 바라보기 |
| [돈나무](MoneyTree/MoneyTree.spine) | 윗가지를 덮은 지폐 25장과 코인 열매 네 개가 시차를 두고 흔들리기 |
| [스프링클러](Sprinkler/Sprinkler.spine) | 고정된 받침대 위에서 원통형 노즐 세 개가 회전하며 살수, 물방울은 Unity 파티클로 표시 |

네펜데스, 고추, 돈나무와 스프링클러는 `Idle`, `Action`, `Weather/Snow`를 사용한다. 눈은 각 부위의 뼈를 따라가는 메시다. [GardenSpineView](../../Assets/Scripts/Plant/Spine/GardenSpineView.cs)가 동작과 표정을 제어한다. [PlantSpineView](../../Assets/Scripts/Plant/Spine/PlantSpineView.cs)는 같은 종끼리 아틀라스와 머티리얼을 공유하고 포기마다 메시를 갱신한다.

[땅콩 Spine 원본](Peanut/Peanut.spine)은 보관용이다. [Unity 시안](Peanut/UnityPreview.zip)에는 땅콩용 아틀라스, 스켈레톤, 프리팹과 연동 당시의 스크립트가 있다. 게임 빌드에는 포함되지 않는다. 다시 적용할 때는 공용 스크립트의 최신 변경 사항과 비교해 땅콩 관련 코드만 반영한다.

황금 광택은 [Unity 셰이더](../../Assets/Resources/PeaSpine/PeaSpine.shader)에서 약 2.38초마다 대각선으로 지나간다. 굵기가 다른 두 줄에 각각 일정한 밝기를 주고 가장자리 한 픽셀만 부드럽게 처리한다. 코인 열매를 비롯해 `gold-`로 시작하는 부품과 왕관 슬롯만 대상이다. 눈과 표정은 그대로 유지된다. Spine 편집기에서는 광택이 흐르기 전의 밑색을 볼 수 있다.

네펜데스는 `Action`의 0.27~0.49초 구간에서 뚜껑이 완전히 닫힌다. 몸통과 뚜껑이 `swallow` 뼈를 공유한다. [몸통 원화](Nepenthes/art/pitcher.svg)의 `pitcher`와 `light` 클리핑 경로가 각각 몸통 외곽과 음영의 경계를 결정한다.

돈나무는 줄기와 아래쪽 갈래만 보인다. 위쪽에는 가지 그림 없이 일곱 개의 `bough-*` 뼈가 지폐와 눈을 지탱한다. 지폐별 `banknote-*` 뼈의 회전축은 지폐 맨 위에 있다. 각 지폐는 연결된 `bough-*` 뼈를 따라가며 `Idle`에서 아래로 늘어져 흔들린다. `Action`에서는 가지의 반동이 지폐 끝에 조금씩 다른 시간에 전달된다. 지폐의 세 가지 밝기는 [bill-0](MoneyTree/art/bill-0.svg), [bill-1](MoneyTree/art/bill-1.svg), [bill-2](MoneyTree/art/bill-2.svg)에서 조절한다.

[돈나무 기둥](MoneyTree/art/bough.svg)의 밝기는 `bark` 그라데이션으로 조절한다. [밑동의 흙](MoneyTree/art/dirt.svg)은 [완두콩 지지대](../PeaIdle/images/stake.png)처럼 윗부분은 짙게, 아래쪽은 외곽선 없이 그렸다. 흙은 `root` 뼈에 고정해 줄기가 흔들려도 제자리에 남는다.

스프링클러는 노즐별로 몸통, 분사구, 끝 단면을 분리했다. [받침대](Sprinkler/art/base.svg)와 [회전부](Sprinkler/art/arm.svg)의 색은 기존 `sprinkler1.png`와 `sprinkler2.png`의 두 단계 음영을 따른다. [투영 스크립트](Sprinkler/project-head.cjs)가 원통의 회전 각도와 깊이로 각 메시 정점의 위치를 계산해 `Action`에 기록한다. `Sprinkler` 폴더에서 `node project-head.cjs --check`로 JSON과의 일치 여부를 검사할 수 있다. 비율을 바꾸려면 스크립트의 `radius`, `length`, `tilt`를 조절하고 `node project-head.cjs`를 실행한 뒤 갱신된 JSON을 Spine으로 다시 가져온다. 게임 실행 중에는 Spine이 이 데이터를 재생한다.

[살수 효과](../../Assets/Scripts/Plant/Spine/SprinklerSpray.cs)는 각 노즐의 분사구 세 곳을 번갈아 사용한다. 분사 순간의 위치와 움직임은 Spine 메시에서 읽고, 그 뒤에는 월드 좌표에서 중력과 초기 속도로 포물선을 계산한다. 흙에 닿으면 더 작은 두 방울로 튄다. F7과 실제 웨이브가 같은 살수 효과를 사용한다. 보너스를 받는 작물의 물방울은 웨이브에서만 표시한다.

[물방울 텍스처](../../Assets/Resource/Sprites/Plant/PeaSweat.png)는 [완두콩의 땀](../PeaIdle/images/sweat.png)을 그대로 복사한 파일이다. 땀 원화가 바뀌면 이 파일도 갱신한다.

## 원화 수정과 내보내기

1. Spine 4.2.40에서 각 폴더의 `.spine`을 연다. `images/` 폴더는 프로젝트와 함께 옮긴다. 같은 이름의 JSON은 초기 리그를 다시 가져올 때 사용한다.
2. `art/`의 SVG를 수정하면 기존 PNG와 같은 픽셀 크기로 렌더링해 `images/`의 해당 파일을 교체한다. 눈은 [완두콩 눈](../PeaIdle/images/snow.png)을 공유한 사본이다. 땅콩의 형질별 몸통 일부와 장식은 기존 PNG를 사용한다.
3. Spine에서 바이너리와 PMA 아틀라스 한 장을 내보낸다. CLI로 내보낼 때는 모델 폴더에서 다음과 같이 실행한다.

   ```powershell
   & 'C:/Program Files/Spine/Spine.com' -u 4.2.40 -i Nepenthes.spine -o ./export/ -e binary+pack
   ```

4. 세 파일을 [Unity 리소스 폴더](../../Assets/Resources/GardenSpine/)의 같은 이름으로 함께 교체한다. 확장자는 각각 `.skel.bytes`, `.atlas.txt`, `.png.bytes`를 사용한다. 아틀라스 안의 PNG 이름은 그대로 둔다.
