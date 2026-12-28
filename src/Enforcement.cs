using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using static HealthyDiary.Art;
using Forms = System.Windows.Forms;
using H = System.Windows.HorizontalAlignment;
using V = System.Windows.VerticalAlignment;

namespace HealthyDiary {
public partial class Main {
    internal static bool enforcedRun = false;
    DateTime? emergencyUnlockedDay;
    bool sessionEnding;
    EventWaitHandle guardUnlockEvent;
    Process guardProcess;
    readonly object guardSync = new object();
    volatile bool guardArmed;
    DispatcherTimer guardTimer;
    readonly List<Window> screenCurtains = new List<Window>();
    Border lockBadge;
    Button quickExitBtn;
    uint currentPid = (uint)Process.GetCurrentProcess().Id;

    public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string RunValueName = "HealthyDisciplineDiary";
    bool suppressAutoStart;

    internal bool IsTodayDone() {
        var now = DateTime.Today;
        return (emergencyUnlockedDay.HasValue && emergencyUnlockedDay.Value == now) || db.Done(now);
    }

    public static string RuntimeDirFor(string dataRoot = null) {
        string baseDir = string.IsNullOrWhiteSpace(dataRoot)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HealthyDisciplineDiary")
            : dataRoot;
        return Path.Combine(baseDir, "Runtime");
    }

    public static string RuntimeExeFor(string dataRoot = null) {
        return Path.Combine(RuntimeDirFor(dataRoot), "健康自律日记本.exe");
    }

