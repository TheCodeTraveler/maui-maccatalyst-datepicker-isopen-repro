using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using UIKit;

namespace Repro;

// The workaround. A subclass, so that the other pickers in this repro keep the .NET MAUI behavior
public class PopoverDatePicker : DatePicker
{
	CalendarViewController? openCalendar;

	public PopoverDatePicker()
	{
		// IsOpen can be set before the picker is on screen, when nothing can be presented yet
		Loaded += (_, _) => Handler?.UpdateValue(nameof(IsOpen));
		// The popover points at the view of the handler that goes away
		HandlerChanging += (_, _) => DismissCalendar();
	}

	public static void AddMapping() => DatePickerHandler.Mapper.AppendToMapping(nameof(IDatePicker.IsOpen), (handler, view) =>
	{
		if (view is PopoverDatePicker datePicker)
		{
			datePicker.ShowOrDismissCalendar(handler.PlatformView);
		}
	});

	void ShowOrDismissCalendar(UIDatePicker platformView)
	{
		if (!IsOpen)
		{
			DismissCalendar();
		}
		// A click already opens the built-in calendar, and .NET MAUI then sets IsOpen to true
		else if (openCalendar is null && platformView.Enabled && !IsBeingEdited(platformView)
			&& platformView.Window?.RootViewController is UIViewController rootViewController)
		{
			openCalendar = new CalendarViewController(this, platformView);
			GetTopViewController(rootViewController).PresentViewController(openCalendar, true, null);
		}
	}

	void DismissCalendar() => openCalendar?.DismissViewController(true, null);

	void OnCalendarDismissed()
	{
		openCalendar = null;
		IsOpen = false;
	}

	static bool IsBeingEdited(UIView view) => view.IsFirstResponder || view.Subviews.Any(IsBeingEdited);

	static UIViewController GetTopViewController(UIViewController viewController) =>
		viewController.PresentedViewController is UIViewController presented ? GetTopViewController(presented) : viewController;

	sealed class CalendarViewController : UIViewController
	{
		// Weak, so that UIKit's references to the popover can't keep the page alive
		readonly WeakReference<PopoverDatePicker> owner;

		public CalendarViewController(PopoverDatePicker datePicker, UIDatePicker platformView)
		{
			var weakOwner = owner = new(datePicker);
			var calendar = new UIDatePicker
			{
				Mode = UIDatePickerMode.Date,
				PreferredDatePickerStyle = UIDatePickerStyle.Inline,
				// .NET MAUI's picker keeps its dates in UTC
				TimeZone = platformView.TimeZone,
				MinimumDate = platformView.MinimumDate,
				MaximumDate = platformView.MaximumDate,
				Date = platformView.Date,
				TranslatesAutoresizingMaskIntoConstraints = false
			};
			// Captures only the weak reference: a view that holds its own controller is never released
			calendar.ValueChanged += (sender, _) =>
			{
				if (sender is UIDatePicker changedCalendar && weakOwner.TryGetTarget(out var changedDatePicker))
				{
					changedDatePicker.Date = changedCalendar.Date.ToDateTime();
				}
			};

			var view = View ?? throw new InvalidOperationException("The view controller has no view");
			view.AddSubview(calendar);
			NSLayoutConstraint.ActivateConstraints(
			[
				calendar.CenterXAnchor.ConstraintEqualTo(view.SafeAreaLayoutGuide.CenterXAnchor),
				calendar.CenterYAnchor.ConstraintEqualTo(view.SafeAreaLayoutGuide.CenterYAnchor)
			]);
			PreferredContentSize = calendar.SystemLayoutSizeFittingSize(UIView.UILayoutFittingCompressedSize);

			ModalPresentationStyle = UIModalPresentationStyle.Popover;
			if (PopoverPresentationController is UIPopoverPresentationController popover)
			{
				popover.SourceView = platformView;
			}
		}

		// Also runs when the user clicks outside the popover, which .NET MAUI doesn't see
		public override void ViewDidDisappear(bool animated)
		{
			base.ViewDidDisappear(animated);
			if (owner.TryGetTarget(out var datePicker))
			{
				datePicker.OnCalendarDismissed();
			}
		}
	}
}
