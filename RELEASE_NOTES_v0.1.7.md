# SCSP VR v0.1.7

## 한국어

- 3D 라이브에서 양안 영상이 안정적으로 들어오면 다음 XR 프레임을 기다리는 동안 양안 영상을 미리 복사합니다. 장면 전환 중에는 기존 동기화 방식을 사용합니다.
- Localify `maxFps` **60 → 120**에서 초당 새 양안 영상은 손 패널을 닫으면 **59.78 → 99.55쌍**, 열면 **59.59 → 79.70쌍**이었습니다. v0.1.6에서는 같은 순서로 57.28 → 57.78쌍, 56.72 → 56.97쌍이었습니다.
- 모드는 제한을 자동 변경하지 않습니다. 변경하려면 게임을 종료하고 `scsp-config.json`을 편집하세요. 일반 화면에도 적용됩니다. `baseFreeCamera.enable`은 `false`로 유지하세요.

*Wandering Dream Chaser*의 같은 근접 장면에서 v0.1.7 최적화를 적용한 출시 전 빌드로 측정했습니다. XR-Toolkit 가상 120Hz, 눈당 1200×1200이며 반복 제출은 제외했습니다. 실제 HMD에서의 성능은 환경에 따라 다릅니다.

## English

- Once both eyes update consistently in 3D Live, the mod copies the next stereo pair while waiting for the next XR frame. It keeps the previous synchronization path during transitions.
- Raising Localify `maxFps` **60 → 120** yielded **59.78 → 99.55** new stereo pairs/s with the hand panel closed and **59.59 → 79.70** with it open. The v0.1.6 figures were 57.28 → 57.78 and 56.72 → 56.97 respectively.
- The mod leaves your cap unchanged. To adjust it, close the game and edit `scsp-config.json`. This also affects desktop play. Keep `baseFreeCamera.enable` set to `false`.

Measured on the same close-up in *Wandering Dream Chaser* with the v0.1.7 optimization before release, using XR-Toolkit at a virtual 120 Hz and 1200×1200 per eye. Counts exclude repeats. Headset results can vary.

## 日本語

- 3Dライブで左右映像の供給が安定すると、次のXRフレームを待つ間に左右映像を先にコピーします。場面の切り替え中は従来の同期方式を使います。
- Localifyの`maxFps`を**60 → 120**にすると、毎秒の新しい左右映像は手元パネルを閉じた状態で**59.78 → 99.55組**、開いた状態で**59.59 → 79.70組**でした。v0.1.6ではそれぞれ57.28 → 57.78組、56.72 → 56.97組でした。
- MODは上限を変更しません。変更する場合はゲームを終了して`scsp-config.json`を編集してください。通常画面にも適用されます。`baseFreeCamera.enable`は`false`のままにしてください。

v0.1.7の最適化を含む公開前のビルドで、*Wandering Dream Chaser*の同じ近距離シーンを測定しました。XR-Toolkitの仮想120 Hz、片目1200×1200で、重複を除いた値です。実機での結果は環境によって異なります。

## Downloads and source

- [SongPrismVR-v0.1.7.zip](https://github.com/deadpixel134/scsp-vr/releases/download/v0.1.7/SongPrismVR-v0.1.7.zip)
- [SongPrismVR-v0.1.7.zip.sha256](https://github.com/deadpixel134/scsp-vr/releases/download/v0.1.7/SongPrismVR-v0.1.7.zip.sha256)
- [Source and build scripts](https://github.com/deadpixel134/scsp-vr/tree/v0.1.7)
- The ZIP includes SOURCE-CODE.txt, the Unity Doorstop 4.5.0 source archive and third-party notices.
