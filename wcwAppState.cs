namespace WindowsCostumizeWizard
{
    public static class wcwAppState
    {
        public static string Mode = "Online";
        public static string ucFPA = "Features";

        // Шлях до змонтованого ISO (наприклад, "D:\")
        // null — ISO не знайдено
        public static string MountedIsoPath { get; set; }

        // Шлях до робочої директорії WCW
        // Наприклад: "D:\WCW"
        public static string WorkDirectory { get; set; }

        // Чи знайдено програму wimlib-imagex.exe
        // true — знайдено, false — не знайдено
        public static bool WimlibExists { get; set; }

        // Повний шлях до папки InstallWIM
        // Наприклад: "D:\WCW\InstallWIM"
        public static string InstallWimPath { get; set; }

        public static string BootWimPath { get; set; }

        // Чи є вміст у папці InstallWIM
        // true — є вміст, false — папка порожня
        public static bool IsWimMounted { get; set; }

        // Повний шлях до папки ExtractISO
        // Наприклад: "D:\WCW\ExtractISO"
        public static string ExtractIsoPath { get; set; }

        // Індекс вибраного образу Windows
        // -1 — індекс ще не визначено
        public static int InstallIndex { get; set; } = -1;

        public static int BootIndex { get; set; } = -1;

        // Чи знайдено oscdimg.exe у системній папці Windows ADK
        // true — знайдено, false — не знайдено
        public static bool OscdimgSysPath { get; set; }

        // Чи знайдено oscdimg.exe у папці програми WCW
        // true — знайдено, false — не знайдено
        public static bool OscdimgProgPath { get; set; }

        public static bool HasBootContent { get; set; }

        public static WimValidationResult InstallValidationResult { get; set; }
            = WimValidationResult.None;

        public static WimValidationResult BootValidationResult { get; set; }
            = WimValidationResult.None;
    }
}