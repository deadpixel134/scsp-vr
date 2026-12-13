# SCSP VR v0.1.6

## 한국어

- 기본값은 OFF입니다. 정리 이력이 없는 경우에만 첫 실행 때 이 모드의 기존 로그 파일을 지우고 기록을 끕니다. 이후에는 업데이트해도 선택을 유지합니다. 설정과 캡처는 삭제하지 않습니다.
- PC 설정의 **로그 → 로그 저장 사용**에서 기록을 켜거나 끌 수 있습니다. **로그 폴더 열기**를 누르면 탐색기에서 저장 위치가 열립니다. 변경 후 저장하고 게임을 다시 실행하세요.
- 런타임, 장면 목록, 업데이트 로그에 같은 설정을 적용합니다. Localify의 baseFreeCamera.enable은 계속 false로 두세요.

**출시 후 측정** · 가상 120Hz, 손 패널을 닫은 *Wandering Dream Chaser*에서 Localify `maxFps` 60 → 120의 초당 새 양안 영상은 v0.1.6 ZIP에서 57.28 → 57.78쌍, 미배포 시험 빌드에서 59.78 → 99.55쌍이었습니다. 시험 빌드의 복사 시점 변경은 이 ZIP에 포함되지 않습니다. [측정 조건과 설정](https://github.com/deadpixel134/scsp-vr/blob/main/README.ko.md)

## English

- Logging defaults to OFF. On first use, only installations without a cleanup record clear old log files from this mod and disable logging. Your choice persists across updates. Settings and screenshots are kept.
- In the desktop settings, use **Logs → Save logs** to turn logging on or off. Choose **Open log folder** to view the files in Explorer. Save your changes and restart the game.
- This setting covers runtime, scene list and updater logs. Keep Localify’s baseFreeCamera.enable set to false.

**Post-release test** · With the hand panel hidden in *Wandering Dream Chaser* at a virtual 120 Hz, raising Localify `maxFps` from 60 to 120 changed new stereo pairs per second from 57.28 to 57.78 in the v0.1.6 ZIP and from 59.78 to 99.55 in an unreleased test build. This ZIP does not include the change to copy timing. [Test conditions and settings](https://github.com/deadpixel134/scsp-vr/blob/main/README.md)

## 日本語

- 初期値はOFFです。整理履歴がない場合だけ、初回起動時にこのMODの既存ログを削除して記録をオフにします。その後は更新しても選択が維持されます。設定や画像は削除しません。
- PC設定の **ログ → ログを保存する** で記録を切り替えます。**ログフォルダーを開く** で保存場所を表示できます。変更を保存してからゲームを再起動してください。
- ランタイム、シーン一覧、更新の各ログに同じ設定を適用します。LocalifyのbaseFreeCamera.enableはfalseのままにしてください。

**リリース後の測定** · 仮想120 Hz、手元パネル非表示で *Wandering Dream Chaser* を再生し、Localifyの`maxFps`を60から120に変更しました。新しい左右映像はv0.1.6のZIPで毎秒57.28 → 57.78組、未配布のテスト版で毎秒59.78 → 99.55組でした。テスト版のコピータイミングの変更はこのZIPに含まれません。[測定条件と設定](https://github.com/deadpixel134/scsp-vr/blob/main/README.ja.md)

## Downloads and source

- [SongPrismVR-v0.1.6.zip](https://github.com/deadpixel134/scsp-vr/releases/download/v0.1.6/SongPrismVR-v0.1.6.zip)
- [SongPrismVR-v0.1.6.zip.sha256](https://github.com/deadpixel134/scsp-vr/releases/download/v0.1.6/SongPrismVR-v0.1.6.zip.sha256)
- [Source and build scripts](https://github.com/deadpixel134/scsp-vr/tree/v0.1.6)
- The ZIP includes SOURCE-CODE.txt, the Unity Doorstop 4.5.0 source archive and third-party notices.
