using SongPrismVR.Configurator;
using SongPrismVR.Management;

namespace Doorstop;

internal sealed partial class SettingsMenu
{
    internal const int Width = 960, Height = 720;
    private readonly record struct Box(int X, int Y, int W, int H)
    {
        internal bool Contains(float x, float y) => x >= X && x < X + W && y >= Y && y < Y + H;
    }
    private static Box LanguageButton => new(700, 18, 236, 52);
    private static Box DefaultsButton => new(700, 80, 236, 52);
    private static Box Minus(int row) => new(536, 148 + 70 * row, 66, 62);
    private static Box Plus(int row) => new(866, 148 + 70 * row, 66, 62);
    private static Box Footer(int index) => new(24 + index * 184, 640, 176, 60);

    private string T(string key)
    {
        string L(string ko, string en, string ja) => Language switch
        {
            VrUiLanguage.Korean => ko, VrUiLanguage.Japanese => ja, _ => en
        };
        return key switch
        {
            "Language" => L("한국어", "English", "日本語"),
            "On" => L("켜짐", "On", "オン"),
            "Off" => L("꺼짐", "Off", "オフ"),
            "Manual" => L("수동", "Manual", "手動"),
            "SyncPosition" => L("라이브 위치를 게임 카메라에 동기화", "Sync live position to game camera", "ライブ位置をゲームカメラに同期"),
            "Restart" => L("저장 후 재시작", "Save and restart", "保存後に再起動"),
            "Previous" => L("이전", "Previous", "前へ"),
            "Next" => L("다음", "Next", "次へ"),
            "Apply" => L("적용", "Apply", "適用"),
            "Close" => L("취소 / 닫기", "Cancel / Close", "取消・閉じる"),
            "Editing" => L("적용하면 이번 실행에 반영됩니다. 다음에도 사용하려면 저장하세요.",
                "Apply for this session. Save to keep changes for next time.",
                "今回のみ変更するには適用、次回も使用するには保存を選びます。"),
            "DefaultDraft" => L("기본값을 불러왔습니다. 적용하거나 저장하세요.",
                "Defaults loaded. Apply or save to confirm.", "初期値を読み込みました。適用または保存してください。"),
            "Applied" => L("적용했습니다. 재시작 항목은 저장해야 반영됩니다.",
                "Applied. Save restart settings before leaving the game.", "適用しました。再起動が必要な項目は保存してください。"),
            "Saving" => L("저장 중…", "Saving…", "保存中…"),
            "Saved" => L("저장했습니다. 재시작 항목은 다음 실행부터 반영됩니다.",
                "Saved. Restart settings take effect at next launch.", "保存しました。再起動が必要な項目は次回から反映されます。"),
            "InvalidDrag" => L("월드 드래그를 사용하려면 활성화 버튼과 추적 손을 선택하세요.",
                "Choose an activation button and tracking hand for world drag.",
                "ワールドドラッグのボタンと追跡する手を選択してください。"),
            "SaveFailed" => L("저장하지 못했습니다. 설정 파일과 쓰기 권한을 확인하세요.",
                "Could not save all settings. Check file permissions.", "保存できませんでした。書き込み権限を確認してください。"),
            "LanguageFailed" => L("언어를 저장하지 못했습니다.", "Could not save language.", "言語を保存できませんでした。"),
            "Gpu" => L("권장 렌더 해상도를 초과하면 GPU 부하가 커집니다.",
                "Rendering above the recommended resolution increases GPU load.",
                "推奨解像度を超えると GPU 負荷が高くなります。"),
            "Hint" => L("패널 버튼을 길게 누르거나 뒤로 가기를 누르면 미적용 변경을 취소합니다.",
                "Hold the panel button or press Back to discard unapplied edits.",
                "パネルボタンの長押し、または戻るボタンで未適用の変更を取り消します。"),
            "GripConflict" => L("패널 손의 Grip은 손 패널 조작이 우선합니다.",
                "The panel hand's grip takes priority over world drag.",
                "パネル側のグリップはパネル操作が優先されます。"),
            _ => UiText.Get((UiLanguage)Language, key)
        };
    }

    internal byte[] Draw(bool bgra)
    {
        string font = Language switch
        {
            VrUiLanguage.Korean => "Malgun Gothic",
            VrUiLanguage.Japanese => "Yu Gothic UI",
            _ => "Segoe UI"
        };
        using MenuBitmap image = new(Width, Height, bgra, font);
        void Button(Box box, string text, uint color = 0x30425d, int size = 23)
        {
            image.Rect(box.X, box.Y, box.W, box.H, color);
            image.Text(text, box.X, box.Y, size, box.W, box.H, center: true);
        }
        image.Rect(0, 0, Width, Height, 0x101827);
        image.Rect(0, 0, Width, 5, 0x42b9a4);
        image.Text(T("AppTitle"), 30, 17, 34, 645, 55);
        image.Text($"{Page + 1:D2}  /  {Pages:D2}", 32, 78, 26, 135, 50, 0x7de2ce);
        for (int i = 0; i < Pages; i++)
            image.Rect(170 + i * 32, 100, 25, 6, i == Page ? 0x7de2ceu : 0x30425du);
        Button(LanguageButton, T("Language"));
        Button(DefaultsButton, T("Defaults"));
        for (int row = 0; row < PageSize; row++)
        {
            int index = Page * PageSize + row;
            if (index >= Editor.Rows.Count) break;
            var entry = Editor.Rows[index];
            int y = Minus(row).Y;
            image.Rect(24, y, 912, 62, 0x1a273c);
            string label = T(entry.Label) + (entry.Multiplier ? "  ×" : "");
            image.Text(label, 38, y + 1, 23, 490, 33);
            string detail = T(entry.Group) + (entry.Restart ? "   ·   " + T("Restart") : "");
            image.Text(detail, 38, y + 33, 18, 490, 26, entry.Restart ? 0xffca80u : 0xa8bcd5u);
            Button(Minus(row), "−", size: 34);
            string value = entry.Value();
            if (char.IsLetter(value[0]) && !value.Contains('/')) value = T(value);
            image.Text(value, 604, y, 22, 260, 62, 0x7de2ce, center: true);
            Button(Plus(row), "+", size: 34);
        }
        var draft = Editor.Draft;
        var drag = draft.Tracking.WorldDrag;
        bool conflict = drag.Enabled && draft.Panel.ToggleBinding == SongPrismVR.Core.PanelToggleBinding.Grip &&
            (draft.Panel.PanelHand == SongPrismVR.Core.VrHand.Left ? drag.LeftGripActivation : drag.RightGripActivation);
        string hint = Page == 0 && draft.Render.EyeRenderScale > 1 ? "Gpu" :
            conflict && Editor.Rows.Skip(Page * PageSize).Take(PageSize).Any(r => r.Group == "WorldDrag")
                ? "GripConflict" : "Hint";
        image.Text(T(_status), 28, 569, 21, 905, 34,
            _status is "InvalidDrag" or "LanguageFailed" or "SaveFailed" ? 0xffca80u : 0x7de2ceu);
        image.Text(T(hint), 28, 601, 18, 905, 30, 0xa8bcd5);
        string[] footer = { "Previous", "Next", "Apply", "Save", "Close" };
        for (int i = 0; i < footer.Length; i++)
            Button(Footer(i), T(footer[i]), i == 2 ? 0x166d63u : 0x30425du);
        return image.Pixels;
    }
}
