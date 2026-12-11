#if IOS
using CoreGraphics;
using Foundation;
using System.Runtime.InteropServices;
using UIKit;
using WebKit;
#endif

namespace SCB
{
    public partial class MainPage : ContentPage
    {
#if IOS
        private WKWebView? webView;

        // Kept in fields so the keyboard observers live as long as the page.
        private readonly NSObject keyboardChange;
        private readonly NSObject keyboardHide;
#endif

        public MainPage()
        {
            InitializeComponent();

#if IOS
            // SafeAreaEdges is "None", so MAUI never resizes the page for the keyboard.
            // Keep clear of the notch and home indicator here instead.
            Loaded += (_, _) => ApplySafeArea();
            SizeChanged += (_, _) => Dispatcher.Dispatch(ApplySafeArea);

            blazorWebView.BlazorWebViewInitialized += (_, e) =>
            {
                webView = e.WebView;
                HideKeyboardAccessoryBar();

                // Stop WKWebView from shifting the whole page when the keyboard opens.
                var center = NSNotificationCenter.DefaultCenter;
                center.RemoveObserver(webView, UIKeyboard.WillShowNotification, null);
                center.RemoveObserver(webView, UIKeyboard.WillHideNotification, null);
                center.RemoveObserver(webView, UIKeyboard.WillChangeFrameNotification, null);
                center.RemoveObserver(webView, UIKeyboard.DidChangeFrameNotification, null);

                // Safety net: the outer page must never scroll (.content scrolls on its own).
                webView.ScrollView.Scrolled += (sender, _) =>
                {
                    if (sender is UIScrollView scroll && scroll.ContentOffset.Y != 0)
                    {
                        scroll.ContentOffset = new CGPoint(scroll.ContentOffset.X, 0);
                    }
                };
            };

            keyboardChange = UIKeyboard.Notifications.ObserveWillChangeFrame((_, e) => SetKeyboardTop(e.FrameEnd.Y));
            keyboardHide = UIKeyboard.Notifications.ObserveWillHide((_, _) => SetKeyboardTop(null));
#endif
        }

#if IOS
        // WKWebView has no public setting for the bar above the keyboard (up, down, checkmark),
        // so replace the "inputAccessoryView" getter of its internal content view with one
        // that returns nothing.
        private delegate IntPtr AccessoryViewGetter(IntPtr self, IntPtr selector);

        private static readonly AccessoryViewGetter noAccessoryView = NoAccessoryView;

        [ObjCRuntime.MonoPInvokeCallback(typeof(AccessoryViewGetter))]
        private static IntPtr NoAccessoryView(IntPtr self, IntPtr selector) => IntPtr.Zero;

        [DllImport("/usr/lib/libobjc.dylib")]
        private static extern IntPtr class_replaceMethod(IntPtr cls, IntPtr selector, IntPtr implementation, string types);

        private static void HideKeyboardAccessoryBar()
        {
            IntPtr contentView = ObjCRuntime.Class.GetHandle("WKContentView");
            if (contentView == IntPtr.Zero) return;

            class_replaceMethod(
                contentView,
                ObjCRuntime.Selector.GetHandle("inputAccessoryView"),
                Marshal.GetFunctionPointerForDelegate(noAccessoryView),
                "@@:");
        }

        // The window's safe area covers the notch and home indicator, never the keyboard.
        private void ApplySafeArea()
        {
            if (Handler?.PlatformView is UIView { Window: { } window })
            {
                var area = window.SafeAreaInsets;
                Padding = new Thickness(area.Left, area.Top, area.Right, area.Bottom);
            }
        }

        // Tell the page how much of it the keyboard covers (points = CSS pixels).
        private void SetKeyboardTop(nfloat? keyboardTop)
        {
            if (webView is null) return;

            var bottom = webView.ConvertRectToView(webView.Bounds, null).Bottom;
            var covered = keyboardTop is { } top ? (int)Math.Round(Math.Max(0, (double)(bottom - top))) : 0;

            webView.EvaluateJavaScript(
                $"document.documentElement.style.setProperty('--keyboard-height', '{covered}px');" +
                "setTimeout(() => document.activeElement?.scrollIntoView({ block: 'nearest' }), 100);",
                null);
        }
#endif
    }
}