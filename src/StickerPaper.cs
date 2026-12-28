using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using static HealthyDiary.Art;
using H = System.Windows.HorizontalAlignment;
using V = System.Windows.VerticalAlignment;

namespace HealthyDiary {
public partial class Main {
    public const double StickerW = 96.0;
    public const double StickerH = 88.0;
    public const double PaperLineH = 36.0;

    ScrollViewer stickerScroll;
    Grid stickerSurface;
    Grid editorAreaHost;
    Brush nativeRuledBrush;
    Canvas stickerCanvas;
    StickerWrapView wrapView;
    TextBlock nativePromptText;
    DispatcherTimer caretTimer;

    internal StickerWrapView ActiveWrapView { get { return wrapView; } }

    void AttachStickerPaper(Grid area, TextBlock promptText, Brush ruledBrush) {
        editorAreaHost = area;
        nativeRuledBrush = ruledBrush;
        nativePromptText = promptText;
        EnsureCaretTimer();

        stickerSurface = GridOf();
        stickerSurface.Background = Brushes.Transparent;

        wrapView = new StickerWrapView(this);
        Add(stickerSurface, wrapView);

        stickerCanvas = new Canvas { Background = null, IsHitTestVisible = true };
        Add(stickerSurface, stickerCanvas);

        stickerScroll = new ScrollViewer {
            Content = stickerSurface,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
            Visibility = Visibility.Collapsed
        };
        // Insert before the "换个问题" inspire button so inspire stays clickable on top
        int insertAt = Math.Max(0, area.Children.Count - 1);
        area.Children.Insert(insertAt, stickerScroll);

        area.SizeChanged += (s, e) => {
            if (entry != null && entry.Stickers.Count > 0) {
                SyncStickerCanvasPositions();
                UpdateWrappedSurfaceHeight();
            }
        };

        body.TextChanged += (s, e) => {
            if (wrapView != null && entry != null && entry.Stickers.Count > 0) {
                wrapView.ResetCaretBlink();
                UpdateWrappedSurfaceHeight();
                wrapView.EnsureCaretInView(stickerScroll);
            }
        };
        body.SelectionChanged += (s, e) => {
            if (wrapView != null && entry != null && entry.Stickers.Count > 0) {
                wrapView.ResetCaretBlink();
                wrapView.InvalidateVisual();
                wrapView.EnsureCaretInView(stickerScroll);
            }
        };
        body.GotKeyboardFocus += (s, e) => {
            if (wrapView != null) { wrapView.ResetCaretBlink(); wrapView.InvalidateVisual(); }
        };
        body.LostKeyboardFocus += (s, e) => {
            if (wrapView != null) wrapView.InvalidateVisual();
        };
        body.PreviewKeyDown += OnWrappedBodyPreviewKeyDown;

        RefreshStickerMode(false);
    }

    void EnsureCaretTimer() {
        if (caretTimer != null) return;
        caretTimer = Timer(530, () => {
            if (wrapView != null && entry != null && entry.Stickers.Count > 0 && body != null && body.IsKeyboardFocused) {
                wrapView.ToggleCaretBlink();
            }
        });
        caretTimer.Start();
        Closed += (s, e) => { if (caretTimer != null) caretTimer.Stop(); };
    }

    void OnWrappedBodyPreviewKeyDown(object sender, KeyEventArgs e) {
        if (entry == null || entry.Stickers.Count == 0 || wrapView == null || body == null) return;
        bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        if (ctrl) return;

        if (e.Key == Key.Up || e.Key == Key.Down) {
            int target = wrapView.MoveCaretVertical(body.CaretIndex, e.Key == Key.Up ? -1 : 1);
            MoveBodyCaret(target, shift);
            e.Handled = true;
        } else if (e.Key == Key.Home || e.Key == Key.End) {
            int target = wrapView.MoveCaretLineEdge(body.CaretIndex, e.Key == Key.Home);
            MoveBodyCaret(target, shift);
            e.Handled = true;
        }
    }

    void MoveBodyCaret(int newIndex, bool extendSelection) {
        newIndex = Math.Max(0, Math.Min((body.Text ?? "").Length, newIndex));
        if (!extendSelection) {
            body.Select(newIndex, 0);
        } else {
            int anchor = body.SelectionLength == 0
                ? body.CaretIndex
                : (body.CaretIndex == body.SelectionStart ? body.SelectionStart + body.SelectionLength : body.SelectionStart);
            int start = Math.Min(anchor, newIndex);
            body.Select(start, Math.Abs(newIndex - anchor));
        }
        wrapView.ResetCaretBlink();
        wrapView.InvalidateVisual();
        wrapView.EnsureCaretInView(stickerScroll);
    }

