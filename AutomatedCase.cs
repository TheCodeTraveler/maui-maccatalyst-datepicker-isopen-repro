using System.ComponentModel;

namespace Repro;

// REPRO_CASE is <control>-<way to open it>, for example DatePicker-button. The app logs what is open, then quits.
static class AutomatedCase
{
	public static ContentPage CreatePage(string name)
	{
		var (controlName, way) = (name.Split('-')[0], name.Split('-')[1]);
		var (openedCount, closedCount) = (0, 0);

		var (picker, isOpenProperty) = controlName switch
		{
			"DatePicker" => (CreateDatePicker(new DatePicker()), DatePicker.IsOpenProperty),
			"PopoverDatePicker" => (CreateDatePicker(new PopoverDatePicker()), DatePicker.IsOpenProperty),
			"TimePicker" => (CreateTimePicker(), TimePicker.IsOpenProperty),
			_ => throw new InvalidOperationException(name)
		};
		picker.HorizontalOptions = LayoutOptions.Start;

		var openState = new OpenState();
		var label = new Label { Text = name, HorizontalOptions = LayoutOptions.Start };
		var button = new Button { Text = "Open", HorizontalOptions = LayoutOptions.Start };
		button.Clicked += (_, _) => picker.SetValue(isOpenProperty, true);

		if (way is "initializer")
		{
			picker.SetValue(isOpenProperty, true);
		}
		else if (way is "binding")
		{
			picker.SetBinding(isOpenProperty, static (OpenState state) => state.IsOpen, source: openState);
		}

		var page = new ContentPage { Content = new VerticalStackLayout { Padding = 80, Spacing = 12, Children = { label, picker, button } } };
		page.Loaded += async (_, _) =>
		{
			try
			{
				await Task.Delay(1500);
				MacWindows.Activate();
				await Task.Delay(1500);
				if (way is not "initializer")
				{
					LogStage("before");
				}

				switch (way)
				{
					case "button" or "dismiss" or "disconnect":
						((IButtonController)button).SendClicked();
						break;
					case "binding":
						openState.IsOpen = true;
						break;
					case "focus":
						Log($"Focus() returned {picker.Focus()}");
						break;
					case "click":
						MacWindows.Click(picker);
						break;
				}

				await Task.Delay(3000);
				LogStage("open");
				// Time for the script's picture
				await Task.Delay(1500);

				if (controlName is "PopoverDatePicker" && way is "button")
				{
					MacWindows.ChooseDateFiveDaysLater(page);
				}

				if (way is "click" || controlName is "PopoverDatePicker")
				{
					switch (way)
					{
						case "dismiss":
							// What a user does to close a popover
							MacWindows.Click(label);
							break;
						case "disconnect":
							// What .NET MAUI does when the app closes the page
							picker.DisconnectHandlers();
							break;
						default:
							picker.SetValue(isOpenProperty, false);
							break;
					}

					await Task.Delay(2500);
					LogStage("closed");
				}

				Log("DONE");
			}
			catch (Exception e)
			{
				Log($"FAILED {e}");
			}

			Environment.Exit(0);
		};
		return page;

		void LogStage(string stage) => Log($"stage={stage} IsOpen={picker.GetValue(isOpenProperty)} opened={openedCount} closed={closedCount} {DescribeDate()}{MacWindows.Describe(page, picker)}");

		string DescribeDate() => picker is DatePicker datePicker ? FormattableString.Invariant($"date={datePicker.Date:yyyy-MM-dd} ") : "";

		void Log(string line) => Console.WriteLine(FormattableString.Invariant($"ISOPEN {name} {line}"));

		View CreateDatePicker(DatePicker datePicker)
		{
			datePicker.Date = new DateTime(2026, 6, 15);
			datePicker.Opened += (_, _) => openedCount++;
			datePicker.Closed += (_, _) => closedCount++;
			return datePicker;
		}

		View CreateTimePicker()
		{
			var timePicker = new TimePicker { Time = new TimeSpan(7, 30, 0) };
			timePicker.Opened += (_, _) => openedCount++;
			timePicker.Closed += (_, _) => closedCount++;
			return timePicker;
		}
	}
}

// Public: the binding source generator needs it
public sealed class OpenState : INotifyPropertyChanged
{
	public event PropertyChangedEventHandler? PropertyChanged;

	public bool IsOpen
	{
		get;
		set
		{
			field = value;
			PropertyChanged?.Invoke(this, new(nameof(IsOpen)));
		}
	}
}
