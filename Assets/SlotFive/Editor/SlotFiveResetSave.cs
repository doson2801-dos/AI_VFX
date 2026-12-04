using UnityEditor;
using UnityEngine;

namespace SlotFive.Editor
{
    /// <summary>
    /// Slot Five → Reset tiến trình chơi (art lead 2026-12-04: "tool reset mọi thứ về ban đầu, tiến trình, cấp, chỉ số, vàng,
    /// kim cương..."): deletes every save of the game (forest walk, bag, hero level / EXP, stat points, training, gear,
    /// gold, diamonds, shop, pending fight). All of them live in PlayerPrefs ("SF.Forest.*", MetaSave) and nothing else in
    /// this project uses PlayerPrefs, so it clears them all. In Play it also leaves Play so the next Play starts fresh.
    /// </summary>
    public static class SlotFiveResetSave
    {
        [MenuItem("Slot Five/Reset tiến trình chơi (về ban đầu)")]
        public static void ResetMenu()
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Slot Five",
                    "Xoá toàn bộ dữ liệu chơi và bắt đầu lại từ đầu?\n\n" +
                    "Tiến trình rừng, túi đi dạo, cấp + EXP, điểm chỉ số, luyện tập, trang bị, vàng, kim cương, shop, trận đang chờ.\n" +
                    "Không hoàn tác được." + (EditorApplication.isPlaying ? "\n\nĐang Play: sẽ thoát Play sau khi xoá." : ""),
                    "Xoá hết", "Huỷ"))
                return;
            Reset();
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            Debug.Log("[SlotFive] Đã reset tiến trình chơi về ban đầu (PlayerPrefs đã xoá). Bấm Play để chơi lại từ đầu.");
        }

        /// <summary>Deletes every save (no dialog): tests / scripts.</summary>
        public static void Reset()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }
    }
}