    internal void EnsureStickerLayoutList(double availWidth, double scrollTop) {
        if (entry == null) return;
        if (entry.StickerLayout == null) entry.StickerLayout = new List<StickerPos>();
        while (entry.StickerLayout.Count > entry.Stickers.Count) {
            entry.StickerLayout.RemoveAt(entry.StickerLayout.Count - 1);
        }
        while (entry.StickerLayout.Count < entry.Stickers.Count) {
            int ix = entry.StickerLayout.Count;
            double x = availWidth > 220
                ? Math.Max(16, availWidth - StickerW - 28 - (ix % 3) * 34)
                : -1;
            double y = Math.Max(4, scrollTop + 10 + (ix % 4) * PaperLineH);
            entry.StickerLayout.Add(new StickerPos { X = Math.Round(x, 1), Y = Math.Round(y, 1) });
        }
        if (availWidth > 220) {
            double maxX = Math.Max(0, availWidth - StickerW);
            for (int i = 0; i < entry.StickerLayout.Count; i++) {
                var p = entry.StickerLayout[i];
                if (p == null) { p = new StickerPos(); entry.StickerLayout[i] = p; }
                if (p.X < 0) p.X = Math.Round(Math.Max(16, Math.Min(maxX, availWidth * 0.58 - (i % 3) * 28)), 1);
                if (p.Y < 0) p.Y = Math.Round((i % 4) * PaperLineH + 8.0, 1);
            }
        }
    }

    internal List<Rect> GetStickerObstacleRects(double availWidth) {
        var list = new List<Rect>();
        if (entry == null || entry.Stickers.Count == 0) return list;
        EnsureStickerLayoutList(availWidth, 0);
        double maxX = Math.Max(0, availWidth - StickerW);
        for (int i = 0; i < entry.Stickers.Count; i++) {
            var p = entry.StickerLayout[i];
            double sx = p.X < 0 ? Math.Max(16, availWidth * 0.58) : Math.Max(0, Math.Min(maxX, p.X));
            double sy = Math.Max(0, p.Y);
            list.Add(new Rect(sx - 10, sy - 4, StickerW + 20, StickerH + 8));
        }
        return list;
    }

