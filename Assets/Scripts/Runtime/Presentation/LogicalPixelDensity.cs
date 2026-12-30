using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace YunaLegend.Presentation
{
    /// <summary>Converts rendering pixels to logical UI pixels, including native macOS Retina windows.</summary>
    public static class LogicalPixelDensity
    {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        [DllImport("/usr/lib/libobjc.A.dylib")]
        private static extern IntPtr objc_getClass(string name);
        [DllImport("/usr/lib/libobjc.A.dylib")]
        private static extern IntPtr sel_registerName(string name);
        [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
        private static extern IntPtr Send(IntPtr receiver, IntPtr selector);
        [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
        private static extern double SendDouble(IntPtr receiver, IntPtr selector);
        [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
        private static extern ulong SendCount(IntPtr receiver, IntPtr selector);
        [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
        private static extern IntPtr SendAtIndex(IntPtr receiver, IntPtr selector, ulong index);
#endif
        public static float Resolve(bool mobile, Vector2 pixels)
        {
            if (mobile)
            {
                return Mathf.Max(1f, Mathf.Min(pixels.x, pixels.y) / 390f);
            }
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            // Query the player's own window, so moving between Retina and external
            // displays updates the conversion. Screen.dpi is not a backing scale.
            IntPtr application = Send(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
            IntPtr window = Send(application, sel_registerName("mainWindow"));
            if (window == IntPtr.Zero)
            {
                window = Send(application, sel_registerName("keyWindow"));
            }
            // A player launched directly may have no key/main window. Its
            // NSApplication windows still contain the rendering window.
            if (window == IntPtr.Zero)
            {
                IntPtr windows = Send(application, sel_registerName("windows"));
                if (SendCount(windows, sel_registerName("count")) > 0)
                {
                    window = SendAtIndex(windows, sel_registerName("objectAtIndex:"), 0);
                }
            }
            if (window != IntPtr.Zero)
            {
                return Mathf.Max(1f, (float)SendDouble(window, sel_registerName("backingScaleFactor")));
            }
            IntPtr screen = Send(objc_getClass("NSScreen"), sel_registerName("mainScreen"));
            if (screen != IntPtr.Zero)
            {
                return Mathf.Max(1f, (float)SendDouble(screen, sel_registerName("backingScaleFactor")));
            }
#endif
            return 1f;
        }
    }
}
