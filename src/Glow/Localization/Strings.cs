using System.Globalization;

namespace Glow.Localization;

public static class Strings
{
    // Windows selects CurrentUICulture. Changing it in the capture process tests both translations.
    private static string Pick(string en, string ru) =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? ru : en;

    public static string TrayTooltip => Pick("Glow — monitor brightness", "Glow — яркость мониторов");
    public static string Title => Pick("Brightness", "Яркость");
    public static string Settings => Pick("Settings", "Настройки");
    public static string Scanning => Pick("Looking for displays…", "Поиск мониторов…");
    public static string ScanError => Pick("Couldn’t read displays. Try scanning again.", "Не удалось опросить мониторы. Повторите поиск.");
    public static string Rescan => Pick("Rescan displays", "Найти мониторы");
    public static string NoMonitors => Pick("No displays found. Check the connection.", "Нет мониторов. Проверьте подключение.");
    public static string RunAtStartup => Pick("Run at startup", "Запускать вместе с Windows");
    public static string StartupFailed => Pick("Couldn’t change startup. Check your Windows permissions.", "Не удалось изменить автозапуск. Проверьте права в Windows.");
    public static string Exit => Pick("Exit Glow", "Выйти из Glow");
    public static string CheckUpdates => Pick("Check for updates", "Проверить обновления");
    public static string AnimateIcon => Pick("Animate tray icon", "Анимировать значок в трее");
    public static string MotionOff => Pick("Animations are off in Windows.", "Анимация отключена в Windows.");
    public static string NightLight => Pick("Night mode", "Ночной режим");
    public static string Warmth => Pick("Warmth", "Теплота");
    public static string AllMonitors => Pick("All monitors", "Все мониторы");
    public static string Mixed => Pick("Mixed", "Разное");
    public static string NoDdcHint => Pick("Brightness unavailable. Check DDC/CI", "Яркость недоступна. Проверьте DDC/CI");
    public static string NoResponse => Pick("No response", "Нет ответа");
    public static string WriteFailed => Pick("No response. Rescan displays.", "Нет ответа. Повторите поиск.");
    public static string EachMonitor => Pick("Show displays", "Развернуть");
    public static string Collapse => Pick("Hide displays", "Свернуть");
    public static string ToggleNightAll => Pick("Night mode on all monitors", "Ночной режим на всех мониторах");
    public static string On => Pick("On", "Вкл.");
    public static string Off => Pick("Off", "Выкл.");
    public static string SetPercent => Pick("Set brightness (0–100)", "Задать яркость (0–100)");
    public static string UpdateAvailable(string tag) => Pick($"Glow {tag} is available", $"Доступна версия Glow {tag}");
    public static string InstallerNotice => Pick("Download and run Setup? Glow will restart. This installs the app even if you’re using the portable version.",
        "Скачать и запустить установщик? Glow перезапустится. Программа будет установлена даже при запуске из portable-версии.");
    public static string Install => Pick("Install", "Установить");
    public static string Later => Pick("Later", "Позже");
    public static string Close => Pick("Close", "Закрыть");
    public static string Checking => Pick("Checking for updates…", "Поиск обновлений…");
    public static string Downloading => Pick("Downloading the installer…", "Загрузка установщика…");
    public static string UpToDate => Pick("Glow is up to date", "Glow обновлён");
    public static string CheckFailed => Pick("Couldn’t check for updates", "Не удалось проверить обновления");
    public static string UpdateDownloadFailed => Pick("Couldn’t install the update", "Не удалось установить обновление");
    public static string RetryHint => Pick("Check your connection and try again later.", "Проверьте подключение и повторите попытку позже.");
    public static string Display(int index) => Pick($"Display {index}", $"Монитор {index}");
}