    internal void RefreshStickerMode(bool focusBody) {
        if (body == null || stickerScroll == null || entry == null) return;
        bool hasStickers = entry.Stickers.Count > 0;
        double w = stickerSurface.ActualWidth > 100 ? stickerSurface.ActualWidth : body.ActualWidth;
        double top = stickerScroll.VerticalOffset;
        EnsureStickerLayoutList(w, top);

        if (!hasStickers) {
            stickerScroll.Visibility = Visibility.Collapsed;
            stickerCanvas.Children.Clear();
            if (editorAreaHost != null && nativeRuledBrush != null) editorAreaHost.Background = nativeRuledBrush;
            body.Opacity = 1;
            body.IsHitTestVisible = true;
            if (nativePromptText != null) {
                nativePromptText.Visibility = body.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
        } else {
            if (editorAreaHost != null) editorAreaHost.Background = Brushes.Transparent;
            body.Opacity = 0;
            body.IsHitTestVisible = false;
            if (nativePromptText != null) nativePromptText.Visibility = Visibility.Collapsed;
            stickerScroll.Visibility = Visibility.Visible;
            RebuildStickerWidgets();
            UpdateWrappedSurfaceHeight();
        }
        if (focusBody) body.Focus();
    }

    void SyncStickerCanvasPositions() {
        if (stickerCanvas == null || entry == null) return;
        double w = stickerSurface.ActualWidth > 100 ? stickerSurface.ActualWidth : body.ActualWidth;
        EnsureStickerLayoutList(w, 0);
        double maxX = w > StickerW ? w - StickerW : 9999;
        for (int i = 0; i < stickerCanvas.Children.Count && i < entry.StickerLayout.Count; i++) {
            var el = stickerCanvas.Children[i];
            var p = entry.StickerLayout[i];
            double cx = Math.Max(0, Math.Min(maxX, p.X < 0 ? 280 : p.X));
            double cy = Math.Max(0, p.Y);
            Canvas.SetLeft(el, cx);
            Canvas.SetTop(el, cy);
        }
    }

    void UpdateWrappedSurfaceHeight() {
        if (wrapView == null || stickerSurface == null || entry == null || entry.Stickers.Count == 0) return;
        double w = stickerSurface.ActualWidth > 80
            ? stickerSurface.ActualWidth
            : (stickerScroll.ActualWidth > 80 ? stickerScroll.ActualWidth : (body.ActualWidth > 80 ? body.ActualWidth : 660));
        double textH = wrapView.RebuildLayout(w);
        double maxStickerBottom = 0;
        EnsureStickerLayoutList(w, 0);
        for (int i = 0; i < entry.StickerLayout.Count; i++) {
            maxStickerBottom = Math.Max(maxStickerBottom, Math.Max(0, entry.StickerLayout[i].Y) + StickerH + 18);
        }
        double minViewport = stickerScroll.ActualHeight > 40 ? stickerScroll.ActualHeight : 260;
        double totalH = Math.Max(minViewport, Math.Max(textH + PaperLineH, maxStickerBottom));
        wrapView.Height = totalH;
        stickerCanvas.Height = totalH;
        stickerSurface.MinHeight = totalH;
        wrapView.InvalidateVisual();
    }

    void RebuildStickerWidgets() {
        stickerCanvas.Children.Clear();
        if (entry == null || entry.Stickers.Count == 0) return;
        double w = stickerSurface.ActualWidth > 100 ? stickerSurface.ActualWidth : (body.ActualWidth > 100 ? body.ActualWidth : 660);
        EnsureStickerLayoutList(w, stickerScroll != null ? stickerScroll.VerticalOffset : 0);

        for (int i = 0; i < entry.Stickers.Count; i++) {
            int ix = i;
            int stickerId = entry.Stickers[i];
            var card = new Grid {
                Width = StickerW,
                Height = StickerH,
                Background = Brushes.Transparent,
                Cursor = Cursors.SizeAll,
                ToolTip = "按住可自由拖动（文字会自动让路），双击查看大图"
            };
            var frame = new Border {
                CornerRadius = new CornerRadius(13),
                BorderBrush = B("#00E59FB2"),
                BorderThickness = new Thickness(1.5),
                Background = B("#00FFFFFF")
            };
            card.Children.Add(frame);
            card.Children.Add(Align(Img(Sticker(stickerId), 86, 78)));

            var delBtn = Align(Btn(Art.Icon("close", 10.5, Ink, null, 2.4), () => {
                if (ix >= 0 && ix < entry.Stickers.Count) {
                    entry.Stickers.RemoveAt(ix);
                    if (entry.StickerLayout != null && ix < entry.StickerLayout.Count) entry.StickerLayout.RemoveAt(ix);
                    RefreshStickerMode(true);
                    MediaChanged();
                }
            }, 21, 21, Paper, BorderColor, Blush, 11, "移除贴纸"), H.Right, V.Top);
            delBtn.Margin = new Thickness(0, -3, -3, 0);
            delBtn.Visibility = Visibility.Collapsed;
            card.Children.Add(delBtn);

            bool dragging = false, moved = false;
            Point dragStart = new Point();
            double startX = 0, startY = 0;

            Action<bool> setHover = active => {
                frame.BorderBrush = B(active ? "#E59FB2" : "#00E59FB2");
                frame.Background = B(active ? "#48FFFFFF" : "#00FFFFFF");
                delBtn.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            };

            card.MouseEnter += (s, e) => setHover(true);
            card.MouseLeave += (s, e) => { if (!dragging) setHover(false); };

            card.MouseLeftButtonDown += (s, e) => {
                if (delBtn.IsMouseOver) return;
                if (e.ClickCount == 2) {
                    e.Handled = true;
                    ShowBox("装饰贴纸", Align(Img(Sticker(stickerId), 251, 250)), 344);
                    return;
                }
                dragging = true;
                moved = false;
                setHover(true);
                Panel.SetZIndex(card, 50);
                dragStart = e.GetPosition(stickerSurface);
                startX = Canvas.GetLeft(card);
                if (double.IsNaN(startX)) startX = Math.Max(0, entry.StickerLayout[ix].X);
                startY = Canvas.GetTop(card);
                if (double.IsNaN(startY)) startY = Math.Max(0, entry.StickerLayout[ix].Y);
                card.CaptureMouse();
                e.Handled = true;
            };

            card.MouseMove += (s, e) => {
                if (!dragging) return;
                Point cur = e.GetPosition(stickerSurface);
                double dx = cur.X - dragStart.X, dy = cur.Y - dragStart.Y;
                if (!moved && Math.Abs(dx) < 2 && Math.Abs(dy) < 2) return;
                moved = true;
                double surfW = stickerSurface.ActualWidth > StickerW ? stickerSurface.ActualWidth : 660;
                double nx = Math.Max(0, Math.Min(Math.Max(0, surfW - StickerW), startX + dx));
                double maxTextY = wrapView != null ? wrapView.LastTextBottom + PaperLineH * 4 : 1200;
                double maxScrollY = Math.Max(stickerScroll.ActualHeight, maxTextY);
                double ny = Math.Max(0, Math.Min(Math.Max(0, maxScrollY - StickerH * 0.3), startY + dy));

                entry.StickerLayout[ix].X = Math.Round(nx, 1);
                entry.StickerLayout[ix].Y = Math.Round(ny, 1);
                Canvas.SetLeft(card, nx);
                Canvas.SetTop(card, ny);
                UpdateWrappedSurfaceHeight();
                e.Handled = true;
            };

            card.MouseLeftButtonUp += (s, e) => {
                if (!dragging) return;
                dragging = false;
                Panel.SetZIndex(card, 1);
                card.ReleaseMouseCapture();
                if (!card.IsMouseOver) setHover(false);
                if (moved) Changed();
                body.Focus();
                e.Handled = true;
            };

            var pos = entry.StickerLayout[i];
            double maxInitX = w > StickerW ? w - StickerW : 9999;
            Canvas.SetLeft(card, Math.Max(0, Math.Min(maxInitX, pos.X < 0 ? 280 : pos.X)));
            Canvas.SetTop(card, Math.Max(0, pos.Y));
            stickerCanvas.Children.Add(card);
        }
    }

    internal string CurrentPromptText() {
        return prompts[question];
    }
}

internal class PlacedTextSegment {
    public int Row;
    public double X;
    public double MaxWidth;
    public double UsedWidth;
    public int StartIndex;
    public int Length;
    public bool EndsWithNewline;
    public int NextIndex;
    public Rect Bounds {
        get { return new Rect(X, Row * Main.PaperLineH, UsedWidth, Main.PaperLineH); }
    }
}

internal class StickerWrapView : FrameworkElement {
    readonly Main owner;
    readonly List<PlacedTextSegment> segments = new List<PlacedTextSegment>();
    readonly Dictionary<int, double> widthCache = new Dictionary<int, double>();
    int cachedFontSize;
    double cachedDpi = 1.0;
    bool caretBlinkOn = true;
    bool selecting;
    int selectAnchor;
    double lastWidth;
    public double LastTextBottom { get; private set; }

