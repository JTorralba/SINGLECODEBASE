using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using AndroidX.Core.View;
using Microsoft.AspNetCore.Components.WebView.Maui;
using AndroidSpecific = Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific;

namespace A
{
    [Activity(Theme = "@style/SCB.SplashTheme", MainLauncher = true, WindowSoftInputMode = SoftInput.AdjustResize, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            // Must be registered before the BlazorWebView is created.
            BlazorWebViewHandler.BlazorWebViewMapper.AppendToMapping("LockViewport", (handler, view) =>
            {
                var webView = handler.PlatformView;
                webView.Settings.TextZoom = 100; // system font size can't inflate the bars
                webView.Settings.SetSupportZoom(false);
                webView.Settings.BuiltInZoomControls = false;
                webView.Settings.DisplayZoomControls = false;
                webView.OverScrollMode = OverScrollMode.Never;
            });

            base.OnCreate(savedInstanceState);

            // keep the bars black after the splash
            Window?.SetStatusBarColor(Android.Graphics.Color.Black);
            Window?.SetNavigationBarColor(Android.Graphics.Color.Black);

            // MAUI defaults to "Pan", which slides the whole page up when the keyboard opens.
            if (Microsoft.Maui.Controls.Application.Current is { } app)
            {
                AndroidSpecific.Application.SetWindowSoftInputModeAdjust(
                    app, AndroidSpecific.WindowSoftInputModeAdjust.Resize);
            }

            // Go edge-to-edge on every Android version. Otherwise Android itself shrinks
            // the window for the keyboard, which lifts the bottom bar.
            WindowCompat.SetDecorFitsSystemWindows(Window!, false);

            // Apply status bar, navigation bar and cutout insets natively,
            // so the WebView reports env(safe-area-inset-*) as 0 and the bars don't grow.
            var root = FindViewById(Android.Resource.Id.Content)!;
            root.SetBackgroundColor(Android.Graphics.Color.Black); // same as iOS
            ViewCompat.SetOnApplyWindowInsetsListener(root, new InsetsListener());
            ViewCompat.RequestApplyInsets(root);

            // Android 14 and older paint the system bars from the theme, so set them here.
            // Android 15+ draws them transparent, so the black root background shows through.
            if (!OperatingSystem.IsAndroidVersionAtLeast(35))
            {
                Window!.SetStatusBarColor(Android.Graphics.Color.Black);
                Window!.SetNavigationBarColor(Android.Graphics.Color.Black);
            }

            // Stop Android adding a grey tint behind the 3-button navigation bar.
            if (OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                Window!.NavigationBarContrastEnforced = false;
            }

            // White status/navigation bar icons on the black background.
            var bars = WindowCompat.GetInsetsController(Window!, Window!.DecorView);
            bars.AppearanceLightStatusBars = false;
            bars.AppearanceLightNavigationBars = false;
        }

        private sealed class InsetsListener : Java.Lang.Object, IOnApplyWindowInsetsListener
        {
            public WindowInsetsCompat? OnApplyWindowInsets(Android.Views.View? v, WindowInsetsCompat? insets)
            {
                if (v is null || insets is null) return insets;

                // The keyboard (Ime) is deliberately left out of the padding, so it
                // covers the bottom bar instead of pushing it up.
                var area = insets.GetInsets(
                    WindowInsetsCompat.Type.SystemBars() |
                    WindowInsetsCompat.Type.DisplayCutout())!;

                v.SetPadding(area.Left, area.Top, area.Right, area.Bottom);

                // Tell the page how much of it the keyboard covers, in CSS pixels.
                var ime = insets.GetInsets(WindowInsetsCompat.Type.Ime())!;
                var covered = (int)Math.Round(Math.Max(0, ime.Bottom - area.Bottom) / v.Resources!.DisplayMetrics!.Density);
                FindWebView(v)?.EvaluateJavascript(
                    $"document.documentElement.style.setProperty('--keyboard-height', '{covered}px');" +
                    "setTimeout(() => document.activeElement?.scrollIntoView({ block: 'nearest' }), 100);",
                    null);

                return WindowInsetsCompat.Consumed;
            }

            private static Android.Webkit.WebView? FindWebView(Android.Views.View? view)
            {
                if (view is Android.Webkit.WebView webView) return webView;

                if (view is ViewGroup group)
                {
                    for (var i = 0; i < group.ChildCount; i++)
                    {
                        if (FindWebView(group.GetChildAt(i)) is { } found) return found;
                    }
                }

                return null;
            }
        }
    }
}
