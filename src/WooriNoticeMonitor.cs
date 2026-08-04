using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WooriNoticeMonitor
{
    public sealed class ApiResponse
    {
        public bool ok { get; set; }
        public NoticeState state { get; set; }
    }

    public sealed class GitHubRelease
    {
        public string tag_name { get; set; }
        public string name { get; set; }
        public string body { get; set; }
        public bool draft { get; set; }
        public bool prerelease { get; set; }
        public List<GitHubReleaseAsset> assets { get; set; }
    }

    public sealed class GitHubReleaseAsset
    {
        public string name { get; set; }
        public string browser_download_url { get; set; }
    }

    internal sealed class PendingUpdate
    {
        public Version Version;
        public string DisplayVersion;
        public string DownloadPath;
        public string Notes;
    }

    public sealed class NoticeState
    {
        public Dictionary<string, CarrierData> carriers { get; set; }
        public List<string> carrierOrder { get; set; }
        public string updatedAt { get; set; }
    }

    public sealed class CarrierData
    {
        public string name { get; set; }
        public List<string> columns { get; set; }
        public List<RowData> rows { get; set; }
        public NoteData note { get; set; }
        public string updatedAt { get; set; }
    }

    public sealed class RowData
    {
        public List<string> cells { get; set; }
        public string hl { get; set; }
    }

    public sealed class NoteData
    {
        public string type { get; set; }
        public string title { get; set; }
        public string body { get; set; }
    }

    public sealed class UserSettings
    {
        public bool Collapsed { get; set; }
        public string CurrentCarrier { get; set; }
        public string PositionMode { get; set; }
        public string Theme { get; set; }
        public int LastQuoteIndex { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public Dictionary<string, CarrierData> Baselines { get; set; }
        public Dictionary<string, string> NotifiedHashes { get; set; }

        public UserSettings()
        {
            Collapsed = true;
            CurrentCarrier = "";
            PositionMode = "bottom-right";
            Theme = "rose";
            LastQuoteIndex = -1;
            Baselines = new Dictionary<string, CarrierData>();
            NotifiedHashes = new Dictionary<string, string>();
        }
    }

    public sealed class DiffInfo
    {
        public HashSet<string> ChangedKeys = new HashSet<string>();
        public Dictionary<string, string> PreviousValues = new Dictionary<string, string>();
        public List<string> DetailLines = new List<string>();
        public int Added;
        public int Modified;
        public int Removed;
        public int StyleChanged;
        public bool NoteChanged;
        public bool StructureChanged;

        public bool HasChanges
        {
            get { return Added + Modified + Removed + StyleChanged > 0 || NoteChanged || StructureChanged; }
        }

        public string Summary
        {
            get
            {
                var parts = new List<string>();
                if (Modified > 0) parts.Add("상부점 변경 " + Modified + "건");
                if (Added > 0) parts.Add("추가 " + Added + "건");
                if (Removed > 0) parts.Add("삭제 " + Removed + "건");
                if (StyleChanged > 0) parts.Add("강조 표시 변경 " + StyleChanged + "건");
                if (NoteChanged) parts.Add("주의사항 변경");
                if (StructureChanged) parts.Add("표 구성 변경");
                return parts.Count == 0 ? "새 변경 없음" : string.Join(" · ", parts.ToArray());
            }
        }
    }

    internal sealed class ThemePalette
    {
        public string Id;
        public string DisplayName;
        public Color HeaderStart;
        public Color HeaderEnd;
        public Color HeaderMuted;
        public Color Primary;
        public Color WarmBackground;
        public Color Surface;
        public Color SoftPrimary;
        public Color SoftSecondary;
        public Color Changed;
        public Color PaleChanged;
        public Color PaleYellow;
        public Color PaleRed;
        public Color Border;
        public Color TextDark;
        public Color TextMuted;
        public Color Success;
    }

    internal static class Skin
    {
        public static readonly ThemePalette Rose = new ThemePalette
        {
            Id = "rose", DisplayName = "로즈 라벤더",
            HeaderStart = Color.FromArgb(105, 58, 82), HeaderEnd = Color.FromArgb(166, 76, 115),
            HeaderMuted = Color.FromArgb(255, 234, 244),
            Primary = Color.FromArgb(166, 63, 105), WarmBackground = Color.FromArgb(255, 249, 252),
            Surface = Color.FromArgb(255, 253, 254), SoftPrimary = Color.FromArgb(250, 237, 243),
            SoftSecondary = Color.FromArgb(244, 239, 249), Changed = Color.FromArgb(185, 76, 63),
            PaleChanged = Color.FromArgb(255, 244, 232), PaleYellow = Color.FromArgb(255, 248, 220),
            PaleRed = Color.FromArgb(253, 236, 239), Border = Color.FromArgb(232, 215, 223),
            TextDark = Color.FromArgb(60, 42, 52), TextMuted = Color.FromArgb(119, 99, 110),
            Success = Color.FromArgb(48, 125, 93)
        };

        public static readonly ThemePalette Classic = new ThemePalette
        {
            Id = "classic", DisplayName = "클래식 네이비",
            HeaderStart = Color.FromArgb(24, 45, 77), HeaderEnd = Color.FromArgb(42, 65, 98),
            HeaderMuted = Color.FromArgb(219, 234, 254),
            Primary = Color.FromArgb(37, 99, 235), WarmBackground = Color.FromArgb(248, 250, 252),
            Surface = Color.White, SoftPrimary = Color.FromArgb(238, 244, 255),
            SoftSecondary = Color.FromArgb(241, 245, 249), Changed = Color.FromArgb(190, 74, 32),
            PaleChanged = Color.FromArgb(255, 247, 237), PaleYellow = Color.FromArgb(255, 251, 220),
            PaleRed = Color.FromArgb(254, 242, 242), Border = Color.FromArgb(213, 220, 230),
            TextDark = Color.FromArgb(30, 41, 59), TextMuted = Color.FromArgb(100, 116, 139),
            Success = Color.FromArgb(22, 135, 72)
        };

        public static readonly ThemePalette Mint = new ThemePalette
        {
            Id = "mint", DisplayName = "민트 크림",
            HeaderStart = Color.FromArgb(47, 91, 84), HeaderEnd = Color.FromArgb(73, 126, 116),
            HeaderMuted = Color.FromArgb(221, 244, 235),
            Primary = Color.FromArgb(55, 121, 103), WarmBackground = Color.FromArgb(246, 251, 248),
            Surface = Color.FromArgb(253, 255, 254), SoftPrimary = Color.FromArgb(231, 245, 239),
            SoftSecondary = Color.FromArgb(241, 238, 247), Changed = Color.FromArgb(176, 78, 63),
            PaleChanged = Color.FromArgb(255, 242, 235), PaleYellow = Color.FromArgb(255, 249, 220),
            PaleRed = Color.FromArgb(253, 237, 239), Border = Color.FromArgb(205, 225, 216),
            TextDark = Color.FromArgb(38, 61, 55), TextMuted = Color.FromArgb(92, 116, 107),
            Success = Color.FromArgb(43, 122, 91)
        };

        private static ThemePalette current = Rose;

        public static IEnumerable<ThemePalette> All
        {
            get { return new[] { Rose, Classic, Mint }; }
        }

        public static ThemePalette Current { get { return current; } }
        public static void Select(string id)
        {
            current = All.FirstOrDefault(x => x.Id == id) ?? Rose;
        }

        public static Color HeaderStart { get { return current.HeaderStart; } }
        public static Color HeaderEnd { get { return current.HeaderEnd; } }
        public static Color HeaderMuted { get { return current.HeaderMuted; } }
        public static Color Primary { get { return current.Primary; } }
        public static Color WarmBackground { get { return current.WarmBackground; } }
        public static Color Surface { get { return current.Surface; } }
        public static Color SoftRose { get { return current.SoftPrimary; } }
        public static Color SoftLavender { get { return current.SoftSecondary; } }
        public static Color Changed { get { return current.Changed; } }
        public static Color PaleChanged { get { return current.PaleChanged; } }
        public static Color PaleYellow { get { return current.PaleYellow; } }
        public static Color PaleRed { get { return current.PaleRed; } }
        public static Color Border { get { return current.Border; } }
        public static Color TextDark { get { return current.TextDark; } }
        public static Color TextMuted { get { return current.TextMuted; } }
        public static Color Success { get { return current.Success; } }
    }

    internal static class WindowChrome
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        public static void ApplyRoundedCorners(Form form)
        {
            try
            {
                int preference = 2;
                DwmSetWindowAttribute(form.Handle, 33, ref preference, sizeof(int));
            }
            catch { }
        }
    }

    public sealed class ChangeAlertForm : Form
    {
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private readonly Label countdownLabel;
        private int secondsLeft = 10;

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        public ChangeAlertForm(string details)
        {
            Text = "공지 변경 알림";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(650, 320);
            BackColor = Skin.Primary;
            Padding = new Padding(4);
            TopMost = true;
            ShowInTaskbar = false;
            Font = new Font("맑은 고딕", 10F);

            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Skin.WarmBackground };
            Controls.Add(panel);

            var badge = new Label
            {
                Text = "NEW  공지 변경",
                ForeColor = Skin.Primary,
                Font = new Font("맑은 고딕", 11F, FontStyle.Bold),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Skin.SoftRose,
                Location = new Point(24, 20),
                Size = new Size(146, 34)
            };
            var title = new Label
            {
                Text = "회사 공지가 변경되었습니다",
                ForeColor = Skin.HeaderStart,
                Font = new Font("맑은 고딕", 20F, FontStyle.Bold),
                AutoSize = false,
                Location = new Point(24, 62),
                Size = new Size(595, 45),
                TextAlign = ContentAlignment.MiddleLeft
            };
            var detailLabel = new Label
            {
                Text = details,
                ForeColor = Skin.TextDark,
                Font = new Font("맑은 고딕", 12F, FontStyle.Bold),
                AutoSize = false,
                Location = new Point(27, 113),
                Size = new Size(595, 126),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };
            var help = new Label
            {
                Text = "자세한 내용은 미니 공지판의 주황색 표시에서 확인할 수 있습니다.",
                ForeColor = Skin.TextMuted,
                AutoSize = false,
                Location = new Point(27, 252),
                Size = new Size(480, 30),
                TextAlign = ContentAlignment.MiddleLeft
            };
            countdownLabel = new Label
            {
                Text = "10초 후 닫힘",
                ForeColor = Skin.TextMuted,
                AutoSize = false,
                Location = new Point(512, 252),
                Size = new Size(110, 30),
                TextAlign = ContentAlignment.MiddleRight
            };
            var close = new Button
            {
                Text = "×",
                FlatStyle = FlatStyle.Flat,
                BackColor = Skin.WarmBackground,
                ForeColor = Skin.TextMuted,
                Font = new Font("맑은 고딕", 12F, FontStyle.Bold),
                Location = new Point(602, 8),
                Size = new Size(34, 34),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            close.FlatAppearance.BorderSize = 0;
            close.FlatAppearance.MouseOverBackColor = Skin.SoftRose;
            close.Click += delegate { Close(); };

            panel.Controls.Add(badge);
            panel.Controls.Add(title);
            panel.Controls.Add(detailLabel);
            panel.Controls.Add(help);
            panel.Controls.Add(countdownLabel);
            panel.Controls.Add(close);

            timer.Interval = 1000;
            timer.Tick += delegate
            {
                secondsLeft--;
                if (secondsLeft <= 0)
                {
                    timer.Stop();
                    Close();
                    return;
                }
                countdownLabel.Text = secondsLeft + "초 후 닫힘";
                if (secondsLeft <= 2) Opacity = Math.Max(0.35, secondsLeft / 2.0);
            };
            Shown += delegate { timer.Start(); };
            FormClosed += delegate { timer.Dispose(); };
            HandleCreated += delegate { WindowChrome.ApplyRoundedCorners(this); };
        }
    }

    public sealed class NoticeForm : Form
    {
        private const string PageUrl = "https://woori-001.github.io/Announcement/";
        private const string DataUrl = "https://script.google.com/macros/s/AKfycbzLXi8cm3KmvC8nye2ok4rjTCdG0lefLFRI3cj9ZkKUZ2vuSo2MIKJ17hTjpNeNFFgR/exec";
        private const string UpdateApiUrl = "https://api.github.com/repos/Raro7777/WooriNoticeMonitor/releases/latest";
        private const string UpdateExeAssetName = "WooriNoticeMonitor.exe";
        private const string UpdateHashAssetName = "WooriNoticeMonitor.sha256";
        private const int UpdateCheckHours = 6;
        private const int PollMinSeconds = 25;
        private const int PollMaxSeconds = 35;
        private const int ExpandedWidth = 390;
        private const int ExpandedHeight = 390;
        private const int CollapsedWidth = 350;
        private const int HeaderHeight = 38;
        private const int QuoteHeight = 24;
        private const int CollapsedHeight = 64;
        private const int QuoteChangeMinutes = 30;

        private static readonly string[] Quotes = new[]
        {
            "오늘의 한 걸음이 내일의 격차를 만든다.",
            "지금의 실행이 최고의 준비다.",
            "작은 집중이 큰 결과를 만든다.",
            "완벽한 때보다 시작하는 지금이 빠르다.",
            "한 번 더 해보는 사람이 결국 앞선다.",
            "오늘의 수고는 반드시 내 편이 된다.",
            "속도보다 방향, 방향보다 꾸준함이다.",
            "움직이면 방법이 보이고 걱정은 작아진다.",
            "할 수 있다는 마음이 첫 번째 실력이다.",
            "어려운 일은 성장 중이라는 신호다.",
            "오늘도 충분히 멋지게 해낼 수 있다.",
            "기회는 실행하는 사람을 먼저 알아본다.",
            "작은 성공을 쌓으면 자신감은 따라온다.",
            "집중한 10분이 망설인 한 시간을 이긴다.",
            "내 가능성은 오늘의 행동만큼 커진다.",
            "힘든 순간에도 나는 앞으로 가고 있다.",
            "포기하지 않은 하루는 실패한 하루가 아니다.",
            "어제보다 나아진 하나면 오늘은 성공이다.",
            "시작한 사람에게만 다음 길이 열린다.",
            "꾸준함은 재능을 매일 새롭게 만든다.",
            "오늘의 선택이 내일의 기준이 된다.",
            "목표는 멀어도 다음 행동은 늘 가깝다.",
            "잘하려는 마음보다 해내는 행동이 강하다.",
            "실수는 멈춤이 아니라 방향 안내다.",
            "한계라고 느낀 곳이 성장의 입구다.",
            "마음을 세우면 하루의 흐름이 달라진다.",
            "지금 버티는 힘이 내일의 여유가 된다.",
            "좋은 결과는 좋은 반복에서 태어난다.",
            "오늘 할 수 있는 최선을 가볍게 시작하자.",
            "나는 생각보다 훨씬 강하고 유연하다.",
            "바쁜 하루에도 내 속도는 내가 정한다.",
            "한 가지를 끝내면 다음 에너지가 생긴다.",
            "자신감은 기다리는 감정이 아니라 쌓는 기록이다.",
            "행동은 불안을 줄이고 가능성을 키운다.",
            "매일의 성실함은 결국 눈에 보이는 힘이 된다.",
            "조금 늦어도 내 길을 가면 된다.",
            "오늘의 나는 어제보다 경험이 많다.",
            "답이 없을 때는 작은 시도부터 만들자.",
            "끝까지 가는 힘은 다시 시작하는 힘이다.",
            "내 노력은 보이지 않는 곳에서도 자라고 있다.",
            "해야 할 일보다 해낼 나를 먼저 믿자.",
            "좋은 하루는 좋은 마음가짐에서 출발한다.",
            "한 번의 용기가 수많은 고민을 끝낸다.",
            "지금의 집중이 미래의 시간을 아껴준다.",
            "성장은 편안함 밖에서 조용히 시작된다.",
            "오늘도 내 가능성에 한 표를 던지자.",
            "큰 변화는 작은 결심을 반복할 때 온다.",
            "잘하고 있고, 더 좋아질 준비도 되어 있다.",
            "나를 믿는 순간 선택은 더 선명해진다.",
            "힘들수록 기본에 충실하면 길이 열린다.",
            "오늘의 땀은 내일의 자신감으로 돌아온다.",
            "꾸준한 사람에게 우연은 기회가 된다.",
            "멈추고 싶을 때 한 걸음만 더 가보자.",
            "내 안의 에너지는 행동할 때 깨어난다.",
            "해야 할 이유가 있다면 방법은 만들어진다.",
            "밝은 태도는 어려운 일의 크기를 줄인다.",
            "작게 시작해도 끝까지 가면 큰 일이 된다.",
            "모든 성장은 익숙하지 않은 첫날을 가진다.",
            "오늘의 노력은 절대 사라지지 않는다.",
            "바꿀 수 있는 것부터 힘차게 시작하자.",
            "좋은 흐름은 첫 번째 완료에서 시작된다.",
            "한계를 정하지 않으면 가능성은 계속 열린다.",
            "지금 이 순간에도 나는 성장하고 있다.",
            "두려움보다 목표를 한 번 더 바라보자.",
            "해낸 경험 하나가 새로운 용기를 열어준다.",
            "오늘은 나를 증명하기 좋은 날이다.",
            "마음이 흔들려도 행동은 앞으로 갈 수 있다.",
            "작은 개선 하나가 하루 전체를 바꾼다.",
            "나의 경쟁력은 매일 다시 시작하는 힘이다.",
            "힘든 일도 나누어 보면 해낼 일이 된다.",
            "자신을 격려하는 사람이 오래 멀리 간다.",
            "오늘의 집중은 내일의 선택지를 넓힌다.",
            "가능성은 믿음보다 시도에서 먼저 자란다.",
            "꾸준히 쌓은 시간은 결정적인 순간에 빛난다.",
            "나는 문제보다 해결에 더 가까운 사람이다.",
            "지금 필요한 것은 완벽함이 아니라 전진이다.",
            "좋은 결과를 기다리지 말고 만들어가자.",
            "해보지 않은 일에는 아직 실패도 없다.",
            "내일의 내가 고마워할 일을 오늘 하나 하자.",
            "한 번의 완료가 열 번의 걱정보다 강하다.",
            "마음속 불꽃은 작은 실행으로 살아난다.",
            "오늘의 도전은 내일의 익숙함이 된다.",
            "피곤해도 내 가능성까지 지친 것은 아니다.",
            "선명한 목표는 지친 마음에 방향을 준다.",
            "내가 만든 리듬이 결국 성과를 만든다.",
            "한 걸음씩 가면 먼 길도 내 길이 된다.",
            "좋은 생각은 행동을 만날 때 힘이 된다.",
            "다시 일어나는 순간 나는 이미 달라져 있다.",
            "오늘은 새로운 기록을 시작하기 좋은 날이다.",
            "최선을 다한 경험은 언제나 다음 힘이 된다.",
            "내 속도를 믿으면 조급함은 작아진다.",
            "실행하는 나는 망설이는 나보다 강하다.",
            "매일 조금씩 강해지는 것이 진짜 성장이다.",
            "어려움은 내 능력을 꺼내는 질문이다.",
            "원하는 미래에 어울리는 행동을 오늘 선택하자.",
            "지금의 작은 용기가 큰 변화를 부른다.",
            "내가 내 편이면 어떤 하루도 다시 시작할 수 있다.",
            "오늘의 에너지는 내가 선택한 태도에서 나온다.",
            "할 수 있는 일을 시작하면 가능성이 늘어난다.",
            "오늘도 힘차게, 내 방식대로 앞으로 가자."
        };

        private static Color Navy { get { return Skin.HeaderStart; } }
        private static Color Blue { get { return Skin.Primary; } }
        private static Color PaleBlue { get { return Skin.SoftLavender; } }
        private static Color Orange { get { return Skin.Changed; } }
        private static Color PaleOrange { get { return Skin.PaleChanged; } }
        private static Color PaleYellow { get { return Skin.PaleYellow; } }
        private static Color PaleRed { get { return Skin.PaleRed; } }
        private static Color Border { get { return Skin.Border; } }
        private static Color TextDark { get { return Skin.TextDark; } }
        private static Color TextMuted { get { return Skin.TextMuted; } }

        private readonly JavaScriptSerializer json = new JavaScriptSerializer();
        private readonly HttpClient http = new HttpClient();
        private readonly System.Windows.Forms.Timer clock = new System.Windows.Forms.Timer();
        private readonly string settingsDir;
        private readonly string settingsPath;

        private Panel header;
        private Panel headerAccent;
        private Label brandLabel;
        private Label compactStatus;
        private Button refreshButton;
        private Button collapseButton;
        private Button menuButton;
        private Button closeButton;
        private Button quoteButton;
        private Panel body;
        private TableLayoutPanel bodyLayout;
        private FlowLayoutPanel tabs;
        private Panel summaryPanel;
        private Label carrierTitle;
        private Label updateLabel;
        private Label diffLabel;
        private Panel scroll;
        private TableLayoutPanel table;
        private Panel footerPanel;
        private Button acknowledgeButton;
        private Button siteButton;
        private Label footerStatus;
        private NotifyIcon tray;
        private ContextMenuStrip menu;
        private ToolStripMenuItem themeMenu;
        private readonly Dictionary<string, ToolStripMenuItem> themeItems = new Dictionary<string, ToolStripMenuItem>();
        private ToolTip tips;

        private NoticeState currentState;
        private UserSettings settings;
        private string currentCarrierId = "";
        private DateTime nextCheck = DateTime.Now;
        private DateTime nextQuoteChange = DateTime.Now;
        private DateTime nextUpdateCheck = DateTime.MaxValue;
        private bool refreshing;
        private bool checkingForUpdate;
        private bool initialized;
        private ChangeAlertForm activeAlert;
        private PendingUpdate pendingUpdate;
        private Point dragOffset;
        private bool dragging;

        public NoticeForm()
        {
            json.MaxJsonLength = 4 * 1024 * 1024;
            string overrideDir = Environment.GetEnvironmentVariable("WOORI_NOTICE_DATA_DIR");
            settingsDir = string.IsNullOrWhiteSpace(overrideDir)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WooriNoticeMonitor")
                : overrideDir;
            settingsPath = Path.Combine(settingsDir, "settings.json");
            settings = LoadSettings();
            Skin.Select(settings.Theme);

            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            http.Timeout = TimeSpan.FromSeconds(20);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("WooriNoticeMonitor/" + CurrentVersion.ToString(3));

            BuildWindow();
            ShowNextQuote(false);
            BuildMenu();
            BuildTray();
            ApplyCollapsed(settings.Collapsed, false);
            RestorePosition();

            clock.Interval = 1000;
            clock.Tick += delegate { OnClockTick(); };
            clock.Start();

            Shown += async delegate
            {
                initialized = true;
                await RefreshData(false);
                await CheckForUpdatesAsync(false);
            };
            FormClosing += delegate
            {
                if (activeAlert != null && !activeAlert.IsDisposed) activeAlert.Close();
                SaveSettings();
                tray.Visible = false;
                http.Dispose();
            };
            HandleCreated += delegate { WindowChrome.ApplyRoundedCorners(this); };
        }

        private void BuildWindow()
        {
            Text = "우리 공지 모니터";
            Icon = SystemIcons.Information;
            ShowInTaskbar = true;
            TopMost = true;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            BackColor = Border;
            Padding = new Padding(1);
            ClientSize = new Size(ExpandedWidth, ExpandedHeight);
            MinimumSize = new Size(320, CollapsedHeight);
            Font = new Font("맑은 고딕", 9F, FontStyle.Regular, GraphicsUnit.Point);

            header = new Panel { BackColor = Navy, Cursor = Cursors.SizeAll };
            Controls.Add(header);

            brandLabel = new Label
            {
                Text = "공지",
                ForeColor = Color.White,
                Font = new Font("맑은 고딕", 10F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoSize = false
            };
            compactStatus = new Label
            {
                Text = "불러오는 중…",
                ForeColor = Skin.HeaderMuted,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                AutoSize = false
            };
            refreshButton = HeaderButton("↻");
            collapseButton = HeaderButton("－");
            menuButton = HeaderButton("⋮");
            closeButton = HeaderButton("×");
            header.Controls.Add(brandLabel);
            header.Controls.Add(compactStatus);
            header.Controls.Add(refreshButton);
            header.Controls.Add(collapseButton);
            header.Controls.Add(menuButton);
            header.Controls.Add(closeButton);
            headerAccent = new Panel { BackColor = Skin.Primary, Location = new Point(0, 0), Size = new Size(4, HeaderHeight) };
            header.Controls.Add(headerAccent);

            refreshButton.Click += async delegate { await RefreshData(true); };
            collapseButton.Click += delegate { ApplyCollapsed(!settings.Collapsed, true); };
            menuButton.Click += delegate { menu.Show(menuButton, new Point(0, menuButton.Height)); };
            closeButton.Click += delegate { Close(); };

            tips = new ToolTip();
            tips.SetToolTip(refreshButton, "지금 확인");
            tips.SetToolTip(collapseButton, "한 줄로 접기/펼치기");
            tips.SetToolTip(menuButton, "위치 및 설정");
            tips.SetToolTip(closeButton, "종료");

            quoteButton = new Button
            {
                Text = "응원 문구를 준비하고 있습니다…",
                FlatStyle = FlatStyle.Flat,
                BackColor = Skin.SoftRose,
                ForeColor = TextDark,
                Font = new Font("맑은 고딕", 8.5F, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Padding = new Padding(8, 0, 8, 0),
                Cursor = Cursors.Hand,
                TabStop = true,
                UseMnemonic = false
            };
            quoteButton.FlatAppearance.BorderSize = 0;
            quoteButton.FlatAppearance.MouseOverBackColor = Skin.SoftLavender;
            quoteButton.FlatAppearance.MouseDownBackColor = Skin.Border;
            quoteButton.Click += delegate
            {
                if (pendingUpdate != null) BeginApplyUpdate();
                else ShowNextQuote(true);
            };
            Controls.Add(quoteButton);
            tips.SetToolTip(quoteButton, "클릭하면 새로운 응원 문구가 표시됩니다.");

            HookDrag(header);
            HookDrag(brandLabel);
            HookDrag(compactStatus);

            body = new Panel { BackColor = Skin.WarmBackground };
            Controls.Add(body);
            body.BringToFront();
            header.BringToFront();

            bodyLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Margin = new Padding(0),
                Padding = new Padding(0),
                BackColor = Skin.WarmBackground
            };
            bodyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            bodyLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            bodyLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            bodyLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            bodyLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            body.Controls.Add(bodyLayout);

            tabs = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(5, 4, 4, 3),
                WrapContents = false,
                AutoScroll = true,
                BackColor = Skin.SoftRose
            };
            bodyLayout.Controls.Add(tabs, 0, 0);

            summaryPanel = new Panel { Dock = DockStyle.Fill, BackColor = Skin.Surface, Padding = new Padding(10, 4, 10, 3) };
            bodyLayout.Controls.Add(summaryPanel, 0, 1);
            carrierTitle = new Label { Font = new Font("맑은 고딕", 11F, FontStyle.Bold), ForeColor = TextDark, AutoSize = false, Location = new Point(10, 3), Size = new Size(130, 24) };
            updateLabel = new Label { ForeColor = TextMuted, TextAlign = ContentAlignment.MiddleRight, AutoSize = false, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            diffLabel = new Label { ForeColor = Orange, Font = new Font("맑은 고딕", 8.5F, FontStyle.Bold), AutoSize = false, AutoEllipsis = true };
            summaryPanel.Controls.Add(carrierTitle);
            summaryPanel.Controls.Add(updateLabel);
            summaryPanel.Controls.Add(diffLabel);
            summaryPanel.Resize += delegate
            {
                updateLabel.SetBounds(summaryPanel.Width - 200, 5, 188, 20);
                diffLabel.SetBounds(10, 29, summaryPanel.Width - 20, 20);
            };

            footerPanel = new Panel { Dock = DockStyle.Fill, BackColor = Skin.SoftRose, Padding = new Padding(8, 5, 8, 5) };
            bodyLayout.Controls.Add(footerPanel, 0, 3);
            acknowledgeButton = FlatButton("변경 확인", Orange, Color.White);
            acknowledgeButton.Width = 88;
            acknowledgeButton.Dock = DockStyle.Left;
            acknowledgeButton.Click += delegate { AcknowledgeCurrent(); };
            siteButton = FlatButton("전체 페이지", Skin.Surface, TextDark);
            siteButton.FlatAppearance.BorderColor = Border;
            siteButton.FlatAppearance.BorderSize = 1;
            siteButton.Width = 88;
            siteButton.Dock = DockStyle.Right;
            siteButton.Click += delegate { OpenWebsite(); };
            footerStatus = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = TextMuted, AutoEllipsis = true };
            footerPanel.Controls.Add(footerStatus);
            footerPanel.Controls.Add(acknowledgeButton);
            footerPanel.Controls.Add(siteButton);

            scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Skin.WarmBackground, Padding = new Padding(10, 0, 10, 10) };
            bodyLayout.Controls.Add(scroll, 0, 2);
            table = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                BackColor = Border,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            scroll.Controls.Add(table);

            Controls.SetChildIndex(header, 0);
            Controls.SetChildIndex(quoteButton, 1);
            Controls.SetChildIndex(body, 2);

            Resize += delegate { LayoutHeader(); };
            LayoutHeader();
        }

        private Button HeaderButton(string text)
        {
            var b = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                BackColor = Navy,
                ForeColor = Color.White,
                Font = new Font("맑은 고딕", 10F, FontStyle.Bold),
                TabStop = false,
                Cursor = Cursors.Hand,
                Margin = new Padding(0)
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Skin.HeaderEnd;
            b.FlatAppearance.MouseDownBackColor = Skin.HeaderStart;
            return b;
        }

        private Button FlatButton(string text, Color back, Color fore)
        {
            var b = new Button
            {
                Text = text,
                Height = 32,
                BackColor = back,
                ForeColor = fore,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("맑은 고딕", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private void LayoutHeader()
        {
            int buttonWidth = 34;
            header.SetBounds(1, 1, Math.Max(1, ClientSize.Width - 2), HeaderHeight);
            quoteButton.SetBounds(1, 1 + HeaderHeight, Math.Max(1, ClientSize.Width - 2), QuoteHeight);
            body.SetBounds(1, 1 + HeaderHeight + QuoteHeight, Math.Max(1, ClientSize.Width - 2), Math.Max(0, ClientSize.Height - HeaderHeight - QuoteHeight - 2));
            int availableWidth = header.ClientSize.Width;
            brandLabel.SetBounds(10, 0, 38, HeaderHeight);
            if (settings.Collapsed)
            {
                menuButton.SetBounds(availableWidth - buttonWidth, 0, buttonWidth, HeaderHeight);
                collapseButton.SetBounds(availableWidth - buttonWidth * 2, 0, buttonWidth, HeaderHeight);
                compactStatus.SetBounds(51, 0, Math.Max(80, availableWidth - 51 - buttonWidth * 2), HeaderHeight);
            }
            else
            {
                closeButton.SetBounds(availableWidth - buttonWidth, 0, buttonWidth, HeaderHeight);
                menuButton.SetBounds(availableWidth - buttonWidth * 2, 0, buttonWidth, HeaderHeight);
                collapseButton.SetBounds(availableWidth - buttonWidth * 3, 0, buttonWidth, HeaderHeight);
                refreshButton.SetBounds(availableWidth - buttonWidth * 4, 0, buttonWidth, HeaderHeight);
                compactStatus.SetBounds(51, 0, Math.Max(80, availableWidth - 51 - buttonWidth * 4), HeaderHeight);
            }
        }

        private void BuildMenu()
        {
            menu = new ContextMenuStrip();
            menu.Font = new Font("맑은 고딕", 9F);
            menu.BackColor = Skin.WarmBackground;
            menu.ForeColor = Skin.TextDark;
            menu.Items.Add("오른쪽 위에 고정", null, delegate { DockTo("top-right"); });
            menu.Items.Add("오른쪽 아래에 고정", null, delegate { DockTo("bottom-right"); });
            menu.Items.Add("왼쪽 위에 고정", null, delegate { DockTo("top-left"); });
            menu.Items.Add("왼쪽 아래에 고정", null, delegate { DockTo("bottom-left"); });
            menu.Items.Add(new ToolStripSeparator());
            themeMenu = new ToolStripMenuItem("스킨 선택");
            foreach (ThemePalette palette in Skin.All)
            {
                string themeId = palette.Id;
                var item = new ToolStripMenuItem(palette.DisplayName);
                item.Click += delegate { SelectTheme(themeId); };
                themeItems[themeId] = item;
                themeMenu.DropDownItems.Add(item);
            }
            menu.Items.Add(themeMenu);
            menu.Items.Add(new ToolStripSeparator());
            var startItem = new ToolStripMenuItem("Windows 시작 시 자동 실행");
            startItem.Checked = IsAutoStartEnabled();
            startItem.Click += delegate
            {
                bool enable = !IsAutoStartEnabled();
                SetAutoStart(enable);
                startItem.Checked = IsAutoStartEnabled();
            };
            menu.Items.Add(startItem);
            menu.Items.Add("프로그램 업데이트 확인", null, async delegate { await CheckForUpdatesAsync(true); });
            menu.Items.Add("전체 공지 페이지 열기", null, delegate { OpenWebsite(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("프로그램 종료", null, delegate { Close(); });
            UpdateThemeChecks();
        }

        private void SelectTheme(string id)
        {
            if (Skin.Current.Id == id) return;
            settings.Theme = id;
            Skin.Select(id);
            if (activeAlert != null && !activeAlert.IsDisposed) activeAlert.Close();
            ApplyTheme();
            UpdateThemeChecks();
            SaveSettings();
        }

        private void UpdateThemeChecks()
        {
            foreach (var pair in themeItems) pair.Value.Checked = pair.Key == Skin.Current.Id;
        }

        private void ApplyTheme()
        {
            BackColor = Border;
            header.BackColor = Navy;
            headerAccent.BackColor = Skin.Primary;
            brandLabel.ForeColor = Color.White;
            compactStatus.ForeColor = Skin.HeaderMuted;
            foreach (Button button in new[] { refreshButton, collapseButton, menuButton, closeButton })
            {
                button.BackColor = Navy;
                button.ForeColor = Color.White;
                button.FlatAppearance.MouseOverBackColor = Skin.HeaderEnd;
                button.FlatAppearance.MouseDownBackColor = Skin.HeaderStart;
            }
            quoteButton.BackColor = Skin.SoftRose;
            quoteButton.ForeColor = TextDark;
            quoteButton.FlatAppearance.MouseOverBackColor = Skin.SoftLavender;
            quoteButton.FlatAppearance.MouseDownBackColor = Skin.Border;
            body.BackColor = Skin.WarmBackground;
            bodyLayout.BackColor = Skin.WarmBackground;
            tabs.BackColor = Skin.SoftRose;
            summaryPanel.BackColor = Skin.Surface;
            carrierTitle.ForeColor = TextDark;
            updateLabel.ForeColor = TextMuted;
            footerPanel.BackColor = Skin.SoftRose;
            footerStatus.ForeColor = TextMuted;
            siteButton.BackColor = Skin.Surface;
            siteButton.ForeColor = TextDark;
            siteButton.FlatAppearance.BorderColor = Border;
            scroll.BackColor = Skin.WarmBackground;
            table.BackColor = Border;
            menu.BackColor = Skin.WarmBackground;
            menu.ForeColor = TextDark;
            if (themeMenu != null)
            {
                themeMenu.DropDown.BackColor = Skin.WarmBackground;
                themeMenu.DropDown.ForeColor = TextDark;
            }
            if (pendingUpdate != null) ShowUpdateReady();
            if (currentState != null) RenderAll();
            Invalidate(true);
        }

        private void BuildTray()
        {
            tray = new NotifyIcon
            {
                Icon = SystemIcons.Information,
                Text = "우리 공지 모니터",
                Visible = true
            };
            var trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("공지판 보이기", null, delegate { ShowFromTray(); });
            trayMenu.Items.Add("지금 확인", null, async delegate { await RefreshData(true); });
            trayMenu.Items.Add("프로그램 업데이트 확인", null, async delegate { await CheckForUpdatesAsync(true); });
            trayMenu.Items.Add("전체 페이지 열기", null, delegate { OpenWebsite(); });
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("종료", null, delegate { Close(); });
            tray.ContextMenuStrip = trayMenu;
            tray.DoubleClick += delegate { ShowFromTray(); };
        }

        private void ShowFromTray()
        {
            Show();
            TopMost = true;
            BringToFront();
        }

        private void HookDrag(Control control)
        {
            control.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                dragging = true;
                dragOffset = new Point(e.X + control.Left, e.Y + control.Top);
            };
            control.MouseMove += delegate(object sender, MouseEventArgs e)
            {
                if (!dragging || e.Button != MouseButtons.Left) return;
                Point screen = control.PointToScreen(e.Location);
                Location = new Point(screen.X - dragOffset.X, screen.Y - dragOffset.Y);
            };
            control.MouseUp += delegate
            {
                if (!dragging) return;
                dragging = false;
                settings.PositionMode = "custom";
                settings.X = Left;
                settings.Y = Top;
                SaveSettings();
            };
            control.DoubleClick += delegate { ApplyCollapsed(!settings.Collapsed, true); };
        }

        private async Task RefreshData(bool manual)
        {
            if (refreshing) return;
            refreshing = true;
            refreshButton.Enabled = false;
            footerStatus.Text = manual ? "지금 확인 중…" : "공지 확인 중…";
            compactStatus.Text = "공지 확인 중…";
            try
            {
                string raw = await http.GetStringAsync(DataUrl);
                ApiResponse response = json.Deserialize<ApiResponse>(raw);
                if (response == null || !response.ok || response.state == null || response.state.carriers == null)
                    throw new InvalidDataException("공지 데이터 형식이 올바르지 않습니다.");

                bool firstRun = settings.Baselines.Count == 0;
                currentState = response.state;
                EnsureStateDefaults();

                if (firstRun)
                {
                    foreach (string id in currentState.carrierOrder)
                        if (currentState.carriers.ContainsKey(id)) settings.Baselines[id] = currentState.carriers[id];
                }

                if (string.IsNullOrEmpty(currentCarrierId) || !currentState.carriers.ContainsKey(currentCarrierId))
                {
                    if (!string.IsNullOrEmpty(settings.CurrentCarrier) && currentState.carriers.ContainsKey(settings.CurrentCarrier))
                        currentCarrierId = settings.CurrentCarrier;
                    else
                        currentCarrierId = MostRecentlyUpdatedCarrier();
                    settings.CurrentCarrier = currentCarrierId;
                }

                var newlyChanged = new List<string>();
                foreach (string id in currentState.carrierOrder)
                {
                    CarrierData carrier;
                    if (!currentState.carriers.TryGetValue(id, out carrier)) continue;
                    if (!IsCarrierChanged(id)) continue;
                    string hash = HashCarrier(carrier);
                    string notified;
                    if (!settings.NotifiedHashes.TryGetValue(id, out notified) || notified != hash)
                    {
                        settings.NotifiedHashes[id] = hash;
                        newlyChanged.Add(id);
                    }
                }

                RenderAll();
                SaveSettings();

                if (!firstRun && newlyChanged.Count > 0)
                {
                    SystemSounds.Exclamation.Play();
                    FlashWindow();
                    ShowLargeChangeAlert(newlyChanged);
                    tray.ShowBalloonTip(5000, "공지 변경 감지", ChangedCarrierNames(newlyChanged) + " 공지가 바뀌었습니다.", ToolTipIcon.Info);
                }

                footerStatus.Text = "정상 연결 · 25~35초 무작위 간격";
                ScheduleNextCheck();
            }
            catch (Exception ex)
            {
                string shortMessage = ex is TaskCanceledException ? "응답 시간 초과" : "연결 오류";
                footerStatus.Text = shortMessage + " · 25~35초 뒤 재시도";
                compactStatus.Text = shortMessage + " · 기존 공지 표시 중";
                ScheduleNextCheck();
            }
            finally
            {
                refreshing = false;
                refreshButton.Enabled = true;
                UpdateStatusLine();
            }
        }

        private void EnsureStateDefaults()
        {
            if (currentState.carrierOrder == null) currentState.carrierOrder = currentState.carriers.Keys.ToList();
            foreach (CarrierData c in currentState.carriers.Values)
            {
                if (c.columns == null) c.columns = new List<string>();
                if (c.rows == null) c.rows = new List<RowData>();
                if (c.note == null) c.note = new NoteData { type = "none", title = "", body = "" };
                foreach (RowData r in c.rows) if (r.cells == null) r.cells = new List<string>();
            }
        }

        private void RenderAll()
        {
            RenderTabs();
            RenderCurrentCarrier();
            UpdateStatusLine();
        }

        private void RenderTabs()
        {
            tabs.SuspendLayout();
            tabs.Controls.Clear();
            if (currentState == null) { tabs.ResumeLayout(); return; }
            int available = Math.Max(54, (tabs.ClientSize.Width - 20) / Math.Max(1, currentState.carrierOrder.Count) - 4);
            foreach (string id in currentState.carrierOrder)
            {
                CarrierData carrier;
                if (!currentState.carriers.TryGetValue(id, out carrier)) continue;
                bool selected = id == currentCarrierId;
                bool changed = IsCarrierChanged(id);
                var b = FlatButton((changed ? "● " : "") + carrier.name, selected ? Blue : Skin.Surface, selected ? Color.White : (changed ? Orange : TextDark));
                b.Width = available;
                b.Height = 29;
                b.Margin = new Padding(2, 0, 2, 0);
                b.Tag = id;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = selected ? Blue : (changed ? Color.FromArgb(224, 155, 139) : Border);
                b.Click += delegate(object sender, EventArgs e)
                {
                    currentCarrierId = (string)((Button)sender).Tag;
                    settings.CurrentCarrier = currentCarrierId;
                    RenderAll();
                    SaveSettings();
                };
                tabs.Controls.Add(b);
            }
            tabs.ResumeLayout();
        }

        private void RenderCurrentCarrier()
        {
            if (currentState == null || string.IsNullOrEmpty(currentCarrierId) || !currentState.carriers.ContainsKey(currentCarrierId)) return;
            CarrierData carrier = currentState.carriers[currentCarrierId];
            DiffInfo diff = GetDiff(settings.Baselines.ContainsKey(currentCarrierId) ? settings.Baselines[currentCarrierId] : null, carrier);
            bool changed = IsCarrierChanged(currentCarrierId);

            carrierTitle.Text = carrier.name;
            updateLabel.Text = "수정 " + RelativeTime(carrier.updatedAt);
            diffLabel.Text = changed ? "● " + diff.Summary + " — 확인 전" : "✓ 확인한 내용과 동일";
            diffLabel.ForeColor = changed ? Orange : Skin.Success;
            acknowledgeButton.Enabled = changed;
            acknowledgeButton.Text = changed ? "변경 확인" : "확인 완료";
            acknowledgeButton.BackColor = changed ? Orange : Color.FromArgb(218, 202, 210);

            RenderTable(carrier, diff);
        }

        private void RenderTable(CarrierData carrier, DiffInfo diff)
        {
            table.SuspendLayout();
            table.Controls.Clear();
            table.RowStyles.Clear();
            table.ColumnStyles.Clear();
            int columns = Math.Max(1, carrier.columns.Count);
            table.ColumnCount = columns;
            table.RowCount = 0;
            for (int i = 0; i < columns; i++) table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columns));

            table.RowCount++;
            for (int i = 0; i < columns; i++)
            {
                string text = i < carrier.columns.Count ? carrier.columns[i] : "";
                table.Controls.Add(CellLabel(text, Navy, Color.White, true), i, 0);
            }

            int rowIndex = 1;
            foreach (RowData row in carrier.rows)
            {
                string key = RowKey(row);
                bool rowChanged = diff.ChangedKeys.Contains(key);
                Color background = rowChanged ? PaleYellow : Skin.Surface;
                if (!rowChanged && string.Equals(row.hl, "warn", StringComparison.OrdinalIgnoreCase)) background = PaleOrange;
                if (!rowChanged && string.Equals(row.hl, "danger", StringComparison.OrdinalIgnoreCase)) background = PaleRed;
                table.RowCount++;
                for (int i = 0; i < columns; i++)
                {
                    string text = row.cells != null && i < row.cells.Count ? row.cells[i] : "";
                    if (rowChanged && i == columns - 1)
                    {
                        string previous;
                        if (diff.PreviousValues.TryGetValue(key, out previous))
                            text = "● " + text + Environment.NewLine + "이전: " + previous;
                        else
                            text = "● " + text;
                    }
                    Color fore = rowChanged && i == columns - 1 ? Orange : TextDark;
                    table.Controls.Add(CellLabel(text, background, fore, rowChanged && i == columns - 1), i, rowIndex);
                }
                rowIndex++;
            }

            if (carrier.note != null && !string.IsNullOrWhiteSpace(carrier.note.body) && !string.Equals(carrier.note.type, "none", StringComparison.OrdinalIgnoreCase))
            {
                table.RowCount++;
                string icon = string.Equals(carrier.note.type, "danger", StringComparison.OrdinalIgnoreCase) ? "⚠ " : "※ ";
                string noteText = icon + (string.IsNullOrWhiteSpace(carrier.note.title) ? "주의사항" : carrier.note.title) + Environment.NewLine + carrier.note.body;
                Color noteBack = string.Equals(carrier.note.type, "danger", StringComparison.OrdinalIgnoreCase) ? PaleRed : PaleOrange;
                var note = CellLabel(noteText, noteBack, TextDark, true);
                note.Padding = new Padding(10);
                table.Controls.Add(note, 0, rowIndex);
                table.SetColumnSpan(note, columns);
            }

            table.ResumeLayout(true);
            scroll.AutoScrollPosition = new Point(0, 0);
        }

        private Label CellLabel(string text, Color back, Color fore, bool bold)
        {
            return new Label
            {
                Text = text ?? "",
                BackColor = back,
                ForeColor = fore,
                Font = new Font("맑은 고딕", 8.5F, bold ? FontStyle.Bold : FontStyle.Regular),
                Dock = DockStyle.Fill,
                AutoSize = true,
                MinimumSize = new Size(0, 34),
                Padding = new Padding(7, 8, 7, 8),
                Margin = new Padding(0),
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
        }

        private void AcknowledgeCurrent()
        {
            if (currentState == null || string.IsNullOrEmpty(currentCarrierId)) return;
            CarrierData carrier;
            if (!currentState.carriers.TryGetValue(currentCarrierId, out carrier)) return;
            settings.Baselines[currentCarrierId] = carrier;
            settings.NotifiedHashes[currentCarrierId] = HashCarrier(carrier);
            SaveSettings();
            RenderAll();
        }

        private bool IsCarrierChanged(string id)
        {
            if (currentState == null || !currentState.carriers.ContainsKey(id)) return false;
            CarrierData baseline;
            if (!settings.Baselines.TryGetValue(id, out baseline)) return true;
            return HashCarrier(baseline) != HashCarrier(currentState.carriers[id]);
        }

        private DiffInfo GetDiff(CarrierData oldCarrier, CarrierData newCarrier)
        {
            var diff = new DiffInfo();
            if (newCarrier == null) return diff;
            if (oldCarrier == null)
            {
                if (newCarrier.rows != null)
                {
                    diff.Added = newCarrier.rows.Count;
                    foreach (RowData row in newCarrier.rows)
                    {
                        string key = RowKey(row);
                        diff.ChangedKeys.Add(key);
                        string value = row.cells != null && row.cells.Count > 0 ? row.cells[row.cells.Count - 1] : "";
                        diff.DetailLines.Add("추가 · " + FriendlyKey(key) + " → " + value);
                    }
                }
                diff.NoteChanged = newCarrier.note != null && !string.IsNullOrWhiteSpace(newCarrier.note.body);
                if (diff.NoteChanged) diff.DetailLines.Add("주의사항이 새로 추가됨");
                return diff;
            }
            var oldMap = RowMap(oldCarrier.rows);
            var newMap = RowMap(newCarrier.rows);
            var oldHighlights = RowHighlightMap(oldCarrier.rows);
            var newHighlights = RowHighlightMap(newCarrier.rows);
            foreach (var pair in newMap)
            {
                string oldValue;
                if (!oldMap.TryGetValue(pair.Key, out oldValue))
                {
                    diff.Added++;
                    diff.ChangedKeys.Add(pair.Key);
                    diff.DetailLines.Add("추가 · " + FriendlyKey(pair.Key) + " → " + pair.Value);
                }
                else if (oldValue != pair.Value)
                {
                    diff.Modified++;
                    diff.ChangedKeys.Add(pair.Key);
                    diff.PreviousValues[pair.Key] = oldValue;
                    diff.DetailLines.Add(FriendlyKey(pair.Key) + " · " + oldValue + " → " + pair.Value);
                }
                else
                {
                    string oldHighlight = oldHighlights.ContainsKey(pair.Key) ? oldHighlights[pair.Key] : "";
                    string newHighlight = newHighlights.ContainsKey(pair.Key) ? newHighlights[pair.Key] : "";
                    if (oldHighlight != newHighlight)
                    {
                        diff.StyleChanged++;
                        diff.ChangedKeys.Add(pair.Key);
                        diff.DetailLines.Add(FriendlyKey(pair.Key) + " · 강조 표시 변경");
                    }
                }
            }
            foreach (string key in oldMap.Keys)
            {
                if (newMap.ContainsKey(key)) continue;
                diff.Removed++;
                diff.DetailLines.Add("삭제 · " + FriendlyKey(key) + " (기존 " + oldMap[key] + ")");
            }
            diff.NoteChanged = NoteSignature(oldCarrier.note) != NoteSignature(newCarrier.note);
            if (diff.NoteChanged) diff.DetailLines.Add("주의사항 내용 변경");
            bool sameColumns = (oldCarrier.columns ?? new List<string>()).SequenceEqual(newCarrier.columns ?? new List<string>());
            diff.StructureChanged = !sameColumns || (oldCarrier.name ?? "") != (newCarrier.name ?? "");
            if (diff.StructureChanged) diff.DetailLines.Add("표 제목 또는 항목 구성 변경");
            return diff;
        }

        private Dictionary<string, string> RowMap(List<RowData> rows)
        {
            var result = new Dictionary<string, string>();
            if (rows == null) return result;
            int duplicate = 0;
            foreach (RowData row in rows)
            {
                string key = RowKey(row);
                while (result.ContainsKey(key)) key = key + "#" + (++duplicate).ToString(CultureInfo.InvariantCulture);
                string value = row.cells != null && row.cells.Count > 0 ? row.cells[row.cells.Count - 1] ?? "" : "";
                result[key] = value;
            }
            return result;
        }

        private Dictionary<string, string> RowHighlightMap(List<RowData> rows)
        {
            var result = new Dictionary<string, string>();
            if (rows == null) return result;
            int duplicate = 0;
            foreach (RowData row in rows)
            {
                string key = RowKey(row);
                while (result.ContainsKey(key)) key = key + "#" + (++duplicate).ToString(CultureInfo.InvariantCulture);
                result[key] = row.hl ?? "";
            }
            return result;
        }

        private string FriendlyKey(string key)
        {
            return (key ?? "").Replace("\u001f", " / ").Replace("\r", " ").Replace("\n", " ").Trim();
        }

        private string RowKey(RowData row)
        {
            if (row == null || row.cells == null || row.cells.Count == 0) return "";
            int keyCount = Math.Max(1, row.cells.Count - 1);
            return string.Join("\u001f", row.cells.Take(keyCount).Select(x => (x ?? "").Trim()).ToArray());
        }

        private string HashCarrier(CarrierData carrier)
        {
            if (carrier == null) return "";
            var text = new StringBuilder();
            text.Append(carrier.name ?? "").Append('\u001e');
            if (carrier.columns != null) text.Append(string.Join("\u001f", carrier.columns.ToArray()));
            text.Append('\u001e');
            if (carrier.rows != null)
            {
                foreach (RowData row in carrier.rows)
                {
                    if (row.cells != null) text.Append(string.Join("\u001f", row.cells.ToArray()));
                    text.Append('\u001d').Append(row.hl ?? "").Append('\u001e');
                }
            }
            text.Append(NoteSignature(carrier.note));
            using (SHA256 sha = SHA256.Create())
            {
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToString())));
            }
        }

        private string NoteSignature(NoteData note)
        {
            if (note == null) return "";
            return (note.type ?? "") + "\u001f" + (note.title ?? "") + "\u001f" + (note.body ?? "");
        }

        private string MostRecentlyUpdatedCarrier()
        {
            string best = currentState.carrierOrder.FirstOrDefault() ?? "";
            DateTime bestTime = DateTime.MinValue;
            foreach (string id in currentState.carrierOrder)
            {
                CarrierData c;
                DateTime dt;
                if (currentState.carriers.TryGetValue(id, out c) && TryParseServerTime(c.updatedAt, out dt) && dt > bestTime)
                {
                    bestTime = dt;
                    best = id;
                }
            }
            return best;
        }

        private string ChangedCarrierNames(IEnumerable<string> ids)
        {
            var names = new List<string>();
            foreach (string id in ids)
            {
                CarrierData c;
                if (currentState.carriers.TryGetValue(id, out c)) names.Add(c.name);
            }
            return string.Join(", ", names.ToArray());
        }

        private void ShowLargeChangeAlert(IEnumerable<string> ids)
        {
            var lines = new List<string>();
            foreach (string id in ids)
            {
                CarrierData carrier;
                if (!currentState.carriers.TryGetValue(id, out carrier)) continue;
                CarrierData baseline = settings.Baselines.ContainsKey(id) ? settings.Baselines[id] : null;
                DiffInfo diff = GetDiff(baseline, carrier);
                lines.Add(carrier.name + " · " + diff.Summary);
                foreach (string detail in diff.DetailLines.Take(2))
                    lines.Add("  • " + detail);
                if (diff.DetailLines.Count > 2)
                    lines.Add("  • 그 외 " + (diff.DetailLines.Count - 2) + "건");
                if (lines.Count >= 6) break;
            }
            if (lines.Count == 0) return;
            if (lines.Count > 6)
            {
                int remaining = lines.Count - 5;
                lines = lines.Take(5).ToList();
                lines.Add("그 외 변경 " + remaining + "건");
            }

            if (activeAlert != null && !activeAlert.IsDisposed) activeAlert.Close();
            activeAlert = new ChangeAlertForm(string.Join(Environment.NewLine, lines.ToArray()));
            activeAlert.FormClosed += delegate { activeAlert = null; };
            activeAlert.Show();
        }

        private async void OnClockTick()
        {
            UpdateStatusLine();
            if (pendingUpdate == null && DateTime.Now >= nextQuoteChange) ShowNextQuote(true);
            if (!refreshing && initialized && DateTime.Now >= nextCheck) await RefreshData(false);
            if (!checkingForUpdate && initialized && DateTime.UtcNow >= nextUpdateCheck) await CheckForUpdatesAsync(false);
        }

        private void ShowNextQuote(bool save)
        {
            if (Quotes.Length == 0 || quoteButton == null) return;
            if (pendingUpdate != null)
            {
                ShowUpdateReady();
                return;
            }
            int previous = settings.LastQuoteIndex;
            int index = SecureRandomIndex(Quotes.Length);
            if (Quotes.Length > 1)
            {
                int attempts = 0;
                while (index == previous && attempts < 5)
                {
                    index = SecureRandomIndex(Quotes.Length);
                    attempts++;
                }
                if (index == previous) index = (previous + 1) % Quotes.Length;
            }
            settings.LastQuoteIndex = index;
            quoteButton.Text = Quotes[index];
            quoteButton.AccessibleName = "응원 한마디: " + Quotes[index];
            tips.SetToolTip(quoteButton, Quotes[index] + Environment.NewLine + "클릭하면 다음 문구를 볼 수 있습니다.");
            nextQuoteChange = DateTime.Now.AddMinutes(QuoteChangeMinutes);
            if (save) SaveSettings();
        }

        private int SecureRandomIndex(int count)
        {
            if (count <= 1) return 0;
            byte[] bytes = new byte[4];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return (int)(BitConverter.ToUInt32(bytes, 0) % (uint)count);
        }

        private void ScheduleNextCheck()
        {
            int range = PollMaxSeconds - PollMinSeconds + 1;
            int seconds = PollMinSeconds + SecureRandomIndex(range);
            nextCheck = DateTime.Now.AddSeconds(seconds);
        }

        private void UpdateStatusLine()
        {
            if (refreshing) return;
            int seconds = Math.Max(0, (int)Math.Ceiling((nextCheck - DateTime.Now).TotalSeconds));
            string countdown = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            if (currentState != null && !string.IsNullOrEmpty(currentCarrierId) && currentState.carriers.ContainsKey(currentCarrierId))
            {
                CarrierData c = currentState.carriers[currentCarrierId];
                string changed = IsCarrierChanged(currentCarrierId) ? " · 변경 있음" : "";
                compactStatus.Text = settings.Collapsed
                    ? c.name + " · " + RelativeTime(c.updatedAt) + changed + " · 다음 " + countdown
                    : c.name + (IsCarrierChanged(currentCarrierId) ? " · 변경" : "") + " · 다음 " + countdown;
            }
            else compactStatus.Text = "다음 확인 " + countdown;
        }

        private string RelativeTime(string iso)
        {
            DateTime dt;
            if (!TryParseServerTime(iso, out dt)) return "시각 미상";
            TimeSpan span = DateTime.UtcNow - dt.ToUniversalTime();
            if (span.TotalSeconds < 0) span = TimeSpan.Zero;
            if (span.TotalMinutes < 1) return "방금 전";
            if (span.TotalHours < 1) return ((int)span.TotalMinutes) + "분 전";
            if (span.TotalDays < 1) return ((int)span.TotalHours) + "시간 전";
            return ((int)span.TotalDays) + "일 전";
        }

        private bool TryParseServerTime(string iso, out DateTime dt)
        {
            return DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out dt);
        }

        private void ApplyCollapsed(bool collapsed, bool save)
        {
            settings.Collapsed = collapsed;
            int oldRight = Right;
            body.Visible = !collapsed;
            refreshButton.Visible = !collapsed;
            closeButton.Visible = !collapsed;
            collapseButton.Text = collapsed ? "□" : "－";
            int oldBottom = Bottom;
            ClientSize = new Size(collapsed ? CollapsedWidth : ExpandedWidth, collapsed ? CollapsedHeight : ExpandedHeight);
            if (settings.PositionMode != null && settings.PositionMode.EndsWith("right", StringComparison.Ordinal)) Left = oldRight - Width;
            if (settings.PositionMode != null && settings.PositionMode.StartsWith("bottom", StringComparison.Ordinal)) Top = oldBottom - Height;
            LayoutHeader();
            if (save)
            {
                SaveSettings();
                KeepOnScreen();
            }
        }

        private void RestorePosition()
        {
            if (settings.PositionMode == "custom")
            {
                Location = new Point(settings.X, settings.Y);
                KeepOnScreen();
            }
            else DockTo(settings.PositionMode);
        }

        private void DockTo(string mode)
        {
            settings.PositionMode = string.IsNullOrEmpty(mode) ? "bottom-right" : mode;
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            int margin = 12;
            int x = settings.PositionMode.EndsWith("right", StringComparison.Ordinal) ? area.Right - Width - margin : area.Left + margin;
            int y = settings.PositionMode.StartsWith("bottom", StringComparison.Ordinal) ? area.Bottom - Height - margin : area.Top + margin;
            Location = new Point(x, y);
            settings.X = x;
            settings.Y = y;
            if (initialized) SaveSettings();
        }

        private void KeepOnScreen()
        {
            Rectangle area = Screen.FromRectangle(Bounds).WorkingArea;
            int x = Math.Min(Math.Max(Left, area.Left), Math.Max(area.Left, area.Right - Width));
            int y = Math.Min(Math.Max(Top, area.Top), Math.Max(area.Top, area.Bottom - Height));
            Location = new Point(x, y);
        }

        private UserSettings LoadSettings()
        {
            try
            {
                if (!File.Exists(settingsPath)) return new UserSettings();
                string raw = File.ReadAllText(settingsPath, Encoding.UTF8);
                UserSettings loaded = json.Deserialize<UserSettings>(raw);
                if (loaded == null) return new UserSettings();
                if (loaded.Baselines == null) loaded.Baselines = new Dictionary<string, CarrierData>();
                if (loaded.NotifiedHashes == null) loaded.NotifiedHashes = new Dictionary<string, string>();
                if (string.IsNullOrEmpty(loaded.PositionMode)) loaded.PositionMode = "bottom-right";
                if (string.IsNullOrEmpty(loaded.Theme)) loaded.Theme = "rose";
                return loaded;
            }
            catch { return new UserSettings(); }
        }

        private void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(settingsDir);
                if (settings.PositionMode == "custom")
                {
                    settings.X = Left;
                    settings.Y = Top;
                }
                File.WriteAllText(settingsPath, json.Serialize(settings), new UTF8Encoding(false));
            }
            catch { }
        }

        private static Version CurrentVersion
        {
            get
            {
                Version version = Assembly.GetExecutingAssembly().GetName().Version;
                return version ?? new Version(1, 0, 0, 0);
            }
        }

        private async Task CheckForUpdatesAsync(bool manual)
        {
            if (checkingForUpdate) return;
            if (pendingUpdate != null)
            {
                if (manual)
                {
                    DialogResult result = MessageBox.Show(this,
                        "새 버전 " + pendingUpdate.DisplayVersion + "이 이미 준비되어 있습니다.\n지금 재시작하여 적용할까요?",
                        "우리 공지 업데이트", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                    if (result == DialogResult.Yes) BeginApplyUpdate();
                }
                return;
            }

            checkingForUpdate = true;
            nextUpdateCheck = DateTime.UtcNow.AddHours(UpdateCheckHours);
            try
            {
                string releaseJson = await http.GetStringAsync(UpdateApiUrl);
                GitHubRelease release = json.Deserialize<GitHubRelease>(releaseJson);
                if (release == null || release.draft || release.prerelease)
                    throw new InvalidDataException("사용 가능한 정식 배포 버전이 없습니다.");

                Version releaseVersion;
                if (!TryParseReleaseVersion(release.tag_name, out releaseVersion))
                    throw new InvalidDataException("배포 버전 형식을 확인할 수 없습니다.");

                if (CompareThreePartVersions(releaseVersion, CurrentVersion) <= 0)
                {
                    if (manual)
                        MessageBox.Show(this, "현재 최신 버전(v" + CurrentVersion.ToString(3) + ")을 사용 중입니다.",
                            "우리 공지 업데이트", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                GitHubReleaseAsset exeAsset = FindReleaseAsset(release, UpdateExeAssetName);
                GitHubReleaseAsset hashAsset = FindReleaseAsset(release, UpdateHashAssetName);
                if (exeAsset == null || hashAsset == null)
                    throw new InvalidDataException("업데이트 파일 또는 검증 파일이 없습니다.");

                byte[] executable = await http.GetByteArrayAsync(exeAsset.browser_download_url);
                string checksumText = await http.GetStringAsync(hashAsset.browser_download_url);
                string expectedHash = FirstChecksumToken(checksumText);
                string actualHash = ComputeSha256Hex(executable);
                if (string.IsNullOrEmpty(expectedHash) ||
                    !string.Equals(expectedHash, actualHash, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("업데이트 파일의 SHA-256 검증에 실패했습니다.");

                string updateDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "WooriNoticeMonitor", "Updates");
                Directory.CreateDirectory(updateDir);
                string downloadPath = Path.Combine(updateDir,
                    "WooriNoticeMonitor-" + releaseVersion.ToString(3) + ".exe");
                File.WriteAllBytes(downloadPath, executable);

                Version downloadedVersion = AssemblyName.GetAssemblyName(downloadPath).Version;
                if (downloadedVersion == null || CompareThreePartVersions(downloadedVersion, releaseVersion) != 0)
                {
                    try { File.Delete(downloadPath); } catch { }
                    throw new InvalidDataException("다운로드한 프로그램의 내부 버전이 배포 버전과 다릅니다.");
                }

                pendingUpdate = new PendingUpdate
                {
                    Version = releaseVersion,
                    DisplayVersion = "v" + releaseVersion.ToString(3),
                    DownloadPath = downloadPath,
                    Notes = release.body ?? ""
                };
                ShowUpdateReady();
                tray.ShowBalloonTip(8000, "프로그램 업데이트 준비됨",
                    pendingUpdate.DisplayVersion + " 다운로드가 끝났습니다. 안내줄을 클릭하면 재시작됩니다.",
                    ToolTipIcon.Info);
            }
            catch (Exception ex)
            {
                if (manual)
                    MessageBox.Show(this, "업데이트를 확인하지 못했습니다.\n\n" + ex.Message,
                        "우리 공지 업데이트", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                checkingForUpdate = false;
            }
        }

        private void ShowUpdateReady()
        {
            if (pendingUpdate == null || quoteButton == null) return;
            quoteButton.Text = "업데이트 " + pendingUpdate.DisplayVersion + " 준비됨 · 클릭해 재시작";
            quoteButton.AccessibleName = "프로그램 업데이트 준비됨. 클릭하면 재시작하여 적용합니다.";
            quoteButton.BackColor = Skin.PaleYellow;
            quoteButton.ForeColor = Skin.Changed;
            quoteButton.Font = new Font("맑은 고딕", 8.5F, FontStyle.Bold);
            tips.SetToolTip(quoteButton, "검증된 새 버전이 다운로드되었습니다. 클릭하면 프로그램을 교체하고 다시 실행합니다.");
        }

        private void BeginApplyUpdate()
        {
            if (pendingUpdate == null || !File.Exists(pendingUpdate.DownloadPath)) return;
            try
            {
                string targetPath = Path.GetFullPath(Application.ExecutablePath);
                string encodedTarget = Convert.ToBase64String(Encoding.UTF8.GetBytes(targetPath));
                string arguments = "--apply-update " + Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture) + " " + encodedTarget;
                Process.Start(new ProcessStartInfo(pendingUpdate.DownloadPath, arguments)
                {
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(targetPath)
                });
                Application.Exit();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "업데이트 재시작을 시작하지 못했습니다.\n\n" + ex.Message,
                    "우리 공지 업데이트", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static GitHubReleaseAsset FindReleaseAsset(GitHubRelease release, string name)
        {
            if (release.assets == null) return null;
            return release.assets.FirstOrDefault(asset =>
                asset != null && string.Equals(asset.name, name, StringComparison.OrdinalIgnoreCase));
        }

        private static bool TryParseReleaseVersion(string tag, out Version version)
        {
            version = null;
            if (string.IsNullOrWhiteSpace(tag)) return false;
            string value = tag.Trim();
            if (value.StartsWith("v", StringComparison.OrdinalIgnoreCase)) value = value.Substring(1);
            int suffix = value.IndexOfAny(new[] { '-', '+' });
            if (suffix >= 0) value = value.Substring(0, suffix);
            Version parsed;
            if (!Version.TryParse(value, out parsed)) return false;
            int minor = parsed.Minor < 0 ? 0 : parsed.Minor;
            int build = parsed.Build < 0 ? 0 : parsed.Build;
            version = new Version(parsed.Major, minor, build);
            return true;
        }

        private static int CompareThreePartVersions(Version left, Version right)
        {
            var normalizedLeft = new Version(left.Major, Math.Max(0, left.Minor), Math.Max(0, left.Build));
            var normalizedRight = new Version(right.Major, Math.Max(0, right.Minor), Math.Max(0, right.Build));
            return normalizedLeft.CompareTo(normalizedRight);
        }

        private static string FirstChecksumToken(string checksumText)
        {
            if (string.IsNullOrWhiteSpace(checksumText)) return "";
            string[] parts = checksumText.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 0 ? "" : parts[0].Trim();
        }

        private static string ComputeSha256Hex(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }

        private void OpenWebsite()
        {
            try { Process.Start(new ProcessStartInfo(PageUrl) { UseShellExecute = true }); }
            catch { }
        }

        private bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", false))
                    return key != null && key.GetValue("WooriNoticeMonitor") != null;
            }
            catch { return false; }
        }

        private void SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", true))
                {
                    if (key == null) return;
                    if (enable) key.SetValue("WooriNoticeMonitor", "\"" + Application.ExecutablePath + "\"");
                    else key.DeleteValue("WooriNoticeMonitor", false);
                }
            }
            catch
            {
                MessageBox.Show("자동 실행 설정을 변경하지 못했습니다.", "우리 공지", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FLASHWINFO
        {
            public uint cbSize;
            public IntPtr hwnd;
            public uint dwFlags;
            public uint uCount;
            public uint dwTimeout;
        }

        [DllImport("user32.dll")]
        private static extern bool FlashWindowEx(ref FLASHWINFO pwfi);

        private void FlashWindow()
        {
            var info = new FLASHWINFO
            {
                cbSize = (uint)Marshal.SizeOf(typeof(FLASHWINFO)),
                hwnd = Handle,
                dwFlags = 3,
                uCount = 5,
                dwTimeout = 0
            };
            FlashWindowEx(ref info);
        }
    }

    internal static class UpdateBootstrapper
    {
        public static void Apply(string[] args)
        {
            if (args == null || args.Length < 3) return;
            int previousProcessId;
            if (!int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out previousProcessId)) return;

            string targetPath;
            try
            {
                targetPath = Path.GetFullPath(Encoding.UTF8.GetString(Convert.FromBase64String(args[2])));
            }
            catch
            {
                return;
            }

            try
            {
                Process previous = Process.GetProcessById(previousProcessId);
                previous.WaitForExit(30000);
                previous.Dispose();
            }
            catch { }

            string sourcePath = Path.GetFullPath(Application.ExecutablePath);
            string stagedPath = targetPath + ".update";
            string backupPath = targetPath + ".previous";
            Exception lastError = null;

            for (int attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    string targetDirectory = Path.GetDirectoryName(targetPath);
                    if (string.IsNullOrEmpty(targetDirectory)) throw new InvalidDataException("설치 경로를 확인할 수 없습니다.");
                    Directory.CreateDirectory(targetDirectory);
                    if (File.Exists(stagedPath)) File.Delete(stagedPath);
                    File.Copy(sourcePath, stagedPath, true);
                    if (File.Exists(targetPath))
                    {
                        if (File.Exists(backupPath)) File.Delete(backupPath);
                        File.Replace(stagedPath, targetPath, backupPath, true);
                    }
                    else
                    {
                        File.Move(stagedPath, targetPath);
                    }

                    Process.Start(new ProcessStartInfo(targetPath) { UseShellExecute = true });
                    try { if (File.Exists(backupPath)) File.Delete(backupPath); } catch { }
                    return;
                }
                catch (Exception ex)
                {
                    lastError = ex;
                    Thread.Sleep(600);
                }
            }

            try { if (File.Exists(stagedPath)) File.Delete(stagedPath); } catch { }
            MessageBox.Show("업데이트 파일을 교체하지 못했습니다. 기존 프로그램을 다시 실행합니다.\n\n" +
                (lastError == null ? "알 수 없는 오류" : lastError.Message),
                "우리 공지 업데이트", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            try { if (File.Exists(targetPath)) Process.Start(new ProcessStartInfo(targetPath) { UseShellExecute = true }); }
            catch { }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && string.Equals(args[0], "--apply-update", StringComparison.Ordinal))
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                UpdateBootstrapper.Apply(args);
                return;
            }

            bool created;
            using (var mutex = new Mutex(true, "WooriNoticeMonitor.SingleInstance.2026", out created))
            {
                if (!created)
                {
                    MessageBox.Show("우리 공지 모니터가 이미 실행 중입니다.", "우리 공지", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new NoticeForm());
                GC.KeepAlive(mutex);
            }
        }
    }
}