    public IList<PlacedTextSegment> Segments { get { return segments; } }

    public StickerWrapView(Main owner) {
        this.owner = owner;
        Cursor = Cursors.IBeam;
        Focusable = false;
    }

    public void ToggleCaretBlink() {
        caretBlinkOn = !caretBlinkOn;
        InvalidateVisual();
    }

    public void ResetCaretBlink() {
        caretBlinkOn = true;
    }

    double GetDpi() {
        try {
            var d = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            return d > 0 ? d : 1.0;
        } catch { return 1.0; }
    }

    Typeface GetTypeface() {
        return new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    }

    double MeasureUnit(string text, int index, int len, int fontSize, double dpi, Typeface tf) {
        if (cachedFontSize != fontSize || Math.Abs(cachedDpi - dpi) > 0.01) {
            widthCache.Clear();
            cachedFontSize = fontSize;
            cachedDpi = dpi;
        }
        int code = len == 2 ? char.ConvertToUtf32(text, index) : text[index];
        double w;
        if (!widthCache.TryGetValue(code, out w)) {
            string s = text.Substring(index, len);
            var ft = new FormattedText(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tf, fontSize, Brushes.Black, dpi);
            w = ft.WidthIncludingTrailingWhitespace;
            widthCache[code] = w;
        }
        return w;
    }