    public static string EnsureAutoStart(string exePath = null, string dataRoot = null, string regValueName = RunValueName) {
        try {
            string exe = string.IsNullOrWhiteSpace(exePath) ? Assembly.GetExecutingAssembly().Location : exePath;
            if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe)) return null;
            string fullSrc = Path.GetFullPath(exe);
            string runDir = RuntimeDirFor(dataRoot);
            Directory.CreateDirectory(runDir);
            string runtimeExe = Path.GetFullPath(RuntimeExeFor(dataRoot));
            if (!string.Equals(fullSrc, runtimeExe, StringComparison.OrdinalIgnoreCase)) {
                try { File.Copy(fullSrc, runtimeExe, true); } catch { }
            }
            string target = File.Exists(runtimeExe) ? runtimeExe : fullSrc;
            using (var key = Registry.CurrentUser.CreateSubKey(RunKeyPath)) {
                if (key != null) key.SetValue(regValueName, "\"" + target + "\" --autostart", RegistryValueKind.String);
            }
            return target;
        } catch {
            return null;
        }
    }

    public static void UninstallAutoStart(string dataRoot = null, string regValueName = RunValueName, bool allowDeferredCleanup = true) {
        try {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true)) {
                if (key != null) key.DeleteValue(regValueName, false);
            }
        } catch { }
        string runDir = RuntimeDirFor(dataRoot);
        if (!Directory.Exists(runDir)) return;
        try {
            Directory.Delete(runDir, true);
        } catch {
            if (allowDeferredCleanup) {
                try {
                    string runtimeExe = RuntimeExeFor(dataRoot);
                    if (File.Exists(runtimeExe)) {
                        string retired = Path.Combine(Path.GetTempPath(), "HealthyDisciplineDiary." + Guid.NewGuid().ToString("N") + ".old");
                        File.Move(runtimeExe, retired);
                    }
                    Directory.Delete(runDir, true);
                } catch { }
            }
        }
    }

    void SetupEnforcementWindow() {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        Left = 0;
        Top = 0;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;
        MinWidth = 0;
        MinHeight = 0;
        WindowState = WindowState.Maximized;
    }

    void StartEnforcement() {
        if (!suppressAutoStart) EnsureAutoStart(null, db != null ? db.Root : null);
        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        var src = HwndSource.FromHwnd(hwnd);
        if (src != null) src.AddHook(EnforcementWndProc);
        ApplyFullScreenBounds(hwnd);
        RebuildCurtains();
        try { SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged; } catch { }
        InstallKeyboardHook(this);
        SyncEnforcementState();
        guardTimer = Timer(150, EnforceForegroundAndFullScreen);
        guardTimer.Start();
        if (IsTodayDone()) {
            Message("今日已完成 100 字打卡，可直接点击右上角关闭退出");
        } else {
            Message("今日尚未打卡：写满 100 字有效日记并保存后才可关闭，强行结束进程将直接关机");
        }
    }

    void StopEnforcement() {
        if (guardTimer != null) guardTimer.Stop();
        UninstallKeyboardHook();
        try { SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged; } catch { }
        CloseCurtains();
        if (IsTodayDone() || sessionEnding || exiting) DisarmGuard();
    }

    void OnDisplaySettingsChanged(object sender, EventArgs e) {
        Dispatcher.BeginInvoke(new Action(() => {
            if (exiting) return;
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero) ApplyFullScreenBounds(hwnd);
            RebuildCurtains();
        }));
    }

    void ApplyFullScreenBounds(IntPtr hwnd) {
        if (!enforcedRun || hwnd == IntPtr.Zero) return;
        Topmost = true;
        if (WindowState != WindowState.Maximized) WindowState = WindowState.Maximized;
        var bounds = Forms.Screen.PrimaryScreen.Bounds;
        Native.SetWindowPos(hwnd, Native.HWND_TOPMOST, bounds.X, bounds.Y, bounds.Width, bounds.Height,
            Native.SWP_SHOWWINDOW | Native.SWP_FRAMECHANGED);
    }

    void RebuildCurtains() {
        CloseCurtains();
        if (!enforcedRun) return;
        try {
            foreach (var scr in Forms.Screen.AllScreens) {
                if (scr.Primary) continue;
                var b = scr.Bounds;
                var w = new Window {
                    Title = "健康自律日记本 · 专注锁屏",
                    WindowStyle = WindowStyle.None,
                    ResizeMode = ResizeMode.NoResize,
                    ShowInTaskbar = false,
                    Topmost = true,
                    Background = Pattern(0),
                    FontFamily = FontFamily,
                    Left = b.X,
                    Top = b.Y,
                    Width = 400,
                    Height = 300
                };
                var card = Card(M(Col(
                    Align(Img(Face(8), 72, 64)),
                    M(Align(T("健康自律日记本 · 强制全屏模式", 20, Ink, true)), 0, 16),
                    M(Align(T("禁止切换后台，请在主屏幕查看或完成今日日记", 14.5, Sub)), 0, 10)
                ), 36, 30, 36, 30), true);
                card.MaxWidth = 460;
                card.MaxHeight = 250;
                w.Content = Align(card);
                w.MouseDown += (s, e) => ActivateMain();
                w.Closing += (s, e) => { if (!exiting && !sessionEnding) e.Cancel = true; };
                w.SourceInitialized += (s, e) => {
                    var ch = new WindowInteropHelper(w).Handle;
                    Native.SetWindowPos(ch, Native.HWND_TOPMOST, b.X, b.Y, b.Width, b.Height,
                        Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW | Native.SWP_FRAMECHANGED);
                };
                w.Show();
                screenCurtains.Add(w);
            }
        } catch { }
    }

    void CloseCurtains() {
        foreach (var w in screenCurtains.ToArray()) {
            try { w.Close(); } catch { }
        }
        screenCurtains.Clear();
    }

    void ActivateMain() {
        try {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;
            if (!IsVisible) Show();
            if (WindowState != WindowState.Maximized) WindowState = WindowState.Maximized;
            Topmost = true;
            IntPtr fg = Native.GetForegroundWindow();
            uint fgPid;
            uint fgThread = fg != IntPtr.Zero ? Native.GetWindowThreadProcessId(fg, out fgPid) : 0;
            uint myThread = Native.GetCurrentThreadId();
            bool attached = false;
            if (fgThread != 0 && fgThread != myThread) {
                attached = Native.AttachThreadInput(myThread, fgThread, true);
            }
            try {
                var bounds = Forms.Screen.PrimaryScreen.Bounds;
                Native.SetWindowPos(hwnd, Native.HWND_TOPMOST, bounds.X, bounds.Y, bounds.Width, bounds.Height, Native.SWP_SHOWWINDOW);
                Native.BringWindowToTop(hwnd);
                Native.SetForegroundWindow(hwnd);
            } finally {
                if (attached) Native.AttachThreadInput(myThread, fgThread, false);
            }
            Activate();
        } catch { }
    }

    void EnforceForegroundAndFullScreen() {
        if (!enforcedRun || exiting || sessionEnding) return;
        if (!IsVisible) Show();
        if (WindowState != WindowState.Maximized) WindowState = WindowState.Maximized;
        if (!Topmost) Topmost = true;
        IntPtr fg = Native.GetForegroundWindow();
        if (fg == IntPtr.Zero) {
            ActivateMain();
            return;
        }
        uint fgPid;
        Native.GetWindowThreadProcessId(fg, out fgPid);
        if (fgPid != currentPid) {
            ActivateMain();
        }
    }

    IntPtr EnforcementWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) {
        const int WM_SYSCOMMAND = 0x0112;
        const int WM_QUERYENDSESSION = 0x0011;
        const int WM_ENDSESSION = 0x0016;
        const int SC_SIZE = 0xF000;
        const int SC_MOVE = 0xF010;
        const int SC_MINIMIZE = 0xF020;
        const int SC_RESTORE = 0xF120;
        const int SC_CLOSE = 0xF060;

        if (msg == WM_QUERYENDSESSION || msg == WM_ENDSESSION) {
            sessionEnding = true;
            Flush(false);
            DisarmGuard();
            exiting = true;
            return IntPtr.Zero;
        }
        if (msg == WM_SYSCOMMAND && enforcedRun) {
            int cmd = wParam.ToInt32() & 0xFFF0;
            if (cmd == SC_MINIMIZE || cmd == SC_RESTORE || cmd == SC_MOVE || cmd == SC_SIZE) {
                handled = true;
                return IntPtr.Zero;
            }
            if (cmd == SC_CLOSE && !CanCloseWithAutoSave()) {
                handled = true;
                Dispatcher.BeginInvoke(new Action(AskLeave));
                return IntPtr.Zero;
            }
        }
        return IntPtr.Zero;
    }

    bool CanCloseWithAutoSave() {
        if (IsTodayDone()) return true;
        if (onDay == DateTime.Today && entry != null && db.Validate(DateTime.Today, entry.Body).OK) {
            try {
                auto.Stop();
                db.Store(DateTime.Today, entry, false);
                dirty = false;
                SyncEnforcementState();
                return true;
            } catch (IOException) {
                emergencyUnlockedDay = DateTime.Today;
                SyncEnforcementState();
                return true;
            } catch { }
        }
        return IsTodayDone();
    }

    internal void SyncEnforcementState() {
        bool done = IsTodayDone();
        if (enforcedRun) {
            if (!done && !exiting && !sessionEnding) ArmGuard();
            else if (done) DisarmGuard();
        }
        RefreshEnforcementHeader(done);
    }

    void RefreshEnforcementHeader(bool done) {
        if (lockBadge != null) {
            lockBadge.Background = B(done ? "#E4F2E7" : "#FFE2E9");
            var tb = lockBadge.Child as TextBlock;
            if (tb != null) {
                tb.Text = done ? "✓ 今日已达标" : "未达标禁退 · 强退关机";
                tb.Foreground = B(done ? "#4B7A5C" : Rose);
            }
        }
        if (quickExitBtn != null) {
            quickExitBtn.Visibility = done ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    void ArmGuard() {
        lock (guardSync) {
            if (!enforcedRun || exiting || sessionEnding) return;
            guardArmed = true;
            if (guardProcess != null) {
                try { if (!guardProcess.HasExited) return; } catch { }
            }
            try {
                if (guardUnlockEvent != null) { try { guardUnlockEvent.Dispose(); } catch { } }
                string unlockName = @"Local\HealthyDisciplineDiary.Unlock." + currentPid + "." + Guid.NewGuid().ToString("N");
                guardUnlockEvent = new EventWaitHandle(false, EventResetMode.ManualReset, unlockName);
                string runtimeExe = RuntimeExeFor(db.Root);
                string exe = File.Exists(runtimeExe) ? runtimeExe : Assembly.GetExecutingAssembly().Location;
                string guardArgs = "--guard " + currentPid + " \"" + unlockName + "\" \"" + db.Root.TrimEnd('\\') + "\"";
                var psi = new ProcessStartInfo(exe, guardArgs) {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetDirectoryName(exe) ?? Environment.CurrentDirectory
                };
                var proc = Process.Start(psi);
                guardProcess = proc;
                if (proc != null) {
                    var watched = proc;
                    ThreadPool.QueueUserWorkItem(_ => {
                        try { watched.WaitForExit(); } catch { }
                        bool trigger = false;
                        lock (guardSync) {
                            if (guardArmed && !exiting && !sessionEnding && ReferenceEquals(guardProcess, watched)) {
                                guardProcess = null;
                                trigger = true;
                            }
                        }
                        if (trigger && !Guard.IsSystemShuttingDown() && !IsTodayDone()) {
                            Guard.TriggerSystemShutdown();
                        }
                    });
                }
            } catch { }
        }
    }

    void DisarmGuard() {
        EventWaitHandle ev;
        Process proc;
        lock (guardSync) {
            guardArmed = false;
            ev = guardUnlockEvent;
            guardUnlockEvent = null;
            proc = guardProcess;
            guardProcess = null;
            if (ev != null) {
                try { ev.Set(); } catch { }
            }
        }
        if (proc != null) {
            try {
                if (!proc.HasExited && !proc.WaitForExit(350)) {
                    try { proc.Kill(); } catch { }
                }
            } catch { }
            try { proc.Dispose(); } catch { }
        }
        if (ev != null) {
            try { ev.Dispose(); } catch { }
        }
    }

    static IntPtr keyboardHook = IntPtr.Zero;
    static Main hookOwner;
    static readonly Native.LowLevelKeyboardProc keyboardProc = KeyboardHookCallback;

    static void InstallKeyboardHook(Main owner) {
        hookOwner = owner;
        if (keyboardHook != IntPtr.Zero) return;
        using (var proc = Process.GetCurrentProcess())
        using (var mod = proc.MainModule) {
            IntPtr hMod = mod != null ? Native.GetModuleHandle(mod.ModuleName) : IntPtr.Zero;
            keyboardHook = Native.SetWindowsHookEx(13, keyboardProc, hMod, 0);
        }
    }

    static void UninstallKeyboardHook() {
        hookOwner = null;
        if (keyboardHook != IntPtr.Zero) {
            try { Native.UnhookWindowsHookEx(keyboardHook); } catch { }
            keyboardHook = IntPtr.Zero;
        }
    }

    static IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam) {
        try {
            var owner = hookOwner;
            if (nCode >= 0 && owner != null && enforcedRun && !owner.exiting && !owner.sessionEnding) {
                int vk = Marshal.ReadInt32(lParam);
                int flags = Marshal.ReadInt32(lParam, 8);
                bool alt = (flags & 0x20) != 0 || (Native.GetAsyncKeyState(0x12) & 0x8000) != 0;
                bool ctrl = (Native.GetAsyncKeyState(0x11) & 0x8000) != 0;

                // Block Left/Right Windows keys and Apps menu key
                if (vk == 0x5B || vk == 0x5C || vk == 0x5D) return (IntPtr)1;

                // Block Alt+Tab, Alt+Esc, Alt+Space (background switching / window menu)
                if (alt && (vk == 0x09 || vk == 0x1B || vk == 0x20)) return (IntPtr)1;

                // Block Ctrl+Esc (Start Menu) and Ctrl+Shift+Esc (Task Manager shortcut)
                if (ctrl && vk == 0x1B) return (IntPtr)1;

                // Block dedicated browser / app-launcher media keys
                if ((vk >= 0xA6 && vk <= 0xAC) || (vk >= 0xB4 && vk <= 0xB7)) return (IntPtr)1;

                // Handle Alt+F4: block when today's diary is incomplete; allow clean close when complete
                if (alt && vk == 0x73) {
                    int msg = wParam.ToInt32();
                    if (msg == 0x0100 || msg == 0x0104) {
                        owner.Dispatcher.BeginInvoke(new Action(() => {
                            if (owner.CanCloseWithAutoSave()) owner.ExitNow();
                            else owner.AskLeave();
                        }));
                    }
                    return (IntPtr)1;
                }
            }
        } catch { }
        return Native.CallNextHookEx(keyboardHook, nCode, wParam, lParam);
    }
}

