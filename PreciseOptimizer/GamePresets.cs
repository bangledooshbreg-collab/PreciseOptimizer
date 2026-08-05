namespace PreciseOptimizer;

internal sealed record GamePreset(
    string Id,
    string Name,
    string Tagline,
    Color AccentColor,
    string Abbrev,
    IReadOnlyList<string> TweakIds,
    int? SteamAppId = null,
    string[]? IconUrls = null);

internal static class GamePresets
{
    private static readonly string[] CompetitiveFps =
    [
        "power_plan", "visual_perf", "game_mode", "game_dvr", "game_bar",
        "mouse_accel", "disable_pointer_trails", "fso", "mmcss_games", "usb_selective_suspend",
        "cpu_responsiveness", "cpu_priority", "menu_speed",
        "gpu_mpo", "gpu_prefer_max",
        "net_throttle", "net_nodelay", "tcp_delack", "disable_ndu",
        "standby_ram", "disable_power_throttling",
    ];

    private static readonly string[] BattleRoyale =
    [
        "power_plan", "visual_perf", "game_mode", "game_dvr", "game_bar",
        "fso", "mmcss_games", "disable_power_throttling",
        "cpu_responsiveness", "cpu_priority", "cpu_core_parking",
        "gpu_prefer_max", "hags", "gpu_mpo",
        "net_throttle", "net_nodelay", "tcp_delack", "disable_ndu",
        "background_apps", "standby_ram", "temp_clean",
    ];

    private static readonly string[] OnlineSandbox =
    [
        "power_plan", "visual_perf", "game_mode", "game_dvr",
        "background_apps", "disable_tips",
        "net_throttle", "net_nodelay", "disable_ndu",
        "standby_ram", "temp_clean",
    ];

    private static readonly string[] MaxPerformance =
    [
        "power_plan", "visual_perf", "transparency", "background_apps", "disable_tips", "disable_power_throttling",
        "game_mode", "game_dvr", "game_bar", "mouse_accel", "fso", "mmcss_games", "usb_selective_suspend", "disable_pointer_trails",
        "cpu_responsiveness", "cpu_priority", "cpu_core_parking", "menu_speed",
        "hags", "gpu_mpo", "gpu_tdr", "gpu_prefer_max",
        "net_throttle", "net_nodelay", "disable_ndu", "tcp_delack",
        "temp_clean", "standby_ram",
    ];

    private static string[] GoogleIcon(string domain) =>
        [$"https://www.google.com/s2/favicons?domain={domain}&sz=128"];

    public static IReadOnlyList<GamePreset> All { get; } =
    [
        new("valorant", "Valorant", "Low-latency competitive FPS", Color.FromArgb(255, 70, 85), "VA", CompetitiveFps,
            IconUrls: GoogleIcon("playvalorant.com")),
        new("cs2", "Counter-Strike 2", "Raw aim · max responsiveness", Color.FromArgb(245, 158, 11), "CS", CompetitiveFps, SteamAppId: 730),
        new("fortnite", "Fortnite", "Battle royale · stable FPS", Color.FromArgb(120, 80, 220), "FN", BattleRoyale,
            IconUrls: GoogleIcon("fortnite.com")),
        new("apex", "Apex Legends", "Fast BR · network tuned", Color.FromArgb(220, 38, 38), "AP", BattleRoyale, SteamAppId: 1172470),
        new("cod", "Call of Duty", "Warzone / MW · shooter preset", Color.FromArgb(40, 40, 40), "COD", CompetitiveFps, SteamAppId: 2519060),
        new("roblox", "Roblox", "Online sandbox · lighter tweaks", Color.FromArgb(226, 35, 26), "RB", OnlineSandbox,
            IconUrls: GoogleIcon("roblox.com")),
        new("minecraft", "Minecraft", "Java / Bedrock · smooth play", Color.FromArgb(85, 160, 45), "MC", OnlineSandbox,
            IconUrls: GoogleIcon("minecraft.net")),
        new("lol", "League of Legends", "MOBA · latency focused", Color.FromArgb(12, 110, 180), "LoL", OnlineSandbox,
            IconUrls: GoogleIcon("leagueoflegends.com")),
        new("overwatch", "Overwatch 2", "Hero shooter · balanced", Color.FromArgb(250, 180, 30), "OW", BattleRoyale, SteamAppId: 2357570),
        new("pubg", "PUBG", "Battle royale · GPU + net", Color.FromArgb(255, 180, 0), "PG", BattleRoyale, SteamAppId: 578080),
        new("r6", "Rainbow Six Siege", "Tactical FPS · input lag", Color.FromArgb(30, 30, 30), "R6", CompetitiveFps, SteamAppId: 359550),
        new("gta5", "GTA V", "Open world · max performance", Color.FromArgb(30, 130, 76), "GTA", BattleRoyale, SteamAppId: 271590),
        new("rocketleague", "Rocket League", "Fast sports · low input lag", Color.FromArgb(0, 120, 215), "RL", CompetitiveFps, SteamAppId: 252950),
        new("rust", "Rust", "Survival · CPU + network", Color.FromArgb(180, 80, 40), "RU", BattleRoyale, SteamAppId: 252490),
        new("max", "Max Performance", "All safe gaming tweaks enabled", Theme.Accent, "MAX", MaxPerformance),
    ];
}