    double MeasureSliceExact(string slice, int fontSize, double dpi, Typeface tf) {
        if (string.IsNullOrEmpty(slice)) return 0;
        var ft = new FormattedText(slice, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tf, fontSize, Brushes.Black, dpi);
        return ft.WidthIncludingTrailingWhitespace;
    }

    static List<Rect> GetRowAvailableIntervals(int row, double width, List<Rect> obstacles, double minSegWidth) {
        double y0 = row * Main.PaperLineH + 5.0;
        double y1 = (row + 1) * Main.PaperLineH - 5.0;
        var spans = new List<Point> { new Point(2.0, Math.Max(2.0, width - 2.0)) };
        for (int i = 0; i < obstacles.Count; i++) {
            Rect obs = obstacles[i];
            if (obs.Bottom <= y0 || obs.Top >= y1) continue;
            var next = new List<Point>();
            for (int j = 0; j < spans.Count; j++) {
                double a = spans[j].X, b = spans[j].Y;
                if (obs.Right <= a || obs.Left >= b) {
                    next.Add(spans[j]);
                } else {
                    if (obs.Left > a) next.Add(new Point(a, obs.Left));
                    if (obs.Right < b) next.Add(new Point(obs.Right, b));
                }
            }
            spans = next;
            if (spans.Count == 0) break;
        }
        var result = new List<Rect>();
        for (int i = 0; i < spans.Count; i++) {
            double len = spans[i].Y - spans[i].X;
            if (len >= minSegWidth) result.Add(new Rect(spans[i].X, row * Main.PaperLineH, len, Main.PaperLineH));
        }
        return result;
    }

    public double RebuildLayout(double width) {
        segments.Clear();
        if (width < 80) width = 640;
        lastWidth = width;
        var body = owner. EditorBodyForWrap();
        string text = body != null ? (body.Text ?? "") : "";
        int fontSize = owner.EditorFontSizeForWrap();
        double dpi = GetDpi();
        var tf = GetTypeface();
        var obstacles = owner.GetStickerObstacleRects(width);
        double minSeg = fontSize * 1.65;

        int maxGuardRow = 4000;
        if (text.Length == 0) {
            int r = 0;
            while (r < maxGuardRow) {
                var avail = GetRowAvailableIntervals(r, width, obstacles, minSeg);
                if (avail.Count > 0) {
                    segments.Add(new PlacedTextSegment {
                        Row = r, X = avail[0].X, MaxWidth = avail[0].Width, UsedWidth = 0,
                        StartIndex = 0, Length = 0, EndsWithNewline = false, NextIndex = 0
                    });
                    break;
                }
                r++;
            }
            LastTextBottom = (segments.Count > 0 ? segments[0].Row + 1 : 1) * Main.PaperLineH;
            return LastTextBottom;
        }

        int pos = 0;
        int row = 0;
        while (pos < text.Length && row < maxGuardRow) {
            var avail = GetRowAvailableIntervals(row, width, obstacles, minSeg);
            if (avail.Count == 0) {
                row++;
                continue;
            }
            for (int s = 0; s < avail.Count && pos < text.Length; s++) {
                Rect slot = avail[s];
                if (text[pos] == '\r' || text[pos] == '\n') {
                    int nl = (text[pos] == '\r' && pos + 1 < text.Length && text[pos + 1] == '\n') ? 2 : 1;
                    segments.Add(new PlacedTextSegment {
                        Row = row, X = slot.X, MaxWidth = slot.Width, UsedWidth = 0,
                        StartIndex = pos, Length = 0, EndsWithNewline = true, NextIndex = pos + nl
                    });
                    pos += nl;
                    break;
                }
                int start = pos, cur = pos;
                double w = 0;
                while (cur < text.Length && text[cur] != '\r' && text[cur] != '\n') {
                    int cl = char.IsSurrogatePair(text, cur) ? 2 : 1;
                    double cw = MeasureUnit(text, cur, cl, fontSize, dpi, tf);
                    if (w + cw > slot.Width && cur > start) break;
                    w += cw;
                    cur += cl;
                }
                bool hitNewline = cur < text.Length && (text[cur] == '\r' || text[cur] == '\n');
                int nlLen = hitNewline ? ((text[cur] == '\r' && cur + 1 < text.Length && text[cur + 1] == '\n') ? 2 : 1) : 0;
                segments.Add(new PlacedTextSegment {
                    Row = row, X = slot.X, MaxWidth = slot.Width, UsedWidth = w,
                    StartIndex = start, Length = cur - start, EndsWithNewline = hitNewline, NextIndex = cur + nlLen
                });
                pos = cur + nlLen;
                if (hitNewline) break;
            }
            row++;
        }

        if (segments.Count > 0 && segments[segments.Count - 1].EndsWithNewline) {
            while (row < maxGuardRow) {
                var avail = GetRowAvailableIntervals(row, width, obstacles, minSeg);
                if (avail.Count > 0) {
                    segments.Add(new PlacedTextSegment {
                        Row = row, X = avail[0].X, MaxWidth = avail[0].Width, UsedWidth = 0,
                        StartIndex = text.Length, Length = 0, EndsWithNewline = false, NextIndex = text.Length
                    });
                    break;
                }
                row++;
            }
        }

        int lastRow = segments.Count > 0 ? segments[segments.Count - 1].Row : 0;
        LastTextBottom = (lastRow + 1) * Main.PaperLineH;
        return LastTextBottom;
    }