public static class Guard {
    public static bool IsSystemShuttingDown() {
        try { return Native.GetSystemMetrics(0x2000) != 0; } catch { return false; }
    }

    public static bool ShouldShutdown(string dataRoot, bool unlockedSignal, bool systemShuttingDown) {
        if (unlockedSignal || systemShuttingDown) return false;
        try {
            if (!string.IsNullOrWhiteSpace(dataRoot) && Directory.Exists(dataRoot)) {
                var lib = new Library(dataRoot);
                if (lib.Done(DateTime.Today)) return false;
            }
        } catch { }
        return true;
    }

    public static int Run(string[] args) {
        try {
            int mainPid = int.Parse(args[1]);
            string unlockName = args[2];
            string dataRoot = args[3];

            EventWaitHandle unlockEvent = null;
            try { unlockEvent = EventWaitHandle.OpenExisting(unlockName); } catch { }

            Process mainProc = null;
            try { mainProc = Process.GetProcessById(mainPid); } catch { }

            bool unlocked = false;
            if (mainProc != null) {
                if (unlockEvent != null) {
                    try {
                        var procWait = new ManualResetEvent(false) {
                            SafeWaitHandle = new SafeWaitHandle(mainProc.Handle, false)
                        };
                        int idx = WaitHandle.WaitAny(new WaitHandle[] { unlockEvent, procWait });
                        unlocked = idx == 0 || unlockEvent.WaitOne(0);
                    } catch {
                        try { mainProc.WaitForExit(); } catch { }
                        try { unlocked = unlockEvent.WaitOne(0); } catch { }
                    }
                } else {
                    try { mainProc.WaitForExit(); } catch { }
                }
            } else if (unlockEvent != null) {
                try { unlocked = unlockEvent.WaitOne(0); } catch { }
            }

            if (!unlocked && unlockEvent != null) {
                try { unlocked = unlockEvent.WaitOne(30); } catch { }
            }

            if (ShouldShutdown(dataRoot, unlocked, IsSystemShuttingDown())) {
                TriggerSystemShutdown();
            }
            return 0;
        } catch {
            return 1;
        }
    }

