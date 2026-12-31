using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace AnirTrim
{
    public static class G
    {
        public const string Privacy = "Privacy and telemetry";
        public const string Ads = "Ads and suggestions";
        public const string Search = "Search, Start and taskbar";
        public const string Svc = "Background services";
        public const string Apps = "Built-in apps";
        public const string Perf = "This PC: 4 GB RAM and a hard disk";
        public const string Clean = "Cleanup - one shot, cannot be undone";
        public const string Kept = "Left alone on purpose";
    }

    public static class Catalog
    {
        // Policy keys
        const string DC = @"SOFTWARE\Policies\Microsoft\Windows\DataCollection";
        const string CC = @"SOFTWARE\Policies\Microsoft\Windows\CloudContent";
        const string WSPOL = @"SOFTWARE\Policies\Microsoft\Windows\Windows Search";
        const string FEEDS = @"SOFTWARE\Policies\Microsoft\Windows\Windows Feeds";
        const string SYSPOL = @"SOFTWARE\Policies\Microsoft\Windows\System";
        const string EXPLPOL = @"SOFTWARE\Policies\Microsoft\Windows\Explorer";

        // User keys
        const string CDM = @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
        const string ADV = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        const string ADINFO = @"SOFTWARE\Microsoft\Windows\CurrentVersion\AdvertisingInfo";
        const string SEARCHU = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Search";
        const string BGAPPS = @"SOFTWARE\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications";
        const string STOREUPD = @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsStore\WindowsUpdate";
        const string VFX = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects";
        const string THEMES = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        public static List<Tweak> Build()
        {
            List<Tweak> l = new List<Tweak>();

            // ------------------------------------------------------------ privacy

            l.Add(new Tweak
            {
                Id = "telemetry-min",
                Group = G.Privacy,
                Title = "Send the least diagnostic data Windows allows",
                What = "Windows' own setting for how much diagnostic data it sends to Microsoft.",
                Effect = "Sends the smallest set this edition allows. Home editions still send their basic set. Windows Update and Defender are not affected.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Reg,
                Note = "Some editions ignore the lowest level and stay on Basic.",
                Values =
                {
                    RegVal.Dword(RegistryHive.LocalMachine, DC, "AllowTelemetry", 0),
                    RegVal.Dword(RegistryHive.LocalMachine, DC, "LimitDiagnosticLogCollection", 1),
                    RegVal.Dword(RegistryHive.LocalMachine, DC, "LimitDumpCollection", 1)
                }
            });

            l.Add(new Tweak
            {
                Id = "svc-diagtrack",
                Group = G.Privacy,
                Title = "Telemetry upload service (DiagTrack)",
                What = "Connected User Experiences and Telemetry - the service that uploads diagnostics and writes them to disk.",
                Effect = "Uploads stop. Feedback Hub stops working. Windows Update and Defender keep working.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Svc,
                ServiceName = "DiagTrack",
                ServiceStart = "Disabled"
            });

            l.Add(new Tweak
            {
                Id = "svc-wap",
                Group = G.Privacy,
                Title = "Device management push service (dmwappushservice)",
                What = "WAP push message routing, used for device management and diagnostics.",
                Effect = "Nothing you use on a desktop. Enterprise device management stops working.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Svc,
                ServiceName = "dmwappushservice",
                ServiceStart = "Disabled"
            });

            l.Add(new Tweak
            {
                Id = "feedback-notifications",
                Group = G.Privacy,
                Title = "Stop Windows asking for feedback",
                What = "The setting behind 'Give feedback' prompts.",
                Effect = "Windows stops asking you to rate things. Nothing else changes.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Reg,
                Values = { RegVal.Dword(RegistryHive.LocalMachine, DC, "DoNotShowFeedbackNotifications", 1) }
            });

            l.Add(new Tweak
            {
                Id = "tasks-telemetry",
                Group = G.Privacy,
                Title = "Scheduled tasks that scan and report",
                What = "Compatibility scanning, the Customer Experience Improvement Program, disk diagnostics and feedback upload tasks.",
                Effect = "They stop running in the background. Mostly they run at idle, so the gain is small but it is real disk time on a hard disk.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Task,
                Tasks =
                {
                    @"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser",
                    @"\Microsoft\Windows\Application Experience\ProgramDataUpdater",
                    @"\Microsoft\Windows\Application Experience\StartupAppTask",
                    @"\Microsoft\Windows\Application Experience\PcaPatchDbTask",
                    @"\Microsoft\Windows\Application Experience\MareBackup",
                    @"\Microsoft\Windows\Autochk\Proxy",
                    @"\Microsoft\Windows\Customer Experience Improvement Program\Consolidator",
                    @"\Microsoft\Windows\Customer Experience Improvement Program\UsbCeip",
                    @"\Microsoft\Windows\Customer Experience Improvement Program\KernelCeipTask",
                    @"\Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector",
                    @"\Microsoft\Windows\Feedback\Siuf\DmClient",
                    @"\Microsoft\Windows\Feedback\Siuf\DmClientOnScenarioDownload",
                    @"\Microsoft\Windows\CloudExperienceHost\CreateObjectTask",
                    @"\Microsoft\Windows\Device Information\Device"
                }
            });

            l.Add(new Tweak
            {
                Id = "activity-history",
                Group = G.Privacy,
                Title = "Activity history and Timeline",
                What = "The record of which apps and documents you open, and the upload of it to your Microsoft account.",
                Effect = "Timeline stays empty and nothing is uploaded. Windows still remembers recent files where apps ask for them.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Reg,
                Values =
                {
                    RegVal.Dword(RegistryHive.LocalMachine, SYSPOL, "EnableActivityFeed", 0),
                    RegVal.Dword(RegistryHive.LocalMachine, SYSPOL, "PublishUserActivities", 0),
                    RegVal.Dword(RegistryHive.LocalMachine, SYSPOL, "UploadUserActivities", 0)
                }
            });

            l.Add(new Tweak
            {
                Id = "advertising-id",
                Group = G.Privacy,
                Title = "Advertising ID",
                What = "The per-user ID apps use to profile you for ads.",
                Effect = "Apps get a zeroed ID instead of yours.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Reg,
                Values = { RegVal.Dword(RegistryHive.CurrentUser, ADINFO, "Enabled", 0) }
            });

            l.Add(new Tweak
            {
                Id = "typing-insights",
                Group = G.Privacy,
                Title = "Typing and handwriting personalisation",
                What = "Windows learning your typing and handwriting to improve suggestions.",
                Effect = "It stops collecting. Touch keyboard suggestions get worse.",
                Risk = Risk.Low,
                DefaultOn = false,
                Kind = Kind.Reg,
                Values = { RegVal.Dword(RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Input\TIPC", "Enabled", 0) }
            });

            l.Add(new Tweak
            {
                Id = "wer",
                Group = G.Privacy,
                Title = "Windows Error Reporting",
                What = "The service and task that collect crash reports.",
                Effect = "Apps that crash stop leaving a report. Nothing gets fixed by the report either way on a home PC, but a developer helping you loses the log.",
                Risk = Risk.Medium,
                DefaultOn = false,
                Kind = Kind.Reg,
                Values = { RegVal.Dword(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\Windows Error Reporting", "Disabled", 1) }
            });

            // ------------------------------------------------------------ ads

            l.Add(new Tweak
            {
                Id = "consumer-features",
                Group = G.Ads,
                Title = "Stop Windows installing promoted apps",
                What = "The consumer-experience policy: suggested apps installed on its own, and the 'let's finish setting up' screens.",
                Effect = "No auto-installed apps and no setup nags. Windows keeps working the same way.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Reg,
                Values =
                {
                    RegVal.Dword(RegistryHive.LocalMachine, CC, "DisableWindowsConsumerFeatures", 1),
                    RegVal.Dword(RegistryHive.LocalMachine, CC, "DisableSoftLanding", 1),
                    RegVal.Dword(RegistryHive.LocalMachine, CC, "DisableConsumerAccountStateContent", 1),
                    RegVal.Dword(RegistryHive.LocalMachine, CC, "DisableCloudOptimizedContent", 1)
                }
            });

            l.Add(new Tweak
            {
                Id = "start-suggestions",
                Group = G.Ads,
                Title = "Suggested apps, tips and promoted tiles",
                What = "The content-delivery switches behind suggested apps in Start, tips, and promoted text on the lock screen.",
                Effect = "Start stops offering apps you did not install. The lock screen keeps its picture but loses the ads.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Reg,
                Values =
                {
                    RegVal.Dword(RegistryHive.CurrentUser, CDM, "SilentInstalledAppsEnabled", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, CDM, "SystemPaneSuggestionsEnabled", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, CDM, "SoftLandingEnabled", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, CDM, "PreInstalledAppsEnabled", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, CDM, "OemPreInstalledAppsEnabled", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, CDM, "RotatingLockScreenOverlayEnabled", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, CDM, "SubscribedContent-310093Enabled", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, CDM, "SubscribedContent-338387Enabled", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, CDM, "SubscribedContent-338388Enabled", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, CDM, "SubscribedContent-338389Enabled", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, CDM, "SubscribedContent-338393Enabled", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, CDM, "SubscribedContent-353694Enabled", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, CDM, "SubscribedContent-353696Enabled", 0)
                }
            });

            l.Add(new Tweak
            {
                Id = "explorer-ads",
                Group = G.Ads,
                Title = "Ads inside File Explorer",
                What = "The OneDrive and Office promotions File Explorer shows above your files.",
                Effect = "They disappear. Nothing else in File Explorer changes.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Reg,
                Values = { RegVal.Dword(RegistryHive.CurrentUser, ADV, "ShowSyncProviderNotifications", 0) }
            });

            l.Add(new Tweak
            {
                Id = "store-auto-update",
                Group = G.Ads,
                Title = "Stop Store apps updating by themselves",
                What = "Automatic updates for apps from the Microsoft Store.",
                Effect = "Store apps stop updating in the background. You update them yourself in Store > Library > Get updates. Their security fixes then wait for you.",
                Risk = Risk.Medium,
                DefaultOn = false,
                Kind = Kind.Reg,
                Values = { RegVal.Dword(RegistryHive.CurrentUser, STOREUPD, "AutoDownload", 2) }
            });

            // ------------------------------------------------------------ search / start

            l.Add(new Tweak
            {
                Id = "web-search",
                Group = G.Search,
                Title = "No web results in Start menu search",
                What = "Bing results and Cortana inside the Start menu search box.",
                Effect = "Search only looks at this PC. Results come back faster, which you notice on a slow disk.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Reg,
                Values =
                {
                    RegVal.Dword(RegistryHive.CurrentUser, SEARCHU, "BingSearchEnabled", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, SEARCHU, "CortanaConsent", 0),
                    RegVal.Dword(RegistryHive.LocalMachine, WSPOL, "AllowCortana", 0),
                    RegVal.Dword(RegistryHive.LocalMachine, WSPOL, "DisableWebSearch", 1),
                    RegVal.Dword(RegistryHive.LocalMachine, WSPOL, "ConnectedSearchUseWeb", 0),
                    RegVal.Dword(RegistryHive.LocalMachine, WSPOL, "AllowSearchToUseLocation", 0)
                }
            });

            l.Add(new Tweak
            {
                Id = "news-interests",
                Group = G.Search,
                Title = "Weather and news button on the taskbar",
                What = "The news-and-interests feed that sits on the taskbar and downloads stories all day.",
                Effect = "The button goes away and the downloads stop. The Weather app, if you keep it, still works.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Reg,
                AvailableIf = delegate { return SysInfo.Build >= 19041; },
                Values = { RegVal.Dword(RegistryHive.LocalMachine, FEEDS, "EnableFeeds", 0) }
            });

            l.Add(new Tweak
            {
                Id = "search-suggestions",
                Group = G.Search,
                Title = "No search suggestions in the taskbar box",
                What = "The suggestion list that appears as you type in the taskbar search box.",
                Effect = "It stops contacting Microsoft as you type. You still get your own results.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Reg,
                Values = { RegVal.Dword(RegistryHive.LocalMachine, EXPLPOL, "DisableSearchBoxSuggestions", 1) }
            });

            l.Add(new Tweak
            {
                Id = "background-apps",
                Group = G.Search,
                Title = "Store apps cannot run in the background",
                What = "The global switch for background activity of Store apps.",
                Effect = "They stop waking up when closed. Some, like Mail, stop notifying until you open them.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Reg,
                Values = { RegVal.Dword(RegistryHive.CurrentUser, BGAPPS, "GlobalUserDisabled", 1) }
            });

            // ------------------------------------------------------------ services

            AddService(l, "svc-wmpnet", "Windows Media Player network sharing", "WMPNetworkSvc",
                "Shares your media library over the network.", "Media sharing stops. Playing local files is unaffected.", true);
            AddService(l, "svc-remote-registry", "Remote Registry", "RemoteRegistry",
                "Lets other machines read and change this PC's registry.", "Remote registry access stops. Nothing local uses it.", true);
            AddService(l, "svc-fax", "Fax", "Fax",
                "Sending and receiving faxes.", "Fax stops working. Almost nobody uses it.", true);
            AddService(l, "svc-retaildemo", "Retail demo mode", "RetailDemo",
                "The shop-demo mode for display PCs.", "Nothing. It only matters on a store display unit.", true);
            AddService(l, "svc-maps", "Offline maps downloader", "MapsBroker",
                "Downloads map data in the background for the Maps app.", "Offline maps stop updating. The Maps app is in the removal list anyway.", true);
            AddService(l, "svc-phone", "Phone service", "PhoneSvc",
                "Telephony support for the Your Phone app.", "Your Phone stops connecting. Nothing else uses it.", true);

            l.Add(new Tweak
            {
                Id = "svc-geolocation",
                Group = G.Svc,
                Title = "Location service (Geolocation)",
                What = "The service that gives apps your physical location.",
                Effect = "Apps cannot get your location. Weather and Maps fall back to a city you type.",
                Risk = Risk.Medium,
                DefaultOn = false,
                Kind = Kind.Svc,
                ServiceName = "lfsvc",
                ServiceStart = "Manual"
            });

            l.Add(new Tweak
            {
                Id = "svc-wsearch",
                Group = G.Svc,
                Title = "Windows Search indexer (WSearch)",
                What = "The indexer that reads your files so search can find words inside them.",
                Effect = "Searching for a file by name still works; searching inside documents stops. Big disk saving on a hard disk, and this is the one most worth trying if the PC is always busy.",
                Risk = Risk.Medium,
                DefaultOn = false,
                Kind = Kind.Svc,
                ServiceName = "WSearch",
                ServiceStart = "Disabled",
                UndoNote = "Undo turns the service back on; the index rebuilds itself over the next hours."
            });

            // ------------------------------------------------------------ apps

            AddApp(l, "app-weather", "Weather", "Microsoft.BingWeather", "The MSN weather app.", true);
            AddApp(l, "app-news", "News", "Microsoft.BingNews", "The MSN news app.", true);
            AddApp(l, "app-gethelp", "Get Help", "Microsoft.GetHelp", "A support app that opens a web page.", true);
            AddApp(l, "app-tips", "Tips", "Microsoft.Getstarted", "Windows tips and how-to videos.", true);
            AddApp(l, "app-officehub", "Office hub", "Microsoft.MicrosoftOfficeHub", "An ad for Office, not Office itself.", true);
            AddApp(l, "app-solitaire", "Solitaire Collection", "Microsoft.MicrosoftSolitaireCollection", "A card game with ads.", true);
            AddApp(l, "app-3dviewer", "3D Viewer", "Microsoft.Microsoft3DViewer", "Opens 3D model files. Windows' own app, hardly used.", true);
            AddApp(l, "app-paint3d", "Paint 3D", "Microsoft.MSPaint", "The 3D Paint app, separate from classic Paint.", true);
            AddApp(l, "app-mixedreality", "Mixed Reality Portal", "Microsoft.MixedReality.Portal", "For VR headsets.", true);
            AddApp(l, "app-oneconnect", "Paid Wi-Fi and mobile plans", "Microsoft.OneConnect", "Buys mobile data plans from the PC.", true);
            AddApp(l, "app-wallet", "Wallet", "Microsoft.Wallet", "Stores payment info. Windows 10's version is retired.", true);
            AddApp(l, "app-print3d", "Print 3D", "Microsoft.Print3D", "Sends models to a 3D printer.", true);
            AddApp(l, "app-yourphone", "Your Phone", "Microsoft.YourPhone", "Mirrors your phone on the PC.", true);
            AddApp(l, "app-people", "People", "Microsoft.People", "A contact list. Mail and Calendar no longer need it.", true);
            AddApp(l, "app-todos", "To Do", "Microsoft.Todos", "The Microsoft To Do app. Your lists stay in your account.", true);
            AddApp(l, "app-feedback", "Feedback Hub", "Microsoft.WindowsFeedbackHub", "Sends feedback to Microsoft.", true);
            AddApp(l, "app-maps", "Maps", "Microsoft.WindowsMaps", "The offline maps app.", true);
            AddApp(l, "app-skype", "Skype (the Windows app)", "Microsoft.SkypeApp", "The Store version of Skype. Skype from the website is separate.", true);
            AddApp(l, "app-teams", "Teams (personal)", "MicrosoftTeams", "The personal Teams app Windows 10 installs for you.", true);
            AddApp(l, "app-teams2", "Teams (personal, other name)", "Microsoft.Teams", "Same app under its newer package name.", true);
            AddApp(l, "app-cortana", "Cortana", "Microsoft.549981C3F5F10", "The Cortana app. Microsoft retired it.", true);

            AddApp(l, "app-movies", "Movies & TV", "Microsoft.ZuneVideo", "Plays films you bought from Microsoft.", false);
            AddApp(l, "app-groove", "Media Player (Groove)", "Microsoft.ZuneMusic", "Plays music you bought from Microsoft.", false);
            AddApp(l, "app-mail", "Mail and Calendar", "microsoft.windowscommunicationsapps", "The built-in mail app.", false);
            AddApp(l, "app-onenote", "OneNote (Store version)", "Microsoft.Office.OneNote", "OneNote from the Store. Office's own OneNote is separate.", false);
            AddApp(l, "app-recorder", "Voice Recorder", "Microsoft.WindowsSoundRecorder", "Records sound from the microphone.", false);
            AddApp(l, "app-alarms", "Alarms & Clock", "Microsoft.WindowsAlarms", "Timers, alarms and the world clock.", false);
            AddApp(l, "app-camera", "Camera", "Microsoft.WindowsCamera", "The camera app, for a webcam.", false);
            AddApp(l, "app-sticky", "Sticky Notes", "Microsoft.MicrosoftStickyNotes", "Notes stuck on the desktop.", false);
            AddApp(l, "app-clipchamp", "Clipchamp", "Clipchamp.Clipchamp", "Video editor, on builds that ship it.", false);

            // ------------------------------------------------------------ performance

            l.Add(new Tweak
            {
                Id = "visual-effects",
                Group = G.Perf,
                Title = "Fewer animations, same sharp text",
                What = "Window and menu animations, taskbar animation and the fade on lists.",
                Effect = "Menus and windows appear at once instead of sliding. Text stays smooth and thumbnails stay, which is what the default 'best performance' setting throws away.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Reg,
                Note = "Sign out and back in to see it everywhere.",
                Values =
                {
                    RegVal.Dword(RegistryHive.CurrentUser, VFX, "VisualFXSetting", 3),
                    RegVal.HKCU(@"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0", RegistryValueKind.String),
                    RegVal.Dword(RegistryHive.CurrentUser, ADV, "TaskbarAnimations", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, ADV, "ListviewAlphaSelect", 0),
                    RegVal.Dword(RegistryHive.CurrentUser, ADV, "ListviewShadow", 0)
                }
            });

            l.Add(new Tweak
            {
                Id = "transparency",
                Group = G.Perf,
                Title = "No window transparency",
                What = "The see-through effect on the Start menu and taskbar.",
                Effect = "Slightly less work for the graphics chip. It looks flatter.",
                Risk = Risk.Low,
                DefaultOn = true,
                Kind = Kind.Reg,
                Values = { RegVal.Dword(RegistryHive.CurrentUser, THEMES, "EnableTransparency", 0) }
            });

            l.Add(new Tweak
            {
                Id = "power-plan",
                Group = G.Perf,
                Title = "High performance power plan",
                What = "Keeps the processor at full speed instead of letting it slow down when idle.",
                Effect = "On a desktop it mostly adds heat and power draw. It does not make a slow disk or 4 GB of RAM faster, so it is off by default.",
                Risk = Risk.Low,
                DefaultOn = false,
                Kind = Kind.Cmd,
                Exe = "powercfg.exe",
                Args = "/setactive SCHEME_MIN",
                Undoable = false,
                UndoNote = "Not undone automatically: choose Balanced in Control Panel > Power Options."
            });

            l.Add(new Tweak
            {
                Id = "hibernate",
                Group = G.Perf,
                Title = "Turn hibernation off",
                What = "The hibernation file and Fast Startup.",
                Effect = "Frees about 1.5 GB of disk (40% of your RAM). It also turns Fast Startup off, which makes booting from a hard disk slower. Off by default for that reason.",
                Risk = Risk.Medium,
                DefaultOn = false,
                Kind = Kind.Cmd,
                Exe = "powercfg.exe",
                Args = "/hibernate off",
                Undoable = false,
                UndoNote = "Not undone automatically: run 'powercfg /hibernate on' in an admin Command Prompt."
            });

            // ------------------------------------------------------------ cleanup

            l.Add(new Tweak
            {
                Id = "cleanup-temp",
                Group = G.Clean,
                Title = "Delete temporary files older than 7 days",
                What = "Leftover files in your temp folder and in Windows\\Temp.",
                Effect = "Frees disk space. Files younger than a week are left alone, and files in use are skipped.",
                Risk = Risk.Low,
                DefaultOn = false,
                Kind = Kind.Internal,
                Undoable = false,
                UndoNote = "Deleted files are gone. This is why the 7-day age limit is there."
            });

            l.Add(new Tweak
            {
                Id = "cleanup-do",
                Group = G.Clean,
                Title = "Empty the update download cache",
                What = "The Delivery Optimization cache: update pieces Windows keeps to share with other PCs.",
                Effect = "Frees disk space. Future updates download again from Microsoft.",
                Risk = Risk.Low,
                DefaultOn = false,
                Kind = Kind.Internal,
                Undoable = false,
                UndoNote = "Nothing to undo: the cache refills itself."
            });

            l.Add(new Tweak
            {
                Id = "cleanup-componentstore",
                Group = G.Clean,
                Title = "Clean up old update files (DISM)",
                What = "Removes superseded copies of Windows components from WinSxS.",
                Effect = "Can free 1-3 GB. Takes 15-40 minutes on a hard disk, and afterwards the older updates it removed can no longer be uninstalled. Windows stays updatable.",
                Risk = Risk.Medium,
                DefaultOn = false,
                Kind = Kind.Internal,
                Undoable = false,
                UndoNote = "Not reversible. Windows keeps working and updating."
            });

            // ------------------------------------------------------------ kept

            AddKept(l, "Windows Update",
                "Stays on, untouched. Turning it off stops security fixes and breaks the servicing stack that lets Windows repair itself.");
            AddKept(l, "Microsoft Defender",
                "Stays on. It is the only antivirus here, and removing it saves very little RAM compared with what you lose.");
            AddKept(l, "Edge and WebView2",
                "Stay. WebView2 is the engine Madify and other apps draw their window with; removing it breaks them.");
            AddKept(l, "WinSxS component store",
                "Stays. Windows repairs and updates itself from it. Removing it makes the PC unrepairable.");
            AddKept(l, "Drivers and device power settings",
                "Untouched. The 'turn this device off to save power' switches cause more trouble than they save on this hardware.");
            AddKept(l, "Xbox services and Game Bar",
                "Untouched, because you play games on this PC. Disabling them is an Atlas tweak that costs you game features.");
            AddKept(l, "Page file",
                "Untouched. On 4 GB of RAM it is what keeps programs from being closed when memory runs out.");
            AddKept(l, "System Restore",
                "Untouched. This tool creates a restore point with it before changing anything.");
            AddKept(l, "SysMain (Superfetch)",
                "Left on. On a hard disk it is what makes programs open faster. On an SSD it would be worth turning off.");
            AddKept(l, "Microsoft Store and winget",
                "Kept. They are how removed apps come back and how you install new ones.");
            AddKept(l, "Windows activation and licences",
                "Untouched. This tool changes no licensing, no product key and no edition.");

            return l;
        }

        static void AddService(List<Tweak> l, string id, string title, string service, string what, string effect, bool defaultOn)
        {
            l.Add(new Tweak
            {
                Id = id,
                Group = G.Svc,
                Title = title,
                What = what,
                Effect = effect,
                Risk = Risk.Low,
                DefaultOn = defaultOn,
                Kind = Kind.Svc,
                ServiceName = service,
                ServiceStart = "Disabled"
            });
        }

        static void AddApp(List<Tweak> l, string id, string title, string pattern, string what, bool defaultOn)
        {
            l.Add(new Tweak
            {
                Id = id,
                Group = G.Apps,
                Title = title,
                What = what,
                Effect = defaultOn
                    ? "The app is uninstalled for every account. Files it made stay. Reinstalling means the Microsoft Store."
                    : "The app is uninstalled for every account. If you use it, leave it ticked off. Reinstalling means the Microsoft Store.",
                Risk = Risk.Low,
                DefaultOn = defaultOn,
                Kind = Kind.Appx,
                AppxPattern = pattern,
                Undoable = false,
                UndoNote = "Not undone automatically. The app comes back from the Microsoft Store, or by resetting Windows apps."
            });
        }

        static void AddKept(List<Tweak> l, string title, string why)
        {
            l.Add(new Tweak
            {
                Id = "kept-" + title.ToLowerInvariant().Replace(' ', '-'),
                Group = G.Kept,
                Title = title,
                What = why,
                Effect = "",
                Risk = Risk.Low,
                Kind = Kind.Info
            });
        }
    }
}