    protected override Size ArrangeOverride(Size finalSize) {
        if (finalSize.Width > 0 && Math.Abs(finalSize.Width - lastWidth) > 0.5) {
            RebuildLayout(finalSize.Width);
        }
        return base.ArrangeOverride(finalSize);
    }

    protected override void OnRender(DrawingContext dc) {
        double w = RenderSize.Width > 40 ? RenderSize.Width : 640;
        double h = RenderSize.Height > 40 ? RenderSize.Height : 360;
        // Transparent background so mouse clicks anywhere on ruled paper hit-test this element
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));

        // Draw ruled dashed horizontal lines every 36px across the scrolled paper
        var rulePen = P("#ECDCD4", 1);
        for (double y = Main.PaperLineH - 0.5; y < h; y += Main.PaperLineH) {
            for (double x = 0.5; x < w; x += 8.0) {
                dc.DrawLine(rulePen, new Point(x, y), new Point(Math.Min(w, x + 4.0), y));
            }
        }

        RebuildLayout(w);

        var body = owner.EditorBodyForWrap();
        if (body == null) return;
        string text = body.Text ?? "";
        int fontSize = owner.EditorFontSizeForWrap();
        double dpi = GetDpi();
        var tf = GetTypeface();

        // Render wrapped placeholder prompt when body is empty
        if (text.Length == 0) {
            DrawPromptWrapped(dc, w, fontSize, dpi, tf);
        } else {
            // Draw selection highlight if any
            int selStart = body.SelectionStart;
            int selEnd = selStart + body.SelectionLength;
            if (body.SelectionLength > 0) {
                var selBrush = B("#99FFB2CA");
                for (int i = 0; i < segments.Count; i++) {
                    var seg = segments[i];
                    int segEnd = seg.StartIndex + seg.Length;
                    int ov0 = Math.Max(selStart, seg.StartIndex);
                    int ov1 = Math.Min(selEnd, segEnd);
                    if (ov1 > ov0) {
                        double x0 = seg.X + MeasureSliceExact(text.Substring(seg.StartIndex, ov0 - seg.StartIndex), fontSize, dpi, tf);
                        double x1 = seg.X + MeasureSliceExact(text.Substring(seg.StartIndex, ov1 - seg.StartIndex), fontSize, dpi, tf);
                        dc.DrawRoundedRectangle(selBrush, null, new Rect(x0, seg.Row * Main.PaperLineH + 5, Math.Max(2, x1 - x0), Main.PaperLineH - 10), 3, 3);
                    }
                }
            }

            // Draw wrapped text slices
            var ink = B("#684633");
            for (int i = 0; i < segments.Count; i++) {
                var seg = segments[i];
                if (seg.Length <= 0) continue;
                string slice = text.Substring(seg.StartIndex, seg.Length);
                var ft = new FormattedText(slice, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tf, fontSize, ink, dpi);
                double ty = seg.Row * Main.PaperLineH + (Main.PaperLineH - ft.Height) * 0.5;
                dc.DrawText(ft, new Point(seg.X, ty));
            }
        }

