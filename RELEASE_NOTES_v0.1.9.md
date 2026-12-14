# SCSP VR v0.1.9

## 한국어

- 지원되는 3D 장면에서 왼손과 오른손 컨트롤러로 캐릭터의 **머리**를 살짝 밀 수 있습니다. 손을 떼면 원래 동작으로 돌아갑니다.
- 기본값은 꺼짐입니다. 게임을 종료하고 PC 설정 앱에서 **접촉 흔들림**을 열어 안내문을 끝까지 읽으세요. 동의한 뒤 **접촉 사용**을 켜고 저장하세요. 현재 Windows 사용자에게만 동의 기록이 저장됩니다.
- 손 패널을 닫고 캐릭터 가까이 이동하세요. 판정 위치 표시를 켜면 평상시 청록색, 접촉 중 주황색으로 보입니다. 처음 닿을 때 손마다 한 번 진동합니다(기본 15%, 30ms).
- 가상 양손으로 홈 장면의 움직임과 복귀, 진동 API 호출을 확인했습니다. 실물 HMD와 진동 체감, 모든 캐릭터와 장면은 검증하지 않았습니다.

## English

- In supported stereo scenes, either tracked controller can gently push a character’s **head**. Release to let the head settle back into its animation.
- Off by default. Close the game, open **Contact motion** in the desktop configurator and read to the end. If you agree, turn on **Enable contact** and save. Consent is specific to the current Windows user.
- Close the hand panel and move within reach. Optional markers change from teal to orange on contact. Each hand pulses once per entry (15% for 30 ms by default).
- Tested motion, return and haptic API calls in the home scene with virtual controllers. Physical hardware, perceived vibration, other scenes and full character coverage remain unverified.

## 日本語

- 対応する 3D シーンで左右のコントローラーでキャラクターの**頭**を軽く押せます。手を離すと元の動きに戻ります。
- 初期状態ではオフです。ゲームを終了し、PC 設定アプリで **接触の揺れ** を開いて案内を最後までお読みください。同意後に **接触を有効にする** をオンにして保存します。同意は現在の Windows ユーザーに保存されます。
- 手元パネルを閉じてキャラクターに近づきます。判定位置を表示すると、接触時に青緑からオレンジに変わります。触れた瞬間に左右それぞれ一度振動します（初期値 15%、30 ms）。
- ホーム画面で仮想コントローラーを使用し、頭の動きと復帰、振動 API 呼び出しを確認しました。実機での表示や振動の体感、全キャラクターと全シーンは未検証です。

## Downloads and source

- [SongPrismVR-v0.1.9.zip](https://github.com/deadpixel134/scsp-vr/releases/download/v0.1.9/SongPrismVR-v0.1.9.zip)
- [SHA-256](https://github.com/deadpixel134/scsp-vr/releases/download/v0.1.9/SongPrismVR-v0.1.9.zip.sha256)
- [Source and build scripts](https://github.com/deadpixel134/scsp-vr/tree/v0.1.9)
- The ZIP includes SOURCE-CODE.txt, the Unity Doorstop 4.5.0 source archive and third-party notices.
