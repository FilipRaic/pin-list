#if !WINDOWS
using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace PinList;

/// <summary>
/// macOS: makes a widget window behave like a desktop widget. It stays on the desktop (Space) where it is, stays
/// where it is when "Show Desktop" or Mission Control moves the other windows aside, and isn't part of Cmd+` window
/// cycling. It doesn't join every Space: a full screen app is a Space of its own, and a widget on every Space was
/// drawn on top of full screen apps.
/// (The Dock icon and Cmd+Tab entry are left out by LSUIElement in the app's Info.plist, always.)
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Objective-C calls on a real NSWindow; only runs on a Mac.")]
static class MacNative
{
    const string ObjC = "/usr/lib/libobjc.A.dylib";

    [DllImport(ObjC)] static extern IntPtr sel_registerName(string name);
    [DllImport(ObjC)] static extern IntPtr objc_getClass(string name);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] static extern IntPtr SendGetPtr(IntPtr receiver, IntPtr selector);
    // An Objective-C BOOL is one byte (C# would pass and read four without MarshalAs)
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] static extern void SendSetBool(IntPtr receiver, IntPtr selector, [MarshalAs(UnmanagedType.I1)] bool value);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] static extern void Send(IntPtr receiver, IntPtr selector);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] [return: MarshalAs(UnmanagedType.I1)] static extern bool SendRespondsTo(IntPtr receiver, IntPtr selector, IntPtr asked);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] static extern nuint SendGetULong(IntPtr receiver, IntPtr selector);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] static extern void SendSetULong(IntPtr receiver, IntPtr selector, nuint value);

    // NSWindowCollectionBehavior
    const nuint CanJoinAllSpaces = 1 << 0;
    const nuint Stationary = 1 << 4;
    const nuint IgnoresCycle = 1 << 6;

    /// <summary>
    /// Brings PinList to the front. An app without a Dock icon doesn't come forward by itself when it shows a
    /// window, so the PinList window would open behind the app in use.
    /// </summary>
    public static void Activate()
    {
        if (!OperatingSystem.IsMacOS()) return;
        try
        {
            var app = SendGetPtr(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
            // macOS 14 and later: activate (activateIgnoringOtherApps: is deprecated there and may be ignored)
            var activate = sel_registerName("activate");
            if (SendRespondsTo(app, sel_registerName("respondsToSelector:"), activate)) Send(app, activate);
            else SendSetBool(app, sel_registerName("activateIgnoringOtherApps:"), true);
        }
        catch (Exception ex) { Store.Log("Bring to front: " + ex.Message); }
    }

    public static void PinToDesktop(Window window)
    {
        if (!OperatingSystem.IsMacOS() || window.TryGetPlatformHandle() is not { HandleDescriptor: "NSWindow" } h || h.Handle == IntPtr.Zero)
            return;
        try
        {
            // not on every Space (it would show on top of full screen apps), but unmoved by Show Desktop and Cmd+`
            var behavior = SendGetULong(h.Handle, sel_registerName("collectionBehavior")) & ~CanJoinAllSpaces;
            SendSetULong(h.Handle, sel_registerName("setCollectionBehavior:"), behavior | Stationary | IgnoresCycle);
        }
        catch (Exception ex) { Store.Log("Desktop widget behavior: " + ex.Message); }
    }
}
#endif