        // Draw blinking caret
        if (body.IsKeyboardFocused && caretBlinkOn && body.SelectionLength == 0) {
            Point cp = GetCaretPoint(body.CaretIndex, text, fontSize, dpi, tf);
            double ch = fontSize + 6;
            double cy = cp.Y + (Main.PaperLineH - ch) * 0.5;
            dc.DrawRectangle(B("#BE506B"), null, new Rect(cp.X, cy, 2.0, ch));
        }
    }

    void DrawPromptWrapped(DrawingContext dc, double width, int fontSize, double dpi, Typeface tf) {
        string prompt = owner.CurrentPromptText() ?? "";
        if (prompt.Length == 0) return;
        double usableW = Math.Max(120, width - 108); // Leave room on top-right for "换个问题" button on row 0
        var obstacles = owner.GetStickerObstacleRects(width);
        var brush = B("#B59E91");
        int pos = 0, row = 0;
        while (pos < prompt.Length && row < 8) {
            double rowW = row == 0 ? usableW : width;
            var avail = GetRowAvailableIntervals(row, rowW, obstacles, fontSize * 1.65);
            if (avail.Count == 0) { row++; continue; }
            for (int s = 0; s < avail.Count && pos < prompt.Length; s++) {
                Rect slot = avail[s];
                int start = pos, cur = pos;
                double w = 0;
                while (cur < prompt.Length) {
                    int cl = char.IsSurrogatePair(prompt, cur) ? 2 : 1;
                    double cw = MeasureUnit(prompt, cur, cl, fontSize, dpi, tf);
                    if (w + cw > slot.Width && cur > start) break;
                    w += cw; cur += cl;
                }
                string slice = prompt.Substring(start, cur - start);
                var ft = new FormattedText(slice, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tf, fontSize, brush, dpi);
                dc.DrawText(ft, new Point(slot.X, row * Main.PaperLineH + (Main.PaperLineH - ft.Height) * 0.5));
                pos = cur;
            }
            row++;
        }
    }

    Point GetCaretPoint(int caretIndex, string text, int fontSize, double dpi, Typeface tf) {
        if (segments.Count == 0) return new Point(2, 0);
        caretIndex = Math.Max(0, Math.Min(text.Length, caretIndex));
        for (int i = 0; i < segments.Count; i++) {
            var seg = segments[i];
            int segEnd = seg.StartIndex + seg.Length;
            bool isLast = i == segments.Count - 1;
            if (caretIndex >= seg.StartIndex && (caretIndex < segEnd || (caretIndex == segEnd && (seg.EndsWithNewline || isLast)))) {
                double dx = MeasureSliceExact(text.Substring(seg.StartIndex, caretIndex - seg.StartIndex), fontSize, dpi, tf);
                return new Point(seg.X + dx, seg.Row * Main.PaperLineH);
            }
        }
        var tail = segments[segments.Count - 1];
        double tailDx = MeasureSliceExact(text.Substring(tail.StartIndex, tail.Length), fontSize, dpi, tf);
        return new Point(tail.X + tailDx, tail.Row * Main.PaperLineH);
    }

    public void EnsureCaretInView(ScrollViewer sv) {
        if (sv == null) return;
        var body = owner.EditorBodyForWrap();
        if (body == null) return;
        Point cp = GetCaretPoint(body.CaretIndex, body.Text ?? "", owner.EditorFontSizeForWrap(), GetDpi(), GetTypeface());
        if (cp.Y < sv.VerticalOffset) {
            sv.ScrollToVerticalOffset(Math.Max(0, cp.Y));
        } else if (cp.Y + Main.PaperLineH > sv.VerticalOffset + sv.ViewportHeight && sv.ViewportHeight > 0) {
            sv.ScrollToVerticalOffset(cp.Y + Main.PaperLineH - sv.ViewportHeight + 8);
        }
    }

