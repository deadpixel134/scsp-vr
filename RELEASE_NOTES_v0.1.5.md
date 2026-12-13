# SCSP VR v0.1.5

## 3D 라이브 헤어 동기화 개선

고개를 빠르게 숙이거나 돌릴 때 VR에서 앞머리가 이마 안으로 사라지거나 머리와 어긋나 보이던 현상을 개선했습니다. 머리카락 물리는 그대로 유지하고, Unity가 양쪽 눈을 그리는 시점을 맞췄습니다.

- **검증 범위** — 수정한 테스트 빌드와 v0.1.4에서 같은 멤버와 의상으로 *Wandering Dream Chaser*의 두 구간을 비교했습니다. 실제 게임의 D3D12 좌우 화면에서 앞머리가 머리를 따라 움직였고 머리카락 끝의 흔들림도 유지됐습니다. 살펴본 구간에서 캐릭터 소실이나 평면 화면 이상은 보이지 않았습니다. 실물 헤드셋과 다른 곡은 검증하지 않았습니다.
- **호환성** — 양쪽 화면의 갱신을 확인할 수 없거나 네 번 연속 갱신이 맞지 않으면 해당 카메라에서 기존 렌더링 방식으로 돌아갑니다. 이때는 증상이 다시 나타날 수 있습니다.
- **설치 및 업데이트** — 게임을 종료하고 `SongPrismVR-v0.1.5.zip`을 게임 폴더 밖에 모두 푼 뒤 `SongPrismVR.Installer.exe`를 실행하세요. 기존 설정과 Localify 파일은 보존됩니다. Localify의 `baseFreeCamera.enable`은 계속 `false`로 두세요. 기존 사용자는 설정 앱의 자동 업데이트도 이용할 수 있습니다.

## English

Improved hair alignment when performers bow or turn quickly in 3D Lives. Unity now renders both eyes during its regular camera pass. Hair physics are unchanged.

- We compared a test build of this fix with v0.1.4 in two sequences of *Wandering Dream Chaser*. In the captured D3D12 game output, the bangs followed the head in both eyes and the hair tips still moved. We saw no missing performer or new flat-panel artifacts in those samples. Physical headsets and other songs remain untested.
- The previous rendering path is used if texture update counters are unavailable or four consecutive passes are incomplete. The issue may recur in that mode.
- Close the game, extract `SongPrismVR-v0.1.5.zip` outside the game folder and run `SongPrismVR.Installer.exe`, or use the configurator’s automatic update. Existing settings and Localify files are preserved. Keep Localify’s `baseFreeCamera.enable` set to `false`.

## 日本語

3Dライブで素早くお辞儀をしたり振り向いたりすると、前髪が額に埋もれたり頭からずれて見えたりする現象を改善しました。髪の物理挙動はそのままに、Unity が左右の映像を描画するタイミングを合わせました。

- *Wandering Dream Chaser* の2つの振り付けで、修正を適用したテスト版と v0.1.4 の実際のゲーム映像を比較しました。D3D12 の左右の映像で前髪が頭の動きに追従し、毛先の揺れも維持されました。確認した範囲でキャラクターの消失や平面映像の異常は見られませんでした。実機のヘッドセットと他の楽曲は未検証です。
- テクスチャの更新回数が取得できない場合や、左右の更新が4回連続でそろわない場合は、従来の描画方式に戻ります。その場合は現象が再発する可能性があります。
- ゲームを終了し、`SongPrismVR-v0.1.5.zip` をゲームフォルダーの外に展開して `SongPrismVR.Installer.exe` を実行してください。設定アプリの自動更新も利用できます。既存の設定と Localify のファイルは保持されます。Localify の `baseFreeCamera.enable` は引き続き `false` にしてください。

## Downloads and source

- [Windows x64 installer package](https://github.com/deadpixel134/scsp-vr/releases/download/v0.1.5/SongPrismVR-v0.1.5.zip) · [SHA-256](https://github.com/deadpixel134/scsp-vr/releases/download/v0.1.5/SongPrismVR-v0.1.5.zip.sha256)
- [Corresponding source with build and installation scripts](https://github.com/deadpixel134/scsp-vr/archive/refs/tags/v0.1.5.zip) · [Browse v0.1.5](https://github.com/deadpixel134/scsp-vr/tree/v0.1.5)
- The installer ZIP includes `SOURCE-CODE.txt`, the Unity Doorstop 4.5.0 source archive and expanded third-party notices.
