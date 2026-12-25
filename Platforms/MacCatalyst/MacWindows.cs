using System.Runtime.InteropServices;
using CoreGraphics;
using Foundation;
using ObjCRuntime;
using UIKit;

namespace Repro;

// Only for the automated run. The built-in calendar is an AppKit window, which UIKit can't see
static class MacWindows
{
	const nuint leftMouseDown = 1, leftMouseUp = 2;

	static NSObject Application => Runtime.GetNSObject(SendMessage(Class.GetHandle("NSApplication"), Selector.GetHandle("sharedApplication")))
		?? throw new InvalidOperationException("No NSApplication");

	static IEnumerable<NSObject> VisibleWindows => (NSArray.FromArray<NSObject>((NSArray)Application.ValueForKey(new("windows")))
		?? throw new InvalidOperationException("No NSWindow list")).Where(window => IsTrue(window, "visible"));

	public static void Activate() => SendMessage(Application.Handle, Selector.GetHandle("activateIgnoringOtherApps:"), true);

	public static string Describe(Page page, View view)
	{
		var windows = VisibleWindows.Select(window => $"{window.Class.Name}{DescribeSize(GetFrame(window).Size)}").ToList();
		var presented = GetPresentedViewController(page);
		return $"active={IsTrue(Application, "active")} idiom={UIDevice.CurrentDevice.UserInterfaceIdiom} firstResponder={DescribeFirstResponder(view)} popoverCalendar={DescribePopoverCalendar(presented)} presented={presented?.GetType().Name ?? "none"} visibleWindows={windows.Count} [{string.Join("; ", windows)}]";
	}

	// Posted to this app only, so it needs no permission, and AppKit handles it like a real click
	public static void Click(View view)
	{
		var platformView = (UIView)view.Handler!.PlatformView!;
		var uiWindow = platformView.Window!;
		var target = GetSubviews(platformView).OfType<UITextField>().FirstOrDefault() ?? platformView;
		var rectangle = target.ConvertRectToView(target.Bounds, null);
		var macWindow = VisibleWindows.First(window => window.Class.Name == "UINSWindow");
		var frame = GetFrame(macWindow);
		var location = new CGPoint(rectangle.GetMidX() / uiWindow.Bounds.Width * frame.Width, frame.Height - rectangle.GetMidY() / uiWindow.Bounds.Height * frame.Height);
		var windowNumber = ((NSNumber)macWindow.ValueForKey(new("windowNumber"))).NIntValue;

		foreach (var type in new[] { leftMouseDown, leftMouseUp })
		{
			var mouseEvent = CreateMouseEvent(Class.GetHandle("NSEvent"), Selector.GetHandle("mouseEventWithType:location:modifierFlags:timestamp:windowNumber:context:eventNumber:clickCount:pressure:"),
				type, location, 0, NSProcessInfo.ProcessInfo.SystemUptime, windowNumber, 0, 0, 1, type == leftMouseDown ? 1 : 0);
			SendMessage(Application.Handle, Selector.GetHandle("postEvent:atStart:"), mouseEvent, false);
		}
	}

	// Changes the date in the workaround's popover the way a user's choice does
	public static void ChooseDateFiveDaysLater(Page page)
	{
		var calendar = FindPopoverCalendar(GetPresentedViewController(page)) ?? throw new InvalidOperationException("No calendar in a popover");
		calendar.Date = calendar.Date.AddSeconds(TimeSpan.FromDays(5).TotalSeconds);
		calendar.SendActionForControlEvents(UIControlEvent.ValueChanged);
	}

	static UIViewController? GetPresentedViewController(Page page) => ((UIView)page.Handler!.PlatformView!).Window?.RootViewController?.PresentedViewController;

	static UIDatePicker? FindPopoverCalendar(UIViewController? presented) => presented?.View is UIView view ? GetSubviews(view).OfType<UIDatePicker>().FirstOrDefault() : null;

	// A presented controller proves nothing yet: its calendar could be empty or cut off
	static string DescribePopoverCalendar(UIViewController? presented)
	{
		if (presented?.View is not UIView popoverView || FindPopoverCalendar(presented) is not UIDatePicker calendar)
		{
			return "none";
		}

		var isFullyVisible = calendar.Window is not null && !calendar.Hidden && calendar.Frame.Width > 100 && calendar.Frame.Height > 100
			&& popoverView.Bounds.Inset(-1, -1).Contains(calendar.Frame);
		return $"{(isFullyVisible ? "visible" : "cutOff")}{DescribeSize(calendar.Frame.Size)}";
	}

	static string DescribeSize(CGSize size) => FormattableString.Invariant($"({size.Width:0} x {size.Height:0})");

	static string DescribeFirstResponder(View view) => view.Handler?.PlatformView is UIView platformView
		? GetSubviews(platformView).Prepend(platformView).FirstOrDefault(subview => subview.IsFirstResponder)?.Class.Name ?? "none"
		: "none";

	static IEnumerable<UIView> GetSubviews(UIView view) => view.Subviews.SelectMany(subview => GetSubviews(subview).Prepend(subview));

	static bool IsTrue(NSObject target, string key) => ((NSNumber)target.ValueForKey(new(key))).BoolValue;

	static CGRect GetFrame(NSObject window) => ((NSValue)window.ValueForKey(new("frame"))).CGRectValue;

	[DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
	static extern IntPtr SendMessage(IntPtr receiver, IntPtr selector);

	[DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
	static extern void SendMessage(IntPtr receiver, IntPtr selector, [MarshalAs(UnmanagedType.I1)] bool value);

	[DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
	static extern void SendMessage(IntPtr receiver, IntPtr selector, IntPtr value, [MarshalAs(UnmanagedType.I1)] bool flag);

	[DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
	static extern IntPtr CreateMouseEvent(IntPtr receiver, IntPtr selector, nuint type, CGPoint location, nuint modifierFlags, double timestamp, nint windowNumber, IntPtr context, nint eventNumber, nint clickCount, float pressure);
}