    int HitTestIndex(Point pt) {
        var body = owner.EditorBodyForWrap();
        if (body == null || segments.Count == 0) return 0;
        string text = body.Text ?? "";
        if (text.Length == 0) return 0;
        int fontSize = owner.EditorFontSizeForWrap();
        double dpi = GetDpi();
        var tf = GetTypeface();

        int targetRow = Math.Max(0, (int)Math.Floor(pt.Y / Main.PaperLineH));
        // Find closest row that actually contains placed text segments
        PlacedTextSegment bestSeg = null;
        int bestRowDist = int.MaxValue;
        for (int i = 0; i < segments.Count; i++) {
            int rd = Math.Abs(segments[i].Row - targetRow);
            if (rd < bestRowDist) bestRowDist = rd;
        }
        double bestXDist = double.MaxValue;
        for (int i = 0; i < segments.Count; i++) {
            var seg = segments[i];
            if (Math.Abs(seg.Row - targetRow) != bestRowDist) continue;
            double segLeft = seg.X, segRight = seg.X + seg.UsedWidth;
            double xd = pt.X < segLeft ? (segLeft - pt.X) : (pt.X > segRight ? (pt.X - segRight) : 0);
            if (xd < bestXDist) {
                bestXDist = xd;
                bestSeg = seg;
            }
        }
        if (bestSeg == null) bestSeg = segments[segments.Count - 1];
        if (pt.X <= bestSeg.X || bestSeg.Length == 0) return bestSeg.StartIndex;

        double acc = 0;
        int cur = bestSeg.StartIndex;
        int end = bestSeg.StartIndex + bestSeg.Length;
        while (cur < end) {
            int cl = char.IsSurrogatePair(text, cur) ? 2 : 1;
            double cw = MeasureUnit(text, cur, cl, fontSize, dpi, tf);
            if (pt.X < bestSeg.X + acc + cw * 0.5) return cur;
            acc += cw;
            cur += cl;
        }
        return end;
    }

    public int MoveCaretVertical(int caretIndex, int rowDelta) {
        var body = owner.EditorBodyForWrap();
        if (body == null || segments.Count == 0) return caretIndex;
        string text = body.Text ?? "";
        Point cp = GetCaretPoint(caretIndex, text, owner.EditorFontSizeForWrap(), GetDpi(), GetTypeface());
        int curRow = (int)Math.Round(cp.Y / Main.PaperLineH);
        int nextRow = curRow + rowDelta;
        if (nextRow < 0) return 0;
        int maxRow = segments[segments.Count - 1].Row;
        if (nextRow > maxRow) return text.Length;
        // Advance in direction until hitting a row that has text segments
        while (nextRow >= 0 && nextRow <= maxRow && !segments.Any(s => s.Row == nextRow)) {
            nextRow += rowDelta;
        }
        if (nextRow < 0) return 0;
        if (nextRow > maxRow) return text.Length;
        return HitTestIndex(new Point(cp.X, nextRow * Main.PaperLineH + Main.PaperLineH * 0.5));
    }

    public int MoveCaretLineEdge(int caretIndex, bool toStart) {
        var body = owner.EditorBodyForWrap();
        if (body == null || segments.Count == 0) return caretIndex;
        string text = body.Text ?? "";
        Point cp = GetCaretPoint(caretIndex, text, owner.EditorFontSizeForWrap(), GetDpi(), GetTypeface());
        int curRow = (int)Math.Round(cp.Y / Main.PaperLineH);
        var rowSegs = segments.Where(s => s.Row == curRow).ToList();
        if (rowSegs.Count == 0) return caretIndex;
        return toStart ? rowSegs[0].StartIndex : (rowSegs[rowSegs.Count - 1].StartIndex + rowSegs[rowSegs.Count - 1].Length);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) {
        var body = owner.EditorBodyForWrap();
        if (body == null) return;
        body.Focus();
        int idx = HitTestIndex(e.GetPosition(this));
        if (e.ClickCount >= 2) {
            var seg = segments.FirstOrDefault(s => idx >= s.StartIndex && idx <= s.StartIndex + s.Length);
            if (seg != null) body.Select(seg.StartIndex, seg.Length);
            e.Handled = true;
            return;
        }
        selecting = true;
        selectAnchor = idx;
        body.Select(idx, 0);
        ResetCaretBlink();
        CaptureMouse();
        InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e) {
        if (!selecting) return;
        var body = owner.EditorBodyForWrap();
        if (body == null) return;
        int idx = HitTestIndex(e.GetPosition(this));
        int start = Math.Min(selectAnchor, idx);
        body.Select(start, Math.Abs(idx - selectAnchor));
        InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) {
        if (!selecting) return;
        selecting = false;
        ReleaseMouseCapture();
        e.Handled = true;
    }
}

public partial class Main {
    internal TextBox EditorBodyForWrap() { return body; }
    internal int EditorFontSizeForWrap() { return db != null && db.Options != null ? db.Options.TextSize : 18; }
}
}