    public static void TriggerSystemShutdown() {
        EnableShutdownPrivilege();
        try {
            var p = Process.Start(new ProcessStartInfo("shutdown.exe", "/s /f /t 0") {
                UseShellExecute = false,
                CreateNoWindow = true
            });
            if (p == null) {
                Process.Start(new ProcessStartInfo("shutdown.exe", "/s /t 0") {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            }
        } catch { }
        try {
            // EWX_SHUTDOWN (0x1) | EWX_POWEROFF (0x8) | EWX_FORCEIFHUNG (0x10)
            Native.ExitWindowsEx(0x00000019, 0);
        } catch { }
    }

    static void EnableShutdownPrivilege() {
        try {
            IntPtr hToken;
            if (!Native.OpenProcessToken(Process.GetCurrentProcess().Handle, 0x0020 | 0x0008, out hToken)) return;
            try {
                Native.TOKEN_PRIVILEGES tp;
                tp.PrivilegeCount = 1;
                tp.Attributes = 0x00000002; // SE_PRIVILEGE_ENABLED
                if (Native.LookupPrivilegeValue(null, "SeShutdownPrivilege", out tp.Luid)) {
                    Native.AdjustTokenPrivileges(hToken, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero);
                }
            } finally {
                Native.CloseHandle(hToken);
            }
        } catch { }
    }
}

static class Native {
    public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    public const uint SWP_NOACTIVATE = 0x0010;
    public const uint SWP_FRAMECHANGED = 0x0020;
    public const uint SWP_SHOWWINDOW = 0x0040;

    public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct LUID {
        public uint LowPart;
        public int HighPart;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct TOKEN_PRIVILEGES {
        public uint PrivilegeCount;
        public LUID Luid;
        public uint Attributes;
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern short GetAsyncKeyState(int vKey);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
    public static extern IntPtr GetModuleHandle(string lpModuleName);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("kernel32.dll")]
    public static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, [MarshalAs(UnmanagedType.Bool)] bool fAttach);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool BringWindowToTop(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    public static extern int GetSystemMetrics(int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool ExitWindowsEx(uint uFlags, uint dwReason);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool OpenProcessToken(IntPtr ProcessHandle, uint DesiredAccess, out IntPtr TokenHandle);

    [DllImport("advapi32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool LookupPrivilegeValue(string lpSystemName, string lpName, out LUID lpLuid);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool AdjustTokenPrivileges(IntPtr TokenHandle, [MarshalAs(UnmanagedType.Bool)] bool DisableAllPrivileges,
        ref TOKEN_PRIVILEGES NewState, uint BufferLength, IntPtr PreviousState, IntPtr ReturnLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool CloseHandle(IntPtr hObject);
}
}
